using SmartPlaylist.Contracts;
using SmartPlaylist.Domain;

namespace SmartPlaylist.Tests;

public class UISectionsTests
{
    [Fact]
    public void Grouping_state_is_persisted_through_the_domain_dto()
    {
        var sections = new UISections(new UISectionsDto
        {
            Setup = true,
            Sort = false,
            Grouping = true,
            Rules = true,
            Notes = false
        });

        Assert.True(sections.ToDto().Grouping);
    }

    [Fact]
    public void Grouping_is_collapsed_by_default_for_older_playlists()
    {
        Assert.False(UISectionsDto.Default.Grouping);
    }
}
