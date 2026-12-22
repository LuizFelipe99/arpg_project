#!/usr/bin/env bash
set -euo pipefail

change_count="${1:-8}"

git log --first-parent "-${change_count}" --format='%H' | while read -r commit; do
    subject="$(git log -1 --format='%s' "$commit")"
    body_title="$(git log -1 --format='%b' "$commit" | sed -n '/./{p;q;}')"
    if [[ "$subject" == "Merge pull request"* && -n "$body_title" ]]; then
        echo "$body_title"
        continue
    fi
    echo "$subject"
done
