using System;
using System.Linq;
using System.Threading.Tasks;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Net;
using MediaBrowser.Model.Services;
using SmartPlaylist.Handlers.Commands;
using SmartPlaylist.Infrastructure.MessageBus;
using SmartPlaylist.Services.SmartPlaylist;
using SmartPlaylist.Services;
using SmartPlaylist.Adapters;
using SmartPlaylist.Contracts;
using SmartPlaylist.Domain.CriteriaDefinition;
using SmartPlaylist.Domain.CriteriaDefinition.CriteriaDefinitions;

namespace SmartPlaylist.Api
{
    [Authenticated]
    public class SmartPlaylistService : IService, IRequiresRequest
    {
        private readonly MessageBus _messageBus;
        private readonly ISessionContext _sessionContext;
        private readonly ISmartPlaylistStore _smartPlaylistStore;
        private readonly SmartPlaylistValidator _smartPlaylistValidator;
        private readonly IFolderRepository _folderRepository;
        private readonly SmartPlaylistPreviewService _previewService;
        private readonly SmartPlaylistDistributeService _distributeService;

        public SmartPlaylistService(ISessionContext sessionContext)
        {
            _sessionContext = sessionContext;

            _messageBus = Plugin.Instance.MessageBus;
            _smartPlaylistStore = Plugin.Instance.SmartPlaylistStore;
            _smartPlaylistValidator = Plugin.Instance.SmartPlaylistValidator;
            _folderRepository = Plugin.Instance.FolderRepository;
            _previewService = new SmartPlaylistPreviewService(
                Plugin.Instance.FolderRepository,
                Plugin.Instance.SmartPlaylistStore,
                Plugin.Instance.SmartPlaylistValidator,
                Plugin.Instance.UserItemsProvider);
            _distributeService = new SmartPlaylistDistributeService(
                Plugin.Instance.FolderRepository,
                Plugin.Instance.SmartPlaylistStore,
                Plugin.Instance.SmartPlaylistValidator,
                Plugin.Instance.UserManager,
                Plugin.Instance.MessageBus);
        }

        public IRequest Request { get; set; }

        public async Task<Contracts.ResponseDto<SmartPlaylistDto>> Post(SaveSortJobPlaylist request)
        {
            try
            {
                if (request == null)
                    return ResponseDto<SmartPlaylistDto>.CreateError("Invalid playlist payload.");

                var user = GetUser();
                var isAdminOrApiKey = IsAdminOrApiKey(user);
                if (user == null && request.UserId == Guid.Empty)
                    throw new SecurityException("Authenticated user context is required.");

                if (!Guid.TryParse(request.Id, out var playlistId))
                    return ResponseDto<SmartPlaylistDto>.CreateError("Invalid smart playlist identifier.");

                var persistedPlaylist = await _smartPlaylistStore.GetSmartPlaylistAsync(playlistId).ConfigureAwait(false);
                if (persistedPlaylist != null)
                {
                    EnsurePlaylistAccess(persistedPlaylist, user, isAdminOrApiKey);
                    request.UserId = persistedPlaylist.UserId;
                }
                else if (user != null && !isAdminOrApiKey)
                {
                    request.UserId = user.Id;
                }
                else if (request.UserId == Guid.Empty && user != null)
                {
                    request.UserId = user.Id;
                }

                if (request.UserId == Guid.Empty)
                    throw new SecurityException("A playlist owner is required.");

                SetTrustedPlaylistFields(request, persistedPlaylist);
                SetMissingPlaylistDefaults(request);
                if (request.RulesTree == null || request.RulesTree.Length == 0)
                    return ResponseDto<SmartPlaylistDto>.CreateError("At least one rule is required.");
                _smartPlaylistValidator.Validate(request);

                Domain.SmartPlaylist smartPlaylist = new Domain.SmartPlaylist(request);
                smartPlaylist.SortJob.LastUpdated = DateTime.Now;

                if (smartPlaylist.SortJob.Enabled && smartPlaylist.SortJob.NextUpdate == null)
                    smartPlaylist.SortJob.UpdateNextUpdate();

                Contracts.SmartPlaylistDto dto = smartPlaylist.ToDto();
                _smartPlaylistStore.Save(dto);
                SetPlaylistImageId(dto);

                return ResponseDto<SmartPlaylistDto>.CreateSuccess(dto);
            }
            catch (SecurityException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Plugin.Instance.Logger.ErrorException($"Error saving smart playlist: {ex.Message}", ex);
                return ResponseDto<SmartPlaylistDto>.CreateError(ex.Message);
            }
        }
        public async Task<Contracts.ResponseDto<SmartPlaylistDto>> Post(SaveSmartPlaylist request)
        {
            try
            {
                if (request == null)
                    return ResponseDto<SmartPlaylistDto>.CreateError("Invalid playlist payload.");

                var user = GetUser();
                var isAdminOrApiKey = IsAdminOrApiKey(user);
                if (user == null && request.UserId == Guid.Empty)
                    throw new SecurityException("Authenticated user context is required.");

                if (!Guid.TryParse(request.Id, out var playlistId))
                    return ResponseDto<SmartPlaylistDto>.CreateError("Invalid smart playlist identifier.");

                var persistedPlaylist = await _smartPlaylistStore.GetSmartPlaylistAsync(playlistId).ConfigureAwait(false);
                if (persistedPlaylist != null)
                {
                    EnsurePlaylistAccess(persistedPlaylist, user, isAdminOrApiKey);
                    request.UserId = persistedPlaylist.UserId;
                }
                else if (user != null && !isAdminOrApiKey)
                    request.UserId = user.Id;
                else if (request.UserId == Guid.Empty && user != null)
                    request.UserId = user.Id;

                if (request.UserId == Guid.Empty)
                    throw new SecurityException("A playlist owner is required.");

                SetTrustedPlaylistFields(request, persistedPlaylist);
                SetMissingPlaylistDefaults(request);
                if (request.RulesTree == null || request.RulesTree.Length == 0)
                    return ResponseDto<SmartPlaylistDto>.CreateError("At least one rule is required.");
                request.LastShuffleUpdate = DateTimeOffset.Now.Date;
                _smartPlaylistValidator.Validate(request);
                await EnsureLinkedSourceAccessAsync(request, user, isAdminOrApiKey).ConfigureAwait(false);

                request.LastUpdated = DateTime.Now;
                _smartPlaylistStore.Save(request);

                _messageBus.Publish(new UpdateSmartPlaylistCommand(playlistId, ExecutionModes.OnSave));
                SetPlaylistImageId(request);

                return ResponseDto<SmartPlaylistDto>.CreateSuccess(request);
            }
            catch (SecurityException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Plugin.Instance.Logger.ErrorException($"Error saving smart playlist: {ex.Message}", ex);
                return ResponseDto<SmartPlaylistDto>.CreateError(ex.Message);
            }
        }

        public async Task Delete(DeleteSmartPlaylist request)
        {
            try
            {
                if (request == null || !Guid.TryParse(request.Id, out var playlistId))
                    throw new ArgumentException("Invalid smart playlist identifier.");

                var user = GetUser();
                var isAdminOrApiKey = IsAdminOrApiKey(user);
                var playlist = await _smartPlaylistStore.GetSmartPlaylistAsync(playlistId).ConfigureAwait(false);
                if (playlist == null)
                    return;

                EnsurePlaylistAccess(playlist, user, isAdminOrApiKey);
                if (!request.Keep)
                    _folderRepository.Remove(SmartPlaylistAdapter.Adapt(playlist));
                _smartPlaylistStore.Delete(playlist.UserId, playlistId.ToString("D"));
            }
            catch (SecurityException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Plugin.Instance.Logger.Error($"Error deleting smart playlist: {ex.Message}", request);
            }
        }

        public async Task<object> Get(GetAppData request)
        {
            var user = GetUser();
            var playlists = user == null
                ? await _smartPlaylistStore.GetAllSmartPlaylistsAsync().ConfigureAwait(false)
                : await _smartPlaylistStore.LoadPlaylistsAsync(user.Id).ConfigureAwait(false);

            foreach (var playlist in playlists)
            {
                SetPlaylistImageId(playlist);
            }

            return new AppDataResponse
            {
                Playlists = playlists,
                StarterTemplates = user == null
                    ? Array.Empty<StarterPlaylistTemplateDto>()
                    : await Plugin.Instance.UserStarterTemplateStore.LoadAsync(user.Id).ConfigureAwait(false),
                Sources = user == null ? SourceDto.All : SourceDto.GetForUser(user),
                Users = user == null || user.Policy?.IsAdministrator == true
                    ? UserDto.All
                    : new[] { new UserDto { Id = user.Id.ToString(), Name = user.Name } },
                IsAdmin = user == null || user.Policy?.IsAdministrator == true,
                RulesCriteriaDefinitions = DefinedCriteriaDefinitions.All
                    .Select(definition => definition is LibraryCriteriaDefinition
                        ? new LibraryCriteriaDefinition(user)
                        : definition)
                    .ToArray()
            };
        }

        public async Task<ResponseDto<StarterPlaylistTemplateDto>> Post(SaveUserPlaylistTemplate request)
        {
            try
            {
                if (request == null)
                    return ResponseDto<StarterPlaylistTemplateDto>.CreateError("Invalid starter template payload.");

                var user = GetUser();
                if (user == null)
                    throw new SecurityException("An authenticated Emby user is required for starter templates.");

                var name = request.Name?.Trim();
                var description = request.Description?.Trim() ?? string.Empty;
                if (string.IsNullOrWhiteSpace(name) || name.Length > 100)
                    return ResponseDto<StarterPlaylistTemplateDto>.CreateError(
                        "A template name of 1 to 100 characters is required.");
                if (string.IsNullOrWhiteSpace(description) || description.Length > 250)
                    return ResponseDto<StarterPlaylistTemplateDto>.CreateError(
                        "A template description of 1 to 250 characters is required.");
                if (request.Playlist == null
                    || request.Playlist.RulesTree == null
                    || request.Playlist.RulesTree.Length == 0
                    || request.Playlist.RulesTree.Length > 500)
                    return ResponseDto<StarterPlaylistTemplateDto>.CreateError(
                        "A template must contain between 1 and 500 rule nodes.");

                var playlist = request.Playlist;
                SetMissingPlaylistDefaults(playlist);
                playlist.Id = Guid.Empty.ToString("D");
                playlist.Name = name;
                playlist.UserId = user.Id;
                playlist.InternalId = 0;
                playlist.ImageId = null;
                playlist.OriginalSmartType = playlist.SmartType;
                playlist.ForceCreate = false;
                playlist.TemplateId = string.Empty;
                playlist.LastShuffleUpdate = null;
                playlist.LastUpdated = null;
                playlist.LastSync = null;
                playlist.SyncCount = 0;
                playlist.LastSyncDuration = 0;
                playlist.Status = null;

                foreach (var node in playlist.RulesTree)
                {
                    if (node?.Data?.Criteria != null)
                        node.Data.Criteria.UserId = user.Id.ToString("D");
                }

                var sortJob = playlist.SortJob;
                playlist.SortJob = new SortJobDto
                {
                    Enabled = sortJob.Enabled,
                    UpdateType = sortJob.UpdateType,
                    OrderBy = sortJob.OrderBy,
                    ThenBys = sortJob.ThenBys
                };

                var template = new StarterPlaylistTemplateDto
                {
                    Id = Guid.NewGuid().ToString("D"),
                    Name = name,
                    Description = description,
                    Playlist = playlist
                };
                var savedTemplate = await Plugin.Instance.UserStarterTemplateStore
                    .SaveAsync(user.Id, template)
                    .ConfigureAwait(false);

                return ResponseDto<StarterPlaylistTemplateDto>.CreateSuccess(savedTemplate);
            }
            catch (SecurityException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Plugin.Instance.Logger.ErrorException($"Error saving starter template: {ex.Message}", ex);
                return ResponseDto<StarterPlaylistTemplateDto>.CreateError(ex.Message);
            }
        }

        public async Task<ResponseDto<bool>> Delete(DeleteUserPlaylistTemplate request)
        {
            try
            {
                if (request == null || !Guid.TryParse(request.Id, out var templateId))
                    return ResponseDto<bool>.CreateError("Invalid starter template identifier.");

                var user = GetUser();
                if (user == null)
                    throw new SecurityException("An authenticated Emby user is required for starter templates.");

                var deleted = await Plugin.Instance.UserStarterTemplateStore
                    .DeleteAsync(user.Id, templateId)
                    .ConfigureAwait(false);
                if (!deleted)
                    return ResponseDto<bool>.CreateError("The starter template was not found.");

                return ResponseDto<bool>.CreateSuccess(true);
            }
            catch (SecurityException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Plugin.Instance.Logger.ErrorException($"Error deleting starter template: {ex.Message}", ex);
                return ResponseDto<bool>.CreateError(ex.Message);
            }
        }

        public async Task<ResponseDto<SmartPlaylistPreviewDto>> Post(PreviewSmartPlaylist request)
        {
            try
            {
                if (request == null)
                    return ResponseDto<SmartPlaylistPreviewDto>.CreateError("Invalid playlist payload.");

                var user = GetUser();
                var targetUser = user;
                if (user == null)
                {
                    if (request.UserId == Guid.Empty)
                        throw new SecurityException("A playlist owner is required.");
                    targetUser = Plugin.Instance.UserManager.GetUserById(request.UserId);
                }

                if (targetUser == null)
                    throw new SecurityException("The requested user does not exist.");

                var preview = await _previewService.PreviewAsync(request, targetUser).ConfigureAwait(false);
                return ResponseDto<SmartPlaylistPreviewDto>.CreateSuccess(preview);
            }
            catch (SecurityException)
            {
                throw;
            }
            catch (UnauthorizedAccessException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Plugin.Instance.Logger.Error($"Error previewing smart playlist: {ex.Message}", request);
                return ResponseDto<SmartPlaylistPreviewDto>.CreateError(ex.Message);
            }
        }

        public async Task<ResponseDto<DistributePlaylistResultDto>> Post(DistributeSmartPlaylist request)
        {
            try
            {
                var user = GetUser();
                var result = await _distributeService.DistributeAsync(request, user).ConfigureAwait(false);
                return ResponseDto<DistributePlaylistResultDto>.CreateSuccess(result);
            }
            catch (SecurityException)
            {
                throw;
            }
            catch (UnauthorizedAccessException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Plugin.Instance.Logger.Error($"Error distributing smart playlist: {ex.Message}", request);
                return ResponseDto<DistributePlaylistResultDto>.CreateError(ex.Message);
            }
        }

        private User GetUser()
        {
            return _sessionContext.GetUser(Request);
        }

        private static bool IsAdminOrApiKey(User user)
        {
            return user == null || user.Policy?.IsAdministrator == true;
        }

        private static void EnsurePlaylistAccess(SmartPlaylistDto playlist, User user, bool isAdminOrApiKey)
        {
            if (user != null && !isAdminOrApiKey && playlist.UserId != user.Id)
                throw new SecurityException("Access denied to another user's smart playlist.");
        }

        private static void SetTrustedPlaylistFields(SmartPlaylistDto request, SmartPlaylistDto persistedPlaylist)
        {
            request.ImageId = null;

            if (persistedPlaylist == null)
            {
                request.InternalId = 0;
                request.ForceCreate = false;
                request.OriginalSmartType = request.SmartType;
                return;
            }

            request.InternalId = persistedPlaylist.InternalId;
            request.ForceCreate = !string.Equals(
                persistedPlaylist.SmartType,
                request.SmartType,
                StringComparison.OrdinalIgnoreCase);
            request.OriginalSmartType = string.IsNullOrWhiteSpace(persistedPlaylist.OriginalSmartType)
                ? persistedPlaylist.SmartType
                : persistedPlaylist.OriginalSmartType;
        }

        private static void SetPlaylistImageId(SmartPlaylistDto playlist)
        {
            var item = playlist.InternalId > 0
                ? Plugin.Instance.LibraryManager.GetItemById(playlist.InternalId)
                : null;
            playlist.ImageId = item?.Id.ToString("D");
        }

        internal static void SetMissingPlaylistDefaults(SmartPlaylistDto playlist)
        {
            playlist.Limit = playlist.Limit ?? new SmartPlaylistLimitDto();
            playlist.NewItemOrder = playlist.NewItemOrder ?? SmartPlaylistNewItemOrderDto.Default;
            playlist.SmartType = playlist.SmartType ?? "Playlist";
            playlist.OriginalSmartType = playlist.OriginalSmartType ?? playlist.SmartType;
            playlist.CollectionMode = playlist.CollectionMode ?? "Item";
            playlist.UpdateType = playlist.UpdateType ?? "Live";
            playlist.SourceType = playlist.SourceType ?? "Media Items";
            playlist.SortJob = playlist.SortJob ?? SortJobDto.Default;
            playlist.UISections = playlist.UISections ?? UISectionsDto.Default;
            playlist.Notes = playlist.Notes ?? string.Empty;
        }

        private async Task EnsureLinkedSourceAccessAsync(SmartPlaylistDto playlist, User user, bool isAdminOrApiKey)
        {
            if (isAdminOrApiKey
                || !string.Equals(playlist.SourceType, "Smart Playlist (Execute)", StringComparison.OrdinalIgnoreCase)
                || !Guid.TryParse(playlist.Source?.Id, out var linkedId))
                return;

            var linkedPlaylist = await _smartPlaylistStore.GetSmartPlaylistAsync(linkedId).ConfigureAwait(false);
            if (linkedPlaylist == null || linkedPlaylist.UserId != user.Id)
                throw new SecurityException("Access denied to another user's linked smart playlist.");
        }
    }
}