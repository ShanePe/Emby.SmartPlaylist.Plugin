using SmartPlaylist.Contracts;
using SmartPlaylist.Domain;
using SmartPlaylist.Domain.CriteriaDefinition;

namespace SmartPlaylist.Api
{
    public class AppDataResponse
    {
        public SmartPlaylistDto[] Playlists { get; set; }

        public CriteriaDefinition[] RulesCriteriaDefinitions { get; set; } = DefinedCriteriaDefinitions.All;

        public string[] LimitOrdersBy => DefinedOrders.AllNames;

        public SourceDto[] Sources { get; set; } = new SourceDto[0];

        public UserDto[] Users { get; set; } = new UserDto[0];
        public bool IsAdmin { get; set; }
        public StarterPlaylistTemplateDto[] StarterTemplates { get; set; } = new StarterPlaylistTemplateDto[0];
    }
}