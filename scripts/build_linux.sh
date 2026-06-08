#!/bin/bash
# NeuralNote Build Script for Linux
# Builds all components for Linux (CLAP and standalone)

set -e

echo "=== NeuralNote Build & Deploy (Linux) ==="
echo

# Configuration
BUILD_CONFIG="Release"
OUTPUT_DIR="./build/Release"
DIST_DIR="./dist"

echo "Detecting Linux distribution..."
if [ -f /etc/os-release ]; then
    . /etc/os-release
    echo "Distribution: $ID $VERSION_ID"
fi
echo

echo "[1/4] Installing dependencies..."
case "$ID" in
    ubuntu|debian)
        echo "Installing apt packages..."
        sudo apt-get update
        sudo apt-get install -y build-essential cmake dotnet-sdk-8.0 \
            libstdc++-12-dev libfreetype6-dev libx11-dev libxext-dev
        ;;
    fedora)
        echo "Installing dnf packages..."
        sudo dnf install -y gcc-c++ cmake dotnet-sdk-8.0 \
            freetype-devel libX11-devel libXext-devel
        ;;
    arch)
        echo "Installing pacman packages..."
        sudo pacman -S --noconfirm base-devel cmake dotnet-runtime \
            freetype libx11 libxext
        ;;
    *)
        echo "Warning: Unknown distribution. Please install build-essential, cmake, and dotnet-sdk-8.0"
        ;;
esac
echo "✓ Dependencies installed"
echo

echo "[2/4] Building C# Core Library..."
dotnet build NeuralNote.CSharp/NeuralNote.CSharp.csproj -c $BUILD_CONFIG /p:RuntimeIdentifier=linux-x64
echo "✓ C# Core Library built"
echo

echo "[3/4] Building C++ CLAP Plugin..."
if [ ! -d "build" ]; then
    mkdir build
fi
cd build
cmake .. -DCMAKE_BUILD_TYPE=Release
make -j$(nproc)
cd ..
echo "✓ CLAP Plugin built"
echo

echo "[4/4] Creating distribution package..."
rm -rf $DIST_DIR
mkdir -p $DIST_DIR/{clap,standalone}
cp build/NeuralNote.clap $DIST_DIR/clap/ 2>/dev/null || echo "⚠ CLAP plugin not found"
echo "✓ Distribution package created"
echo

echo "=== Build Complete ==="
echo
echo "Installation paths:"
echo "CLAP plugins typically go in: ~/.clap/ or /usr/lib/clap/"
echo
echo "To install:"
echo "mkdir -p ~/.clap"
echo "cp dist/clap/*.clap ~/.clap/"
