using System;

namespace SmartPlaylist.Contracts
{
    [Serializable]
    public class StarterPlaylistTemplateDto
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public SmartPlaylistDto Playlist { get; set; }
    }
}
