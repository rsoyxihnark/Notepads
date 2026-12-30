#!/usr/bin/env bash
set -euo pipefail

before="${1:-}"
head="${2:?head commit required}"
manifest="src/Notepads/Package.appxmanifest"
changelog="CHANGELOG.md"
limit=248
zero="0000000000000000000000000000000000000000"
failed=0

fail() {
  echo "::error::$1"
  failed=1
}

if [ -n "$before" ] && [ "$before" != "$zero" ] && git cat-file -e "${before}^{commit}" 2>/dev/null; then
  mapfile -t commits < <(git rev-list --reverse "${before}..${head}")
else
  commits=("$head")
fi

manifest_version() {
  git show "$1:$manifest" | tr -d '\r' | tr '\n' ' ' \
    | grep -oE '<Identity[^>]*>' | head -n1 \
    | grep -oE 'Version="[0-9.]+"' | head -n1 | sed -E 's/Version="([0-9.]+)"/\1/'
}

three_part() {
  local v="$1"
  if [[ "$v" =~ ^([0-9]+\.[0-9]+\.[0-9]+)\.0$ ]]; then
    echo "${BASH_REMATCH[1]}"
  else
    echo "$v"
  fi
}

changelog_text() {
  git show "$1:$changelog" 2>/dev/null | tr -d '\r' || true
}

section_entries() {
  changelog_text "$1" | awk -v h="## $2" '
    $0 == h { inside = 1; next }
    /^## / { if (inside) exit }
    inside && /^- / { print }'
}

allowed_without_changelog() {
  case "$1" in
    .github/*|.claude/*|CLAUDE.md|README.md|COMPARISON.md|.gitignore|.gitattributes|src/.editorconfig) return 0 ;;
    *) return 1 ;;
  esac
}

release="false"
build="false"
version=""

for c in "${commits[@]}"; do
  short="$(git rev-parse --short "$c")"
  subject="$(git log -1 --format=%s "$c")"
  mapfile -t files < <(git diff-tree --no-commit-id --name-only -r --root "$c")
  touches_changelog="false"
  for f in "${files[@]}"; do
    [ "$f" = "$changelog" ] && touches_changelog="true"
    allowed_without_changelog "$f" || [ "$f" = "$changelog" ] || build="true"
  done

  if [[ "$subject" =~ ^\[no\ release\]\ .+ ]]; then
    if [ "$touches_changelog" = "false" ]; then
      others=()
      for f in "${files[@]}"; do
        allowed_without_changelog "$f" || others+=("$f")
      done
      if [ "${#others[@]}" -gt 0 ]; then
        echo "::warning::$short is marked [no release] and changes program files without a changelog entry: ${others[*]}"
      fi
    fi
  elif [[ "$subject" =~ ^\[([0-9]+\.[0-9]+\.[0-9]+)\]\ .+ ]]; then
    v="${BASH_REMATCH[1]}"
    if [ "$c" != "$(git rev-parse "$head")" ]; then
      fail "$short ships $v but is not the last commit of the push; push a version commit last"
    fi
    if [ "$touches_changelog" = "false" ]; then
      fail "$short ships $v but leaves $changelog untouched"
    fi
    mv="$(manifest_version "$c")"
    if [ "$mv" != "$v.0" ]; then
      fail "$short ships $v but $manifest carries $mv"
    fi
    top="$(changelog_text "$c" | grep -m1 -E '^## ' || true)"
    if [ "$top" != "## $v" ]; then
      fail "$short ships $v but the top section of $changelog is '$top'"
    fi
    if changelog_text "$c" | grep -qiE '^## +Unreleased'; then
      fail "$short ships $v but $changelog still has an Unreleased heading"
    fi
    entries="$(section_entries "$c" "$v")"
    if [ -z "$entries" ]; then
      fail "$short ships $v but its section in $changelog has no entries"
    fi
    body="$(git log -1 --format=%b "$c" | tr -d '\r' | grep -E '^- ' || true)"
    if [ "$body" != "$entries" ]; then
      fail "$short ships $v but its commit body does not match the $v entries in $changelog"
    fi
    if tag_commit="$(git rev-parse -q --verify "refs/tags/v$v^{commit}")"; then
      if [ "$tag_commit" != "$(git rev-parse "$c")" ]; then
        fail "$short ships $v but v$v was already released from another commit"
      fi
    fi
    release="true"
  else
    fail "$short has no [x.y.z] or [no release] marking: $subject"
  fi
done

version="$(three_part "$(manifest_version "$head")")"

if ! python3 -I - "$limit" <<'PY'
import glob, re, sys
limit = int(sys.argv[1])
bad = 0
for path in ("README.md", "CHANGELOG.md"):
    try:
        lines = open(path, encoding="utf-8-sig").read().splitlines()
    except FileNotFoundError:
        continue
    for number, line in enumerate(lines, 1):
        if len(line) > limit:
            print(f"::error file={path},line={number}::{len(line)} characters, the limit is {limit}")
            bad += 1
for path in glob.glob("src/**/*.resw", recursive=True):
    text = open(path, encoding="utf-8-sig").read()
    for match in re.finditer(r'<data name="([^"]*)"[^>]*>\s*<value>(.*?)</value>', text, re.S):
        if len(match.group(2)) > limit:
            print(f"::error file={path}::{match.group(1)} is {len(match.group(2))} characters, the limit is {limit}")
            bad += 1
sys.exit(1 if bad else 0)
PY
then
  failed=1
fi

if [ "$failed" -ne 0 ]; then
  exit 1
fi

echo "release=$release" >> "${GITHUB_OUTPUT:-/dev/stdout}"
echo "build=$build" >> "${GITHUB_OUTPUT:-/dev/stdout}"
echo "version=$version" >> "${GITHUB_OUTPUT:-/dev/stdout}"
