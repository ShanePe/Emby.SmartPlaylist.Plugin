using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Net;
using MediaBrowser.Model.Services;
using SmartPlaylist.Contracts;
using SmartPlaylist.Infrastructure;
using SmartPlaylist.Services.SmartPlaylist;

namespace SmartPlaylist.Api
{
    [Authenticated]
    public class IOService : IService, IRequiresRequest
    {
        private readonly ISmartPlaylistStore _smartPlaylistStore;
        private readonly ISessionContext _sessionContext;
        public IRequest Request { get; set; }

        public IOService(ISessionContext sessionContext)
        {
            _sessionContext = sessionContext;
            _smartPlaylistStore = Plugin.Instance.SmartPlaylistStore;
        }

        public async Task Get(ExportPlaylists request)
        {
            string tempFile = string.Empty;
            try
            {
                if (request == null || string.IsNullOrEmpty(request.payload))
                    throw new ArgumentException("No playlists were selected for export.");

                byte[] decodedBytes = Convert.FromBase64String(request.payload);
                string[] requestedIds = Encoding.UTF8.GetString(decodedBytes).Split(',');
                var user = GetUser();
                var isAdminOrApiKey = user == null || user.Policy?.IsAdministrator == true;
                var entries = new List<(Guid UserId, string Id)>();

                foreach (var requestedId in requestedIds)
                {
                    if (!Guid.TryParse(requestedId, out var playlistId))
                        throw new ArgumentException("Invalid smart playlist identifier.");

                    var playlist = await _smartPlaylistStore.GetSmartPlaylistAsync(playlistId).ConfigureAwait(false);
                    if (playlist == null)
                        continue;

                    if (!isAdminOrApiKey && playlist.UserId != user.Id)
                        throw new SecurityException("Access denied to another user's smart playlist.");

                    entries.Add((playlist.UserId, playlistId.ToString("D")));
                }

                tempFile = await _smartPlaylistStore.ExportAsync(entries).ConfigureAwait(false);

                Request.Response.AddHeader("Content-Disposition", "attachment; filename=\"" + Path.GetFileName(tempFile) + "\"");
                await Request.Response.TransmitFile(
                    tempFile,
                    0,
                    0,
                    MediaBrowser.Model.IO.FileShareMode.Read,
                    CancellationToken.None).ConfigureAwait(false);
            }
            finally
            {
                if (!string.IsNullOrEmpty(tempFile))
                    _smartPlaylistStore.Delete(tempFile);
            }
        }

        public async Task<ResponseDto<string>> Post(Import import)
        {
            try
            {
                if (import == null)
                    throw new ArgumentException("Invalid import request.");

                var user = GetUser();
                if (user == null)
                    throw new SecurityException("A user session is required to import playlists.");

                if (string.Equals(import?.type, "import", StringComparison.OrdinalIgnoreCase))
                {
                    if (string.IsNullOrEmpty(import.UploadFile)
                        || import.UploadFile.Length > ((SmartPlaylistStore.MaxImportArchiveBytes + 2L) / 3L * 4L) + 128L)
                        throw new ArgumentException("Invalid or oversized ZIP upload.");

                    DataUrl data = new DataUrl(import.UploadFile);
                    if (!string.Equals(data.ContentType, "application/zip", StringComparison.OrdinalIgnoreCase))
                        throw new Exception("Invalid uploaded file, expected a zip file.");

                    var res = await _smartPlaylistStore.ImportAsync(data.FileData, user.Id).ConfigureAwait(false);

                    return ResponseDto<string>.CreateSuccess(res);
                }

                throw new ArgumentException("Invalid import type.");
            }
            catch (Exception ex)
            {
                return ResponseDto<string>.CreateError(ex.Message);
            }
        }

        private User GetUser()
        {
            return _sessionContext.GetUser(Request);
        }
    }
}