#!/usr/bin/env bash
set -euo pipefail

repo_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

cd "$repo_dir/frontend"
npm ci
npm run build

cd "$repo_dir/backend"
dotnet build SmartPlaylist.sln --configuration Release