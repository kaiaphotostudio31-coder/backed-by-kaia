#!/bin/sh
# Build di Linux/macOS dengan Mono: sudo apt install mono-devel
set -e
mkdir -p dist
mcs -target:winexe -optimize+ -out:dist/BackedByKaia.exe \
  -r:System.Windows.Forms.dll -r:System.Drawing.dll -r:System.Core.dll src/BackedByKaia.cs
echo "OK: dist/BackedByKaia.exe"
