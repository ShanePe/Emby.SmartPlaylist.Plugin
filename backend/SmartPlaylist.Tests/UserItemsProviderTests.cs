using MediaBrowser.Controller.Library;
using SmartPlaylist.Services;

namespace SmartPlaylist.Tests;

public class UserItemsProviderTests
{
    [Fact]
    public void Query_includes_all_requested_item_types()
    {
        var itemTypes = new[] { "Movie", "Episode", "Audio" };

        var query = UserItemsProvider.GetItemsQuery(null!, itemTypes);

        Assert.Equal(itemTypes, query.IncludeItemTypes);
        Assert.False(query.DtoOptions.EnableImages);
    }

    [Fact]
    public void Query_includes_image_metadata_when_requested()
    {
        var query = UserItemsProvider.GetItemsQuery(null!, new[] { "Movie" }, includeImages: true);

        Assert.True(query.DtoOptions.EnableImages);
    }
}
