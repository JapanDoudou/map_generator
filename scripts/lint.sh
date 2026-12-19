#!/bin/sh
set -eu
cd "$(dirname "$0")/.."
case "${1:-}" in
    '') mode=--verify-no-changes ;;
    --fix) mode= ;;
    *) echo 'Usage: sh scripts/lint.sh [--fix]' >&2; exit 2 ;;
esac

sources() {
    find src godot tests scripts -type d \( -name bin -o -name obj -o -name .godot \) -prune \
        -o -type f -name '*.cs' -exec "$@" {} +
}

sources dotnet format whitespace . --folder $mode --include
sources sh scripts/readability.sh
for project in src/*/*.csproj godot/*/*.csproj tests/*/*.csproj scripts/*/*.csproj; do
    dotnet build "$project" --disable-build-servers --no-incremental -warnaserror \
        -p:AnalysisLevel=10-recommended -p:EnforceCodeStyleInBuild=true
done
