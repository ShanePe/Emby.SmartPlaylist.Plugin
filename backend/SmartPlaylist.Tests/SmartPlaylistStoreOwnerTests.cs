using SmartPlaylist.Contracts;
using SmartPlaylist.Services.SmartPlaylist;

namespace SmartPlaylist.Tests;

public class SmartPlaylistStoreOwnerTests
{
    [Fact]
    public void User_folder_is_authoritative_when_loading_a_playlist()
    {
        var ownerId = Guid.NewGuid();
        var playlist = new SmartPlaylistDto { UserId = Guid.Empty };
        var filePath = Path.Combine(Path.GetTempPath(), ownerId.ToString("D"), $"{Guid.NewGuid():D}.json");

        SmartPlaylistStore.AssignOwnerFromUserFolder(playlist, filePath);

        Assert.Equal(ownerId, playlist.UserId);
    }

    [Fact]
    public void Non_user_folder_does_not_replace_a_saved_owner()
    {
        var ownerId = Guid.NewGuid();
        var playlist = new SmartPlaylistDto { UserId = ownerId };
        var filePath = Path.Combine(Path.GetTempPath(), "smartplaylists", $"{Guid.NewGuid():D}.json");

        SmartPlaylistStore.AssignOwnerFromUserFolder(playlist, filePath);

        Assert.Equal(ownerId, playlist.UserId);
    }
}
