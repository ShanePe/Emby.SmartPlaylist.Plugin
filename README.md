# Emby Smart Playlist

![Smart Playlist plugin logo](backend/SmartPlaylist/Configuration/thumb.png)

Emby Smart Playlist lets you define rules for playlists and collections, then manage them from Emby's configuration page.

## Features

- Create rule-based smart playlists and collections.
- Configure playlist sorting jobs.
- Import and export playlist configurations.

## Installation

1. Download the latest `SmartPlaylist-<version>.zip` from [GitHub Releases](https://github.com/ShanePe/Emby.SmartPlaylist.Plugin/releases).
2. Extract `SmartPlaylist.dll` into your Emby Server plugins folder.
3. Restart Emby Server to load the plugin.

## Build and test

Requirements: Node.js 20 and the .NET 10 SDK.

On Windows, run from the repository root:

```powershell
.\build.ps1 -Configuration Release
dotnet test .\backend\SmartPlaylist.sln --configuration Release
```

On Linux or macOS:

```sh
./build.sh
dotnet test backend/SmartPlaylist.sln --configuration Release
```

The plugin DLL is written to `backend/SmartPlaylist/bin/Release/netstandard2.0/SmartPlaylist.dll`.

## Versioning

Plugin versions use `Major.Minor.Patch.EmbyBuild`, where `EmbyBuild` identifies the Emby Server build targeted by the release.

See [CHANGELOG.md](CHANGELOG.md) for recent changes.
