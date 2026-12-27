using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Playlists;
using SmartPlaylist.Contracts;
using SmartPlaylist.Domain;
using SmartPlaylist.Domain.Values;
using SmartPlaylist.PerfLoggerDecorators.Services;
using SmartPlaylist.Services;
using SmartPlaylist.Services.SmartPlaylist;

namespace SmartPlaylist.Tests
{
    public class SmartPlaylistPreviewServiceTests
    {
        [Fact]
        public async Task Preview_is_read_only_and_returns_matching_items_without_saving()
        {
            var item = new Movie
            {
                Id = Guid.NewGuid(),
                InternalId = 10,
                Name = "Candidate"
            };
            var service = new SmartPlaylistPreviewService(
                new PreviewFolderRepository(),
                null,
                new SmartPlaylistValidator(),
                new PreviewItemsProvider(item));
            var request = new SmartPlaylistDto
            {
                Id = Guid.NewGuid().ToString(),
                Name = "Preview",
                UserId = Guid.NewGuid(),
                RulesTree = new[]
                {
                    new RuleTreeNodeDto
                    {
                        Id = "root",
                        IsRoot = true,
                        Children = new string[0],
                        Data = new RuleOrRuleGroupDto
                        {
                            Id = "root",
                            Kind = "ruleGroup",
                            MatchMode = "All"
                        }
                    }
                }
            };

            var result = await service.PreviewAsync(request, new User());

            Assert.Equal(1, result.TotalCandidates);
            Assert.Equal(1, result.MatchedBeforeGrouping);
            Assert.Equal(1, result.FinalCount);
            Assert.Equal(item.Id.ToString(), result.Items.Single().Id);
        }

        [Fact]
        public async Task Preview_requests_image_metadata_when_primary_image_criterion_is_used()
        {
            var provider = new PreviewItemsProvider(new Movie
            {
                Id = Guid.NewGuid(),
                InternalId = 10,
                Name = "Candidate"
            });
            var service = new SmartPlaylistPreviewService(
                new PreviewFolderRepository(),
                null,
                new SmartPlaylistValidator(),
                provider);
            var request = new SmartPlaylistDto
            {
                Id = Guid.NewGuid().ToString(),
                Name = "Primary image preview",
                RulesTree = new[]
                {
                    new RuleTreeNodeDto
                    {
                        Id = "root",
                        IsRoot = true,
                        Children = new[] { "primary-image" },
                        Data = new RuleOrRuleGroupDto
                        {
                            Id = "root",
                            Kind = "ruleGroup",
                            MatchMode = "All"
                        }
                    },
                    new RuleTreeNodeDto
                    {
                        Id = "primary-image",
                        Children = new string[0],
                        Data = new RuleOrRuleGroupDto
                        {
                            Id = "primary-image",
                            Kind = "rule",
                            Criteria = new RuleCriteriaValueDto
                            {
                                Name = "Has Primary Image",
                                Value = BoolValue.Create(true),
                                Operator = new OperatorDto { Name = "is true", Type = "bool" }
                            }
                        }
                    }
                }
            };

            await service.PreviewAsync(request, new User());

            Assert.True(provider.IncludeImagesRequested);
        }

        [Fact]
        public async Task Preview_resolves_linked_playlist_owner_through_folder_repository_decorator()
        {
            var owner = new User { Id = Guid.NewGuid() };
            var item = new Movie { Id = Guid.NewGuid(), InternalId = 10, Name = "Linked candidate" };
            var linkedPlaylistId = Guid.NewGuid();
            var linkedPlaylist = CreatePlaylist(linkedPlaylistId, owner.Id);
            var repository = new PreviewFolderRepository(owner);
            var service = new SmartPlaylistPreviewService(
                repository,
                new PreviewPlaylistStore(linkedPlaylist),
                new SmartPlaylistValidator(),
                new PreviewItemsProvider(item));
            var request = new SmartPlaylistDto
            {
                Id = Guid.NewGuid().ToString(),
                Name = "Preview",
                UserId = owner.Id,
                SmartType = "playlist",
                SourceType = "Smart Playlist (Execute)",
                Source = new SourceDto
                {
                    Id = linkedPlaylistId.ToString(),
                    Name = "Linked",
                    Type = "Smart Playlist (Execute)"
                },
                RulesTree = CreateRootGroup()
            };

            var result = await service.PreviewAsync(request, owner);

            Assert.Equal(1, result.TotalCandidates);
            Assert.Equal(1, result.MatchedBeforeGrouping);
            Assert.Equal(1, result.FinalCount);
            Assert.Equal(item.Id.ToString(), result.Items.Single().Id);
        }

        [Fact]
        public void Repository_decorator_forwards_user_lookup_to_wrapped_repository()
        {
            var user = new User { Id = Guid.NewGuid() };
            var repository = new PreviewFolderRepository(user);
            var decorator = new PlaylistRepositoryPerfLoggerDecorator(repository);

            Assert.Same(user, decorator.GetUser(user.Id));
        }

        private static SmartPlaylistDto CreatePlaylist(Guid id, Guid userId)
        {
            return new SmartPlaylistDto
            {
                Id = id.ToString(),
                Name = "Linked",
                UserId = userId,
                RulesTree = CreateRootGroup(),
                Limit = new SmartPlaylistLimitDto(),
                NewItemOrder = SmartPlaylistNewItemOrderDto.Default,
                UpdateType = "manual",
                SmartType = "playlist",
                OriginalSmartType = "playlist",
                SortJob = SortJobDto.Default,
                UISections = UISectionsDto.Default,
                GroupOptions = SmartPlaylistGroupOptionsDto.Default
            };
        }

        private static RuleTreeNodeDto[] CreateRootGroup()
        {
            return new[]
            {
                new RuleTreeNodeDto
                {
                    Id = "root",
                    IsRoot = true,
                    Children = new string[0],
                    Data = new RuleOrRuleGroupDto
                    {
                        Id = "root",
                        Kind = "ruleGroup",
                        MatchMode = "All"
                    }
                }
            };
        }

        private sealed class PreviewItemsProvider : IUserItemsProvider
        {
            private readonly BaseItem[] _items;

            public bool IncludeImagesRequested { get; private set; }

            public PreviewItemsProvider(params BaseItem[] items)
            {
                _items = items;
            }

            public IEnumerable<BaseItem> GetItems(User user, string[] itemTypes, bool includeImages = false)
            {
                IncludeImagesRequested = includeImages;
                return _items;
            }
        }

        private sealed class PreviewPlaylistStore : ISmartPlaylistStore
        {
            private readonly SmartPlaylistDto _playlist;

            public PreviewPlaylistStore(SmartPlaylistDto playlist)
            {
                _playlist = playlist;
            }

            public Task<SmartPlaylistDto> GetSmartPlaylistAsync(Guid smartPlaylistId)
            {
                if (smartPlaylistId != Guid.Parse(_playlist.Id))
                    throw new KeyNotFoundException();

                return Task.FromResult(_playlist);
            }

            public Task<SmartPlaylistDto[]> LoadPlaylistsAsync(Guid userId) => throw new NotImplementedException();
            public Task<SmartPlaylistDto[]> GetAllSmartPlaylistsAsync() => throw new NotImplementedException();
            public void Save(SmartPlaylistDto smartPlaylist) => throw new NotImplementedException();
            public Task WriteToLogAsync(Domain.SmartPlaylist smartPlaylist) => throw new NotImplementedException();
            public Stream GetLogFileStream(Guid userId, string smartPlaylistId) => throw new NotImplementedException();
            public string GetLogFilePath(Guid userId, string smartPlaylistId) => throw new NotImplementedException();
            public void Delete(Guid userId, string smartPlaylistId) => throw new NotImplementedException();
            public void Delete(string path) => throw new NotImplementedException();
            public bool Exists(Guid userId, string smartPlaylistId) => throw new NotImplementedException();
            public Task<string> ExportAsync(IEnumerable<(Guid UserId, string Id)> entries) => throw new NotImplementedException();
            public Task<string> ImportAsync(byte[] fileData, Guid userId) => throw new NotImplementedException();
        }

        private sealed class PreviewFolderRepository : IFolderRepository
        {
            private readonly User _user;

            public PreviewFolderRepository()
                : this(new User())
            {
            }

            public PreviewFolderRepository(User user)
            {
                _user = user;
            }

            internal override User GetUser(Guid userId)
            {
                if (userId != _user.Id)
                    throw new InvalidOperationException("Unexpected user id.");

                return _user;
            }

            public override UserFolder GetUserPlaylistOrCollectionFolder(Domain.SmartPlaylist smartPlaylist)
            {
                return new UserFolder(_user, smartPlaylist);
            }

            public override UserFolder FindCollection(Domain.SmartPlaylist smartPlaylist) => throw new NotImplementedException();
            public override UserFolder FindCollection(Domain.SmartPlaylist smartPlaylist, string collectionName) => throw new NotImplementedException();
            public override Folder FindCollectionFolder(Domain.SmartPlaylist smartPlaylist, string collectionName) => throw new NotImplementedException();
            public override UserFolder FindPlaylist(Domain.SmartPlaylist smartPlaylist) => throw new NotImplementedException();
            public override UserFolder FindPlaylist(Domain.SmartPlaylist smartPlaylist, string playlistName) => throw new NotImplementedException();
            public override Playlist FindPlaylistFolder(Domain.SmartPlaylist smartPlaylist, string playlistName) => throw new NotImplementedException();
            public override void Remove(Domain.SmartPlaylist smartPlaylist) => throw new NotImplementedException();
            public override BaseItem[] GetAllPlaylists() => throw new NotImplementedException();
            public override BaseItem[] GetAllCollections() => throw new NotImplementedException();
            public override long[] GetItemsIdsForFolderId(Guid folderId, User user) => throw new NotImplementedException();
            public override BaseItem[] GetItemsForFolderId(Guid folderId, User user) => throw new NotImplementedException();
            public override BaseItem[] GetItemsForFolderId(Domain.SmartPlaylist smartPlaylist, User user) => throw new NotImplementedException();
            public override Folder GetFolder(Domain.SmartPlaylist smartPlaylist) => throw new NotImplementedException();
            public override Task<(UserFolder, BaseItem[])> GetBaseItemsForSmartPlayList(
                Domain.SmartPlaylist smartPlaylist,
                IUserItemsProvider userItemsProvider) => throw new NotImplementedException();
        }
    }
}
