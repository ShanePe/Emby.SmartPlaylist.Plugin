using System.Reflection;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Playlists;
using SmartPlaylist.Contracts;
using SmartPlaylist.Domain;
using SmartPlaylist.Domain.Rule;
using SmartPlaylist.Services;

namespace SmartPlaylist.Tests;

public class PlayListItemsUpdaterTests
{
    [Fact]
    public void Update_sorted_playlist_replaces_existing_order()
    {
        var manager = DispatchProxy.Create<IPlaylistManager, TestPlaylistManagerProxy>();
        var proxy = (TestPlaylistManagerProxy)(object)manager;
        var addCalls = 0;
        proxy.AddItems = _ => addCalls++;
        var updater = new PlayListItemsUpdater(manager);
        var playlist = new Playlist { Name = "test" };
        var existingItems = new BaseItem[] { new Folder(), new Folder() };
        var folder = new TestPlaylistFolder(new User(), playlist, CreateSmartPlaylist(sorted: true), existingItems);

        updater.UpdateAsync(folder, existingItems);

        Assert.Equal(1, addCalls);
    }

    [Fact]
    public void ClearPlaylist_surfaces_remove_failures()
    {
        var manager = DispatchProxy.Create<IPlaylistManager, TestPlaylistManagerProxy>();
        ((TestPlaylistManagerProxy)(object)manager).RemoveTask = () =>
            Task.FromException(new InvalidOperationException("Remove failed"));
        var updater = new PlayListItemsUpdater(manager);
        var playlist = new Playlist { Name = "test" };
        var folder = new TestPlaylistFolder(new User(), playlist, CreateSmartPlaylist(), new BaseItem[] { new Folder() });

        var exception = Assert.Throws<InvalidOperationException>(() => updater.ClearPlaylist(folder));

        Assert.Equal("Remove failed", exception.Message);
    }

    private static SmartPlaylist.Domain.SmartPlaylist CreateSmartPlaylist(bool sorted = false)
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
            NewItemOrder = sorted
                ? new SmartPlaylistNewItemOrderDto { HasSort = true, OrderBy = "Name" }
                : SmartPlaylistNewItemOrderDto.Default,
            UpdateType = UpdateType.Manual.ToString(),
            SmartType = SmartType.Playlist.ToString(),
            OriginalSmartType = SmartType.Playlist.ToString()
        });
    }

    private sealed class TestPlaylistFolder : LibraryUserFolder<Playlist>
    {
        private readonly BaseItem[] _items;

        public TestPlaylistFolder(User user, Playlist playlist, SmartPlaylist.Domain.SmartPlaylist smartPlaylist, BaseItem[] items)
            : base(user, playlist, smartPlaylist)
        {
            _items = items;
        }

        public override BaseItem[] GetItems() => _items;
    }

    public class TestPlaylistManagerProxy : DispatchProxy
    {
        public Func<Task> RemoveTask { get; set; } = () => Task.CompletedTask;
        public Action<long[]> AddItems { get; set; } = _ => { };

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            switch (targetMethod?.Name)
            {
                case "AddToPlaylist":
                    AddItems((long[])args![1]!);
                    return null;
                case "RemoveFromPlaylist":
                    return RemoveTask();
                default:
                    throw new NotSupportedException(targetMethod?.Name);
            }
        }
    }
}
