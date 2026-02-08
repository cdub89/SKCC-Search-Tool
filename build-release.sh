#!/bin/bash
# SKCC Search Tool - Release Build Script
# Version 1.1
# This script builds standalone executables for Windows, macOS, and Linux

set -e

# Colors
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
CYAN='\033[0;36m'
GRAY='\033[0;37m'
NC='\033[0m' # No Color

# Extract version from .csproj file (single source of truth)
PROJECT_NAME="SKCC-Search-Tool"
CSPROJ_PATH="./${PROJECT_NAME}.csproj"

if [ ! -f "$CSPROJ_PATH" ]; then
    echo -e "${RED}✗ Error: Could not find ${CSPROJ_PATH}${NC}"
    exit 1
fi

# Extract version using grep and sed (works on Linux/macOS)
VERSION=$(grep -m 1 '<Version>' "$CSPROJ_PATH" | sed 's/.*<Version>\(.*\)<\/Version>.*/\1/' | xargs)

if [ -z "$VERSION" ]; then
    echo -e "${RED}✗ Error: Could not extract version from ${CSPROJ_PATH}${NC}"
    exit 1
fi

# Default platform
PLATFORM="${1:-all}"
SKIP_CLEAN="${2:-false}"

echo -e "${CYAN}======================================${NC}"
echo -e "${CYAN}SKCC Search Tool - Release Builder${NC}"
echo -e "${CYAN}======================================${NC}"
echo ""
echo -e "${CYAN}Building version: ${VERSION}${NC}"

# Output directory
RELEASE_DIR="./releases/v${VERSION}"

# Create release directory structure
if [ "$SKIP_CLEAN" != "true" ] && [ -d "$RELEASE_DIR" ]; then
    echo -e "${YELLOW}Cleaning previous release builds...${NC}"
    rm -rf "$RELEASE_DIR"
fi

mkdir -p "$RELEASE_DIR"

# Function to build for a specific platform
build_platform() {
    local RUNTIME_ID=$1
    local PLATFORM_NAME=$2
    local EXTENSION=$3
    
    echo ""
    echo -e "${GREEN}Building for ${PLATFORM_NAME}...${NC}"
    echo -e "${GRAY}Runtime: ${RUNTIME_ID}${NC}"
    
    local OUTPUT_PATH="${RELEASE_DIR}/${PLATFORM_NAME}"
    
    if dotnet publish \
        -c Release \
        -r "$RUNTIME_ID" \
        --self-contained true \
        -p:PublishSingleFile=true \
        -p:IncludeNativeLibrariesForSelfExtract=true \
        -p:EnableCompressionInSingleFile=true \
        -p:PublishReadyToRun=true \
        -p:PublishTrimmed=false \
        -o "$OUTPUT_PATH"; then
        
        echo -e "${GREEN}✓ Build successful for ${PLATFORM_NAME}${NC}"
        
        # Find the executable
        local EXE_NAME="${PROJECT_NAME}${EXTENSION}"
        local EXE_PATH="${OUTPUT_PATH}/${EXE_NAME}"
        
        if [ -f "$EXE_PATH" ]; then
            # Make executable on Unix systems
            if [ -z "$EXTENSION" ]; then
                chmod +x "$EXE_PATH"
            fi
            
            local FILE_SIZE=$(du -h "$EXE_PATH" | cut -f1)
            echo -e "${GRAY}  Executable: ${EXE_NAME}${NC}"
            echo -e "${GRAY}  Size: ${FILE_SIZE}${NC}"
            echo -e "${GRAY}  Location: ${OUTPUT_PATH}${NC}"
        fi
        
        # Copy the Data folder if it exists
        if [ -d "./Data" ]; then
            cp -r "./Data" "$OUTPUT_PATH/"
            echo -e "${GRAY}  ✓ Data folder copied${NC}"
        fi
        
        # Copy user guide if it exists
        if [ -f "./USER-GUIDE.txt" ]; then
            cp "./USER-GUIDE.txt" "${OUTPUT_PATH}/README.txt"
            echo -e "${GRAY}  ✓ User guide copied${NC}"
        fi
        
        return 0
    else
        echo -e "${RED}✗ Build failed for ${PLATFORM_NAME}${NC}"
        return 1
    fi
}

# Function to create ZIP archive
create_archive() {
    local PLATFORM_NAME=$1
    
    local SOURCE_PATH="${RELEASE_DIR}/${PLATFORM_NAME}"
    local ARCHIVE_NAME="${PROJECT_NAME}-v${VERSION}-${PLATFORM_NAME}.zip"
    local ARCHIVE_PATH="${RELEASE_DIR}/${ARCHIVE_NAME}"
    
    if [ -d "$SOURCE_PATH" ]; then
        echo -e "${CYAN}Creating archive: ${ARCHIVE_NAME}${NC}"
        
        # Remove existing archive
        [ -f "$ARCHIVE_PATH" ] && rm "$ARCHIVE_PATH"
        
        # Create ZIP archive
        (cd "$RELEASE_DIR" && zip -q -r "$ARCHIVE_NAME" "$(basename "$SOURCE_PATH")")
        
        if [ -f "$ARCHIVE_PATH" ]; then
            local ARCHIVE_SIZE=$(du -h "$ARCHIVE_PATH" | cut -f1)
            echo -e "${GREEN}  ✓ Archive created: ${ARCHIVE_SIZE}${NC}"
        fi
    fi
}

# Build platforms based on parameter
BUILD_SUCCESS=true

case "${PLATFORM}" in
    windows)
        build_platform "win-x64" "Windows-x64" ".exe" || BUILD_SUCCESS=false
        if [ "$BUILD_SUCCESS" = true ]; then
            create_archive "Windows-x64"
        fi
        ;;
    macos)
        build_platform "osx-x64" "macOS-x64" "" || BUILD_SUCCESS=false
        build_platform "osx-arm64" "macOS-ARM64" "" || BUILD_SUCCESS=false
        if [ "$BUILD_SUCCESS" = true ]; then
            create_archive "macOS-x64"
            create_archive "macOS-ARM64"
        fi
        ;;
    linux)
        build_platform "linux-x64" "Linux-x64" "" || BUILD_SUCCESS=false
        if [ "$BUILD_SUCCESS" = true ]; then
            create_archive "Linux-x64"
        fi
        ;;
    all)
        # Windows
        build_platform "win-x64" "Windows-x64" ".exe" || BUILD_SUCCESS=false
        
        # macOS
        build_platform "osx-x64" "macOS-x64" "" || BUILD_SUCCESS=false
        build_platform "osx-arm64" "macOS-ARM64" "" || BUILD_SUCCESS=false
        
        # Linux
        build_platform "linux-x64" "Linux-x64" "" || BUILD_SUCCESS=false
        
        # Create archives
        if [ "$BUILD_SUCCESS" = true ]; then
            echo ""
            echo -e "${CYAN}Creating distribution archives...${NC}"
            create_archive "Windows-x64"
            create_archive "macOS-x64"
            create_archive "macOS-ARM64"
            create_archive "Linux-x64"
        fi
        ;;
    *)
        echo -e "${RED}Invalid platform: ${PLATFORM}${NC}"
        echo -e "${YELLOW}Valid options: windows, macos, linux, all${NC}"
        exit 1
        ;;
esac

# Summary
echo ""
echo -e "${CYAN}======================================${NC}"
echo -e "${CYAN}Build Summary${NC}"
echo -e "${CYAN}======================================${NC}"

if [ "$BUILD_SUCCESS" = true ]; then
    echo -e "${GREEN}✓ All builds completed successfully!${NC}"
    echo ""
    echo -e "${GREEN}Release files are in: ${RELEASE_DIR}${NC}"
    echo ""
    echo -e "${YELLOW}Next steps:${NC}"
    echo -e "${GRAY}1. Test executables on each platform${NC}"
    echo -e "${GRAY}2. Create GitHub release and upload ZIP files${NC}"
    echo -e "${GRAY}3. Update release notes in GitHub${NC}"
else
    echo -e "${RED}✗ Some builds failed. Please check the errors above.${NC}"
    exit 1
fi

echo ""
echo -e "${CYAN}73 de WX7V${NC}"
