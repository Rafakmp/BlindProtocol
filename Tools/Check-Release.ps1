param(
    [string]$BuildReceipt,
    [string]$TestResults,
    [string]$DiagnosticsFile,
    [string]$ManualResultsFile,
    [string]$OutputFile,
    [switch]$RequireAccepted
)
$ErrorActionPreference = 'Stop'
if(!$BuildReceipt) { $BuildReceipt = Join-Path $PSScriptRoot 'BUILD_RESULT.json' }
if(!$TestResults) { $TestResults = Join-Path $PSScriptRoot 'EDITMODE_RESULTS.xml' }
if(!$ManualResultsFile) { $ManualResultsFile = if(Test-Path "$PSScriptRoot/PHASE_5_MANUAL_RESULTS.json") { "$PSScriptRoot/PHASE_5_MANUAL_RESULTS.json" } else { "$PSScriptRoot/../PHASE_5_MANUAL_RESULTS.json" } }
if(!$OutputFile) {
    $outputDirectory = if(Test-Path -LiteralPath $BuildReceipt) { Split-Path ([IO.Path]::GetFullPath($BuildReceipt)) -Parent } else { Join-Path (Split-Path $PSScriptRoot -Parent) 'Logs' }
    $OutputFile = Join-Path $outputDirectory 'RELEASE_GATE.json'
}
$checks = [ordered]@{}
function Result($value) { if($value) { 'Passed' } else { 'Failed' } }
if(Test-Path -LiteralPath $BuildReceipt) {
    $receipt = Get-Content -LiteralPath $BuildReceipt -Raw | ConvertFrom-Json
    $checks.Build = Result ($receipt.result -eq 'Succeeded' -and $receipt.errors -eq 0)
} else { $checks.Build = 'Pending' }
if(Test-Path -LiteralPath $TestResults) {
    [xml]$tests = Get-Content -LiteralPath $TestResults -Raw
    $checks.EditMode = Result ($tests.'test-run'.result -eq 'Passed' -and [int]$tests.'test-run'.total -gt 0 -and [int]$tests.'test-run'.failed -eq 0 -and [int]$tests.'test-run'.skipped -eq 0)
} else { $checks.EditMode = 'Pending' }
foreach($name in @('FrameTime','Startup','Memory','SoakDuration','RuntimeErrors')) { $checks[$name] = 'Pending' }
if($DiagnosticsFile -and (Test-Path -LiteralPath $DiagnosticsFile)) {
    $diagnostics = Get-Content -LiteralPath $DiagnosticsFile -Raw | ConvertFrom-Json
    $checks.FrameTime = Result ($diagnostics.recentFrameSamples -ge 1800 -and $diagnostics.p95Milliseconds -gt 0 -and $diagnostics.p95Milliseconds -le 25 -and $diagnostics.p99Milliseconds -ge $diagnostics.p95Milliseconds -and $diagnostics.p99Milliseconds -le 50)
    $checks.Startup = Result ($diagnostics.startupSeconds -gt 0 -and $diagnostics.startupSeconds -le 15)
    $checks.Memory = Result ($diagnostics.workingSetMiB -gt 0 -and $diagnostics.peakWorkingSetMiB -ge $diagnostics.workingSetMiB -and $diagnostics.peakWorkingSetMiB -lt 1024)
    $checks.SoakDuration = Result ($diagnostics.activeSeconds -ge 1800)
    $checks.RuntimeErrors = Result ($diagnostics.errors -eq 0 -and $diagnostics.exceptions -eq 0 -and $diagnostics.cleanExit -eq $true)
}
$manual = if(Test-Path -LiteralPath $ManualResultsFile) { Get-Content -LiteralPath $ManualResultsFile -Raw | ConvertFrom-Json } else { $null }
foreach($name in @('offlineMission','accessibilityAndBindings','restartAndDifficulty','memoryGrowth','fullGameplayRegression','twoPlayerDesignResolved','latencyReconnectAndHostLoss','noCriticalOrHighDefects','hardwareRecorded')) {
    $value = if($manual) { $manual.$name } else { $null }
    $checks[$name] = if($null -eq $value) { 'Pending' } elseif($value -is [bool]) { Result $value } else { 'Failed' }
}
$matrixNames = @('onlineByCode2PlayerShort','onlineByCode3PlayerFull','onlineByCode4PlayerFull','lan2PlayerShort','lan3PlayerFull','lan4PlayerFull')
$requiredRunEvidence = @('buildId','tester','date','machines','topology','roles','expected','actual','failures','playerLogs')
$matrixResults = @()
foreach($runName in $matrixNames) {
    $run = if($manual -and $manual.multiplayerRuns) { $manual.multiplayerRuns.$runName } else { $null }
    $result = 'Pending'
    if($null -ne $run) {
        if($run -isnot [pscustomobject]) { $result = 'Failed' }
        elseif($null -eq $run.result) { $result = 'Pending' }
        elseif($run.result -isnot [bool]) { $result = 'Failed' }
        elseif($run.result -eq $false) { $result = 'Failed' }
        else {
            $missingEvidence = $false
            foreach($field in $requiredRunEvidence) {
                $property = $run.PSObject.Properties[$field]
                if($null -eq $property -or $null -eq $property.Value -or [string]::IsNullOrWhiteSpace([string]$property.Value)) { $missingEvidence = $true; break }
            }
            $result = if($missingEvidence) { 'Pending' } else { 'Passed' }
        }
    }
    $checks["multiplayerRuns.$runName"] = $result
    $matrixResults += $result
}
$checks.MultiplayerMatrix = if($matrixResults -contains 'Failed') { 'Failed' } elseif($matrixResults -contains 'Pending') { 'Pending' } else { 'Passed' }
$checks.multiplayerMissions = $checks.MultiplayerMatrix
$values = @($checks.Values)
$status = if($values -contains 'Failed') { 'Failed' } elseif($values -contains 'Pending') { 'PendingAcceptance' } else { 'Accepted' }
$report = [ordered]@{ status=$status; recordedUtc=[DateTime]::UtcNow.ToString('O'); checks=$checks; note='EditMode/build evidence does not replace manual gameplay or multiplayer acceptance. Recent frame budgets do not prove a full-session percentile.' }
$json = $report | ConvertTo-Json -Depth 5
[IO.Directory]::CreateDirectory((Split-Path ([IO.Path]::GetFullPath($OutputFile)) -Parent)) > $null
[IO.File]::WriteAllText([IO.Path]::GetFullPath($OutputFile), $json)
$json
if($RequireAccepted -and $status -ne 'Accepted') { exit 2 }
