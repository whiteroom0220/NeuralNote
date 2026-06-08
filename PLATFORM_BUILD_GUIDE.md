# Platform-Specific Build Guides

## Windows (x64)

### Prerequisites

```bash
# .NET SDK
winget install Microsoft.DotNet.SDK.8

# Visual Studio 2022
winget install Microsoft.VisualStudio.2022.Community

# Build tools
winget install cmake
winget install git
```

### Building

```bash
# Clone repository
git clone https://github.com/whiteroom0220/NeuralNote.git
cd NeuralNote
git checkout csharp-hybrid-conversion

# Build C# components
dotnet build NeuralNote.CSharp/NeuralNote.CSharp.csproj -c Release
dotnet build NeuralNote.CSharp.UI/NeuralNote.CSharp.UI.csproj -c Release

# Build tests
dotnet test NeuralNote.CSharp.Tests/NeuralNote.Tests.csproj -c Release

# Build C++ plugin
mkdir build && cd build
cmake .. -G "Visual Studio 17 2022" -A x64
cmake --build . --config Release
cd ..

# Create distribution
scripts/build_windows.sh
```

### Installation

```bash
# Run installer (requires Admin)
scripts/install_windows.sh
```

### Troubleshooting

```
Error: CMake not found
Solution: winget install cmake

Error: Visual Studio not found
Solution: Install Visual Studio 2022 Community Edition

Error: RTNeuralBridge.dll not found
Solution: Check build/Release/ directory exists
```

### File Structure

```
C:\Program Files\Common Files\VST3\NeuralNote\
├── NeuralNoteVST3.dll          [Plugin]  
├── NeuralNote.CSharp.dll       [Engine]
├── RTNeuralBridge.dll          [CNN Bridge]
├── features_model.ort          [ONNX Model]
├── contour_model.json          [RTNeural Model]
├── note_model.json             [RTNeural Model]
└── onset_model.json            [RTNeural Model]
```

## macOS (Intel & Apple Silicon)

### Prerequisites

```bash
# Xcode Command Line Tools
xcode-select --install

# Homebrew
/bin/bash -c "$(curl -fsSL https://raw.githubusercontent.com/Homebrew/install/HEAD/install.sh)"

# Dependencies
brew install cmake dotnet@8
brew install --cask visual-studio-code
```

### Building

```bash
# Clone repository
git clone https://github.com/whiteroom0220/NeuralNote.git
cd NeuralNote
git checkout csharp-hybrid-conversion

# Set architecture (Intel)
export MACOSX_DEPLOYMENT_TARGET=10.13

# Or: Apple Silicon
export MACOSX_DEPLOYMENT_TARGET=11.0

# Build C# components (supports both architectures)
dotnet build NeuralNote.CSharp/NeuralNote.CSharp.csproj -c Release \
  /p:RuntimeIdentifier=osx-arm64  # or osx-x64

# Build C++ components (universal binary)
mkdir build && cd build
cmake .. -G Xcode -DCMAKE_OSX_ARCHITECTURES="arm64;x86_64"
cmake --build . --config Release
cd ..

# Create Audio Unit
mkdir -p "dist/NeuralNote.component/Contents/MacOS"
mkdir -p "dist/NeuralNote.component/Contents/Resources"
cp build/Release/libNeuralNote.dylib "dist/NeuralNote.component/Contents/MacOS/NeuralNote"

# Code signing
codesign -s - "dist/NeuralNote.component"

# Create distribution
scripts/build_macos.sh
```

### Installation

```bash
# Run installer
scripts/install_macos.sh

# Verify installation
ls -la ~/Library/Audio/Plug-Ins/Components/NeuralNote.component
```

### Troubleshooting

```
Error: Unsupported arch
Solution: Check architecture: uname -m
         For Intel: use osx-x64
         For Apple Silicon: use osx-arm64

Error: Code signature invalid
Solution: codesign -s - -f --all-architectures plugin_path

Error: Plugin not loading
Solution: Check ~/Library/Logs/ for crash logs
         Try: security find-identity -p codesigning -v
```

### Plugin Locations

```
~/Library/Audio/Plug-Ins/Components/  [AU Plugins]
~/Library/Audio/Plug-Ins/CLAP/        [CLAP Plugins]
/Library/Application Support/CrashReporter/  [Logs]
```

### Testing

```bash
# Test with command-line
otool -L dist/NeuralNote.component/Contents/MacOS/NeuralNote

# Check if 64-bit
file dist/NeuralNote.component/Contents/MacOS/NeuralNote
```

## Linux (Ubuntu 22.04+, Fedora 38+, Arch)

### Prerequisites (Ubuntu/Debian)

```bash
sudo apt-get update
sudo apt-get install -y \
  build-essential \
  cmake \
  dotnet-sdk-8.0 \
  libstdc++-12-dev \
  libfreetype6-dev \
  libx11-dev \
  libxext-dev \
  libasound2-dev
```

### Prerequisites (Fedora)

```bash
sudo dnf install -y \
  gcc-c++ \
  cmake \
  dotnet-sdk-8.0 \
  libstdc++-devel \
  freetype-devel \
  libX11-devel \
  libXext-devel \
  alsa-lib-devel
```

### Prerequisites (Arch)

```bash
sudo pacman -S --noconfirm \
  base-devel \
  cmake \
  dotnet-runtime-8.0 \
  freetype2 \
  libx11 \
  libxext \
  alsa-lib
```

### Building

```bash
# Clone repository
git clone https://github.com/whiteroom0220/NeuralNote.git
cd NeuralNote
git checkout csharp-hybrid-conversion

# Build C# components
dotnet build NeuralNote.CSharp/NeuralNote.CSharp.csproj -c Release \
  /p:RuntimeIdentifier=linux-x64

# Build tests
dotnet test NeuralNote.CSharp.Tests/NeuralNote.Tests.csproj -c Release

# Build C++ CLAP plugin
mkdir build && cd build
cmake .. -DCMAKE_BUILD_TYPE=Release
make -j$(nproc)
cd ..

# Create distribution
scripts/build_linux.sh
```

### Installation

```bash
# Run installer
scripts/install_linux.sh

# Verify
ls -la ~/.clap/NeuralNote.clap
```

### Troubleshooting

```
Error: CMake not found
Solution: sudo apt-get install cmake  # Ubuntu
         sudo dnf install cmake      # Fedora

Error: Missing libraries
Solution: Check with: ldd NeuralNote.clap
         Install missing with: sudo apt-get install libxxx-dev

Error: Plugin not loading in DAW
Solution: Check plugin path: echo $HOME/.clap
         Check plugin type: file NeuralNote.clap
```

### Plugin Locations

```
~/.clap/                    [User CLAP Plugins]
/usr/lib/x86_64-linux-gnu/  [System CLAP]
/usr/lib64/                 [System CLAP - Fedora]
~/.config/NeuralNote/       [Config files]
```

### Testing

```bash
# Check dependencies
ldd ./dist/NeuralNote.clap

# Check architecture
file ./dist/NeuralNote.clap

# Check if ELF binary
readelf -h ./dist/NeuralNote.clap
```

## Cross-Compilation

### Building on Linux for Windows (MinGW)

```bash
# Install cross-compiler
sudo apt-get install mingw-w64

# Build
mkdir build_mingw && cd build_mingw
cmake .. -DCMAKE_TOOLCHAIN_FILE=../mingw-toolchain.cmake
make
cd ..
```

### Building on Windows for Linux (WSL2)

```bash
# In WSL2
wsl -d Ubuntu-22.04

# Build as normal Linux
scripts/build_linux.sh

# Transfer to Windows
cp dist/NeuralNote.clap /mnt/c/Users/$USERNAME/Downloads/
```

### Building on macOS for iOS (Future)

```bash
# Requires Xcode 14+
mkdir build_ios && cd build_ios
cmake .. -DCMAKE_SYSTEM_NAME=iOS \
         -DCMAKE_OSX_SYSROOT=iphoneos
make
cd ..
```

## Continuous Integration

### GitHub Actions Workflow

```yaml
name: Build All Platforms

on: [push, pull_request]

jobs:
  build-windows:
    runs-on: windows-latest
    steps:
      - uses: actions/checkout@v3
      - uses: actions/setup-dotnet@v3
        with:
          dotnet-version: '8.0.x'
      - run: scripts/build_windows.sh
      - uses: actions/upload-artifact@v3
        with:
          name: NeuralNote-Windows
          path: dist/

  build-macos:
    runs-on: macos-latest
    steps:
      - uses: actions/checkout@v3
      - uses: actions/setup-dotnet@v3
        with:
          dotnet-version: '8.0.x'
      - run: scripts/build_macos.sh
      - uses: actions/upload-artifact@v3
        with:
          name: NeuralNote-macOS
          path: dist/

  build-linux:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v3
      - uses: actions/setup-dotnet@v3
        with:
          dotnet-version: '8.0.x'
      - run: scripts/build_linux.sh
      - uses: actions/upload-artifact@v3
        with:
          name: NeuralNote-Linux
          path: dist/
```

## Version Matrix

| Component | Windows | macOS | Linux |
|-----------|---------|-------|-------|
| .NET 8 | ✓ x64 | ✓ arm64+x64 | ✓ x64 |
| VST3 Plugin | ✓ | ✗ | ✗ |
| AU Plugin | ✗ | ✓ | ✗ |
| CLAP Plugin | ✓ | ✓ | ✓ |
| Standalone UI | ✓ | ⚠ WIP | ⚠ WIP |
| Profiling | ✓ dotTrace | ✓ Instruments | ✓ perf |

## Quick Start by Platform

**Windows:**
```bash
scripts/build_windows.sh && scripts/install_windows.sh
```

**macOS:**
```bash
scripts/build_macos.sh && scripts/install_macos.sh
```

**Linux:**
```bash
scripts/build_linux.sh && scripts/install_linux.sh
```

---

**For updates and latest versions, check: COMPLETE_IMPLEMENTATION.md**
