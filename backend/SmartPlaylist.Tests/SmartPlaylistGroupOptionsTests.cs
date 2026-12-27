using System;
using System.Collections.Generic;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using SmartPlaylist.Contracts;
using SmartPlaylist.Domain;

namespace SmartPlaylist.Tests
{
    public class SmartPlaylistGroupOptionsTests
    {
        [Fact]
        public void Next_up_returns_one_unwatched_episode_per_series_and_skips_specials()
        {
            var first = CreateEpisode("Pilot", "Series A", 1, 1);
            var next = CreateEpisode("Episode 2", "Series A", 1, 2);
            var special = CreateEpisode("Special", "Series A", 0, 1);
            var otherSeries = CreateEpisode("Other Pilot", "Series B", 1, 1);
            var watchedIds = new HashSet<Guid> { first.Id };
            var previousResolver = SmartPlaylistGroupOptions.IsPlayedResolver;

            try
            {
                SmartPlaylistGroupOptions.IsPlayedResolver = (user, item) => watchedIds.Contains(item.Id);
                var options = new SmartPlaylistGroupOptions(new SmartPlaylistGroupOptionsDto
                {
                    NextUpPerSeries = true,
                    SkipSpecialsInNextUp = true
                });

                var result = options.ApplyNextUpPerSeries(
                    new BaseItem[] { special, next, otherSeries, first },
                    null);

                Assert.Equal(new[] { next.Id, otherSeries.Id }, Array.ConvertAll(result, item => item.Id));
            }
            finally
            {
                SmartPlaylistGroupOptions.IsPlayedResolver = previousResolver;
            }
        }

        [Fact]
        public void Per_group_cap_preserves_sorted_order_and_respects_total_limit()
        {
            var firstAction = new Movie { Id = Guid.NewGuid(), InternalId = 1, Name = "Action first" };
            var firstDrama = new Movie { Id = Guid.NewGuid(), InternalId = 2, Name = "Drama" };
            var secondAction = new Movie { Id = Guid.NewGuid(), InternalId = 3, Name = "Action sequel" };
            var previousResolver = SmartPlaylistGroupOptions.DirectorResolver;
            try
            {
                SmartPlaylistGroupOptions.DirectorResolver = item =>
                    item.Name.StartsWith("Action", StringComparison.Ordinal) ? "Director A" : "Director B";
                var options = new SmartPlaylistGroupOptions(new SmartPlaylistGroupOptionsDto
                {
                    GroupBy = "Director",
                    MaxItemsPerGroup = 1
                });

                var result = options.ApplyPerGroupCap(
                    new BaseItem[] { firstAction, firstDrama, secondAction },
                    maxTotalItems: 2);

                Assert.Equal(new[] { firstAction.Id, firstDrama.Id }, Array.ConvertAll(result, item => item.Id));
            }
            finally
            {
                SmartPlaylistGroupOptions.DirectorResolver = previousResolver;
            }
        }

        private static Episode CreateEpisode(string name, string series, int season, int episode)
        {
            return new Episode
            {
                Id = Guid.NewGuid(),
                InternalId = Guid.NewGuid().GetHashCode(),
                Name = name,
                SeriesName = series,
                ParentIndexNumber = season,
                IndexNumber = episode
            };
        }
    }
}
