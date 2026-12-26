#!/usr/bin/env python3
import argparse
import re
from pathlib import Path


VERSION_PATTERN = re.compile(r"^\d+\.\d+\.\d+\.\d+$")


def read_text(path: Path) -> tuple[str, str, bool]:
    raw = path.read_bytes()
    has_bom = raw.startswith(b"\xef\xbb\xbf")
    text = raw.decode("utf-8-sig")
    newline = "\r\n" if "\r\n" in text else "\n"
    return text.replace("\r\n", "\n"), newline, has_bom


def write_text(path: Path, text: str, newline: str, has_bom: bool) -> None:
    if newline != "\n":
        text = text.replace("\n", newline)
    if has_bom:
        text = "\ufeff" + text
    path.write_bytes(text.encode("utf-8"))


def replace_version(path: Path, old: str, new: str, expected: int | None = None) -> None:
    text, newline, has_bom = read_text(path)
    count = text.count(old)
    if count == 0 or (expected is not None and count != expected):
        raise RuntimeError(f"Expected {expected or 'at least one'} version reference in {path}, found {count}")
    write_text(path, text.replace(old, new), newline, has_bom)


def update_version(root: Path, new_version: str) -> None:
    if not VERSION_PATTERN.fullmatch(new_version):
        raise ValueError(f"Version must have four numeric components: {new_version}")

    project_path = root / "backend/SmartPlaylist/SmartPlaylist.csproj"
    project, newline, has_bom = read_text(project_path)
    match = re.search(r"<Version>(\d+\.\d+\.\d+\.\d+)</Version>", project)
    if not match:
        raise RuntimeError(f"Could not read the plugin version from {project_path}")
    current_version = match.group(1)

    if current_version == new_version:
        print(f"Version is already {new_version}")
        return

    configuration = root / "backend/SmartPlaylist/Configuration"
    old_html = configuration / f"smartplaylist.{current_version}.html"
    new_html = configuration / f"smartplaylist.{new_version}.html"
    if not old_html.is_file():
        raise RuntimeError(f"Expected current page asset at {old_html}")
    if new_html.exists():
        raise RuntimeError(f"Target page asset already exists: {new_html}")

    plugin_path = root / "backend/SmartPlaylist/Plugin.cs"
    plugin, plugin_newline, plugin_bom = read_text(plugin_path)
    old_alias = (
        "                new PluginPageInfo\n"
        "                {\n"
        f'                    Name = "smartplaylist.{current_version}.js",\n'
        f'                    EmbeddedResourcePath = GetType().Namespace + ".Configuration.smartplaylist.{current_version}.js"\n'
        "                }"
    )
    if plugin.count(old_alias) != 1:
        raise RuntimeError(f"Expected one current JavaScript alias in {plugin_path}")
    alias_marker = "__SMARTPLAYLIST_CURRENT_VERSION_ALIAS__"
    plugin = plugin.replace(old_alias, alias_marker, 1)
    plugin = plugin.replace(current_version, new_version)
    new_alias = (
        "                new PluginPageInfo\n"
        "                {\n"
        f'                    Name = "smartplaylist.{current_version}.js",\n'
        f'                    EmbeddedResourcePath = GetType().Namespace + ".Configuration.smartplaylist.{new_version}.js"\n'
        "                },\n"
        "                new PluginPageInfo\n"
        "                {\n"
        f'                    Name = "smartplaylist.{new_version}.js",\n'
        f'                    EmbeddedResourcePath = GetType().Namespace + ".Configuration.smartplaylist.{new_version}.js"\n'
        "                }"
    )
    plugin = plugin.replace(alias_marker, new_alias, 1)
    write_text(plugin_path, plugin, plugin_newline, plugin_bom)

    page, page_newline, page_bom = read_text(old_html)
    if current_version not in page:
        raise RuntimeError(f"Expected a versioned controller reference in {old_html}")
    write_text(new_html, page.replace(current_version, new_version), page_newline, page_bom)
    old_html.unlink()

    project = project.replace(current_version, new_version)
    write_text(project_path, project, newline, has_bom)
    replace_version(root / "frontend/src/emby/app.data.ts", current_version, new_version, expected=1)
    replace_version(root / "frontend/webpack.config.prod.js", current_version, new_version, expected=2)
    replace_version(root / "publish.sh", current_version, new_version, expected=1)
    print(f"Updated plugin version {current_version} -> {new_version}")


def main() -> None:
    parser = argparse.ArgumentParser(description="Update versioned Smart Playlist plugin assets.")
    parser.add_argument("version", help="New four-component plugin version")
    parser.add_argument(
        "--root",
        type=Path,
        default=Path(__file__).resolve().parents[1],
        help="Repository root (defaults to the parent of scripts/)",
    )
    args = parser.parse_args()
    update_version(args.root.resolve(), args.version)


if __name__ == "__main__":
    main()
