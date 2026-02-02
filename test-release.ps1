# Test Release Builds
# This script helps verify that the release builds work correctly

param(
    [string]$Version = "1.1.0"
)

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "SKCC Search Tool - Release Test Script" -ForegroundColor Cyan
Write-Host "Testing v$Version" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

$releaseDir = ".\releases\v$Version"

if (-not (Test-Path $releaseDir)) {
    Write-Host "Error: Release directory not found: $releaseDir" -ForegroundColor Red
    Write-Host "Run build-release.ps1 first!" -ForegroundColor Yellow
    exit 1
}

# Function to test a platform build
function Test-Platform {
    param(
        [string]$PlatformName,
        [string]$ExeName
    )
    
    Write-Host ""
    Write-Host "Testing $PlatformName..." -ForegroundColor Green
    
    $buildPath = Join-Path $releaseDir $PlatformName
    $exePath = Join-Path $buildPath $ExeName
    $zipName = "SKCC-Search-Tool-v$Version-$PlatformName.zip"
    $zipPath = Join-Path $releaseDir $zipName
    
    $passed = $true
    
    # Check if folder exists
    if (Test-Path $buildPath) {
        Write-Host "  ✓ Build folder exists" -ForegroundColor Gray
    } else {
        Write-Host "  ✗ Build folder missing" -ForegroundColor Red
        $passed = $false
    }
    
    # Check if executable exists
    if (Test-Path $exePath) {
        $fileSize = (Get-Item $exePath).Length / 1MB
        Write-Host "  ✓ Executable exists ($([math]::Round($fileSize, 2)) MB)" -ForegroundColor Gray
    } else {
        Write-Host "  ✗ Executable missing" -ForegroundColor Red
        $passed = $false
    }
    
    # Check if Data folder exists
    $dataPath = Join-Path $buildPath "Data"
    if (Test-Path $dataPath) {
        Write-Host "  ✓ Data folder exists" -ForegroundColor Gray
    } else {
        Write-Host "  ⚠ Data folder missing (will be created at runtime)" -ForegroundColor Yellow
    }
    
    # Check if README exists
    $readmePath = Join-Path $buildPath "README.txt"
    if (Test-Path $readmePath) {
        Write-Host "  ✓ README.txt exists" -ForegroundColor Gray
    } else {
        Write-Host "  ✗ README.txt missing" -ForegroundColor Red
        $passed = $false
    }
    
    # Check if ZIP exists
    if (Test-Path $zipPath) {
        $zipSize = (Get-Item $zipPath).Length / 1MB
        Write-Host "  ✓ ZIP archive exists ($([math]::Round($zipSize, 2)) MB)" -ForegroundColor Gray
    } else {
        Write-Host "  ✗ ZIP archive missing" -ForegroundColor Red
        $passed = $false
    }
    
    if ($passed) {
        Write-Host "  ✓ ${PlatformName}: PASSED" -ForegroundColor Green
    } else {
        Write-Host "  ✗ ${PlatformName}: FAILED" -ForegroundColor Red
    }
    
    return $passed
}

# Test all platforms
$allPassed = $true

$allPassed = (Test-Platform -PlatformName "Windows-x64" -ExeName "SKCC-Search-Tool.exe") -and $allPassed
$allPassed = (Test-Platform -PlatformName "macOS-x64" -ExeName "SKCC-Search-Tool") -and $allPassed
$allPassed = (Test-Platform -PlatformName "macOS-ARM64" -ExeName "SKCC-Search-Tool") -and $allPassed
$allPassed = (Test-Platform -PlatformName "Linux-x64" -ExeName "SKCC-Search-Tool") -and $allPassed

# Summary
Write-Host ""
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Test Summary" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan

if ($allPassed) {
    Write-Host "✓ All platforms PASSED!" -ForegroundColor Green
    Write-Host ""
    Write-Host "Release builds are ready for distribution!" -ForegroundColor Green
    Write-Host ""
    Write-Host "Next steps:" -ForegroundColor Yellow
    Write-Host "1. Test executables manually on each platform" -ForegroundColor Gray
    Write-Host "2. Follow GITHUB-RELEASE-GUIDE.md to publish" -ForegroundColor Gray
    Write-Host "3. Use RELEASE-CHECKLIST.md to track progress" -ForegroundColor Gray
} else {
    Write-Host "✗ Some platforms FAILED!" -ForegroundColor Red
    Write-Host ""
    Write-Host "Please check the errors above and rebuild." -ForegroundColor Red
    exit 1
}

Write-Host ""
Write-Host "73 de WX7V" -ForegroundColor Cyan
