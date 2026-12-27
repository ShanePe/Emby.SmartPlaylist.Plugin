using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using MediaBrowser.Model.Entities;
using SmartPlaylist.Domain.Rule;
using SmartPlaylist.Domain.Values;

namespace SmartPlaylist.Domain.CriteriaDefinition.CriteriaDefinitions
{
    public class StreamVideoRangeCriteriaDefinition : CriteriaDefinition
    {
        private static readonly PropertyInfo VideoRangeProp =
            typeof(MediaStream).GetProperty("VideoRange", BindingFlags.Public | BindingFlags.Instance);
        private static readonly PropertyInfo VideoRangeTypeProp =
            typeof(MediaStream).GetProperty("VideoRangeType", BindingFlags.Public | BindingFlags.Instance);
        private static readonly HashSet<string> AttachedPictureCodecs = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "mjpeg", "png", "bmp", "gif", "webp", "tiff", "image2"
        };

        public override string Name => "Stream: Video Range";
        public override CriteriaDefinitionType Type => new ListValueDefinitionType(Getter.VideoRanges.First());
        public override Value[] Values => Getter.VideoRanges;

        public override Value GetValue(UserItem item)
        {
            var streams = item?.Item?.GetMediaStreams();
            if (streams == null)
                return Value.None;

            var allVideo = streams.Where(stream => stream != null && stream.Type == MediaStreamType.Video).ToArray();
            if (allVideo.Length == 0)
                return Value.None;

            var realVideo = allVideo
                .Where(stream => string.IsNullOrWhiteSpace(stream.Codec) || !AttachedPictureCodecs.Contains(stream.Codec.Trim()))
                .ToArray();
            var selected = realVideo.Length > 0 ? realVideo : allVideo;
            var ranges = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var stream in selected)
                ExtractVideoRanges(stream, ranges);

            if (ranges.Count == 0)
                return Value.None;
            return ArrayValue<ListValue>.Create(ranges
                .OrderBy(range => range, StringComparer.OrdinalIgnoreCase)
                .Select(range => ListValue.Create(range))
                .ToArray());
        }

        internal static void ExtractVideoRanges(MediaStream stream, HashSet<string> target)
        {
            if (stream == null || target == null)
                return;

            var extendedType = stream.ExtendedVideoType.ToString();
            var videoRange = ReadStringProperty(VideoRangeProp, stream);
            var videoRangeType = ReadStringProperty(VideoRangeTypeProp, stream);
            var colorTransfer = stream.ColorTransfer ?? string.Empty;
            var displayTitle = stream.DisplayTitle ?? string.Empty;
            var isHdr = false;

            if (ContainsToken(extendedType, "DolbyVision")
                || ContainsToken(videoRangeType, "DOVI")
                || ContainsToken(videoRange, "Dolby")
                || ContainsToken(displayTitle, "Dolby Vision")
                || ContainsToken(displayTitle, "DoVi"))
            {
                target.Add("Dolby Vision");
                isHdr = true;
            }

            if (ContainsToken(extendedType, "Hdr10Plus")
                || ContainsToken(videoRangeType, "HDR10Plus")
                || ContainsToken(displayTitle, "HDR10+"))
            {
                target.Add("HDR10+");
                target.Add("HDR10");
                isHdr = true;
            }
            else if (ContainsToken(extendedType, "Hdr10")
                || ContainsToken(videoRangeType, "HDR10")
                || ContainsToken(displayTitle, "HDR10")
                || string.Equals(colorTransfer, "smpte2084", StringComparison.OrdinalIgnoreCase))
            {
                target.Add("HDR10");
                isHdr = true;
            }

            if (ContainsToken(extendedType, "HyperLogGamma")
                || ContainsToken(videoRangeType, "HLG")
                || ContainsToken(displayTitle, "HLG")
                || string.Equals(colorTransfer, "arib-std-b67", StringComparison.OrdinalIgnoreCase))
            {
                target.Add("HLG");
                isHdr = true;
            }

            if (!isHdr && (ContainsToken(videoRange, "HDR") || ContainsToken(displayTitle, "HDR")))
                isHdr = true;

            target.Add(isHdr ? "HDR" : "SDR");
        }

        private static string ReadStringProperty(PropertyInfo property, object instance)
        {
            return property?.GetValue(instance)?.ToString() ?? string.Empty;
        }

        private static bool ContainsToken(string source, string token)
        {
            return !string.IsNullOrEmpty(source)
                && source.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
