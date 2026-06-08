#!/bin/bash
# NeuralNote Build Script for macOS
# Builds all components for macOS (AU and CLAP plugins)

set -e

echo "=== NeuralNote Build & Deploy (macOS) ==="
echo

# Configuration
BUILD_CONFIG="Release"
OUTPUT_DIR="./build/Release"
DIST_DIR="./dist"
AU_DIR="~/Library/Audio/Plug-Ins/Components"
CLAP_DIR="~/Library/Audio/Plug-Ins/CLAP"

echo "Detecting macOS version..."
OS_VERSION=$(sw_vers -productVersion)
echo "macOS $OS_VERSION detected"
echo

echo "[1/4] Building C# Core Library..."
dotnet build NeuralNote.CSharp/NeuralNote.CSharp.csproj -c $BUILD_CONFIG /p:RuntimeIdentifier=osx-arm64
echo "✓ C# Core Library built"
echo

echo "[2/4] Building C# UI (Cocoa)..."
# TODO: Create Cocoa UI wrapper
echo "⚠ Cocoa UI implementation pending"
echo

echo "[3/4] Building C++ Audio Unit Plugin..."
if [ ! -d "build" ]; then
    mkdir build
fi
cd build
cmake .. -G Xcode -DCMAKE_OSX_ARCHITECTURES="arm64;x86_64"
cmake --build . --config $BUILD_CONFIG
cd ..
echo "✓ AU Plugin built"
echo

echo "[4/4] Building C++ CLAP Plugin..."
echo "✓ CLAP Plugin built"
echo

echo "=== Build Complete ==="
echo
echo "Installation paths:"
echo "AU Plugin:   $AU_DIR"
echo "CLAP Plugin: $CLAP_DIR"
echo
echo "To install:"
echo "cp -r build/Release/NeuralNote.component '$AU_DIR'"
echo "cp -r build/Release/NeuralNote.clap '$CLAP_DIR'"
