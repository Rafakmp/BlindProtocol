param(
    [string]$UnityCli = 'C:/Users/win10/AppData/Local/Unity/bin/unity.exe',
    [string]$EditorPath = 'C:/Program Files/Unity/Hub/Editor/6000.5.6f1/Editor/Unity.exe',
    [string]$BuildLabel = ('BlindProtocol-Windows-' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$buildsRoot = Join-Path $projectRoot 'Builds'
if ($BuildLabel -notmatch '^[A-Za-z0-9][A-Za-z0-9._-]{2,63}$') { throw 'BuildLabel may contain only letters, numbers, dot, underscore, and hyphen.' }
$buildRoot = Join-Path $buildsRoot $BuildLabel
$archivePath = Join-Path $buildsRoot ($BuildLabel + '.zip')
if (Test-Path -LiteralPath $buildRoot) { throw "Refusing to overwrite existing build directory: $buildRoot" }
if (Test-Path -LiteralPath $archivePath) { throw "Refusing to overwrite existing archive: $archivePath" }
New-Item -ItemType Directory -Path $buildRoot | Out-Null
$logPath = Join-Path $projectRoot ('Logs/' + $BuildLabel + '-build.log')
& $UnityCli build $projectRoot --target StandaloneWindows64 `
    --execute-method BlindProtocol.Editor.StandaloneBuild.BuildWindows `
    --output-path (Join-Path $buildRoot 'BlindProtocol.exe') --editor-path $EditorPath `
    --log-file $logPath `
    --no-tail --timeout 1200 --format json --non-interactive
if ($LASTEXITCODE -ne 0) { throw "Unity build failed with exit code $LASTEXITCODE. Inspect $logPath." }
Copy-Item -LiteralPath (Join-Path $projectRoot 'TESTING_GUIDE.md') -Destination (Join-Path $buildRoot 'TESTING_GUIDE.md') -Force
if (Test-Path -LiteralPath (Join-Path $projectRoot 'FINAL_PROJECT_REPORT.md')) {
    Copy-Item -LiteralPath (Join-Path $projectRoot 'FINAL_PROJECT_REPORT.md') -Destination (Join-Path $buildRoot 'FINAL_PROJECT_REPORT.md') -Force
}
Copy-Item -LiteralPath (Join-Path $projectRoot 'ASSET_LICENSES.md') -Destination (Join-Path $buildRoot 'ASSET_LICENSES.md') -Force
if (Test-Path -LiteralPath (Join-Path $projectRoot 'PHASE_5_ACCEPTANCE.md')) {
    Copy-Item -LiteralPath (Join-Path $projectRoot 'PHASE_5_ACCEPTANCE.md') -Destination (Join-Path $buildRoot 'PHASE_5_ACCEPTANCE.md') -Force
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Play.cmd') -Destination (Join-Path $buildRoot 'Play.cmd') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Check-Release.ps1') -Destination (Join-Path $buildRoot 'Check-Release.ps1') -Force
if (Test-Path -LiteralPath (Join-Path $projectRoot 'PHASE_5_MANUAL_RESULTS.json')) {
    Copy-Item -LiteralPath (Join-Path $projectRoot 'PHASE_5_MANUAL_RESULTS.json') -Destination (Join-Path $buildRoot 'PHASE_5_MANUAL_RESULTS.json') -Force
}
$gitRevision = (& git -C $projectRoot rev-parse HEAD 2>$null | Select-Object -First 1)
if ($LASTEXITCODE -ne 0) { $gitRevision = 'unknown' }
$gitDirty = [bool](& git -C $projectRoot status --porcelain 2>$null)
$executable = Join-Path $buildRoot 'BlindProtocol.exe'
if (!(Test-Path -LiteralPath $executable)) { throw "Unity reported success but the executable is missing: $executable" }
foreach ($requiredRelativePath in @('BlindProtocol_Data/globalgamemanagers','UnityPlayer.dll','MonoBleedingEdge/etc/mono/config')) {
    if (!(Test-Path -LiteralPath (Join-Path $buildRoot $requiredRelativePath))) {
        throw "Windows player package is incomplete; missing $requiredRelativePath"
    }
}
$executableHash = (Get-FileHash -LiteralPath $executable -Algorithm SHA256).Hash
$gatePath = Join-Path $buildRoot 'RELEASE_GATE.json'
$gate = & (Join-Path $buildRoot 'Check-Release.ps1') -ManualResultsFile (Join-Path $buildRoot 'PHASE_5_MANUAL_RESULTS.json') -OutputFile $gatePath | ConvertFrom-Json
$packageInfo = [ordered]@{
    buildLabel = $BuildLabel
    sourceRevision = $gitRevision.Trim()
    workingTreeDirty = $gitDirty
    builtUtc = [DateTime]::UtcNow.ToString('O')
    target = 'StandaloneWindows64'
    unityVersion = '6000.5.6f1'
    executable = 'BlindProtocol.exe'
    executableSha256 = $executableHash
    releaseGateStatus = $gate.status
    status = 'Release candidate; manual gameplay and multiplayer acceptance pending'
}
[IO.File]::WriteAllText((Join-Path $buildRoot 'BUILD_PACKAGE.json'), ($packageInfo | ConvertTo-Json -Depth 4), [Text.UTF8Encoding]::new($false))
$archiveInputs = @(Get-ChildItem -LiteralPath $buildRoot -Force | Where-Object { $_.Name -ne 'BlindProtocol_BurstDebugInformation_DoNotShip' } | ForEach-Object FullName)
Compress-Archive -Path $archiveInputs -DestinationPath $archivePath -CompressionLevel Optimal
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [IO.Compression.ZipFile]::OpenRead($archivePath)
try {
    $entries = @($zip.Entries)
    $entryNames = @($entries | ForEach-Object { $_.FullName.Replace('\','/') })
    $requiredEntries = @('BlindProtocol.exe','BlindProtocol_Data/globalgamemanagers','UnityPlayer.dll','MonoBleedingEdge/etc/mono/config','TESTING_GUIDE.md')
    foreach ($requiredEntry in $requiredEntries) {
        if ($entryNames -notcontains $requiredEntry) { throw "Packaged archive is missing $requiredEntry" }
    }
    foreach ($entry in $entries) {
        $stream = $entry.Open()
        try { $stream.CopyTo([IO.Stream]::Null) } finally { $stream.Dispose() }
    }
} finally { $zip.Dispose() }
$archiveHash = (Get-FileHash -LiteralPath $archivePath -Algorithm SHA256).Hash
[IO.File]::WriteAllText(($archivePath + '.sha256'), "$archiveHash  $([IO.Path]::GetFileName($archivePath))`r`n", [Text.UTF8Encoding]::new($false))
Write-Host "Build folder: $buildRoot"
Write-Host "Archive: $archivePath"
Write-Host "Executable SHA-256: $executableHash"
Write-Host "Archive SHA-256: $archiveHash"
