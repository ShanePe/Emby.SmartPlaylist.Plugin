using System;

namespace SmartPlaylist.Contracts
{
    [Serializable]
    public class SmartPlaylistPreviewItemDto
    {
        public string Id { get; set; }
        public long InternalId { get; set; }
        public string Name { get; set; }
        public string Type { get; set; }
        public string SeriesName { get; set; }
        public int? SeasonNumber { get; set; }
        public int? EpisodeNumber { get; set; }
        public int? Year { get; set; }
        public float? CommunityRating { get; set; }
        public int? RuntimeMinutes { get; set; }
    }

    [Serializable]
    public class RuleMatchBreakdownDto
    {
        public string RuleLabel { get; set; }
        public int MatchedCount { get; set; }
        public int TotalEvaluated { get; set; }
    }

    [Serializable]
    public class SmartPlaylistPreviewDto
    {
        public int TotalCandidates { get; set; }
        public int MatchedBeforeGrouping { get; set; }
        public int FinalCount { get; set; }
        public long DurationMs { get; set; }
        public SmartPlaylistPreviewItemDto[] Items { get; set; } = new SmartPlaylistPreviewItemDto[0];
        public RuleMatchBreakdownDto[] RuleBreakdown { get; set; } = new RuleMatchBreakdownDto[0];
    }
}
