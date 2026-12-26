#!/bin/bash
version=3.0.8.41030
repo_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
cd "$repo_dir/frontend"
npm ci
npm run build
cd "$repo_dir/backend"
rm -rv SmartPlaylist/bin/Release
dotnet publish --configuration Release
cd SmartPlaylist/bin/Release/netstandard2.0/publish
zip SmartPlaylist-$version.zip SmartPlaylist.dll
rm -v ../../../../../../Release/SmartPlaylist-$version.zip
cp SmartPlaylist-$version.zip ../../../../../../Release/
ls -lh .