# Packs the Threadly.Shared.* libraries into the local NuGet feed (./nuget-local).
# Also clears their cached copy from the global-packages folder so consumers pick up
# changes even at the SAME version (e.g. 1.0.0) — needed because the local feed lets you
# overwrite a version, but NuGet caches extracted packages by version.
#
# Run this after changing any Shared.* library, then rebuild the solution.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$feed = Join-Path $root 'nuget-local'
$projects = 'Shared.Kernel', 'Shared.Telemetry', 'Shared.Auth', 'Shared.Caching', 'Shared.Messaging', 'Shared.Messaging.Postgres'

foreach ($name in $projects) {
    $packageId = "threadly.$name".ToLowerInvariant()
    $cache = Join-Path $env:USERPROFILE ".nuget\packages\$packageId"
    if (Test-Path $cache) { Remove-Item $cache -Recurse -Force }
    dotnet pack (Join-Path $root "apps\shared\$name\$name.csproj") -c Release -o $feed --nologo
}

Write-Host "Packed Threadly.Shared.* -> $feed (cache cleared; rebuild the solution to pick up changes)."
