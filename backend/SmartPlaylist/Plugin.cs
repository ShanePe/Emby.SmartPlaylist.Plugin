using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Controller;
using MediaBrowser.Controller.Collections;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Playlists;
using MediaBrowser.Controller.Persistence;
using MediaBrowser.Controller.Session;
using MediaBrowser.Model.Drawing;
using MediaBrowser.Model.Logging;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;
using SmartPlaylist.Configuration;
using SmartPlaylist.Handlers.CommandHandlers;
using SmartPlaylist.Infrastructure.MessageBus;
using SmartPlaylist.Infrastructure.MessageBus.Decorators;
using SmartPlaylist.PerfLoggerDecorators;
using SmartPlaylist.PerfLoggerDecorators.Services;
using SmartPlaylist.Services;
using SmartPlaylist.Services.SmartPlaylist;

namespace SmartPlaylist
{
    public class Plugin : BasePlugin<PluginConfiguration>, IHasWebPages, IHasThumbImage
    {
        private const string CurrentPageName = "smartplaylist.3.1.3.41030-ui39.html";
        private const string CurrentHtmlResourceName = "smartplaylist.3.1.3.41030-ui39.html";
        private const string CurrentStylesheetName = "smartplaylist.3.1.3.41030-ui39.css";
        private const string CurrentScriptName = "smartplaylist.3.1.3.41030-ui39.js";

        public readonly ILogger Logger;
        private readonly ISessionManager _sessionManager;
        public SmartPlaylistValidator SmartPlaylistValidator { get; }
        public UserStarterTemplateStore UserStarterTemplateStore { get; }
        public IFolderRepository FolderRepository { get; }
        public override Guid Id => Guid.Parse("3C96F5BC-4182-4B86-B05D-F730F2611E45");
        public override string Name => "Smart Playlist";
        public override string Description => "Allow to define smart playlist and collection rules.";
        public static Plugin Instance { get; private set; }
        public MessageBus MessageBus { get; }
        public UpdateSmartPlaylistCommandHandler SmartPlaylistCommandHandler { get; }
        public ISmartPlaylistStore SmartPlaylistStore { get; }
        public IUserManager UserManager { get; }
        public ILibraryManager LibraryManager { get; }
        public IItemRepository ItemRepository { get; }
        public IUserItemsProvider UserItemsProvider { get; }
        public Dictionary<object, object> GlobalCache { get; } = new Dictionary<object, object>();
        public Plugin(IApplicationPaths applicationPaths, IXmlSerializer xmlSerializer,
            IPlaylistManager playlistManager,
            ILibraryManager libraryManager,
            ILogger logger, IUserManager userManager, IJsonSerializer jsonSerializer,
            IServerApplicationPaths serverApplicationPaths, ISessionManager sessionManager, ICollectionManager collectionManager,
            IItemRepository itemRepository)
            : base(applicationPaths, xmlSerializer)
        {
            Logger = logger;
            _sessionManager = sessionManager;
            UserManager = userManager;
            Instance = this;
            var smartPlaylistFileSystem =
                new EnsureBaseDirSmartPlaylistFileSystemDecorator(new SmartPlaylistFileSystem(serverApplicationPaths));
            var smartPlaylistStore = new SmartPlaylistStorePerfLoggerDecorator(new CacheableSmartPlaylistStore(
                new CleanupOldCriteriaDecorator(new SmartPlaylistStore(jsonSerializer, smartPlaylistFileSystem))));
            var userItemsProvider = new UserItemsProviderPerfLoggerDecorator(new UserItemsProvider(libraryManager));
            UserItemsProvider = userItemsProvider;
            var smartPlaylistProvider =
                new SmartPlaylistProviderPerfLoggerDecorator(new SmartPlaylistProvider(smartPlaylistStore));
            var playlistItemsUpdater =
                new PlaylistItemsUpdaterPerfLoggerDecorator(new PlayListItemsUpdater(playlistManager));
            var collectionItemsUpdater =
                new PlaylistItemsUpdaterPerfLoggerDecorator(new CollectionItemUpdater(libraryManager, collectionManager));
            FolderRepository =
                new PlaylistRepositoryPerfLoggerDecorator(new FolderRepository(userManager, libraryManager, collectionItemsUpdater, playlistItemsUpdater, smartPlaylistStore));

            MessageBus = new MessageBus();
            SmartPlaylistCommandHandler =
                new UpdateSmartPlaylistCommandHandler(userItemsProvider, smartPlaylistProvider,
                    FolderRepository, playlistItemsUpdater, smartPlaylistStore, collectionItemsUpdater,
                    libraryManager);

            LibraryManager = libraryManager;
            ItemRepository = itemRepository;
            UserStarterTemplateStore = new UserStarterTemplateStore(jsonSerializer, serverApplicationPaths);
            SubscribeMessageHandlers(smartPlaylistProvider, userItemsProvider, FolderRepository,
                playlistItemsUpdater, smartPlaylistStore, collectionItemsUpdater, libraryManager);

            SmartPlaylistStore = smartPlaylistStore;
            SmartPlaylistValidator = new SmartPlaylistValidator();

            SmartPlaylist.Logger.Instance = new Logger(logger);
        }

        public Stream GetThumbImage()
        {
            Type type = GetType();
            return type.Assembly.GetManifestResourceStream(type.Namespace + ".Configuration.thumb.png");
        }

        public T GetOrCreateGlobalCache<T>(object key, Func<T> createFunction)
        {
            if (GlobalCache.ContainsKey(key))
                return (T)GlobalCache[key];
            else
            {
                T item = createFunction();
                if (item == null)
                    return default(T);

                GlobalCache.Add(key, item);
                return item;
            }
        }

        public ImageFormat ThumbImageFormat => ImageFormat.Png;

        public IEnumerable<PluginPageInfo> GetPages()
        {
            return new[]
            {
                new PluginPageInfo
                {
                    Name = CurrentPageName,
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName,
                    DisplayName = "Smart Playlist",
                    EnableInMainMenu = true,
                    MenuIcon = "subscriptions",
                    IsMainConfigPage = true
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.3.41030-ui38.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.3.41030-ui38.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.3.41030-ui38.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.3.41030-ui37.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.3.41030-ui37.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.3.41030-ui37.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.3.41030-ui36.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.3.41030-ui36.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.3.41030-ui36.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.3.41030-ui35.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.3.41030-ui35.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.3.41030-ui35.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.3.41030-ui34.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.3.41030-ui34.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.3.41030-ui34.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.3.41030-ui33.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.3.41030-ui33.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.3.41030-ui33.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.3.41030-ui32.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.3.41030-ui32.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.3.41030-ui32.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.3.41030-ui31.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.3.41030-ui31.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.3.41030-ui31.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.3.41030-ui30.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.3.41030-ui30.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.3.41030-ui30.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.3.41030-ui29.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.3.41030-ui29.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.3.41030-ui29.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.3.41030-ui28.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.3.41030-ui28.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.3.41030-ui28.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.3.41030-ui27.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.3.41030-ui27.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.3.41030-ui27.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.1.41030-ui26.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.1.41030-ui26.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.1.41030-ui26.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.0.41030-ui25.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.0.41030-ui24.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui24.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui23.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui22.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui21.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui20.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui19.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui18.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui17.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui16.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui15.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui14.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui13.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui12.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui11.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui10.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui9.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui8.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui7.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui6.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui5.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui4.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui3.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui2.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui1.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.21.41030.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.20.41030.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.19.41030.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.18.41030.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.17.41030.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.16.41030.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.15.41030.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.14.41030.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.13.41030.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.12.41030.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.11.41030.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.10.41030.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.9.41030.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.8.41030.html",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentHtmlResourceName
                },
                new PluginPageInfo
                {
                    Name = CurrentStylesheetName,
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.0.41030-ui25.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.0.41030-ui24.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui24.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui23.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui22.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui21.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui20.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui19.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui18.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui17.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui16.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui15.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui14.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui13.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui12.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui11.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui10.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui9.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui8.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui7.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui6.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui5.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui4.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.21.41030.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.20.41030.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.19.41030.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.18.41030.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.17.41030.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.16.41030.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.15.41030.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.14.41030.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.13.41030.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.12.41030.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.11.41030.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.10.41030.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.9.41030.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.8.41030.css",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentStylesheetName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.2.5.1.4850.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.2.5.1.4851.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.2.5.1.4852.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.2.5.1.4853.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.2.5.1.4854.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.2.5.1.4855.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.1.41030.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.2.41030.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.3.41030.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.4.41030.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.5.41030.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.6.41030.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.7.41030.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.21.41030.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.20.41030.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.19.41030.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.18.41030.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.17.41030.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.16.41030.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.15.41030.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.14.41030.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.13.41030.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.12.41030.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.11.41030.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.10.41030.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.9.41030.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.8.41030.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui11.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui14.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui13.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui15.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui16.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui19.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui18.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui17.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui12.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui10.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui9.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui8.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui7.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui6.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui5.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui4.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui3.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui2.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui1.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui23.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui22.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui20.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui21.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.0.22.41030-ui24.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.0.41030-ui24.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = "smartplaylist.3.1.0.41030-ui25.js",
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                },
                new PluginPageInfo
                {
                    Name = CurrentScriptName,
                    EmbeddedResourcePath = GetType().Namespace + ".Configuration." + CurrentScriptName
                }
            };
        }

        private void SubscribeMessageHandlers(ISmartPlaylistProvider smartPlaylistProvider,
            IUserItemsProvider userItemsProvider, IFolderRepository folderRepository,
            IFolderItemsUpdater playlistItemsUpdater, ISmartPlaylistStore smartPlaylistStore,
            IFolderItemsUpdater collectionItemsUpdater, ILibraryManager libraryManager)
        {
            var updateAllSmartPlaylistsWithItemsCommandHandler =
                new UpdateAllSmartPlaylistsCommandHandler(MessageBus, smartPlaylistProvider,
                    folderRepository, playlistItemsUpdater, collectionItemsUpdater, smartPlaylistStore, userItemsProvider);

            var sortAllSmartPlaylistsCommandHandler =
            new SortAllSmartPlaylistsCommandHandler(smartPlaylistProvider, folderRepository, userItemsProvider,
                    collectionItemsUpdater, playlistItemsUpdater, smartPlaylistStore);

            MessageBus.Subscribe(Decorate(SmartPlaylistCommandHandler));
            MessageBus.Subscribe(Decorate(updateAllSmartPlaylistsWithItemsCommandHandler));
            MessageBus.Subscribe(Decorate(sortAllSmartPlaylistsCommandHandler));
        }

        private IMessageHandler<T> Decorate<T>(IMessageHandler<T> messageHandler) where T : IMessage
        {
            return new SuppressExceptionDecorator<T>(messageHandler, Logger);
        }

        private IMessageHandlerAsync<T> Decorate<T>(IMessageHandlerAsync<T> messageHandler) where T : IMessage
        {
            return new SuppressAsyncExceptionDecorator<T>(
                new PerLoggerMessageDecorator<T>(messageHandler),
                Logger);
        }
    }
}