#!/bin/sh
set -eu
cd "$(dirname "$0")/.."

# Building the CLI also builds Core and checks both resolved reference sets.
dotnet build src/MapGenerator.Cli --disable-build-servers
output=$(dotnet src/MapGenerator.Cli/bin/Debug/net10.0/MapGenerator.Cli.dll)
if [ "$output" != "Map Generator" ]; then
    echo "MG-001: unexpected CLI output: $output" >&2
    exit 1
fi
dotnet build godot/MapGenerator.Editor/MapGenerator.Godot.csproj --disable-build-servers
