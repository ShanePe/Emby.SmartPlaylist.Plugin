using MediaBrowser.Controller.Entities.TV;
using SmartPlaylist.Domain.CriteriaDefinition.CriteriaDefinitions;
using SmartPlaylist.Domain.Rule;
using SmartPlaylist.Domain.Values;

namespace SmartPlaylist.Tests;

public class ParentalRatingCriteriaTests
{
    [Fact]
    public void Episode_inherits_official_rating_from_its_series()
    {
        var series = new Series { OfficialRating = "TV-14" };
        var episode = new Episode();

        var value = ParentalRatingCriteriaDefinition.GetInheritedRating(
            episode,
            current => ReferenceEquals(current, episode) ? series : null!);

        Assert.Equal("TV-14", Assert.IsType<ListValue>(value).Value);
    }

    [Fact]
    public void Item_rating_takes_precedence_over_parent_rating()
    {
        var series = new Series { OfficialRating = "TV-14" };
        var episode = new Episode { OfficialRating = "TV-PG" };

        var value = ParentalRatingCriteriaDefinition.GetInheritedRating(
            episode,
            current => ReferenceEquals(current, episode) ? series : null!);

        Assert.Equal("TV-PG", Assert.IsType<ListValue>(value).Value);
    }

    [Fact]
    public void Returns_none_when_no_rating_exists_in_parent_chain()
    {
        var episode = new Episode();

        var value = ParentalRatingCriteriaDefinition.GetInheritedRating(episode, _ => null!);

        Assert.Same(Value.None, value);
    }
}
