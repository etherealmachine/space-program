#!/bin/bash

# Configuration
GODOT_PATH="/Applications/Godot_mono.app/Contents/MacOS/Godot"
PROJECT_PATH="/Users/james/code/space-program/project.godot"
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

echo "Building C# project..."
"$SCRIPT_DIR/build.sh"

if [ $? -ne 0 ]; then
    echo "Build failed!"
    exit 1
fi

echo "Build successful!"
echo "Starting Godot project..."

"$GODOT_PATH" --path "$(dirname "$PROJECT_PATH")"