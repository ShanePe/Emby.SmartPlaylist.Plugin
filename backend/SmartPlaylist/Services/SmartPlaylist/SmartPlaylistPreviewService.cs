using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;
using SmartPlaylist.Contracts;
using SmartPlaylist.Domain;
using SmartPlaylist.Domain.CriteriaDefinition;
using SmartPlaylist.Domain.Rule;

namespace SmartPlaylist.Services.SmartPlaylist
{
    public class SmartPlaylistPreviewService
    {
        private const string MediaItemsSource = "Media Items";
        private const string PlaylistSource = "Playlist";
        private const string CollectionSource = "Collection";
        private const string SmartPlaylistSource = "Smart Playlist (Execute)";

        private readonly IFolderRepository _folderRepository;
        private readonly ISmartPlaylistStore _playlistStore;
        private readonly SmartPlaylistValidator _validator;
        private readonly IUserItemsProvider _userItemsProvider;

        public SmartPlaylistPreviewService(
            IFolderRepository folderRepository,
            ISmartPlaylistStore playlistStore,
            SmartPlaylistValidator validator,
            IUserItemsProvider userItemsProvider)
        {
            _folderRepository = folderRepository;
            _playlistStore = playlistStore;
            _validator = validator;
            _userItemsProvider = userItemsProvider;
        }

        public async Task<SmartPlaylistPreviewDto> PreviewAsync(SmartPlaylistDto request, User user)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (user == null) throw new UnauthorizedAccessException("A signed-in user is required.");

            var dto = CopyForPreview(request, user);
            _validator.Validate(dto);
            var playlist = new Domain.SmartPlaylist(dto);
            var userFolder = _folderRepository.GetUserPlaylistOrCollectionFolder(playlist);

            var stopwatch = Stopwatch.StartNew();
            var candidates = await ResolveSourceItemsAsync(playlist, user, new HashSet<Guid>());
            candidates = UserFolder.ExpandFolders(candidates, user);
            var matching = candidates
                .Where(item => playlist.Rules.All(rule => rule.IsMatch(new UserItem(user, item, playlist))))
                .ToArray();
            var breakdown = BuildRuleBreakdown(playlist, candidates, user);
            var finalItems = playlist.ApplyPostFilterPipeline(userFolder, matching);
            stopwatch.Stop();

            return new SmartPlaylistPreviewDto
            {
                TotalCandidates = candidates.Length,
                MatchedBeforeGrouping = matching.Length,
                FinalCount = finalItems.Length,
                DurationMs = stopwatch.ElapsedMilliseconds,
                RuleBreakdown = breakdown,
                Items = finalItems.Take(200).Select(ToPreviewItem).ToArray()
            };
        }

        private async Task<BaseItem[]> ResolveSourceItemsAsync(
            Domain.SmartPlaylist playlist,
            User user,
            HashSet<Guid> visited)
        {
            if (string.Equals(playlist.SourceType, MediaItemsSource, StringComparison.OrdinalIgnoreCase))
                return _userItemsProvider.GetItems(user, Const.SupportedItemTypeNames, playlist.RequiresImageMetadata).ToArray();

            if (playlist.Source == null || !Guid.TryParse(playlist.Source.Id, out var sourceId))
                throw new ArgumentException("The selected source is invalid.");

            if (string.Equals(playlist.SourceType, PlaylistSource, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(playlist.SourceType, CollectionSource, StringComparison.OrdinalIgnoreCase))
            {
                var visibleSources = string.Equals(playlist.SourceType, PlaylistSource, StringComparison.OrdinalIgnoreCase)
                    ? _folderRepository.GetAllPlaylists(user)
                    : _folderRepository.GetAllCollections(user);
                if (!visibleSources.Any(x => x.Id == sourceId))
                    throw new UnauthorizedAccessException("The selected source is unavailable to this user.");

                return _folderRepository.GetItemsForFolderId(sourceId, user);
            }

            if (!string.Equals(playlist.SourceType, SmartPlaylistSource, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("The selected source type is not supported.");

            if (!visited.Add(sourceId))
                throw new InvalidOperationException("A cycle was found in the linked smart playlist sources.");

            var linkedDto = await _playlistStore.GetSmartPlaylistAsync(sourceId);
            if (linkedDto == null)
                throw new ArgumentException("The linked smart playlist does not exist.");
            if (linkedDto.UserId != user.Id && !IsAdministrator(user))
                throw new UnauthorizedAccessException("Access denied to another user's linked smart playlist.");

            var linkedUser = _folderRepository.GetUser(linkedDto.UserId);
            if (linkedUser == null)
                throw new InvalidOperationException("The owner of the linked smart playlist no longer exists.");

            var linkedPlaylist = new Domain.SmartPlaylist(linkedDto);
            var linkedFolder = _folderRepository.GetUserPlaylistOrCollectionFolder(linkedPlaylist);
            var linkedCandidates = await ResolveSourceItemsAsync(linkedPlaylist, linkedUser, visited);
            return linkedPlaylist.FilterPlaylistItems(linkedFolder, linkedCandidates, false);
        }

        private static SmartPlaylistDto CopyForPreview(SmartPlaylistDto source, User user)
        {
            if (source.RulesTree == null || source.RulesTree.Length == 0)
                throw new ArgumentException("At least one rule is required.");
            return new SmartPlaylistDto
            {
                Id = string.IsNullOrWhiteSpace(source.Id) ? Guid.NewGuid().ToString() : source.Id,
                Name = string.IsNullOrWhiteSpace(source.Name) ? "Preview" : source.Name,
                UserId = user.Id,
                RulesTree = CopyRulesForUser(source.RulesTree, user),
                Limit = source.Limit ?? new SmartPlaylistLimitDto(),
                NewItemOrder = source.NewItemOrder ?? SmartPlaylistNewItemOrderDto.Default,
                UpdateType = source.UpdateType ?? "manual",
                SmartType = source.SmartType ?? "playlist",
                InternalId = 0,
                OriginalSmartType = source.OriginalSmartType ?? source.SmartType ?? "playlist",
                ForceCreate = true,
                CollectionMode = source.CollectionMode,
                SourceType = source.SourceType ?? MediaItemsSource,
                Source = source.Source,
                SortJob = source.SortJob ?? SortJobDto.Default,
                UISections = source.UISections ?? UISectionsDto.Default,
                GroupOptions = source.GroupOptions ?? SmartPlaylistGroupOptionsDto.Default
            };
        }

        private static RuleTreeNodeDto[] CopyRulesForUser(RuleTreeNodeDto[] source, User user)
        {
            if (source == null)
                return new RuleTreeNodeDto[0];

            var containsUserSpecificRule = source.Any(node =>
            {
                var criteria = node.Data.Criteria;
                return criteria != null && DefinedCriteriaDefinitions.All.Any(x =>
                    x.IsUserSpecific && string.Equals(x.Name, criteria.Name, StringComparison.Ordinal));
            });
            var isAdministrator = containsUserSpecificRule && IsAdministrator(user);
            return source.Select(node =>
            {
                var criteria = node.Data.Criteria;
                var definition = criteria == null
                    ? null
                    : DefinedCriteriaDefinitions.All.FirstOrDefault(x =>
                        string.Equals(x.Name, criteria.Name, StringComparison.Ordinal));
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
                            UserId = definition != null && definition.IsUserSpecific && !isAdministrator
                                ? user.Id.ToString("D")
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

        private static RuleMatchBreakdownDto[] BuildRuleBreakdown(
            Domain.SmartPlaylist playlist,
            BaseItem[] candidates,
            User user)
        {
            var rules = new List<Rule>();
            CollectRules(playlist.Rules, rules);
            return rules.Select(rule => new RuleMatchBreakdownDto
            {
                RuleLabel = rule.Criteria.Definition.Name,
                MatchedCount = candidates.Count(item => rule.IsMatch(new UserItem(user, item, playlist))),
                TotalEvaluated = candidates.Length
            }).ToArray();
        }

        private static void CollectRules(IEnumerable<RuleBase> nodes, ICollection<Rule> rules)
        {
            foreach (var node in nodes)
            {
                var rule = node as Rule;
                if (rule != null)
                {
                    rules.Add(rule);
                    continue;
                }

                var group = node as RuleGroup;
                if (group != null) CollectRules(group.Children, rules);
            }
        }

        private static SmartPlaylistPreviewItemDto ToPreviewItem(BaseItem item)
        {
            var episode = item as Episode;
            var ticks = item.RunTimeTicks;
            return new SmartPlaylistPreviewItemDto
            {
                Id = item.Id.ToString(),
                InternalId = item.InternalId,
                Name = item.Name,
                Type = item.GetType().Name,
                SeriesName = episode != null && episode.Series != null ? episode.Series.Name : null,
                SeasonNumber = episode == null ? (int?)null : episode.ParentIndexNumber,
                EpisodeNumber = episode == null ? (int?)null : episode.IndexNumber,
                Year = item.ProductionYear,
                CommunityRating = item.CommunityRating,
                RuntimeMinutes = ticks.HasValue ? (int?)(TimeSpan.FromTicks(ticks.Value).TotalMinutes) : null
            };
        }

        private static bool IsAdministrator(User user)
        {
            return user.Policy != null && user.Policy.IsAdministrator;
        }
    }
}
