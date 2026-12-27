using System;
using System.Collections.Generic;
using System.Linq;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Audio;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Model.Entities;
using SmartPlaylist.Contracts;

namespace SmartPlaylist.Domain
{
    public enum GroupByMode
    {
        None = 0,
        Series = 1,
        Album = 2,
        Artist = 3,
        Director = 4,
        Genre = 5,
        Studio = 6
    }

    public class SmartPlaylistGroupOptions
    {
        internal static Func<User, BaseItem, bool> IsPlayedResolver;
        internal static Func<BaseItem, string> DirectorResolver;

        public static readonly SmartPlaylistGroupOptions Default = new SmartPlaylistGroupOptions();

        public SmartPlaylistGroupOptions()
        {
            SkipSpecialsInNextUp = true;
            GroupBy = GroupByMode.None;
        }

        public SmartPlaylistGroupOptions(SmartPlaylistGroupOptionsDto dto)
        {
            dto = dto ?? SmartPlaylistGroupOptionsDto.Default;
            NextUpPerSeries = dto.NextUpPerSeries;
            SkipSpecialsInNextUp = dto.SkipSpecialsInNextUp;
            GroupBy = Enum.TryParse(dto.GroupBy ?? "None", true, out GroupByMode parsed)
                && Enum.IsDefined(typeof(GroupByMode), parsed)
                ? parsed
                : GroupByMode.None;
            MaxItemsPerGroup = dto.MaxItemsPerGroup > 0 ? dto.MaxItemsPerGroup : 0;
        }

        public bool NextUpPerSeries { get; }
        public bool SkipSpecialsInNextUp { get; }
        public GroupByMode GroupBy { get; }
        public int MaxItemsPerGroup { get; }
        public bool HasPerGroupCap => GroupBy != GroupByMode.None && MaxItemsPerGroup > 0;

        public SmartPlaylistGroupOptionsDto ToDto()
        {
            return new SmartPlaylistGroupOptionsDto
            {
                NextUpPerSeries = NextUpPerSeries,
                SkipSpecialsInNextUp = SkipSpecialsInNextUp,
                GroupBy = GroupBy.ToString(),
                MaxItemsPerGroup = MaxItemsPerGroup
            };
        }

        public BaseItem[] ApplyNextUpPerSeries(BaseItem[] items, User user)
        {
            if (!NextUpPerSeries || items == null || items.Length == 0)
                return items ?? new BaseItem[0];

            var result = new List<BaseItem>();
            var episodesBySeries = new Dictionary<string, List<Episode>>(StringComparer.OrdinalIgnoreCase);
            var seriesOrder = new List<string>();

            foreach (var item in items)
            {
                if (item == null)
                    continue;
                var episode = item as Episode;
                if (episode == null)
                {
                    result.Add(item);
                    continue;
                }
                if (SkipSpecialsInNextUp && episode.ParentIndexNumber == 0)
                    continue;

                var key = GetSeriesGroupKey(episode);
                List<Episode> episodes;
                if (!episodesBySeries.TryGetValue(key, out episodes))
                {
                    episodes = new List<Episode>();
                    episodesBySeries.Add(key, episodes);
                    seriesOrder.Add(key);
                }
                episodes.Add(episode);
            }

            foreach (var key in seriesOrder)
            {
                var ordered = episodesBySeries[key]
                    .OrderBy(episode => episode.ParentIndexNumber ?? int.MaxValue)
                    .ThenBy(episode => episode.IndexNumber ?? int.MaxValue)
                    .ThenBy(episode => episode.PremiereDate ?? DateTimeOffset.MaxValue)
                    .ThenBy(episode => episode.Name ?? string.Empty, StringComparer.OrdinalIgnoreCase)
                    .ToList();
                var playedFlags = new bool[ordered.Count];
                var lastWatchedIndex = -1;
                (int Season, int Episode)? lastWatchedNumbered = null;
                var hasNumberedEpisodes = ordered.Any(episode =>
                    episode.ParentIndexNumber.HasValue && episode.IndexNumber.HasValue);

                for (var i = 0; i < ordered.Count; i++)
                {
                    var episode = ordered[i];
                    playedFlags[i] = ResolveIsPlayed(user, episode);
                    var isNumbered = episode.ParentIndexNumber.HasValue && episode.IndexNumber.HasValue;
                    if (!playedFlags[i])
                        continue;
                    if (isNumbered)
                    {
                        lastWatchedNumbered = (episode.ParentIndexNumber.Value, episode.IndexNumber.Value);
                        lastWatchedIndex = i;
                    }
                    else if (!hasNumberedEpisodes)
                    {
                        lastWatchedIndex = i;
                    }
                }

                Episode nextUp = null;
                if (lastWatchedNumbered.HasValue)
                {
                    var watched = lastWatchedNumbered.Value;
                    for (var i = lastWatchedIndex + 1; i < ordered.Count; i++)
                    {
                        if (playedFlags[i])
                            continue;
                        var candidate = ordered[i];
                        if (candidate.ParentIndexNumber == watched.Season && candidate.IndexNumber == watched.Episode)
                            continue;
                        nextUp = candidate;
                        break;
                    }
                }
                else
                {
                    for (var i = Math.Max(0, lastWatchedIndex + 1); i < ordered.Count; i++)
                    {
                        if (!playedFlags[i])
                        {
                            nextUp = ordered[i];
                            break;
                        }
                    }
                }

                if (nextUp != null)
                    result.Add(nextUp);
            }

            return result.ToArray();
        }

        public BaseItem[] ApplyPerGroupCap(BaseItem[] items, int? maxTotalItems = null)
        {
            if (!HasPerGroupCap || items == null || items.Length == 0)
                return items ?? new BaseItem[0];
            if (maxTotalItems.HasValue && maxTotalItems.Value <= 0)
                return new BaseItem[0];

            var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var kept = new List<BaseItem>();
            foreach (var item in items)
            {
                if (item == null)
                    continue;
                var key = GetGroupKey(item, GroupBy);
                int count;
                counts.TryGetValue(key, out count);
                if (count >= MaxItemsPerGroup)
                    continue;

                counts[key] = count + 1;
                kept.Add(item);
                if (maxTotalItems.HasValue && kept.Count >= maxTotalItems.Value)
                    break;
            }
            return kept.ToArray();
        }

        private static bool ResolveIsPlayed(User user, BaseItem item)
        {
            if (IsPlayedResolver != null)
                return IsPlayedResolver(user, item);
            if (user == null || item == null || BaseItem.UserDataManager == null)
                return false;
            var userData = BaseItem.UserDataManager.GetUserData(user, item);
            return userData != null && userData.Played;
        }

        private static string GetSeriesGroupKey(Episode episode)
        {
            if (episode.SeriesId > 0)
                return "series-id:" + episode.SeriesId;
            if (!string.IsNullOrWhiteSpace(episode.SeriesName))
                return "series-name:" + episode.SeriesName.Trim();
            if (!string.IsNullOrWhiteSpace(episode.Parent?.Name))
                return "parent:" + episode.Parent.Name.Trim();
            return $"__ungrouped:{episode.InternalId}:{episode.Id}";
        }

        private static string GetGroupKey(BaseItem item, GroupByMode mode)
        {
            var fallback = $"__ungrouped:{item.InternalId}:{item.Id}";
            switch (mode)
            {
                case GroupByMode.Series:
                    var episode = item as Episode;
                    if (episode != null)
                        return GetSeriesGroupKey(episode);
                    var season = item as Season;
                    return season != null && season.SeriesId > 0 ? "series-id:" + season.SeriesId : fallback;
                case GroupByMode.Album:
                    return !string.IsNullOrWhiteSpace(item.Album) ? "album:" + item.Album.Trim() : fallback;
                case GroupByMode.Artist:
                    var audio = item as Audio;
                    if (audio != null)
                    {
                        var artist = audio.Artists?.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))
                                     ?? audio.AlbumArtists?.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));
                        if (!string.IsNullOrWhiteSpace(artist))
                            return "artist:" + artist.Trim();
                    }
                    return fallback;
                case GroupByMode.Director:
                    var director = ResolvePrimaryDirector(item);
                    return !string.IsNullOrWhiteSpace(director) ? "director:" + director.Trim() : fallback;
                case GroupByMode.Genre:
                    var genre = item.Genres?.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));
                    return !string.IsNullOrWhiteSpace(genre) ? "genre:" + genre.Trim() : fallback;
                case GroupByMode.Studio:
                    var studio = item.Studios?.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));
                    return !string.IsNullOrWhiteSpace(studio) ? "studio:" + studio.Trim() : fallback;
                default:
                    return fallback;
            }
        }

        private static string ResolvePrimaryDirector(BaseItem item)
        {
            if (DirectorResolver != null)
                return DirectorResolver(item);
            var libraryManager = Plugin.Instance?.LibraryManager;
            if (libraryManager == null)
                return null;
            var people = libraryManager.GetItemPeople(item);
            var director = people?.FirstOrDefault(person => person != null
                && person.Type == PersonType.Director
                && !string.IsNullOrWhiteSpace(person.Name));
            return director?.Name;
        }
    }
}
