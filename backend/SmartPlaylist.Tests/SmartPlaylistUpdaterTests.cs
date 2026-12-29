using MediaBrowser.Controller.Entities;
using SmartPlaylist.Contracts;
using SmartPlaylist.Domain;
using SmartPlaylist.Domain.Rule;
using SmartPlaylist.Handlers.CommandHandlers;
using SmartPlaylist.Handlers.Commands;

namespace SmartPlaylist.Tests;

public class SmartPlaylistUpdaterTests
{
    [Theory]
    [InlineData("Series", true)]
    [InlineData("Season", true)]
    [InlineData("Item", false)]
    public void Live_collection_rollups_reprocess_source_items(string collectionMode, bool shouldReprocessSource)
    {
        var sourceItem = new Folder();
        var sourceItems = new BaseItem[] { sourceItem };
        var playlist = CreateLiveCollection(collectionMode);
        var updater = new SmartPlaylistUpdater(null!, null!, null!, null!, ExecutionModes.Scheduled);

        var itemsToProcess = updater.GetItemsToProcess(playlist, Array.Empty<BaseItem>(), sourceItems);

        if (shouldReprocessSource)
            Assert.Contains(sourceItem, itemsToProcess);
        else
            Assert.Empty(itemsToProcess);
    }

    [Fact]
    public void Live_sorted_playlist_reprocesses_existing_and_incoming_items()
    {
        var existingItem = new Folder { Id = Guid.NewGuid() };
        var incomingItem = new Folder { Id = Guid.NewGuid() };
        var playlist = CreateLiveSortedPlaylist();
        var updater = new SmartPlaylistUpdater(null!, null!, null!, null!, ExecutionModes.Scheduled);

        var itemsToProcess = updater.GetItemsToProcess(
            playlist,
            new BaseItem[] { incomingItem },
            new BaseItem[] { existingItem });

        Assert.Equal(2, itemsToProcess.Length);
        Assert.Contains(existingItem, itemsToProcess);
        Assert.Contains(incomingItem, itemsToProcess);
    }

    [Fact]
    public void Live_playlist_reprocesses_all_current_source_items_after_queued_updates()
    {
        var sourceItems = new BaseItem[]
        {
            new Folder { Id = Guid.NewGuid() },
            new Folder { Id = Guid.NewGuid() },
            new Folder { Id = Guid.NewGuid() }
        };
        var playlist = CreateLivePlaylist();
        var updater = new SmartPlaylistUpdater(null!, null!, null!, null!, ExecutionModes.Scheduled);

        var itemsToProcess = updater.GetItemsToProcess(playlist, new[] { sourceItems[1] }, sourceItems);

        Assert.Equal(sourceItems.Length, itemsToProcess.Length);
        Assert.All(sourceItems, item => Assert.Contains(item, itemsToProcess));
    }

    private static SmartPlaylist.Domain.SmartPlaylist CreateLiveCollection(string collectionMode)
    {
        return new SmartPlaylist.Domain.SmartPlaylist(new SmartPlaylistDto
        {
            Id = Guid.NewGuid().ToString(),
            Name = "test",
            RulesTree = new[]
            {
                new RuleTreeNodeDto
                {
                    Id = "root",
                    Children = Array.Empty<string>(),
                    Data = new RuleOrRuleGroupDto
                    {
                        Id = "root",
                        Kind = RuleGroup.Kind,
                        MatchMode = RuleGroupMatchMode.All.ToString()
                    }
                }
            },
            Limit = new SmartPlaylistLimitDto(),
            UpdateType = UpdateType.Live.ToString(),
            SmartType = SmartType.Collection.ToString(),
            OriginalSmartType = SmartType.Collection.ToString(),
            CollectionMode = collectionMode
        });
    }

    private static SmartPlaylist.Domain.SmartPlaylist CreateLiveSortedPlaylist()
    {
        return new SmartPlaylist.Domain.SmartPlaylist(new SmartPlaylistDto
        {
            Id = Guid.NewGuid().ToString(),
            Name = "test",
            RulesTree = new[]
            {
                new RuleTreeNodeDto
                {
                    Id = "root",
                    Children = Array.Empty<string>(),
                    Data = new RuleOrRuleGroupDto
                    {
                        Id = "root",
                        Kind = RuleGroup.Kind,
                        MatchMode = RuleGroupMatchMode.All.ToString()
                    }
                }
            },
            Limit = new SmartPlaylistLimitDto(),
            NewItemOrder = new SmartPlaylistNewItemOrderDto { HasSort = true, OrderBy = "Name" },
            UpdateType = UpdateType.Live.ToString(),
            SmartType = SmartType.Playlist.ToString(),
            OriginalSmartType = SmartType.Playlist.ToString()
        });
    }

    private static SmartPlaylist.Domain.SmartPlaylist CreateLivePlaylist()
    {
        return new SmartPlaylist.Domain.SmartPlaylist(new SmartPlaylistDto
        {
            Id = Guid.NewGuid().ToString(),
            Name = "test",
            RulesTree = new[]
            {
                new RuleTreeNodeDto
                {
                    Id = "root",
                    Children = Array.Empty<string>(),
                    Data = new RuleOrRuleGroupDto
                    {
                        Id = "root",
                        Kind = RuleGroup.Kind,
                        MatchMode = RuleGroupMatchMode.All.ToString()
                    }
                }
            },
            Limit = new SmartPlaylistLimitDto(),
            NewItemOrder = SmartPlaylistNewItemOrderDto.Default,
            UpdateType = UpdateType.Live.ToString(),
            SmartType = SmartType.Playlist.ToString(),
            OriginalSmartType = SmartType.Playlist.ToString()
        });
    }
}
