using System;
using System.Linq;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Model.Entities;
using SmartPlaylist.Domain.Rule;
using SmartPlaylist.Domain.Values;

namespace SmartPlaylist.Domain.CriteriaDefinition.CriteriaDefinitions
{
    public class ParentalRatingCriteriaDefinition : CriteriaDefinition
    {
        public override string Name => "Parental Rating";
        public override CriteriaDefinitionType Type => new ListValueDefinitionType(Getter.OfficialRatings.First());
        public override Value[] Values { get; } = Getter.OfficialRatings;
        public override Value GetValue(UserItem item)
        {
            return GetInheritedRating(item.Item, current => current.Parent);
        }

        internal static Value GetInheritedRating(BaseItem item, Func<BaseItem, BaseItem> getParent)
        {
            for (var current = item; current != null; current = getParent(current))
            {
                if (!string.IsNullOrEmpty(current.OfficialRating))
                    return ListValue.Create(current.OfficialRating);
            }

            return Value.None;
        }


    }
}