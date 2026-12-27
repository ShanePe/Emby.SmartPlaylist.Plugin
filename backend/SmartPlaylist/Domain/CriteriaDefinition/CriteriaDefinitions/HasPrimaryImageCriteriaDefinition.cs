using MediaBrowser.Model.Entities;
using SmartPlaylist.Domain.Rule;
using SmartPlaylist.Domain.Values;

namespace SmartPlaylist.Domain.CriteriaDefinition.CriteriaDefinitions
{
    public class HasPrimaryImageCriteriaDefinition : CriteriaDefinition
    {
        public override string Name => "Has Primary Image";
        public override CriteriaDefinitionType Type => BoolValueDefinitionType.Instance;

        public override Value GetValue(UserItem item)
        {
            return BoolValue.Create(item?.Item != null && item.Item.HasImage(ImageType.Primary, 0));
        }
    }
}
