$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$fixtureRoot = Join-Path $projectRoot 'Temp/Phase5GateFixtures'
[IO.Directory]::CreateDirectory($fixtureRoot) > $null
function WriteFixture($name, $value) { [IO.File]::WriteAllText((Join-Path $fixtureRoot $name), ($value | ConvertTo-Json -Depth 5)) }
$script:caseIndex = 0
WriteFixture 'build.json' @{ result='Succeeded'; errors=0 }
[IO.File]::WriteAllText((Join-Path $fixtureRoot 'tests.xml'), '<test-run result="Passed" total="1" passed="1" failed="0" skipped="0" />')
$manual = [ordered]@{}
foreach($name in @('offlineMission','accessibilityAndBindings','restartAndDifficulty','memoryGrowth','fullGameplayRegression','twoPlayerDesignResolved','multiplayerMissions','latencyReconnectAndHostLoss','noCriticalOrHighDefects','hardwareRecorded')) { $manual[$name] = $true }
$runNames = @('onlineByCode2PlayerShort','onlineByCode3PlayerFull','onlineByCode4PlayerFull','lan2PlayerShort','lan3PlayerFull','lan4PlayerFull')
$manual.multiplayerRuns = [ordered]@{}
foreach($name in $runNames) {
    $manual.multiplayerRuns[$name] = [ordered]@{
        result=$true; buildId='fixture-build'; tester='fixture tester'; date='2026-01-01'
        machines='fixture host/client'; topology='fixture network'; roles='Hacker + Field Agent'
        expected='fixture expectation'; actual='fixture result'; failures='none'; playerLogs='fixture.log'
    }
}
$diagnostics = @{ recentFrameSamples=1800; p95Milliseconds=16; p99Milliseconds=20; startupSeconds=5; workingSetMiB=300; peakWorkingSetMiB=350; activeSeconds=1801; errors=0; exceptions=0; cleanExit=$true }
function CheckCase($expected) {
    $script:caseIndex++
    WriteFixture 'manual.json' $manual
    WriteFixture 'diagnostics.json' $diagnostics
    $result = & "$PSScriptRoot/Check-Release.ps1" -BuildReceipt (Join-Path $fixtureRoot 'build.json') -TestResults (Join-Path $fixtureRoot 'tests.xml') -DiagnosticsFile (Join-Path $fixtureRoot 'diagnostics.json') -ManualResultsFile (Join-Path $fixtureRoot 'manual.json') -OutputFile (Join-Path $fixtureRoot 'result.json') | ConvertFrom-Json
    if($result.status -ne $expected) { throw "Case $script:caseIndex expected $expected, got $($result.status)" }
}
function CopyRun($source) {
    $copy = [ordered]@{}
    foreach($key in $source.Keys) { $copy[$key] = $source[$key] }
    return ,$copy
}
CheckCase 'Accepted'
$savedRun = $manual.multiplayerRuns.lan4PlayerFull
$manual.Remove('multiplayerRuns')
CheckCase 'PendingAcceptance'
$manual.multiplayerRuns = [ordered]@{}
foreach($name in $runNames) { $manual.multiplayerRuns[$name] = $savedRun }
$manual.multiplayerRuns.lan4PlayerFull = CopyRun $savedRun
$manual.multiplayerRuns.lan4PlayerFull.result = $null
CheckCase 'PendingAcceptance'
$manual.multiplayerRuns.lan4PlayerFull = CopyRun $savedRun
$manual.multiplayerRuns.lan4PlayerFull.playerLogs = $null
CheckCase 'PendingAcceptance'
$manual.multiplayerRuns.lan4PlayerFull = CopyRun $savedRun
$manual.multiplayerRuns.lan4PlayerFull.result = $false
CheckCase 'Failed'
$manual.multiplayerRuns.lan4PlayerFull = CopyRun $savedRun
$manual.multiplayerRuns.lan4PlayerFull.result = 'true'
CheckCase 'Failed'
$manual.multiplayerRuns.lan4PlayerFull = $savedRun
$manual.noCriticalOrHighDefects = $null
CheckCase 'PendingAcceptance'
$manual.noCriticalOrHighDefects = 'true'
CheckCase 'Failed'
$manual.noCriticalOrHighDefects = $true
$diagnostics.p95Milliseconds = -1
CheckCase 'Failed'
$diagnostics.p95Milliseconds = 16
$diagnostics.activeSeconds = 0
CheckCase 'Failed'
$defaultResult = & "$PSScriptRoot/Check-Release.ps1" -OutputFile (Join-Path $fixtureRoot 'source-defaults.json') | ConvertFrom-Json
if($defaultResult.status -ne 'PendingAcceptance' -or $defaultResult.checks.Build -ne 'Pending' -or $defaultResult.checks.EditMode -ne 'Pending') {
    throw 'Source-tree defaults must not reuse historical build or EditMode receipts.'
}
'Release checker: 11 synthetic gate cases passed, including separate mode/player evidence and stale-receipt default checks. Fixtures are not gameplay or performance evidence.'
