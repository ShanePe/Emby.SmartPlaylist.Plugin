using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using MediaBrowser.Model.Serialization;
using SmartPlaylist.Contracts;

namespace SmartPlaylist.Services.SmartPlaylist
{
    public class SmartPlaylistStore : ISmartPlaylistStore
    {
        public const int MaxImportEntries = 200;
        public const int MaxImportEntryBytes = 1024 * 1024;
        public const long MaxImportTotalBytes = 10L * 1024 * 1024;
        public const int MaxImportArchiveBytes = 12 * 1024 * 1024;

        private readonly ISmartPlaylistFileSystem _fileSystem;
        private readonly IJsonSerializer _jsonSerializer;

        public SmartPlaylistStore(IJsonSerializer jsonSerializer, ISmartPlaylistFileSystem fileSystem)
        {
            _jsonSerializer = jsonSerializer;
            _fileSystem = fileSystem;
        }


        public async Task<SmartPlaylistDto> GetSmartPlaylistAsync(Guid smartPlaylistId)
        {
            var fileName = _fileSystem.GetSmartPlaylistFilePath(smartPlaylistId);
            if (string.IsNullOrEmpty(fileName))
                return null;

            return await LoadPlaylistAsync(fileName).ConfigureAwait(false);
        }

        public async Task<SmartPlaylistDto[]> LoadPlaylistsAsync(Guid userId)
        {
            var deserializeTasks = _fileSystem.GetSmartPlaylistFilePaths(userId).Select(LoadPlaylistAsync).ToArray();

            await Task.WhenAll(deserializeTasks).ConfigureAwait(false);

            return deserializeTasks.Where(x => x.Result != null).Select(x => x.Result).OrderBy(x => x.Name).ToArray();
        }

        public async Task<SmartPlaylistDto[]> GetAllSmartPlaylistsAsync()
        {
            var deserializeTasks = _fileSystem.GetAllSmartPlaylistFilePaths().Select(LoadPlaylistAsync).ToArray();

            await Task.WhenAll(deserializeTasks).ConfigureAwait(false);

            return deserializeTasks.Where(x => x.Result != null).Select(x => x.Result).ToArray();
        }

        public void Save(SmartPlaylistDto smartPlaylist)
        {
            var filePath = _fileSystem.GetSmartPlaylistPath(smartPlaylist.UserId, smartPlaylist.Id);
            _jsonSerializer.SerializeToFile(smartPlaylist, filePath);
        }

        public void Delete(Guid userId, string smartPlaylistId)
        {
            var filePath = _fileSystem.GetSmartPlaylistPath(userId, smartPlaylistId);
            if (File.Exists(filePath))
                File.Delete(filePath);
            var logPath = _fileSystem.GetSmartPlaylistLog(userId, smartPlaylistId);
            if (File.Exists(logPath))
                File.Delete(logPath);
        }

        private async Task<SmartPlaylistDto> LoadPlaylistAsync(string filePath)
        {
            try
            {
                using (var reader = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.None, 4096,
                    FileOptions.Asynchronous))
                {
                    var res = await _jsonSerializer.DeserializeFromStreamAsync<SmartPlaylistDto>(reader)
                        .ConfigureAwait(false);
                    reader.Close();
                    if (res == null)
                        throw new ArgumentNullException();
                    AssignOwnerFromUserFolder(res, filePath);
                    return res;
                }
            }
            catch (Exception ex)
            {
                MoveToFailed(filePath);
                Logger.Instance?.LogError(new Exception($"Failed to load playlist {filePath}: Error: {ex.Message}"));
                return null;
            }
        }

        internal static void AssignOwnerFromUserFolder(SmartPlaylistDto playlist, string filePath)
        {
            var userFolder = Path.GetFileName(Path.GetDirectoryName(filePath));
            if (Guid.TryParse(userFolder, out var userId))
                playlist.UserId = userId;
        }

        private void MoveToFailed(string filePath)
        {
            FileInfo fileInfo = new FileInfo(filePath);
            var failed = Path.Combine(fileInfo.DirectoryName,
                Path.GetFileNameWithoutExtension(filePath) + ".failed");
            if (File.Exists(failed))
                File.Delete(failed);
            File.Move(filePath, failed);
        }

        public bool Exists(Guid userId, string smartPlaylistId)
        {
            return _fileSystem.PlaylistFileExists(userId, smartPlaylistId);
        }

        public async Task WriteToLogAsync(Domain.SmartPlaylist smartPlaylist)
        {
            var filePath = _fileSystem.GetSmartPlaylistLog(smartPlaylist.UserId, smartPlaylist.Id.ToString());
            if (File.Exists(filePath))
                File.Delete(filePath);

            using (TextWriter tw = File.CreateText(filePath))
            {
                for (int i = 0; i < smartPlaylist.LogEntries.Count; i++)
                    await tw.WriteLineAsync(smartPlaylist.LogEntries[i]);
                tw.Close();
            }
        }

        public Stream GetLogFileStream(Guid userId, string smartPlaylistId)
        {
            return File.Open(GetLogFilePath(userId, smartPlaylistId), FileMode.Open);
        }

        public string GetLogFilePath(Guid userId, string smartPlaylistId)
        {
            var filePath = _fileSystem.GetSmartPlaylistLog(userId, smartPlaylistId);
            if (!File.Exists(filePath))
                throw new FileLoadException($"Log file {filePath} does not exist");
            return filePath;
        }

        public Task<string> ExportAsync(IEnumerable<(Guid UserId, string Id)> entries)
        {
            var tempPath = Path.Combine(Path.GetTempPath(), $"Export-{DateTime.Now.ToFileTimeUtc()}.zip");
            var paths = new List<FileInfo>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in entries ?? Array.Empty<(Guid UserId, string Id)>())
            {
                if (!Guid.TryParse(entry.Id, out var playlistId))
                    continue;

                var filePath = _fileSystem.GetSmartPlaylistPath(entry.UserId, playlistId.ToString("D"));
                if (File.Exists(filePath) && seen.Add(filePath))
                    paths.Add(new FileInfo(filePath));
            }

            using (FileStream zipFile = File.Open(tempPath, FileMode.Create))
            using (var archive = new ZipArchive(zipFile, ZipArchiveMode.Create, true))
            {
                var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var path in paths)
                {
                    if (usedNames.Add(path.Name))
                        archive.CreateEntryFromFile(path.FullName, path.Name);
                }
            }

            return Task.FromResult<string>(tempPath);


        }

        public void Delete(string path)
        {
            if (File.Exists(path))
                File.Delete(path);
        }

        public async Task<string> ImportAsync(byte[] fileData, Guid userId)
        {
            if (fileData == null || fileData.Length < 4 || fileData.Length > MaxImportArchiveBytes)
                throw new ArgumentException("Invalid or oversized ZIP archive.", nameof(fileData));

            (int add, int update, int fail) stats = (0, 0, 0);
            var validator = new SmartPlaylistValidator();
            var importedIds = new HashSet<Guid>();
            long totalDecompressedBytes = 0;
            _fileSystem.GetOrCreateSmartPlaylistDir(userId);
            using (var ms = new MemoryStream(fileData))
            using (var archive = new ZipArchive(ms, ZipArchiveMode.Read, true))
            {
                if (archive.Entries.Count > MaxImportEntries)
                    throw new InvalidOperationException($"Zip archive contains too many entries (maximum {MaxImportEntries}).");

                foreach (var entry in archive.Entries)
                {
                    if (string.IsNullOrEmpty(entry.Name) && entry.FullName.EndsWith("/", StringComparison.Ordinal))
                        continue;

                    try
                    {
                        if (entry.FullName.Contains("..")
                            || entry.FullName.Contains("/")
                            || entry.FullName.Contains("\\")
                            || !entry.Name.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
                            || entry.Length > MaxImportEntryBytes)
                        {
                            stats.fail++;
                            continue;
                        }

                        if (!Guid.TryParse(Path.GetFileNameWithoutExtension(entry.Name), out var entryId))
                        {
                            stats.fail++;
                            continue;
                        }

                        var entryBytes = await ReadBoundedEntryAsync(entry, MaxImportEntryBytes).ConfigureAwait(false);
                        totalDecompressedBytes += entryBytes.Length;
                        if (totalDecompressedBytes > MaxImportTotalBytes)
                            throw new InvalidOperationException("Zip archive exceeds maximum allowed uncompressed size.");

                        SmartPlaylistDto smartPlaylistDto;
                        using (var entryStream = new MemoryStream(entryBytes, false))
                            smartPlaylistDto = await _jsonSerializer.DeserializeFromStreamAsync<SmartPlaylistDto>(entryStream)
                                .ConfigureAwait(false);

                        if (smartPlaylistDto == null || !Guid.TryParse(smartPlaylistDto.Id, out var dtoId) || dtoId != entryId)
                        {
                            stats.fail++;
                            continue;
                        }

                        if (!importedIds.Add(entryId))
                        {
                            stats.fail++;
                            continue;
                        }

                        smartPlaylistDto.Id = entryId.ToString("D");
                        smartPlaylistDto.UserId = userId;
                        smartPlaylistDto.ForceCreate = false;
                        smartPlaylistDto.OriginalSmartType = smartPlaylistDto.SmartType;
                        validator.Validate(smartPlaylistDto);

                        var existingGlobalPath = _fileSystem.GetSmartPlaylistFilePath(entryId);
                        var expectedUserPath = _fileSystem.GetSmartPlaylistPath(userId, entryId.ToString("D"));
                        if (!string.IsNullOrEmpty(existingGlobalPath)
                            && !string.Equals(
                                Path.GetFullPath(existingGlobalPath),
                                Path.GetFullPath(expectedUserPath),
                                StringComparison.OrdinalIgnoreCase))
                        {
                            entryId = Guid.NewGuid();
                            smartPlaylistDto.Id = entryId.ToString("D");
                            expectedUserPath = _fileSystem.GetSmartPlaylistPath(userId, smartPlaylistDto.Id);
                        }

                        var persistedPlaylist = File.Exists(expectedUserPath)
                            ? await LoadPlaylistAsync(expectedUserPath).ConfigureAwait(false)
                            : null;

                        if (persistedPlaylist != null)
                        {
                            smartPlaylistDto.InternalId = persistedPlaylist.InternalId;
                            stats.update++;
                        }
                        else
                        {
                            smartPlaylistDto.InternalId = -1;
                            stats.add++;
                        }

                        Save(smartPlaylistDto);
                    }
                    catch (InvalidOperationException)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        stats.fail++;
                        Logger.Instance?.LogError(new Exception(
                            $"Failed to import playlist entry {entry.Name}: {ex.Message}", ex));
                    }
                }
            }

            return $"Added: {stats.add}, Updated: {stats.update}, Failed: {stats.fail}";
        }

        private static async Task<byte[]> ReadBoundedEntryAsync(ZipArchiveEntry entry, int maxBytes)
        {
            using (var source = entry.Open())
            using (var buffer = new MemoryStream())
            {
                var chunk = new byte[8192];
                int read;
                var total = 0;
                while ((read = await source.ReadAsync(chunk, 0, chunk.Length).ConfigureAwait(false)) > 0)
                {
                    total += read;
                    if (total > maxBytes)
                        throw new InvalidOperationException("Zip entry exceeds maximum allowed size.");

                    buffer.Write(chunk, 0, read);
                }

                return buffer.ToArray();
            }
        }
    }
}