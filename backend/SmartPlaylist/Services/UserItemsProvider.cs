using System.Collections.Generic;
using MediaBrowser.Controller.Dto;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;

namespace SmartPlaylist.Services
{
    public interface IUserItemsProvider
    {
        IEnumerable<BaseItem> GetItems(User user, string[] itemTypes, bool includeImages = false);
    }

    public class UserItemsProvider : IUserItemsProvider
    {
        private readonly ILibraryManager _libraryManager;

        public UserItemsProvider(ILibraryManager libraryManager)
        {
            _libraryManager = libraryManager;
        }

        public IEnumerable<BaseItem> GetItems(User user, string[] itemTypes, bool includeImages = false)
        {
            var query = GetItemsQuery(user, itemTypes, includeImages);
            return BaseItem.LibraryManager.GetItemsResult(query).Items;
            //return _libraryManager.GetUserRootFolder().GetItems(query).Items;
        }

        internal static InternalItemsQuery GetItemsQuery(User user, string[] itemTypes, bool includeImages = false)
        {
            return new InternalItemsQuery(user)
            {
                IncludeItemTypes = itemTypes,

                Recursive = true,
                IsVirtualItem = false,
                DtoOptions = new DtoOptions(true)
                {
                    EnableImages = includeImages
                }
            };
        }
    }
}