using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediaBrowser.Controller;
using MediaBrowser.Model.Serialization;
using SmartPlaylist.Contracts;

namespace SmartPlaylist.Services.SmartPlaylist
{
    public class UserStarterTemplateStore
    {
        public const int MaxTemplatesPerUser = 100;

        private readonly string _basePath;
        private readonly IJsonSerializer _jsonSerializer;
        private readonly ConcurrentDictionary<Guid, SemaphoreSlim> _userLocks =
            new ConcurrentDictionary<Guid, SemaphoreSlim>();

        public UserStarterTemplateStore(IJsonSerializer jsonSerializer, IServerApplicationPaths applicationPaths)
        {
            _jsonSerializer = jsonSerializer;
            _basePath = Path.Combine(applicationPaths.DataPath, "smartplaylist-templates");
        }

        public async Task<StarterPlaylistTemplateDto[]> LoadAsync(Guid userId)
        {
            var userLock = _userLocks.GetOrAdd(userId, _ => new SemaphoreSlim(1, 1));
            await userLock.WaitAsync().ConfigureAwait(false);
            try
            {
                return await LoadUnsafeAsync(userId).ConfigureAwait(false);
            }
            finally
            {
                userLock.Release();
            }
        }

        public async Task<StarterPlaylistTemplateDto> SaveAsync(
            Guid userId,
            StarterPlaylistTemplateDto template)
        {
            var userLock = _userLocks.GetOrAdd(userId, _ => new SemaphoreSlim(1, 1));
            await userLock.WaitAsync().ConfigureAwait(false);
            try
            {
                var templates = (await LoadUnsafeAsync(userId).ConfigureAwait(false)).ToList();
                var existingIndex = templates.FindIndex(x => x.Id == template.Id);
                if (existingIndex < 0 && templates.Count >= MaxTemplatesPerUser)
                    throw new InvalidOperationException(
                        $"A user can save up to {MaxTemplatesPerUser} starter templates.");

                if (existingIndex < 0)
                    templates.Add(template);
                else
                    templates[existingIndex] = template;

                Directory.CreateDirectory(_basePath);
                _jsonSerializer.SerializeToFile(templates.ToArray(), GetFilePath(userId));
                return template;
            }
            finally
            {
                userLock.Release();
            }
        }

        public async Task<bool> DeleteAsync(Guid userId, Guid templateId)
        {
            var userLock = _userLocks.GetOrAdd(userId, _ => new SemaphoreSlim(1, 1));
            await userLock.WaitAsync().ConfigureAwait(false);
            try
            {
                var templates = (await LoadUnsafeAsync(userId).ConfigureAwait(false)).ToList();
                var remainingTemplates = templates.Where(x => x.Id != templateId.ToString("D")).ToArray();
                if (remainingTemplates.Length == templates.Count)
                    return false;

                _jsonSerializer.SerializeToFile(remainingTemplates, GetFilePath(userId));
                return true;
            }
            finally
            {
                userLock.Release();
            }
        }

        private async Task<StarterPlaylistTemplateDto[]> LoadUnsafeAsync(Guid userId)
        {
            var filePath = GetFilePath(userId);
            if (!File.Exists(filePath))
                return new StarterPlaylistTemplateDto[0];

            using (var stream = new FileStream(
                filePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                4096,
                FileOptions.Asynchronous))
            {
                var templates = await _jsonSerializer
                    .DeserializeFromStreamAsync<StarterPlaylistTemplateDto[]>(stream)
                    .ConfigureAwait(false);
                if (templates == null)
                    throw new InvalidDataException("The saved starter template file is empty.");
                if (templates.Length > MaxTemplatesPerUser)
                    throw new InvalidDataException("The saved starter template file exceeds the template limit.");

                return templates;
            }
        }

        private string GetFilePath(Guid userId)
        {
            if (userId == Guid.Empty)
                throw new ArgumentException("A user is required to access saved starter templates.", nameof(userId));

            return Path.Combine(_basePath, userId.ToString("D") + ".json");
        }
    }
}
