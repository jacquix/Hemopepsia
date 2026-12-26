#!/usr/bin/env bash
# Full-replace deployment of the packaged Hemopepsia mod into the default
# Meitou/Kenshi mods folder. Close Meitou first so its DLLs are not in use.
#
# Usage: ./scripts/deploy.sh [target-dir]
# The target directory name must be Hemopepsia.
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
source_dir="$root/mod/Hemopepsia"
target_dir="${1:-C:/Games/Kenshi/mods/Hemopepsia}"

if [ ! -f "$source_dir/meitou.json" ]; then
  echo "error: packaged mod not found at $source_dir" >&2
  exit 1
fi

case "$target_dir" in
  */Hemopepsia) ;;
  *)
    echo "error: refusing to replace '$target_dir' (not the Hemopepsia folder)" >&2
    exit 1
    ;;
esac

if tasklist 2>/dev/null | grep -qiE 'MeitouClient\.exe|meitou-tools\.exe'; then
  echo "error: Meitou is running; close it before deploying" >&2
  exit 1
fi

backup="$(mktemp -d "${TMPDIR:-/tmp}/hemopepsia-deploy.XXXXXX")"
trap 'rm -rf "$backup"' EXIT

if [ -d "$target_dir/logs" ]; then
  cp -r "$target_dir/logs" "$backup/logs"
fi

mkdir -p "$(dirname "$target_dir")"
rm -rf "$target_dir"
cp -r "$source_dir" "$target_dir"

if [ -d "$backup/logs" ]; then
  rm -rf "$target_dir/logs"
  cp -r "$backup/logs" "$target_dir/logs"
fi

diff -r --exclude=logs "$source_dir" "$target_dir"
echo "deployed $source_dir -> $target_dir (logs preserved)"
