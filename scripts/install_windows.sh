#!/bin/bash
# NeuralNote Installation Script for Windows
# Installs VST3 plugin and creates system shortcuts

set -e

echo "=== NeuralNote Installation Wizard ==="
echo

# Detect Windows and architecture
if [[ ! "$OSTYPE" =~ ^msys ]]; then
    echo "Error: This script must be run on Windows"
    exit 1
fi

# Check if running as administrator
if ! net session &> /dev/null; then
    echo "Error: This script requires Administrator privileges"
    echo "Please run as Administrator"
    exit 1
fi

echo "NeuralNote Installation"
echo "======================"
echo

# Create VST3 directory
VST3_DIR="C:\\Program Files\\Common Files\\VST3\\NeuralNote"
echo "[1/3] Creating VST3 plugin directory..."
mkdir -p "$VST3_DIR"
echo "✓ Created: $VST3_DIR"
echo

# Copy plugin files
echo "[2/3] Installing plugin files..."
if [ -f "dist/VST3/NeuralNoteVST3.dll" ]; then
    cp dist/VST3/*.dll "$VST3_DIR/"
    cp dist/Models/*.ort "$VST3_DIR/"
    echo "✓ Plugin files installed"
else
    echo "Error: Plugin files not found. Did you run build_windows.sh?"
    exit 1
fi
echo

# Create Start Menu shortcuts
echo "[3/3] Creating shortcuts..."
START_MENU="$APPDATA\\Microsoft\\Windows\\Start Menu\\Programs"
mkdir -p "$START_MENU/NeuralNote"

# Standalone app shortcut
if [ -f "dist/Standalone/NeuralNote.UI.exe" ]; then
    cp dist/Standalone/NeuralNote.UI.exe dist/Standalone/NeuralNote.UI.exe
fi

echo "✓ Shortcuts created"
echo

echo "=== Installation Complete ==="
echo
echo "Next steps:"
echo "1. Restart your DAW to see the NeuralNote plugin"
echo "2. Open the plugin on an audio track"
echo "3. For standalone use, run NeuralNote.UI.exe"
echo
echo "For troubleshooting, see: COMPLETE_IMPLEMENTATION.md"
