#!/bin/bash
set -e

echo "========================================="
echo "  BaseProject - Test Build"
echo "========================================="

# Clean
echo "[1/4] Cleaning previous build..."
dotnet clean BaseProject.sln -c Release --nologo -v q

# Restore
echo "[2/4] Restoring packages..."
dotnet restore BaseProject.sln --nologo -v q

# Build
echo "[3/4] Building solution (Release)..."
dotnet build BaseProject.sln -c Release --no-restore --nologo

# Test
echo "[4/4] Running tests..."
dotnet test BaseProject.sln -c Release --no-build --nologo --verbosity normal

echo "========================================="
echo "  Test Build SUCCEEDED"
echo "========================================="
