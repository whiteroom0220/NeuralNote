#!/bin/bash
# NeuralNote Installation Script for Linux
# Installs CLAP plugin and standalone application

set -e

echo "=== NeuralNote Installation (Linux) ==="
echo

# Create plugin directories
echo "[1/2] Creating plugin directories..."
CLAP_DIR="$HOME/.clap"
mkdir -p "$CLAP_DIR"
mkdir -p "$HOME/.config/NeuralNote"
echo "✓ Directories created"
echo

# Install CLAP plugin
echo "[2/2] Installing CLAP plugin..."
if [ -f "dist/clap/NeuralNote.clap" ]; then
    cp dist/clap/NeuralNote.clap "$CLAP_DIR/"
    chmod +x "$CLAP_DIR/NeuralNote.clap"
    echo "✓ CLAP plugin installed: $CLAP_DIR/NeuralNote.clap"
else
    echo "Error: CLAP plugin not found. Did you run build_linux.sh?"
    exit 1
fi
echo

echo "=== Installation Complete ==="
echo
echo "Configuration:"
echo "Config directory: $HOME/.config/NeuralNote/"
echo
echo "Troubleshooting:"
echo "- Verify plugin: file $CLAP_DIR/NeuralNote.clap"
echo "- Check permissions: ls -la $CLAP_DIR/"
echo "- View logs: tail -f $HOME/.config/NeuralNote/debug.log"
