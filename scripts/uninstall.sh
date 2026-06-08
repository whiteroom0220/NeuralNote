#!/bin/bash
# NeuralNote Uninstaller
# Removes plugin files and configuration from all platforms

set -e

echo "=== NeuralNote Uninstaller ==="
echo

# Detect OS
if [[ "$OSTYPE" == "win32" || "$OSTYPE" == "msys" ]]; then
    echo "Detected: Windows"
    VST3_DIR="C:\\Program Files\\Common Files\\VST3\\NeuralNote"
    echo "Removing from: $VST3_DIR"
    read -p "Continue? (y/n) " -n 1 -r
    echo
    if [[ $REPLY =~ ^[Yy]$ ]]; then
        rm -rf "$VST3_DIR"
        echo "✓ Uninstalled"
    fi
elif [[ "$OSTYPE" == "darwin"* ]]; then
    echo "Detected: macOS"
    AU_DIR="$HOME/Library/Audio/Plug-Ins/Components/NeuralNote.component"
    CLAP_DIR="$HOME/Library/Audio/Plug-Ins/CLAP/NeuralNote.clap"
    echo "Removing from: $AU_DIR"
    echo "Removing from: $CLAP_DIR"
    read -p "Continue? (y/n) " -n 1 -r
    echo
    if [[ $REPLY =~ ^[Yy]$ ]]; then
        rm -rf "$AU_DIR" "$CLAP_DIR"
        echo "✓ Uninstalled"
    fi
elif [[ "$OSTYPE" == "linux-gnu"* ]]; then
    echo "Detected: Linux"
    CLAP_DIR="$HOME/.clap/NeuralNote.clap"
    echo "Removing from: $CLAP_DIR"
    read -p "Continue? (y/n) " -n 1 -r
    echo
    if [[ $REPLY =~ ^[Yy]$ ]]; then
        rm -rf "$CLAP_DIR"
        echo "✓ Uninstalled"
    fi
else
    echo "Unknown OS: $OSTYPE"
    exit 1
fi

echo "Configuration files may remain in ~/.config/NeuralNote/"
