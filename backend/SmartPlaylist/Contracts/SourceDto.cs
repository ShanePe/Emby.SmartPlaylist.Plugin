using System;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Playlists;
using System.Linq;

namespace SmartPlaylist.Contracts
{
    [Serializable]
    public class SourceDto
    {
        public string Type { get; set; }
        public string Id { get; set; }
        public string Name { get; set; }

        public static SourceDto[] All
        {
            get
            {
                return GetForUser(null);
            }
        }

        public static SourceDto[] GetForUser(User user)
        {
            var playlists = user == null
                ? Plugin.Instance.FolderRepository.GetAllPlaylists()
                : Plugin.Instance.FolderRepository.GetAllPlaylists(user);
            var collections = user == null
                ? Plugin.Instance.FolderRepository.GetAllCollections()
                : Plugin.Instance.FolderRepository.GetAllCollections(user);
            return playlists.Select(x => new SourceDto()
                {
                    Type = "Playlist",
                    Id = x.Id.ToString(),
                    Name = x.Name
                }).Concat(collections.Select(x => new SourceDto()
                {
                    Type = "Collection",
                    Id = x.Id.ToString(),
                    Name = x.Name
                })).OrderBy(x => x.Name).ToArray();
        }
    }
}
