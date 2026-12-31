param([ValidatePattern('^[0-9]+$')][string]$Round='9')
$ErrorActionPreference='Stop'
$qa=Join-Path (Split-Path $PSScriptRoot) 'QA/KB09'
$logs=Get-ChildItem -Path "$qa/*$Round/runtime*.log" -File |Where-Object {$_.Directory.Name -match ('\D'+$Round+'$')} |Sort-Object FullName
$count=0
$evidence=foreach($item in $logs){
    $lines=[IO.File]::ReadAllLines($item.FullName)
    $pass=@($lines -match '^KB03 PASS |^KB02 CUTS PASSED|^KB07 PASS|^KB08 PASS|^KB09 PASS')
    $errors=@($lines -match '^KB03 ASSERT|^KB03 FAIL|[a-zA-Z]+Exception:|^KB07 bad series|^KB02 contact drift')
    if($pass.Count -ne 1 -or $errors.Count){throw ("Check "+$item.Directory.Name+'/'+$item.Name+' '+($errors -join ', '))}
    $count++
    "== "+$item.Directory.Name+'/'+$item.Name
    $lines | Where-Object {$_ -match '^KB09 |^KB08 |^KB07 (PICK |HALFWAY |DEFER |FINAL |CHANGE |ABANDON |BOTH |PRESSURE |FALLBACK |SCORE |SCOUT |ARC |GRACE |SAME_INPUT |PROTECT |FORK |LIVE |TOUR |READ |ORDERS |FIRST TWO )|^KB0[3-6] (PITCH BADGE|EXCHANGE |GAME |BASELINE |FLOW |SWEEP |PROBE |MODEL |CURVE |HELD |LATE |ASSERT|RELOAD|RETRY |HOLD |TABLE |RECOVER |RESUMED |ABANDON |JOURNAL |CHANGE |STABLE |SALVAGE |FALLBACK |RESTORE |RHYTHM |MOTION |DEFENCE |REPLAY |ROUTE |ARM PROBE|GAIN |REWARDED |MIGRATE |UPGRADE |ISSUE |FIVE |STROKE )'}| Select-Object -Last 7
    $pass[0]
}
if(!$count){throw 'No results for this build'}
$footer="PASS $count out of $count secondary QA Windows player runs (automated and staged)."
$evidence+=$footer
[IO.File]::WriteAllLines((Join-Path $qa "session$Round.txt"),[string[]]$evidence,[Text.UTF8Encoding]::new($false))
$footer
