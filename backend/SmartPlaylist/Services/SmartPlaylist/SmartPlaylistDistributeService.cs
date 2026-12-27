using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;
using SmartPlaylist.Contracts;
using SmartPlaylist.Domain.CriteriaDefinition;
using SmartPlaylist.Domain.CriteriaDefinition.CriteriaDefinitions;
using SmartPlaylist.Handlers.Commands;
using SmartPlaylist.Infrastructure.MessageBus;

namespace SmartPlaylist.Services.SmartPlaylist
{
    public class SmartPlaylistDistributeService
    {
        private static readonly SemaphoreSlim DistributionLock = new SemaphoreSlim(1, 1);

        private readonly IFolderRepository _folderRepository;
        private readonly ISmartPlaylistStore _playlistStore;
        private readonly SmartPlaylistValidator _validator;
        private readonly IUserManager _userManager;
        private readonly MessageBus _messageBus;

        public SmartPlaylistDistributeService(
            IFolderRepository folderRepository,
            ISmartPlaylistStore playlistStore,
            SmartPlaylistValidator validator,
            IUserManager userManager,
            MessageBus messageBus)
        {
            _folderRepository = folderRepository;
            _playlistStore = playlistStore;
            _validator = validator;
            _userManager = userManager;
            _messageBus = messageBus;
        }

        public async Task<DistributePlaylistResultDto> DistributeAsync(
            DistributePlaylistRequest request,
            User requestingUser)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (requestingUser != null &&
                (requestingUser.Policy == null || !requestingUser.Policy.IsAdministrator))
                throw new UnauthorizedAccessException("Only an administrator can distribute smart playlists.");
            if (!Guid.TryParse(request.SourcePlaylistId, out var sourceId))
                throw new ArgumentException("A valid source playlist identifier is required.");
            if (request.TargetUserIds == null || request.TargetUserIds.Length == 0)
                throw new ArgumentException("Select at least one target user.");

            await DistributionLock.WaitAsync().ConfigureAwait(false);
            try
            {
                var source = await _playlistStore.GetSmartPlaylistAsync(sourceId).ConfigureAwait(false);
                if (source == null)
                    throw new ArgumentException("The source smart playlist does not exist.");
                if (string.Equals(source.SmartType, "collection", StringComparison.OrdinalIgnoreCase))
                    throw new ArgumentException("Only smart playlists can be distributed.");
                if (string.Equals(source.SourceType, "Smart Playlist (Execute)", StringComparison.OrdinalIgnoreCase))
                    throw new ArgumentException("A playlist with a private linked source cannot be distributed.");

                var templateId = Guid.TryParse(source.TemplateId, out var existingTemplateId)
                    ? existingTemplateId.ToString("D")
                    : source.Id;
                var result = new DistributePlaylistResultDto();
                var seenTargetIds = new HashSet<Guid>();
                var nameTemplate = string.IsNullOrWhiteSpace(request.NameTemplate) ? "{Name}" : request.NameTemplate;

                foreach (var targetIdValue in request.TargetUserIds ?? new string[0])
                {
                    if (!Guid.TryParse(targetIdValue, out var targetId))
                    {
                        AddSkipped(result, targetIdValue, null, "The target user identifier is invalid.");
                        continue;
                    }
                    if (!seenTargetIds.Add(targetId))
                    {
                        AddSkipped(result, targetId.ToString("D"), null, "The target user was selected more than once.");
                        continue;
                    }

                    var targetUser = _userManager.GetUserById(targetId);
                    if (targetUser == null)
                    {
                        AddSkipped(result, targetId.ToString("D"), null, "The target user does not exist.");
                        continue;
                    }

                    if (targetId == source.UserId)
                    {
                        AddSkipped(result, targetId.ToString("D"), targetUser.Name, "The source playlist owner is not a distribution target.");
                        continue;
                    }
                    if (!CanAccessSource(source, targetUser))
                    {
                        AddSkipped(result, targetId.ToString("D"), targetUser.Name, "The target user cannot access the source folder.");
                        continue;
                    }

                    var targetPlaylists = await _playlistStore.LoadPlaylistsAsync(targetId).ConfigureAwait(false);
                    var existing = targetPlaylists
                        .FirstOrDefault(x => string.Equals(x.TemplateId, templateId, StringComparison.OrdinalIgnoreCase));
                    var targetName = FormatNameTemplate(nameTemplate, source.Name ?? string.Empty, targetUser.Name ?? string.Empty);
                    if (string.IsNullOrWhiteSpace(targetName))
                        targetName = source.Name;
                    targetName = GetUniqueName(targetName, targetUser, targetPlaylists, existing);

                    var playlist = CloneForUser(source, targetId, targetName, templateId, existing);
                    _validator.Validate(playlist);
                    _playlistStore.Save(playlist);

                    if (request.ExecuteImmediately)
                        _messageBus.Publish(new UpdateSmartPlaylistCommand(Guid.Parse(playlist.Id), ExecutionModes.Manual));

                    var created = existing == null;
                    if (created) result.CreatedCount++;
                    else result.UpdatedCount++;
                    result.Targets = result.Targets.Concat(new[]
                    {
                        new DistributeTargetResultDto
                        {
                            UserId = targetId.ToString("D"),
                            UserName = targetUser.Name,
                            PlaylistId = playlist.Id,
                            PlaylistName = playlist.Name,
                            Action = created ? "created" : "updated",
                            Message = created ? "Created from template." : "Updated from template."
                        }
                    }).ToArray();
                }

                return result;
            }
            finally
            {
                DistributionLock.Release();
            }
        }

        private SmartPlaylistDto CloneForUser(
            SmartPlaylistDto source,
            Guid targetUserId,
            string targetName,
            string templateId,
            SmartPlaylistDto existing)
        {
            var playlist = new SmartPlaylistDto
            {
                Id = existing == null ? Guid.NewGuid().ToString("D") : existing.Id,
                Name = targetName,
                UserId = targetUserId,
                RulesTree = CloneRules(source.RulesTree, targetUserId),
                Limit = source.Limit == null ? new SmartPlaylistLimitDto() : new SmartPlaylistLimitDto
                {
                    HasLimit = source.Limit.HasLimit,
                    MaxItems = source.Limit.MaxItems,
                    OrderBy = source.Limit.OrderBy
                },
                NewItemOrder = source.NewItemOrder == null ? SmartPlaylistNewItemOrderDto.Default : new SmartPlaylistNewItemOrderDto
                {
                    HasSort = source.NewItemOrder.HasSort,
                    OrderBy = source.NewItemOrder.OrderBy
                },
                UpdateType = source.UpdateType,
                SmartType = source.SmartType,
                InternalId = existing == null ? 0 : existing.InternalId,
                OriginalSmartType = existing == null ? source.SmartType : existing.OriginalSmartType,
                ForceCreate = existing != null && !string.Equals(existing.SmartType, source.SmartType, StringComparison.OrdinalIgnoreCase),
                CollectionMode = source.CollectionMode,
                SyncCount = existing == null ? 0 : existing.SyncCount,
                LastSyncDuration = existing == null ? 0 : existing.LastSyncDuration,
                Enabled = source.Enabled,
                SourceType = source.SourceType,
                Source = source.Source == null ? null : new SourceDto
                {
                    Id = source.Source.Id,
                    Name = source.Source.Name,
                    Type = source.Source.Type
                },
                SortJob = CloneSortJob(source.SortJob),
                MonitorMode = source.MonitorMode,
                UISections = source.UISections,
                Notes = source.Notes,
                GroupOptions = source.GroupOptions,
                TemplateId = templateId
            };
            return playlist;
        }

        internal static string FormatNameTemplate(string template, string playlistName, string userName)
        {
            var result = Regex.Replace(
                template,
                @"\{name\}",
                _ => playlistName,
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            return Regex.Replace(
                result,
                @"\{username\}",
                _ => userName,
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }

        private static RuleTreeNodeDto[] CloneRules(RuleTreeNodeDto[] source, Guid targetUserId)
        {
            if (source == null) return new RuleTreeNodeDto[0];
            return source.Select(node =>
            {
                var criteria = node.Data.Criteria;
                return new RuleTreeNodeDto
                {
                    Id = node.Id,
                    IsRoot = node.IsRoot,
                    IsExpanded = node.IsExpanded,
                    Level = node.Level,
                    Children = node.Children == null ? null : (string[])node.Children.Clone(),
                    Data = new RuleOrRuleGroupDto
                    {
                        Id = node.Data.Id,
                        Kind = node.Data.Kind,
                        MatchMode = node.Data.MatchMode,
                        Criteria = criteria == null ? null : new RuleCriteriaValueDto
                        {
                            Name = criteria.Name,
                            UserId = IsUserSpecific(criteria.Name)
                                ? targetUserId.ToString("D")
                                : criteria.UserId,
                            Value = criteria.Value,
                            Operator = criteria.Operator == null ? null : new OperatorDto
                            {
                                Name = criteria.Operator.Name,
                                Type = criteria.Operator.Type
                            }
                        }
                    }
                };
            }).ToArray();
        }

        private static bool IsUserSpecific(string criteriaName)
        {
            var definition = DefinedCriteriaDefinitions.All
                .FirstOrDefault(x => string.Equals(x.Name, criteriaName, StringComparison.Ordinal));
            return definition != null && definition.IsUserSpecific;
        }

        private static SortJobDto CloneSortJob(SortJobDto source)
        {
            if (source == null) return SortJobDto.Default;
            return new SortJobDto
            {
                Enabled = source.Enabled,
                UpdateType = source.UpdateType,
                OrderBy = source.OrderBy,
                SyncCount = source.SyncCount,
                LastSyncDuration = source.LastSyncDuration,
                Status = source.Status,
                NextUpdate = source.NextUpdate,
                LastUpdated = source.LastUpdated,
                LastRan = source.LastRan,
                ThenBys = source.ThenBys == null ? null : (string[])source.ThenBys.Clone()
            };
        }

        private string GetUniqueName(
            string requestedName,
            User targetUser,
            SmartPlaylistDto[] targetPlaylists,
            SmartPlaylistDto existing)
        {
            var existingNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var playlist in targetPlaylists)
            {
                if (existing == null || !string.Equals(playlist.Id, existing.Id, StringComparison.OrdinalIgnoreCase))
                    existingNames.Add(playlist.Name);
            }
            foreach (var item in _folderRepository.GetAllPlaylists(targetUser))
            {
                if (existing == null || existing.InternalId <= 0 || item.InternalId != existing.InternalId)
                    existingNames.Add(item.Name);
            }
            if (!existingNames.Contains(requestedName))
                return requestedName;

            var suffix = 2;
            var candidate = requestedName;
            while (existingNames.Contains(candidate))
                candidate = requestedName + " (" + suffix++ + ")";
            return candidate;
        }

        private bool CanAccessSource(SmartPlaylistDto source, User targetUser)
        {
            if (string.Equals(source.SourceType, "Media Items", StringComparison.OrdinalIgnoreCase))
                return true;

            if (source.Source == null || !Guid.TryParse(source.Source.Id, out var sourceFolderId))
                return false;

            var visibleSources = string.Equals(source.SourceType, "Playlist", StringComparison.OrdinalIgnoreCase)
                ? _folderRepository.GetAllPlaylists(targetUser)
                : string.Equals(source.SourceType, "Collection", StringComparison.OrdinalIgnoreCase)
                    ? _folderRepository.GetAllCollections(targetUser)
                    : new BaseItem[0];
            return visibleSources.Any(item => item.Id == sourceFolderId);
        }

        private static void AddSkipped(
            DistributePlaylistResultDto result,
            string userId,
            string userName,
            string message)
        {
            result.SkippedCount++;
            result.Targets = result.Targets.Concat(new[]
            {
                new DistributeTargetResultDto
                {
                    UserId = userId,
                    UserName = userName,
                    Action = "skipped",
                    Message = message
                }
            }).ToArray();
        }
    }
}
