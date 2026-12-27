using System;

namespace SmartPlaylist.Contracts
{
    [Serializable]
    public class DistributePlaylistRequest
    {
        public string SourcePlaylistId { get; set; }
        public string[] TargetUserIds { get; set; } = Array.Empty<string>();
        public string NameTemplate { get; set; } = "{Name}";
        public bool ExecuteImmediately { get; set; } = true;
    }

    [Serializable]
    public class DistributeTargetResultDto
    {
        public string UserId { get; set; }
        public string UserName { get; set; }
        public string PlaylistId { get; set; }
        public string PlaylistName { get; set; }
        public string Action { get; set; }
        public string Message { get; set; }
    }

    [Serializable]
    public class DistributePlaylistResultDto
    {
        public int CreatedCount { get; set; }
        public int UpdatedCount { get; set; }
        public int SkippedCount { get; set; }
        public DistributeTargetResultDto[] Targets { get; set; } = new DistributeTargetResultDto[0];
    }
}
