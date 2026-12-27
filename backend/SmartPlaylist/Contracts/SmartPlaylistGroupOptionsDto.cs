using System;

namespace SmartPlaylist.Contracts
{
    [Serializable]
    public class SmartPlaylistGroupOptionsDto
    {
        public static SmartPlaylistGroupOptionsDto Default => new SmartPlaylistGroupOptionsDto();

        public bool NextUpPerSeries { get; set; }
        public bool SkipSpecialsInNextUp { get; set; } = true;
        public string GroupBy { get; set; } = "None";
        public int MaxItemsPerGroup { get; set; }
    }
}
