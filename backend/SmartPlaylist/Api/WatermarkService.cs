using System;
using System.IO;
using MediaBrowser.Controller.Net;
using MediaBrowser.Model.Services;

namespace SmartPlaylist.Api
{
    [Unauthenticated]
    [Route("/smartplaylist/watermark.png", "GET")]
    public class GetSmartPlaylistWatermark : IReturn<Stream>
    {
    }

    public sealed class WatermarkService : IService, IRequiresRequest
    {
        public IRequest Request { get; set; }

        public Stream Get(GetSmartPlaylistWatermark request)
        {
            var stream = typeof(Plugin).Assembly.GetManifestResourceStream(
                typeof(Plugin).Namespace + ".Configuration.watermark.png");
            if (stream == null)
                throw new InvalidOperationException("The Smart Playlist watermark resource is missing.");

            Request.ResponseContentType = "image/png";
            Request.Response.ContentType = "image/png";
            Request.Response.AddHeader("Cache-Control", "public, max-age=31536000, immutable");
            return stream;
        }
    }
}
