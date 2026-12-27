using System;
using System.Collections.Generic;
using System.Linq;
using MediaBrowser.Controller.Dto;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;
using SmartPlaylist.Comparers;

namespace SmartPlaylist.Domain
{
    public class UserFolder
    {
        private const int FolderExpandBatchSize = 500;

        public UserFolder(User user, SmartPlaylist smartPlaylist)
        {
            User = user;
            SmartPlaylist = smartPlaylist;
        }

        public User User { get; }
        public SmartPlaylist SmartPlaylist { get; }


        public virtual BaseItem[] GetItems()
        {
            return new BaseItem[0];
        }

        public virtual BaseItem[] GetSourceItems()
        {
            return ExpandFolders(GetItems(), User);
        }

        public static BaseItem[] ExpandFolders(IEnumerable<BaseItem> items, User user)
        {
            if (items == null)
                return new BaseItem[0];

            var results = new List<BaseItem>();
            var folderIds = new HashSet<long>();
            foreach (var item in items)
            {
                if (item == null)
                    continue;

                var folder = item as Folder;
                if (folder != null)
                {
                    if (folder.InternalId > 0)
                        folderIds.Add(folder.InternalId);
                }
                else
                {
                    results.Add(item);
                }
            }

            var libraryManager = BaseItem.LibraryManager;
            if (folderIds.Count > 0 && libraryManager == null)
                throw new InvalidOperationException("Emby's library manager is unavailable while expanding folder items.");

            var ids = folderIds.ToArray();
            for (var offset = 0; offset < ids.Length; offset += FolderExpandBatchSize)
            {
                var batch = ids.Skip(offset).Take(FolderExpandBatchSize).ToArray();
                var expanded = libraryManager.GetItemsResult(new InternalItemsQuery(user)
                {
                    AncestorIds = batch,
                    Recursive = true,
                    IsVirtualItem = false,
                    IncludeItemTypes = Const.SupportedItemTypeNames,
                    DtoOptions = new DtoOptions(true) { EnableImages = true }
                });
                if (expanded != null && expanded.Items != null)
                    results.AddRange(expanded.Items);
            }

            return results
                .Where(x => x != null)
                .Distinct(new BaseItemEqualByInternalId())
                .ToArray();
        }
    }
}