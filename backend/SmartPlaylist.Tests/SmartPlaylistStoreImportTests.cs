using System.IO.Compression;
using System.Text;
using SmartPlaylist.Services.SmartPlaylist;

namespace SmartPlaylist.Tests;

public class SmartPlaylistStoreImportTests
{
    [Fact]
    public async Task Import_rejects_zip_paths_without_writing_files()
    {
        var fileSystem = new ImportTestFileSystem();
        var store = new SmartPlaylistStore(null!, fileSystem);
        var archive = CreateArchive("../outside.json", "{}");

        var result = await store.ImportAsync(archive, Guid.NewGuid());

        Assert.Equal("Added: 0, Updated: 0, Failed: 1", result);
        Assert.Equal(0, fileSystem.PlaylistPathRequests);
    }

    [Fact]
    public async Task Import_rejects_archives_over_the_compressed_size_limit()
    {
        var store = new SmartPlaylistStore(null!, new ImportTestFileSystem());
        var archive = new byte[SmartPlaylistStore.MaxImportArchiveBytes + 1];

        await Assert.ThrowsAsync<ArgumentException>(() => store.ImportAsync(archive, Guid.NewGuid()));
    }

    [Fact]
    public async Task Export_reads_only_the_requested_user_playlist_path()
    {
        var root = Path.Combine(Path.GetTempPath(), $"smartplaylist-export-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        var fileSystem = new ExportTestFileSystem(root);
        var playlistId = Guid.NewGuid();
        var requestedUserId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        var requestedPath = fileSystem.GetSmartPlaylistPath(requestedUserId, playlistId.ToString("D"));
        var otherPath = fileSystem.GetSmartPlaylistPath(otherUserId, playlistId.ToString("D"));
        Directory.CreateDirectory(Path.GetDirectoryName(requestedPath)!);
        Directory.CreateDirectory(Path.GetDirectoryName(otherPath)!);
        File.WriteAllText(requestedPath, "requested user");
        File.WriteAllText(otherPath, "other user");

        var store = new SmartPlaylistStore(null!, fileSystem);
        string? archivePath = null;
        try
        {
            archivePath = await store.ExportAsync(new[] { (requestedUserId, playlistId.ToString("D")) });
            using var archive = ZipFile.OpenRead(archivePath);
            var entry = Assert.Single(archive.Entries);
            using var reader = new StreamReader(entry.Open());

            Assert.Equal("requested user", await reader.ReadToEndAsync());
        }
        finally
        {
            if (archivePath != null)
                store.Delete(archivePath);
            Directory.Delete(root, true);
        }
    }

    private static byte[] CreateArchive(string entryName, string contents)
    {
        using var buffer = new MemoryStream();
        using (var archive = new ZipArchive(buffer, ZipArchiveMode.Create, true))
        using (var writer = new StreamWriter(archive.CreateEntry(entryName).Open(), Encoding.UTF8))
            writer.Write(contents);

        return buffer.ToArray();
    }

    private sealed class ImportTestFileSystem : ISmartPlaylistFileSystem
    {
        public string BasePath => string.Empty;
        public int PlaylistPathRequests { get; private set; }

        public string GetOrCreateSmartPlaylistDir(Guid userId) => string.Empty;
        public string? GetSmartPlaylistFilePath(Guid smartPlaylistId) => null;
        public string[] GetSmartPlaylistFilePaths(Guid userId) => Array.Empty<string>();
        public string[] GetAllSmartPlaylistFilePaths() => Array.Empty<string>();

        public string GetSmartPlaylistPath(Guid userId, string playlistId)
        {
            PlaylistPathRequests++;
            return string.Empty;
        }

        public string GetSmartPlaylistLog(Guid userId, string playlistId) => string.Empty;
        public bool PlaylistFileExists(Guid userId, string playlistId) => false;
    }

    private sealed class ExportTestFileSystem : ISmartPlaylistFileSystem
    {
        private readonly string _root;

        public ExportTestFileSystem(string root)
        {
            _root = root;
        }

        public string BasePath => _root;

        public string GetOrCreateSmartPlaylistDir(Guid userId)
        {
            var path = Path.Combine(_root, userId.ToString("D"));
            Directory.CreateDirectory(path);
            return path;
        }

        public string GetSmartPlaylistFilePath(Guid smartPlaylistId) => null!;

        public string[] GetSmartPlaylistFilePaths(Guid userId) => Array.Empty<string>();

        public string[] GetAllSmartPlaylistFilePaths() => Array.Empty<string>();

        public string GetSmartPlaylistPath(Guid userId, string playlistId)
        {
            return Path.Combine(GetOrCreateSmartPlaylistDir(userId), $"{Guid.Parse(playlistId):D}.json");
        }

        public string GetSmartPlaylistLog(Guid userId, string playlistId) => string.Empty;

        public bool PlaylistFileExists(Guid userId, string playlistId) => false;
    }
}
