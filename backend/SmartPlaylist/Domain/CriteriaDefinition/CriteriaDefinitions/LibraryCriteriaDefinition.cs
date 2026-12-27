using System;
using System.Linq;
using MediaBrowser.Controller.Entities;
using SmartPlaylist.Domain.Rule;
using SmartPlaylist.Domain.Values;

namespace SmartPlaylist.Domain.CriteriaDefinition.CriteriaDefinitions
{
    public class LibraryCriteriaDefinition : CriteriaDefinition
    {
        internal static Func<BaseItem, string[]> LibraryResolver;
        private readonly User _user;

        public LibraryCriteriaDefinition() { }

        public LibraryCriteriaDefinition(User user)
        {
            _user = user;
        }

        public override string Name => "Library";
        public override CriteriaDefinitionType Type =>
            new ListValueDefinitionType(Getter.GetLibrariesForUser(_user).First());
        public override Value[] Values => Getter.GetLibrariesForUser(_user);

        public override Value GetValue(UserItem item)
        {
            if (item?.Item == null)
                return Value.None;

            var resolver = LibraryResolver ?? Getter.GetItemLibraryNames;
            var names = resolver(item.Item);
            if (names == null || names.Length == 0)
                return Value.None;
            return ArrayValue<ListValue>.Create(names.Select(name => ListValue.Create(name)).ToArray());
        }
    }
}
