using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Net;
using MediaBrowser.Model.Services;

namespace SmartPlaylist.Api
{
    [Authenticated]
    public class PlaylistLogService : IService, IRequiresRequest
    {
        private readonly ISessionContext _sessionContext;
        public IRequest Request { get; set; }

        public PlaylistLogService(ISessionContext sessionContext)
        {
            _sessionContext = sessionContext;
        }

        public async Task Get(LogFileRequest request)
        {
            if (request == null || !Guid.TryParse(request.Id, out var playlistId))
                throw new ArgumentException("Invalid smart playlist identifier.");

            var user = GetUser();
            if (user == null)
                throw new SecurityException("A user session is required to access playlist logs.");

            await Request.Response.TransmitFile(Plugin.Instance.SmartPlaylistStore.GetLogFilePath(user.Id, playlistId.ToString("D"))
                , 0, 0, MediaBrowser.Model.IO.FileShareMode.Read, CancellationToken.None);
        }

        private User GetUser()
        {
            return _sessionContext.GetUser(Request);
        }
    }
}