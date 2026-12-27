using System;
using System.Collections.Generic;
using System.Linq;
using MediaBrowser.Model.Entities;
using SmartPlaylist.Domain.Rule;
using SmartPlaylist.Domain.Values;

namespace SmartPlaylist.Domain.CriteriaDefinition.CriteriaDefinitions
{
    public class StreamSpatialAudioCriteriaDefinition : CriteriaDefinition
    {
        public override string Name => "Stream: Spatial Audio";
        public override CriteriaDefinitionType Type => new ListValueDefinitionType(Getter.SpatialAudioFormats.First());
        public override Value[] Values => Getter.SpatialAudioFormats;

        public override Value GetValue(UserItem item)
        {
            var streams = item?.Item?.GetMediaStreams();
            if (streams == null)
                return Value.None;

            var formats = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var stream in streams.Where(stream => stream != null && stream.Type == MediaStreamType.Audio))
                ExtractSpatialAudioFormats(stream, formats);

            return formats.Count == 0
                ? ArrayValue<ListValue>.Create(Array.Empty<ListValue>())
                : ArrayValue<ListValue>.Create(formats
                    .OrderBy(format => format, StringComparer.OrdinalIgnoreCase)
                    .Select(format => ListValue.Create(format))
                    .ToArray());
        }

        internal static void ExtractSpatialAudioFormats(MediaStream stream, HashSet<string> target)
        {
            if (stream == null || target == null)
                return;

            var codec = stream.Codec ?? string.Empty;
            var combined = $"{codec} {stream.Profile} {stream.DisplayTitle}";
            if (ContainsToken(combined, "Atmos"))
                target.Add("Dolby Atmos");
            if (ContainsToken(combined, "DTS:X") || ContainsToken(combined, "DTS-X") || ContainsToken(combined, "DTSX"))
                target.Add("DTS:X");
            if (string.Equals(codec, "truehd", StringComparison.OrdinalIgnoreCase) || ContainsToken(combined, "TrueHD"))
                target.Add("TrueHD");
            if (ContainsToken(combined, "DTS-HD MA") || ContainsToken(combined, "DTS-HD.MA") || ContainsToken(combined, "DTS HD MA"))
                target.Add("DTS-HD MA");
            else if (ContainsToken(combined, "DTS-HD HRA") || ContainsToken(combined, "DTS-HD.HRA") || ContainsToken(combined, "DTS HD HRA"))
                target.Add("DTS-HD HRA");
            if (string.Equals(codec, "flac", StringComparison.OrdinalIgnoreCase))
                target.Add("FLAC");
            if (codec.StartsWith("pcm", StringComparison.OrdinalIgnoreCase))
                target.Add("PCM");
        }

        private static bool ContainsToken(string source, string token)
        {
            return !string.IsNullOrEmpty(source)
                && source.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
