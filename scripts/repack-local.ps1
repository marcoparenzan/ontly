<#
.SYNOPSIS
Clears each Ontly.* package's own slot in the local NuGet cache and repacks it into the local
feed, in dependency order.

.DESCRIPTION
`dotnet pack` overwriting a .nupkg at an unchanged <Version> is invisible to a consumer: the
global package cache (~/.nuget/packages/<id>/) keeps serving the old extracted bits until that
one package's cache folder is removed. This script does the "clear, then pack" convention from
_rules.md for every Ontly.* package in one pass, scoped to just those packages - never the whole
global cache.

.PARAMETER Feed
The local NuGet feed to pack into. Defaults to D:\Dev\NuGetLocalFeed.

.PARAMETER ReinstallTool
Also uninstall and reinstall the global `ontly` tool after repacking Ontly.Tool. Off by default
because it changes global machine state, not just the local feed/cache.

.EXAMPLE
./scripts/repack-local.ps1
Repacks all five Ontly.* packages after clearing each one's cache slot.

.EXAMPLE
./scripts/repack-local.ps1 -ReinstallTool
Same, and also refreshes the globally-installed `ontly` command.
#>
param(
    [string]$Feed = "D:\Dev\NuGetLocalFeed",
    [switch]$ReinstallTool
)

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path -Parent $PSScriptRoot
$src = Join-Path $repoRoot "src"
$packagesRoot = Join-Path $env:USERPROFILE ".nuget\packages"

# Dependency order (informational - dotnet pack builds each project's own references
# automatically; this order just makes the console output easier to follow).
$projects = @(
    "Ontly.Domain\Ontly.Domain\Ontly.Domain.csproj",
    "Ontly.CSharp\Ontly.CSharp\Ontly.CSharp.csproj",
    "Ontly.Python\Ontly.Python\Ontly.Python.csproj",
    "Ontly.Generators\Ontly.Generators\Ontly.Generators.csproj",
    "Ontly.Tool\Ontly.Tool\Ontly.Tool.csproj"
)

foreach ($relativePath in $projects) {
    $projectPath = Join-Path $src $relativePath
    # Assumes PackageId matches the project file name, true for all five projects today.
    $packageId = [System.IO.Path]::GetFileNameWithoutExtension($relativePath).ToLowerInvariant()
    $cacheDir = Join-Path $packagesRoot $packageId

    if (Test-Path $cacheDir) {
        Write-Host "Clearing cache: $cacheDir" -ForegroundColor Yellow
        Remove-Item -Recurse -Force $cacheDir
    }

    Write-Host "Packing: $relativePath" -ForegroundColor Cyan
    dotnet pack $projectPath -c Release -o $Feed
    if ($LASTEXITCODE -ne 0) { throw "dotnet pack failed for $relativePath" }
}

if ($ReinstallTool) {
    Write-Host "`nReinstalling the global 'ontly' tool..." -ForegroundColor Cyan
    dotnet tool uninstall --global Ontly.Tool 2>$null | Out-Null
    dotnet tool install --global --add-source $Feed Ontly.Tool
}

Write-Host "`nDone. Any consumer (e.g. examples/mes/Ontly.Mes) still needs its own obj/bin cleared and a fresh build to pick this up." -ForegroundColor Green
