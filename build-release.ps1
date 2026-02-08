# SKCC Search Tool - Release Build Script
# Version 1.1
# This script builds standalone executables for Windows, macOS, and Linux

param(
    [string]$Platform = "all",
    [switch]$SkipClean = $false
)

Write-Host "======================================" -ForegroundColor Cyan
Write-Host "SKCC Search Tool - Release Builder" -ForegroundColor Cyan
Write-Host "Version 1.1" -ForegroundColor Cyan
Write-Host "======================================" -ForegroundColor Cyan
Write-Host ""

$ErrorActionPreference = "Stop"

# Extract version from .csproj file (single source of truth)
$projectName = "SKCC-Search-Tool"
$csprojPath = ".\$projectName.csproj"

if (-not (Test-Path $csprojPath)) {
    Write-Host "✗ Error: Could not find $csprojPath" -ForegroundColor Red
    exit 1
}

[xml]$csproj = Get-Content $csprojPath
$version = $csproj.Project.PropertyGroup.Version | Where-Object { $_ -ne $null } | Select-Object -First 1

if ([string]::IsNullOrWhiteSpace($version)) {
    Write-Host "✗ Error: Could not extract version from $csprojPath" -ForegroundColor Red
    exit 1
}

Write-Host "Building version: $version" -ForegroundColor Magenta

# Output directory
$releaseDir = ".\releases\v$version"

# Create release directory structure
if (-not $SkipClean -and (Test-Path $releaseDir)) {
    Write-Host "Cleaning previous release builds..." -ForegroundColor Yellow
    Remove-Item -Recurse -Force $releaseDir
}

New-Item -ItemType Directory -Path $releaseDir -Force | Out-Null

# Function to build for a specific platform
function Build-Platform {
    param(
        [string]$RuntimeId,
        [string]$PlatformName,
        [string]$Extension
    )
    
    Write-Host ""
    Write-Host "Building for $PlatformName..." -ForegroundColor Green
    Write-Host "Runtime: $RuntimeId" -ForegroundColor Gray
    
    $outputPath = Join-Path $releaseDir $PlatformName
    
    try {
        dotnet publish `
            -c Release `
            -r $RuntimeId `
            --self-contained true `
            -p:PublishSingleFile=true `
            -p:IncludeNativeLibrariesForSelfExtract=true `
            -p:EnableCompressionInSingleFile=true `
            -p:PublishReadyToRun=true `
            -p:PublishTrimmed=false `
            -o $outputPath
        
        if ($LASTEXITCODE -eq 0) {
            Write-Host "✓ Build successful for $PlatformName" -ForegroundColor Green
            
            # Find the executable
            $exeName = "$projectName$Extension"
            $exePath = Join-Path $outputPath $exeName
            
            if (Test-Path $exePath) {
                $fileSize = (Get-Item $exePath).Length / 1MB
                Write-Host "  Executable: $exeName" -ForegroundColor Gray
                Write-Host "  Size: $([math]::Round($fileSize, 2)) MB" -ForegroundColor Gray
                Write-Host "  Location: $outputPath" -ForegroundColor Gray
            }
            
            # Copy the Data folder if it exists
            if (Test-Path ".\Data") {
                Copy-Item -Path ".\Data" -Destination $outputPath -Recurse -Force
                Write-Host "  ✓ Data folder copied" -ForegroundColor Gray
            }
            
            # Copy user guide if it exists
            if (Test-Path ".\USER-GUIDE.txt") {
                Copy-Item -Path ".\USER-GUIDE.txt" -Destination (Join-Path $outputPath "README.txt") -Force
                Write-Host "  ✓ User guide copied" -ForegroundColor Gray
            }
            
        } else {
            Write-Host "✗ Build failed for $PlatformName" -ForegroundColor Red
            return $false
        }
    } catch {
        Write-Host "✗ Error building for $PlatformName`: $_" -ForegroundColor Red
        return $false
    }
    
    return $true
}

# Function to create ZIP archive
function Create-Archive {
    param(
        [string]$PlatformName,
        [string]$Extension
    )
    
    $sourcePath = Join-Path $releaseDir $PlatformName
    $archiveName = "$projectName-v$version-$PlatformName.zip"
    $archivePath = Join-Path $releaseDir $archiveName
    
    if (Test-Path $sourcePath) {
        Write-Host "Creating archive: $archiveName" -ForegroundColor Cyan
        
        # Use .NET compression to create ZIP
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        if (Test-Path $archivePath) {
            Remove-Item $archivePath -Force
        }
        [System.IO.Compression.ZipFile]::CreateFromDirectory($sourcePath, $archivePath)
        
        $archiveSize = (Get-Item $archivePath).Length / 1MB
        Write-Host "  ✓ Archive created: $([math]::Round($archiveSize, 2)) MB" -ForegroundColor Green
    }
}

# Build platforms based on parameter
$buildSuccess = $true

switch ($Platform.ToLower()) {
    "windows" {
        $buildSuccess = Build-Platform -RuntimeId "win-x64" -PlatformName "Windows-x64" -Extension ".exe"
        if ($buildSuccess) {
            Create-Archive -PlatformName "Windows-x64" -Extension ".exe"
        }
    }
    "macos" {
        $buildSuccess = Build-Platform -RuntimeId "osx-x64" -PlatformName "macOS-x64" -Extension ""
        if ($buildSuccess) {
            $buildSuccess = Build-Platform -RuntimeId "osx-arm64" -PlatformName "macOS-ARM64" -Extension ""
        }
        if ($buildSuccess) {
            Create-Archive -PlatformName "macOS-x64" -Extension ""
            Create-Archive -PlatformName "macOS-ARM64" -Extension ""
        }
    }
    "linux" {
        $buildSuccess = Build-Platform -RuntimeId "linux-x64" -PlatformName "Linux-x64" -Extension ""
        if ($buildSuccess) {
            Create-Archive -PlatformName "Linux-x64" -Extension ""
        }
    }
    "all" {
        # Windows
        $success = Build-Platform -RuntimeId "win-x64" -PlatformName "Windows-x64" -Extension ".exe"
        $buildSuccess = $buildSuccess -and $success
        
        # macOS
        $success = Build-Platform -RuntimeId "osx-x64" -PlatformName "macOS-x64" -Extension ""
        $buildSuccess = $buildSuccess -and $success
        
        $success = Build-Platform -RuntimeId "osx-arm64" -PlatformName "macOS-ARM64" -Extension ""
        $buildSuccess = $buildSuccess -and $success
        
        # Linux
        $success = Build-Platform -RuntimeId "linux-x64" -PlatformName "Linux-x64" -Extension ""
        $buildSuccess = $buildSuccess -and $success
        
        # Create archives
        if ($buildSuccess) {
            Write-Host ""
            Write-Host "Creating distribution archives..." -ForegroundColor Cyan
            Create-Archive -PlatformName "Windows-x64" -Extension ".exe"
            Create-Archive -PlatformName "macOS-x64" -Extension ""
            Create-Archive -PlatformName "macOS-ARM64" -Extension ""
            Create-Archive -PlatformName "Linux-x64" -Extension ""
        }
    }
    default {
        Write-Host "Invalid platform: $Platform" -ForegroundColor Red
        Write-Host "Valid options: windows, macos, linux, all" -ForegroundColor Yellow
        exit 1
    }
}

# Summary
Write-Host ""
Write-Host "======================================" -ForegroundColor Cyan
Write-Host "Build Summary" -ForegroundColor Cyan
Write-Host "======================================" -ForegroundColor Cyan

if ($buildSuccess) {
    Write-Host "✓ All builds completed successfully!" -ForegroundColor Green
    Write-Host ""
    Write-Host "Release files are in: $releaseDir" -ForegroundColor Green
    Write-Host ""
    Write-Host "Next steps:" -ForegroundColor Yellow
    Write-Host "1. Test executables on each platform" -ForegroundColor Gray
    Write-Host "2. Create GitHub release and upload ZIP files" -ForegroundColor Gray
    Write-Host "3. Update release notes in GitHub" -ForegroundColor Gray
} else {
    Write-Host "✗ Some builds failed. Please check the errors above." -ForegroundColor Red
    exit 1
}

Write-Host ""
Write-Host "73 de WX7V" -ForegroundColor Cyan
