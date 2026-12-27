using System;
using MediaBrowser.Controller.Entities;
using SmartPlaylist;
using System.Linq;
using SmartPlaylist.Domain.Values;
using MediaBrowser.Model.Querying;
using System.Collections.Generic;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Entities;
using SmartPlaylist.Infrastructure.Compatibility;

public static class Getter
{
    public enum FavoriteLikedEnum
    {
        Favorite,
        Liked,
        None
    }
    private static ListValue[] _officialRatings;
    private static ListValue[] _genre;
    private static Value[] _supportedTypes;
    private static ListValue[] _audioCodecs;
    private static ListValue[] _audioLanguages;
    private static ListValue[] _subtitleLanguages;
    private static ListValue[] _videoCodecs;
    internal static Func<VirtualFolderInfo[]> VirtualFoldersProvider;
    private static readonly ListValue[] _videoRanges =
    {
        ListValue.Create("Dolby Vision"),
        ListValue.Create("HDR"),
        ListValue.Create("HDR10"),
        ListValue.Create("HDR10+"),
        ListValue.Create("HLG"),
        ListValue.Create("SDR")
    };
    private static readonly ListValue[] _spatialAudioFormats =
    {
        ListValue.Create("Dolby Atmos"),
        ListValue.Create("DTS-HD HRA"),
        ListValue.Create("DTS-HD MA"),
        ListValue.Create("DTS:X"),
        ListValue.Create("FLAC"),
        ListValue.Create("PCM"),
        ListValue.Create("TrueHD")
    };
    private static Dictionary<FavoriteLikedEnum, ListValue> _favLikedNon = new Dictionary<FavoriteLikedEnum, ListValue>() {
        {FavoriteLikedEnum.Favorite,ListValue.Create("Favorite")},
        {FavoriteLikedEnum.Liked,ListValue.Create("Liked")},
        {FavoriteLikedEnum.None,ListValue.Create("None")},
    };


    public static Dictionary<FavoriteLikedEnum, ListValue> FavoriteLiked => _favLikedNon;

    private static ListValue[] CreateListValues(Func<ListValue[]> funct, string def = "")
    {
        ListValue[] ret = funct.Invoke();
        if (ret.Length == 0)
        {
            ret = new ListValue[] { ListValue.Create(def) };
        }
        return ret;
    }

    public static ListValue[] Genres
    {
        get
        {
            if (_genre == null)
            {
                _genre = CreateListValues(() => Plugin.Instance.LibraryManager.GetGenres(new InternalItemsQuery()).Items.Select(x => x.Item1.ToString())
                        .Distinct().OrderBy(x => x).Select(x => ListValue.Create(x)).ToArray(), "None");
            }
            return _genre;
        }
    }

    public static ListValue[] OfficialRatings
    {
        get
        {
            if (_officialRatings == null)
            {
                try
                {
                    //Bug with 4.8, TODO :Fix when fixed, don't use base items!!!
                    QueryResult<BaseItem> result = Plugin.Instance.LibraryManager.QueryItems(new InternalItemsQuery()
                    {
                        HasOfficialRating = true
                    });

                    _officialRatings = CreateListValues(() => result.Items.Select(x => x.OfficialRating).Distinct()
                                                        .OrderBy(x => x).Select(x => ListValue.Create(x)).ToArray());

                    //_officialRatings = BaseItem.LibraryManager.GetOfficialRatings(new InternalItemsQuery())
                    //                    .Items.OrderBy(x => x).Select(x => ListValue.Create(x)).ToArray();

                }
                catch (Exception ex)
                {
                    Console.WriteLine("Error:" + ex.Message);
                    throw ex;
                }
            }

            return _officialRatings;
        }
    }

    public static Value[] SupportedTypes
    {
        get
        {
            if (_supportedTypes == null)
            {
                _supportedTypes = Const.SupportedItemTypes.OrderBy(x => x.MediaType.Name).Select(s => ListMapValue.Create(s.Description, s.MediaType.Name)).Cast<Value>().ToArray();
            }
            return _supportedTypes;
        }
    }

    public static ListValue[] AudioCodecs
    {
        get
        {
            if (_audioCodecs == null)
            {
                _audioCodecs = CreateListValues(() => QueryLibraryStrings(
                        Plugin.Instance.LibraryManager,
                        EmbyCompatibility.LibraryManagerMethod.GetAudioCodecs,
                        new InternalItemsQuery())
                    .Select(x => ListValue.Create(x))
                    .ToArray());
            }
            return _audioCodecs;
        }
    }

    public static ListValue[] AudioLanguages
    {
        get
        {
            if (_audioLanguages == null)
            {
                _audioLanguages = CreateListValues(() => QueryLibraryStrings(
                        Plugin.Instance.LibraryManager,
                        EmbyCompatibility.LibraryManagerMethod.GetStreamLanguages,
                        new InternalItemsQuery(),
                        MediaBrowser.Model.Entities.MediaStreamType.Audio)
                    .Select(x => ListValue.Create(x))
                    .ToArray());
            }
            return _audioLanguages;
        }
    }

    public static ListValue[] SubtitleLanguages
    {
        get
        {
            if (_subtitleLanguages == null)
            {
                _subtitleLanguages = CreateListValues(() => QueryLibraryStrings(
                        Plugin.Instance.LibraryManager,
                        EmbyCompatibility.LibraryManagerMethod.GetStreamLanguages,
                        new InternalItemsQuery(),
                        MediaBrowser.Model.Entities.MediaStreamType.Subtitle)
                    .Select(x => ListValue.Create(x))
                    .ToArray());
            }
            return _subtitleLanguages;
        }
    }

    public static ListValue[] VideoCodecs
    {
        get
        {
            if (_videoCodecs == null)
            {
                _videoCodecs = CreateListValues(() => QueryLibraryStrings(
                        Plugin.Instance.LibraryManager,
                        EmbyCompatibility.LibraryManagerMethod.GetVideoCodecs,
                        new InternalItemsQuery())
                    .Select(x => ListValue.Create(x))
                    .ToArray());
            }
            return _videoCodecs;
        }
    }

    internal static string[] QueryLibraryStrings(
        object libraryManager,
        EmbyCompatibility.LibraryManagerMethod method,
        params object[] baseArgs)
    {
        if (libraryManager == null)
            throw new ArgumentNullException(nameof(libraryManager));

        var args = baseArgs ?? Array.Empty<object>();
        var queryResult = EmbyCompatibility.Invoke<QueryResult<string>>(libraryManager, method, args);

        if (queryResult == null)
            return Array.Empty<string>();

        return (queryResult.Items ?? Array.Empty<string>())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public static ListValue[] VideoRanges => _videoRanges;

    public static ListValue[] SpatialAudioFormats => _spatialAudioFormats;

    public static ListValue[] Libraries => GetLibrariesForUser(null);

    public static ListValue[] GetLibrariesForUser(User user)
    {
        IEnumerable<VirtualFolderInfo> folders;
        if (VirtualFoldersProvider != null)
            folders = VirtualFoldersProvider();
        else
            folders = Plugin.Instance?.LibraryManager?.GetVirtualFolders();
        if (folders == null)
            return new[] { ListValue.Create(string.Empty) };

        IEnumerable<VirtualFolderInfo> visible = folders.Where(x => x != null && !string.IsNullOrWhiteSpace(x.Name));
        if (user?.Policy != null && !user.Policy.IsAdministrator && !user.Policy.EnableAllFolders)
        {
            var enabled = new HashSet<string>(
                (user.Policy.EnabledFolders ?? Array.Empty<string>())
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Select(NormalizeFolderId),
                StringComparer.OrdinalIgnoreCase);
            visible = visible.Where(folder =>
                (!string.IsNullOrWhiteSpace(folder.Guid) && enabled.Contains(NormalizeFolderId(folder.Guid)))
                || (!string.IsNullOrWhiteSpace(folder.ItemId) && enabled.Contains(NormalizeFolderId(folder.ItemId))));
        }

        var values = visible
            .Select(folder => folder.Name)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .Select(name => ListValue.Create(name))
            .ToArray();
        return values.Length > 0 ? values : new[] { ListValue.Create(string.Empty) };
    }

    public static string[] GetItemLibraryNames(BaseItem item)
    {
        if (item == null || Plugin.Instance?.LibraryManager == null)
            return Array.Empty<string>();

        var folders = Plugin.Instance.LibraryManager.GetCollectionFolders(item);
        var names = folders?
            .Select(folder => folder?.Name)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (names != null && names.Length > 0)
            return names;
        return Array.Empty<string>();
    }

    private static string NormalizeFolderId(string id)
    {
        return (id ?? string.Empty).Trim().Replace("-", string.Empty);
    }
}
