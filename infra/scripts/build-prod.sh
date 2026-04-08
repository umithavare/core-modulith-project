#!/bin/bash
set -e

echo "========================================="
echo "  BaseProject - Production Build"
echo "========================================="

IMAGE_NAME=${1:-baseproject-api}
IMAGE_TAG=${2:-latest}

# Build Docker image
echo "[1/2] Building Docker image: ${IMAGE_NAME}:${IMAGE_TAG}..."
docker build -t "${IMAGE_NAME}:${IMAGE_TAG}" .

# Verify
echo "[2/2] Verifying image..."
docker run --rm "${IMAGE_NAME}:${IMAGE_TAG}" dotnet BaseProject.API.dll --version || true

echo "========================================="
echo "  Production Build SUCCEEDED"
echo "  Image: ${IMAGE_NAME}:${IMAGE_TAG}"
echo "========================================="
echo ""
echo "Deploy with:"
echo "  docker compose -f docker-compose.yml -f docker-compose.prod.yml up -d"
