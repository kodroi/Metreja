#!/bin/bash
set -euo pipefail

# Build the Metreja profiler shared library on Linux (x64 or ARM64) using CMake

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
ROOT_DIR="$(cd "$SCRIPT_DIR/.." && pwd)"
PROFILER_DIR="$ROOT_DIR/src/Metreja.Profiler"

echo "Building Metreja.Profiler (Linux $(uname -m))..."

cd "$PROFILER_DIR"
cmake -B build -DCMAKE_BUILD_TYPE=Release
cmake --build build

# Copy to bin/Release/ (matching Windows convention)
mkdir -p "$ROOT_DIR/bin/Release"
cp build/libMetreja.Profiler.so "$ROOT_DIR/bin/Release/"

echo ""
echo "Build complete: bin/Release/libMetreja.Profiler.so"
