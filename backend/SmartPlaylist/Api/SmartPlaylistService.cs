using System;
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

        public SmartPlaylistService(ISessionContext sessionContext)
        {
            _sessionContext = sessionContext;

            _messageBus = Plugin.Instance.MessageBus;
            _smartPlaylistStore = Plugin.Instance.SmartPlaylistStore;
            _smartPlaylistValidator = Plugin.Instance.SmartPlaylistValidator;
            _folderRepository = Plugin.Instance.FolderRepository;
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

                SmartPlaylistDto responsePlaylist = request;
                var updateCommand = new UpdateSmartPlaylistCommand(playlistId, ExecutionModes.OnSave);
                if (persistedPlaylist == null)
                {
                    await Plugin.Instance.SmartPlaylistCommandHandler.HandleAsync(updateCommand).ConfigureAwait(false);
                    responsePlaylist = await _smartPlaylistStore.GetSmartPlaylistAsync(playlistId).ConfigureAwait(false)
                        ?? request;
                }
                else
                {
                    _messageBus.Publish(updateCommand);
                }

                SetPlaylistImageId(responsePlaylist);

                return ResponseDto<SmartPlaylistDto>.CreateSuccess(responsePlaylist);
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
                Playlists = playlists
            };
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