using SmartPlaylist.Contracts;
using SmartPlaylist.Domain;

namespace SmartPlaylist.Tests;

public class UISectionsTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Grouping_state_is_persisted_through_the_domain_dto(bool grouping)
    {
        var sections = new UISections(new UISectionsDto
        {
            Setup = true,
            Sort = false,
            Grouping = grouping,
            GroupingStateInitialized = true,
            Rules = true,
            Notes = false
        });

        Assert.Equal(grouping, sections.ToDto().Grouping);
    }

    [Fact]
    public void Older_playlists_migrate_to_expanded_grouping_once()
    {
        var sections = new UISections(new UISectionsDto
        {
            Grouping = false
        });

        Assert.True(sections.Grouping);
        Assert.True(sections.ToDto().GroupingStateInitialized);
    }

    [Fact]
    public void Grouping_is_expanded_by_default_for_new_playlists()
    {
        Assert.True(UISectionsDto.Default.Grouping);
        Assert.True(UISectionsDto.Default.GroupingStateInitialized);
    }
}
