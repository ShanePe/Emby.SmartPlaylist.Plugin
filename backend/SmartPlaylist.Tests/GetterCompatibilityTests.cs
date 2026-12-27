using System;
using System.Collections.Generic;
using System.Threading;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.Querying;
using SmartPlaylist.Infrastructure.Compatibility;

namespace SmartPlaylist.Tests
{
    public class GetterCompatibilityTests
    {
        private sealed class Emby48LibraryManager
        {
            public QueryResult<string> GetAudioCodecs(InternalItemsQuery query)
            {
                return new QueryResult<string> { Items = new[] { "dts", null!, "", "AAC", "aac" } };
            }
        }

        private sealed class Emby49LibraryManager
        {
            public int Calls { get; private set; }

            public QueryResult<string> GetAudioCodecs(InternalItemsQuery query, CancellationToken cancellationToken)
            {
                if (cancellationToken == CancellationToken.None)
                    Calls++;
                return new QueryResult<string> { Items = new[] { "flac", "ac3" } };
            }
        }

        private sealed class ThrowingLibraryManager
        {
            public QueryResult<string> GetAudioCodecs(InternalItemsQuery query, CancellationToken cancellationToken)
            {
                throw new InvalidOperationException("Library query failed.");
            }
        }

        private sealed class Emby48ItemRepository
        {
            public IEnumerable<ChapterInfo> GetChapters(BaseItem item)
            {
                return Array.Empty<ChapterInfo>();
            }
        }

        private sealed class Emby49ItemRepository
        {
            public int Calls { get; private set; }

            public IEnumerable<ChapterInfo> GetChapters(BaseItem item, CancellationToken cancellationToken)
            {
                if (cancellationToken == CancellationToken.None)
                    Calls++;
                return Array.Empty<ChapterInfo>();
            }
        }

        [Fact]
        public void QueryLibraryStrings_UsesEmby48SignatureAndNormalizesResults()
        {
            var actual = Getter.QueryLibraryStrings(
                new Emby48LibraryManager(),
                EmbyCompatibility.LibraryManagerMethod.GetAudioCodecs,
                new InternalItemsQuery());

            Assert.Equal(new[] { "AAC", "dts" }, actual);
        }

        [Fact]
        public void QueryLibraryStrings_UsesCancellationTokenSignatureWhenRequired()
        {
            var manager = new Emby49LibraryManager();

            var actual = Getter.QueryLibraryStrings(
                manager,
                EmbyCompatibility.LibraryManagerMethod.GetAudioCodecs,
                new InternalItemsQuery());

            Assert.Equal(1, manager.Calls);
            Assert.Equal(new[] { "ac3", "flac" }, actual);
        }

        [Fact]
        public void Invoke_UsesBothItemRepositorySignatures()
        {
            var item = new object[] { (BaseItem)null! };
            var emby48 = EmbyCompatibility.Invoke<IEnumerable<ChapterInfo>>(
                new Emby48ItemRepository(),
                EmbyCompatibility.ItemRepositoryMethod.GetChapters,
                item);
            var emby49Manager = new Emby49ItemRepository();
            var emby49 = EmbyCompatibility.Invoke<IEnumerable<ChapterInfo>>(
                emby49Manager,
                EmbyCompatibility.ItemRepositoryMethod.GetChapters,
                item);

            Assert.Empty(emby48);
            Assert.Empty(emby49);
            Assert.Equal(1, emby49Manager.Calls);
        }

        [Fact]
        public void QueryLibraryStrings_ReportsMissingMethodsAndInvocationFailures()
        {
            Assert.Throws<MissingMethodException>(() =>
                Getter.QueryLibraryStrings(
                    new object(),
                    EmbyCompatibility.LibraryManagerMethod.GetAudioCodecs,
                    new InternalItemsQuery()));

            var error = Assert.Throws<InvalidOperationException>(() =>
                Getter.QueryLibraryStrings(
                    new ThrowingLibraryManager(),
                    EmbyCompatibility.LibraryManagerMethod.GetAudioCodecs,
                    new InternalItemsQuery()));

            Assert.Contains("GetAudioCodecs", error.Message, StringComparison.Ordinal);
            Assert.IsType<InvalidOperationException>(error.InnerException);
        }
    }
}
