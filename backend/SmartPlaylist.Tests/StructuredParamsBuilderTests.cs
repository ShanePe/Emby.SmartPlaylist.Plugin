using SmartPlaylist.Infrastructure;

namespace SmartPlaylist.Tests;

public class StructuredParamsBuilderTests
{
    [Fact]
    public void BuildDict_formats_null_properties_without_throwing()
    {
        string? playlistName = null;
        var result = StructuredParamsBuilder.BuildDict(new { playlistName });

        Assert.Equal("null", result["playlistName"]);
    }
}
