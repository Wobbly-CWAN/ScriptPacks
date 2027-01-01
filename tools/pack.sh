#!/usr/bin/env bash
# tools/pack.sh <id>      makes dist/<mod>-<version>.zip with the folder packs/<id> inside
# tools/pack.sh --check   checks every pack and makes no zip
set -euo pipefail
cd "$(dirname "$0")/.."

fail() { echo "pack.sh: $*" >&2; exit 1; }

# The name a pack has in the catalogue.
mod_name() {
  case $1 in
    football) echo GameMode-Football ;;
    hide-and-seek) echo GameMode-HideAndSeek ;;
    roleplaying) echo GameMode-Roleplaying ;;
    race) echo GameMode-Race ;;
    game-manager) echo ServerScript-GameManager ;;
    *) fail "packs/$1 has no mod name in tools/pack.sh" ;;
  esac
}

# Sets mod and version, or stops with what is wrong.
check() {
  local heading
  [ -f "packs/$1/wobblyscript.json" ] || fail "there is no packs/$1/wobblyscript.json"
  mod=$(mod_name "$1")
  version=$(jq -er .version "packs/$1/wobblyscript.json")
  heading=$(grep -m1 '^## ' "packs/$1/CHANGELOG.md") || fail "packs/$1/CHANGELOG.md has no version heading"
  heading=${heading#'## '}
  [ "${heading%% *}" = "$version" ] || fail "packs/$1/CHANGELOG.md starts with $heading, the manifest says $version"
  [ -f "netkan/$mod.netkan" ] || fail "there is no netkan/$mod.netkan"
}

[ $# = 1 ] || fail "give a pack's folder name or --check"
if [ "$1" = --check ]; then
  for dir in packs/*/; do
    check "$(basename "$dir")"
    echo "$mod $version"
  done
else
  check "$1"
  zip=dist/$mod-$version.zip
  [ ! -e "$zip" ] || fail "$zip is there already"
  mkdir -p dist
  (cd packs && zip -qrX "../$zip" "$1")
  echo "$zip"
fi
