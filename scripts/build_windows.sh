#!/bin/bash
# NeuralNote Build and Deploy Script for Windows
# Builds C# and C++ components and creates installers

set -e

echo "=== NeuralNote Build & Deploy (Windows) ==="
echo

# Configuration
BUILD_CONFIG="Release"
OUTPUT_DIR="./build/Release"
DIST_DIR="./dist"
VST3_DIR="C:\\Program Files\\Common Files\\VST3\\NeuralNote"

echo "[1/5] Building C# Core Library..."
dotnet build NeuralNote.CSharp/NeuralNote.CSharp.csproj -c $BUILD_CONFIG
echo "✓ C# Core Library built"
echo

echo "[2/5] Building C# UI..."
dotnet build NeuralNote.CSharp.UI/NeuralNote.CSharp.UI.csproj -c $BUILD_CONFIG
echo "✓ C# UI built"
echo

echo "[3/5] Running Unit Tests..."
dotnet test NeuralNote.CSharp.Tests/NeuralNote.Tests.csproj -c $BUILD_CONFIG --logger "console;verbosity=detailed"
echo "✓ All tests passed"
echo

echo "[4/5] Building C++ VST3 Plugin..."
if [ ! -d "build" ]; then
    mkdir build
fi
cd build
cmake .. -G "Visual Studio 17 2022" -A x64
cmake --build . --config $BUILD_CONFIG
cd ..
echo "✓ C++ Plugin built"
echo

echo "[5/5] Creating Distribution Package..."
rm -rf $DIST_DIR
mkdir -p $DIST_DIR/VST3
mkdir -p $DIST_DIR/Standalone
mkdir -p $DIST_DIR/Models

# Copy VST3 files
cp $OUTPUT_DIR/NeuralNoteVST3.dll $DIST_DIR/VST3/
cp $OUTPUT_DIR/NeuralNote.CSharp.dll $DIST_DIR/VST3/
cp $OUTPUT_DIR/RTNeuralBridge.dll $DIST_DIR/VST3/
cp Lib/ModelData/*.ort $DIST_DIR/Models/

# Copy Standalone files
cp $OUTPUT_DIR/NeuralNote.UI.exe $DIST_DIR/Standalone/
cp $OUTPUT_DIR/NeuralNote.CSharp.dll $DIST_DIR/Standalone/

# Create README
cat > $DIST_DIR/README.txt << 'EOF'
NeuralNote - Audio to MIDI Transcription

INSTALLATION:

1. VST3 Plugin:
   - Copy VST3/* to: C:\Program Files\Common Files\VST3\NeuralNote\
   - Restart your DAW

2. Standalone Application:
   - Extract Standalone/* to any directory
   - Run NeuralNote.UI.exe

3. Model Files:
   - Place .ort files in plugin directory or C:\ProgramData\NeuralNote\Models

For detailed instructions, see COMPLETE_IMPLEMENTATION.md
EOF

echo "✓ Distribution package created in $DIST_DIR"
echo
echo "=== Build Complete ==="
echo
echo "Distribution contents:"
ls -la $DIST_DIR
