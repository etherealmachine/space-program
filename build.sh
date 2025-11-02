#!/bin/bash

# Build script for space-program
# Runs dotnet build with verbose output to diagnose issues

echo "========================================="
echo "Building space-program C# project..."
echo "========================================="
echo ""

# Find the .csproj file
CSPROJ_FILE=$(find . -name "*.csproj" -type f | head -n 1)

if [ -z "$CSPROJ_FILE" ]; then
    echo "ERROR: No .csproj file found!"
    echo "Searching for .sln file instead..."
    SLN_FILE=$(find . -name "*.sln" -type f | head -n 1)

    if [ -z "$SLN_FILE" ]; then
        echo "ERROR: No .sln or .csproj file found!"
        echo "This might be a Godot project without a C# solution yet."
        echo ""
        echo "Contents of current directory:"
        ls -la
        exit 1
    else
        BUILD_TARGET="$SLN_FILE"
    fi
else
    BUILD_TARGET="$CSPROJ_FILE"
fi

echo "Found build target: $BUILD_TARGET"
echo ""

# Run dotnet build with verbose output
echo "Running: dotnet build \"$BUILD_TARGET\" --verbosity detailed"
echo ""

dotnet build "$BUILD_TARGET" --verbosity detailed

BUILD_RESULT=$?

echo ""
echo "========================================="
if [ $BUILD_RESULT -eq 0 ]; then
    echo "✅ Build succeeded!"
else
    echo "❌ Build failed with exit code: $BUILD_RESULT"
fi
echo "========================================="

exit $BUILD_RESULT
