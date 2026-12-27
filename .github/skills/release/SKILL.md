---
name: release
description: Prepare and publish a versioned Smart Playlist release after the user reviews the changelog.
---

# Smart Playlist release

Use this workflow when the user explicitly asks to do or prepare a release. Do not start a release for a request to inspect release status or discuss release plans.

## Preconditions

- The repository is `ShanePe/Emby.SmartPlaylist.Plugin` and its default branch is `master`.
- Confirm the checkout is on `master`, synchronized with `origin/master`, and has no staged, unstaged, or untracked changes. If not, stop before editing anything; ask the user to merge or clean up the work first.
- Fetch the latest branch and tags. Read the latest published GitHub release and its tag as the changelog baseline. If no GitHub release exists, stop and ask which commit or tag should be the baseline.
- Do not deploy the plugin to tvserver as part of a release unless the user separately asks.

## Prepare and confirm the changelog

1. If the user did not provide a version, ask for it before editing files. The project uses four numeric components, for example `3.0.22.41031`; the Git tag is `v` followed by that version.
2. Reject malformed, already-published, already-tagged, or non-increasing versions. Compare all four numeric components with the latest release version.
3. Inspect the existing `## Unreleased` section in `CHANGELOG.md`, the commit subjects since the last release tag, and the changed-file summary for the same range. Use these as evidence for a concise, user-facing changelog. Do not invent changes or merely copy low-level commit messages.
4. Present the proposed versioned changelog section to the user and wait for explicit confirmation or requested edits. Do not edit `CHANGELOG.md`, update project version fields, commit, tag, or push before the user confirms the changelog. If the user requests edits, revise and show the full proposed section again.
5. After confirmation, replace the current `## Unreleased` content with an empty `## Unreleased` section and insert the confirmed notes beneath `## Version <version>` in the existing changelog style. Preserve all earlier release sections.

## Version, commit, tag, and CI

1. Update both `<Version>` and `<FileVersion>` in `backend/SmartPlaylist/SmartPlaylist.csproj` to the confirmed version.
2. Review the diff and run `git diff --check`. The release-preparation diff should contain only the version fields and `CHANGELOG.md`; stop if unrelated changes appear.
3. Commit with message `chore(release): v<version>` and the required `Co-authored-by: Copilot App <223556219+Copilot@users.noreply.github.com>` trailer, then create an annotated tag `v<version>` pointing to that commit.
4. Push the branch and tag atomically to `origin` (for example, `git push --atomic origin master refs/tags/v<version>`). Do not use force-push or move an existing tag.
5. The push triggers `.github/workflows/test-and-release.yml`. It runs the frontend build and the full backend solution tests for master pushes and release tags. For a `v*` tag, it also verifies the tag matches the project version, that the commit is on the default branch, and that `CHANGELOG.md` contains nonempty notes for that version. Only after all tests pass does the workflow package the plugin and publish the GitHub Release using those notes.
6. Wait for the tag-triggered workflow and confirm the release exists with `gh release view v<version>`. If CI fails, report the failure and do not claim a release was created; do not delete or move the tag automatically.
