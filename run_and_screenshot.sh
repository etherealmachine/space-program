#!/bin/bash

# Configuration
GODOT_PATH="/Applications/Godot_mono.app/Contents/MacOS/Godot"
PROJECT_PATH="/Users/james/code/space-program/project.godot"
WAIT_TIME=${1:-5}  # Default to 5 seconds if not specified
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

echo "Building C# project..."
"$SCRIPT_DIR/build.sh"

if [ $? -ne 0 ]; then
    echo "Build failed!"
    exit 1
fi

echo "Build successful!"
echo "Starting Godot project..."
echo "Screenshot will be taken after $WAIT_TIME seconds and game will exit automatically"

# Run Godot with screenshot-after argument
"$GODOT_PATH" --path "$(dirname "$PROJECT_PATH")" --screenshot-after="$WAIT_TIME"

echo "Done! Screenshot saved in screenshots folder."
