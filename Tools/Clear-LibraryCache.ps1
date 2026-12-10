<#
.SYNOPSIS
    Clears the Unity Library cache items that cause Editor console errors, and nothing else.

.DESCRIPTION
    Deletes only regenerable files. Assets, packages, ProjectSettings and Builds are not touched.
    The script stops if Unity is running, because the Editor rewrites these files on exit.

    Items removed:
      Library/BuildProfileContext.asset   - corrupt serialized build-profile state (version 0)
      Library/EditorSnapSettings.asset    - corrupt serialized snap state (version 0)
      Library/StateCache                  - view state JSON cache (some files were empty)
      Library/ScriptAssemblies            - stale codegen assemblies (Collections.CodeGen reference error)
      Library/Bee                         - script build cache (forces a full script recompile)
      Library/Unused                      - old deleted assets (version 0 warnings)
      Temp/UnityLockfile                  - stale lock file, only when no Editor is running

    Library/ArtifactDB and the imported assets are kept, so the asset import stays fast.

.EXAMPLE
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File Tools/Clear-LibraryCache.ps1
#>

$ErrorActionPreference = 'Stop'

$projectRoot = Split-Path -Parent $PSScriptRoot
$library     = Join-Path $projectRoot 'Library'
$temp        = Join-Path $projectRoot 'Temp'

if (-not (Test-Path $library)) {
    Write-Host "No Library folder at $library. Nothing to clear."
    exit 0
}

$running = @(Get-Process -Name 'Unity' -ErrorAction SilentlyContinue)
if ($running.Count -gt 0) {
    Write-Host "Unity is running (PID: $($running.Id -join ', '))."
    Write-Host "Close the Unity Editor first, then run this script again."
    exit 1
}

$targets = @(
    (Join-Path $library 'BuildProfileContext.asset'),
    (Join-Path $library 'EditorSnapSettings.asset'),
    (Join-Path $library 'StateCache'),
    (Join-Path $library 'ScriptAssemblies'),
    (Join-Path $library 'Bee'),
    (Join-Path $library 'Unused'),
    (Join-Path $temp 'UnityLockfile')
)

foreach ($target in $targets) {
    $relative = $target.Substring($projectRoot.Length + 1)
    if (Test-Path -LiteralPath $target) {
        Remove-Item -LiteralPath $target -Recurse -Force
        Write-Host "removed  $relative"
    }
    else {
        Write-Host "absent   $relative"
    }
}

Write-Host ""
Write-Host "Done. Open the project again. Unity rebuilds the script assemblies and the cache."
