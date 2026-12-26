using System;
using System.Threading.Tasks;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Net;
using MediaBrowser.Model.Services;
using SmartPlaylist.Contracts;
using SmartPlaylist.Handlers.Commands;
using System.Linq;
using System.Threading;
using SmartPlaylist.Services.SmartPlaylist;

namespace SmartPlaylist.Api
{
    [Authenticated]
    public class PlaylistInfoService : IService, IRequiresRequest
    {
        private readonly ISessionContext _sessionContext;
        public IRequest Request { get; set; }

        public PlaylistInfoService(ISessionContext sessionContext)
        {
            _sessionContext = sessionContext;
        }

        public async Task<object> Get(GetPlaylistItems request)
        {
            if (request == null || !Guid.TryParse(request.Id, out var playlistId))
                throw new ArgumentException("Invalid smart playlist identifier.");

            var user = GetUser();
            var persistedPlaylist = await Plugin.Instance.SmartPlaylistStore.GetSmartPlaylistAsync(playlistId).ConfigureAwait(false);
            if (persistedPlaylist != null)
            {
                EnsurePlaylistAccess(persistedPlaylist, user);
                return getInfo(persistedPlaylist);
            }

            return "{}";
        }

        public ResponseDto<HierarchyStringDto> Post(ExplainPlaylistRules request)
        {
            try
            {
                if (!SmartPlaylistValidator.ValidateCriteriaEmpty(request))
                    throw new Exception("Criteria missing a value.");
                Domain.SmartPlaylist smartPlaylist = new Domain.SmartPlaylist(request);

                return ResponseDto<HierarchyStringDto>.CreateSuccess(smartPlaylist.ExplainRules());
            }
            catch (Exception ex)
            {
                return ResponseDto<HierarchyStringDto>.CreateError($"Error translating: {ex.Message}");
            }
        }

        private SmartPlaylistInfoDto getInfo(SmartPlaylistDto dto)
        {
            SmartPlaylistInfoDto smartPlaylistInfo = SmartPlaylistInfoDto.FromSmartPlaylist(dto);
            var folder = Plugin.Instance.FolderRepository.GetUserPlaylistOrCollectionFolder(new Domain.SmartPlaylist(dto));
            smartPlaylistInfo.Items = folder.GetItems().Select(x => x.Name).ToArray();
            return smartPlaylistInfo;
        }

        public async Task<object> Post(ExecutePlaylist request)
        {
            if (request == null || !Guid.TryParse(request.Id, out var playlistId))
                throw new ArgumentException("Invalid smart playlist identifier.");

            var user = GetUser();
            var smartPlaylist = await Plugin.Instance.SmartPlaylistStore.GetSmartPlaylistAsync(playlistId).ConfigureAwait(false);
            if (smartPlaylist == null)
                return "{}";

            EnsurePlaylistAccess(smartPlaylist, user);

            new Thread(new ThreadStart(async () =>
            {
                await Plugin.Instance.SmartPlaylistCommandHandler.HandleAsync(
                    new UpdateSmartPlaylistCommand(playlistId, ExecutionModes.Manual));
            })).Start();

            return getInfo(smartPlaylist);
        }

        private User GetUser()
        {
            return _sessionContext.GetUser(Request);
        }

        private static void EnsurePlaylistAccess(SmartPlaylistDto playlist, User user)
        {
            if (user != null
                && user.Policy?.IsAdministrator != true
                && playlist.UserId != user.Id)
                throw new SecurityException("Access denied to another user's smart playlist.");
        }
    }
}