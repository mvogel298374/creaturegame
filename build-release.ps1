#requires -Version 7
<#
.SYNOPSIS
  Produce a single self-contained Release build that serves the React frontend,
  the REST API, and the SignalR hub from one ASP.NET Core process.

.DESCRIPTION
  Steps:
    1. Build the frontend (tsc + vite build) -> creaturegame.Web/ClientApp/dist
    2. Copy the build into creaturegame.Web/wwwroot, preserving the static
       audio/ and sprites/ directories the backend already serves.
    3. dotnet publish creaturegame.Web -> ./publish

  Run the result with:
      dotnet publish/creaturegame.Web.dll
  then open http://localhost:5000 (or the URL Kestrel prints).

.PARAMETER Configuration
  Build configuration passed to dotnet publish. Default: Release.

.PARAMETER OutputDir
  Publish output directory (relative to repo root). Default: publish.

.PARAMETER SkipFrontend
  Skip the npm build + wwwroot copy; only run dotnet publish. Useful when the
  frontend is already built and you are iterating on the backend.
#>
[CmdletBinding()]
param(
    [string]$Configuration = 'Release',
    [string]$OutputDir     = 'publish',
    [switch]$SkipFrontend
)

$ErrorActionPreference = 'Stop'
$repoRoot = $PSScriptRoot
# The repo root must be the cwd so dotnet resolves the global.json SDK pin; restored in the finally.
Push-Location $repoRoot
try {
    # Resolve the SDK 9.0.200 dotnet (mirrors test.ps1).
    $dotnet = if ($env:DOTNET_EXE) { $env:DOTNET_EXE }
              elseif (Test-Path 'J:\dotnet\dotnet.exe') { 'J:\dotnet\dotnet.exe' }
              elseif (Test-Path "$env:USERPROFILE\.dotnet\dotnet.exe") { "$env:USERPROFILE\.dotnet\dotnet.exe" }
              else { 'dotnet' }

    $web       = Join-Path $repoRoot 'creaturegame.Web'
    $clientApp = Join-Path $web 'ClientApp'
    $wwwroot   = Join-Path $web 'wwwroot'
    $dist      = Join-Path $clientApp 'dist'
    $publish   = Join-Path $repoRoot $OutputDir

    if (-not $SkipFrontend) {
        Write-Host '==> Building frontend (tsc + vite build)...' -ForegroundColor Cyan
        Push-Location $clientApp
        try {
            if (-not (Test-Path 'node_modules')) {
                Write-Host '    node_modules missing - running npm ci' -ForegroundColor Yellow
                npm ci
                if ($LASTEXITCODE -ne 0) { throw 'npm ci failed' }
            }
            npm run build
            if ($LASTEXITCODE -ne 0) { throw 'frontend build failed' }
        }
        finally { Pop-Location }

        Write-Host '==> Copying frontend into wwwroot (preserving audio/ + sprites/)...' -ForegroundColor Cyan
        # Remove only the previously-published SPA assets, never the static audio/sprites dirs.
        Remove-Item (Join-Path $wwwroot 'index.html') -Force -ErrorAction SilentlyContinue
        Remove-Item (Join-Path $wwwroot 'assets') -Recurse -Force -ErrorAction SilentlyContinue
        Copy-Item (Join-Path $dist '*') $wwwroot -Recurse -Force
    }

    Write-Host "==> dotnet publish ($Configuration) -> $OutputDir ..." -ForegroundColor Cyan
    & $dotnet publish $web -c $Configuration -o $publish
    if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed' }

    Write-Host ''
    Write-Host '==> Release build complete.' -ForegroundColor Green
    Write-Host "    Run it with:  $dotnet $(Join-Path $publish 'creaturegame.Web.dll')"
    Write-Host '    Then open the URL Kestrel prints (default http://localhost:5000).'
}
finally { Pop-Location }
