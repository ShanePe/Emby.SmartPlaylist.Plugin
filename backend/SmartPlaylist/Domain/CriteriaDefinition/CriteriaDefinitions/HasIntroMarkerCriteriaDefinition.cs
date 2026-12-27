using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Model.Entities;
using SmartPlaylist.Domain.Rule;
using SmartPlaylist.Domain.Values;
using SmartPlaylist.Infrastructure.Compatibility;

namespace SmartPlaylist.Domain.CriteriaDefinition.CriteriaDefinitions
{
    public class HasIntroMarkerCriteriaDefinition : CriteriaDefinition
    {
        private static readonly PropertyInfo MarkerTypeProperty =
            typeof(ChapterInfo).GetProperty("MarkerType", BindingFlags.Public | BindingFlags.Instance);
        internal static Func<BaseItem, IEnumerable<ChapterInfo>> ChaptersProvider;

        public override string Name => "Has Intro Marker";
        public override CriteriaDefinitionType Type => BoolValueDefinitionType.Instance;

        public override Value GetValue(UserItem item)
        {
            if (item?.Item == null)
                return BoolValue.Create(false);

            var provider = ChaptersProvider;
            var chapters = provider != null
                ? provider(item.Item)
                : Plugin.Instance?.ItemRepository == null
                    ? null
                    : EmbyCompatibility.Invoke<IEnumerable<ChapterInfo>>(
                        Plugin.Instance.ItemRepository,
                        EmbyCompatibility.ItemRepositoryMethod.GetChapters,
                        item.Item);
            return BoolValue.Create(chapters != null && chapters.Any(IsIntroStartChapter));
        }

        private static bool IsIntroStartChapter(ChapterInfo chapter)
        {
            if (chapter == null)
                return false;
            var markerType = MarkerTypeProperty?.GetValue(chapter);
            return markerType != null && string.Equals(markerType.ToString(), "IntroStart", StringComparison.OrdinalIgnoreCase);
        }
    }
}
