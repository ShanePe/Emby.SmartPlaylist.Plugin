using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Playlists;
using SmartPlaylist.Services;

namespace SmartPlaylist.Tests;

public class FolderRepositoryTests
{
    [Fact]
    public void Empty_live_playlist_falls_back_to_library_items()
    {
        var libraryItem = new Folder();
        var queryCalled = false;

        var sourceItems = FolderRepository.GetLivePlaylistSourceItems(
            Array.Empty<BaseItem>(),
            () =>
            {
                queryCalled = true;
                return new BaseItem[] { libraryItem };
            });

        Assert.True(queryCalled);
        Assert.Same(libraryItem, Assert.Single(sourceItems));
    }

    [Fact]
    public void Nonempty_live_playlist_uses_existing_items_without_library_scan()
    {
        var playlistItem = new Folder();
        var queryCalled = false;

        var sourceItems = FolderRepository.GetLivePlaylistSourceItems(
            new BaseItem[] { playlistItem },
            () =>
            {
                queryCalled = true;
                return Array.Empty<BaseItem>();
            });

        Assert.False(queryCalled);
        Assert.Same(playlistItem, Assert.Single(sourceItems));
    }

    [Fact]
    public void Removal_ignores_a_folder_that_is_not_the_expected_playlist_type()
    {
        var folder = new Folder();

        Assert.Null(FolderRepository.GetRemovableFolder<Playlist>(folder));
    }
}
