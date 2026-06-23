# Publishes the Threadly.Shared.* packages from ./nuget-local to GitHub Packages.
# Requires env vars:
#   GITHUB_USER  - your GitHub username (or pass -Owner for an org)
#   GITHUB_TOKEN - a classic PAT with write:packages
# Note: GitHub Packages versions are IMMUTABLE — bump <Version> in apps/shared/Directory.Build.props
# before publishing a change. --skip-duplicate avoids erroring on already-published versions.
param([string]$Owner = $env:GITHUB_USER)
$ErrorActionPreference = 'Stop'
if (-not $Owner) { throw 'Set -Owner or the GITHUB_USER env var.' }
if (-not $env:GITHUB_TOKEN) { throw 'Set the GITHUB_TOKEN env var (classic PAT with write:packages).' }

$root = Split-Path -Parent $PSScriptRoot
$feed = Join-Path $root 'nuget-local'
$source = "https://nuget.pkg.github.com/$Owner/index.json"

Get-ChildItem $feed -Filter 'Threadly.Shared.*.nupkg' | ForEach-Object {
    dotnet nuget push $_.FullName --source $source --api-key $env:GITHUB_TOKEN --skip-duplicate
}
Write-Host "Pushed Threadly.Shared.* -> $source"
