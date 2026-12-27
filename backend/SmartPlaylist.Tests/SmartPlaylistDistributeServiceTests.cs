using SmartPlaylist.Services.SmartPlaylist;

namespace SmartPlaylist.Tests;

public class SmartPlaylistDistributeServiceTests
{
    [Theory]
    [InlineData("{name} - {username}", "Christie TV", "Shane", "Christie TV - Shane")]
    [InlineData("{Name} - {UserName}", "Christie TV", "Shane", "Christie TV - Shane")]
    [InlineData("{NAME} - {USERNAME}", "Christie TV", "Shane", "Christie TV - Shane")]
    public void FormatNameTemplate_replaces_tokens_case_insensitively(
        string template,
        string playlistName,
        string userName,
        string expected)
    {
        var actual = SmartPlaylistDistributeService.FormatNameTemplate(template, playlistName, userName);

        Assert.Equal(expected, actual);
    }
}
