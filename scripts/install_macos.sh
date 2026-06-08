#!/bin/bash
# NeuralNote Installation Script for macOS
# Installs AU and CLAP plugins

set -e

echo "=== NeuralNote Installation (macOS) ==="
echo

echo "Detecting macOS architecture..."
ARCH=$(uname -m)
echo "Architecture: $ARCH"
echo

# Create plugin directories
AU_DIR="$HOME/Library/Audio/Plug-Ins/Components"
CLAP_DIR="$HOME/Library/Audio/Plug-Ins/CLAP"
echo "[1/3] Creating plugin directories..."
mkdir -p "$AU_DIR"
mkdir -p "$CLAP_DIR"
echo "✓ Directories created"
echo

# Install AU plugin
echo "[2/3] Installing Audio Unit plugin..."
if [ -d "build/Release/NeuralNote.component" ]; then
    cp -r build/Release/NeuralNote.component "$AU_DIR/"
    echo "✓ AU plugin installed: $AU_DIR/NeuralNote.component"
else
    echo "⚠ AU plugin not found"
fi
echo

# Install CLAP plugin
echo "[3/3] Installing CLAP plugin..."
if [ -f "build/Release/NeuralNote.clap" ]; then
    cp build/Release/NeuralNote.clap "$CLAP_DIR/"
    echo "✓ CLAP plugin installed: $CLAP_DIR/NeuralNote.clap"
else
    echo "⚠ CLAP plugin not found"
fi
echo

echo "=== Installation Complete ==="
echo
echo "Troubleshooting:"
echo "- If plugin doesn't appear, restart your DAW"
echo "- Check ~/Library/Logs/ for error messages"
echo "- Verify plugin signature: codesign -v plugin_path"
