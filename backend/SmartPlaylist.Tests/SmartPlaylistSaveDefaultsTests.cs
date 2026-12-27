using System;
using SmartPlaylist.Api;
using SmartPlaylist.Contracts;
using SmartPlaylist.Services.SmartPlaylist;

namespace SmartPlaylist.Tests
{
    public class SmartPlaylistSaveDefaultsTests
    {
        [Fact]
        public void Missing_optional_fields_are_defaulted_before_validation()
        {
            var playlist = new SmartPlaylistDto
            {
                Name = "New playlist",
                RulesTree = Array.Empty<RuleTreeNodeDto>(),
                Limit = null,
                NewItemOrder = null,
                SmartType = null,
                OriginalSmartType = null,
                CollectionMode = null,
                UpdateType = null,
                SourceType = null,
                SortJob = null,
                UISections = null,
                Notes = null
            };

            SmartPlaylistService.SetMissingPlaylistDefaults(playlist);

            new SmartPlaylistValidator().Validate(playlist);
        }
    }
}
