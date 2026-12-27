using System.Linq;
using MediaBrowser.Model.Entities;
using SmartPlaylist.Domain.Rule;
using SmartPlaylist.Domain.Values;

namespace SmartPlaylist.Domain.CriteriaDefinition.CriteriaDefinitions
{
    public class StreamAudioChannelsCriteriaDefinition : CriteriaDefinition
    {
        public override string Name => "Stream: Audio Channels";
        public override CriteriaDefinitionType Type => NumberDefinitionType.Instance;

        public override Value GetValue(UserItem item)
        {
            var streams = item?.Item?.GetMediaStreams();
            var channels = streams?
                .Where(stream => stream != null
                    && stream.Type == MediaStreamType.Audio
                    && stream.Channels.HasValue
                    && stream.Channels.Value > 0)
                .Select(stream => stream.Channels.Value)
                .Distinct()
                .Select(channel => NumberValue.Create(channel))
                .ToArray();

            if (channels == null || channels.Length == 0)
                return Value.None;
            return ArrayValue<NumberValue>.Create(channels);
        }
    }
}
