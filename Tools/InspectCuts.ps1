param([string[]]$Cases = @("phone_30", "tall_60", "slow_15", "backup_20", "tab_30"))
$ErrorActionPreference = "Stop"
$qa = Join-Path (Split-Path $PSScriptRoot) "QA/KB09"
function Test-KickCut([bool]$ok, [string]$cause) {
    if (!$ok) { throw "$case - $cause" }
}
foreach ($case in $Cases) {
    if ($case -notmatch '^[a-zA-Z0-9_-]+$') { throw 'Use QA folder names' }
    $root = Join-Path $qa $case
    $log = Get-Content -LiteralPath (Join-Path $root "runtime-yes.log") -Encoding UTF8
    $fps = [int]([regex]::Match($case,'\d+$').Value)
    $capture=@($log -match '^KB03 CAPTURE [0-9]+$')
    if ($capture.Count -eq 1) { $fps=[int]($capture[0].Split(' ')[2]) }
    if ($fps -lt 15 -or $fps -gt 60) { throw "Filename must end in capture rate" }
    Test-KickCut (@($log -match 'Exception|^Error:|^Assertion|KB02 (Timeout|failed|missed|duplicate|hidden|non-homer|second|option|pause drift|contact drift)').Count -eq 0) "Runtime error"
    Test-KickCut (@($log -match "^KB02 CUTS PASSED").Count -eq 1) "Did not finish"
    Test-KickCut (@($log -match '^SHOT .*HomeRun$').Count -eq 2) "Expected 2 home runs"
    Test-KickCut (@($log -match '^SHOT .*Double$').Count -eq 1) "Expected normal hit"
    $pattern = @($log -match '^KB02 HAPTIC_REQUEST')
    Test-KickCut ($pattern.Count -eq 2 -and $pattern[0] -match '34/62/42' -and $pattern[1] -match '18 ') "Wrong haptic events"
    Test-KickCut (@($log -match '^KB02 CONTACT .*vibration=False muted=True').Count -eq 1) "No muted shot"
    $order = @($log -match '^KB02 (CONTACT|PITCHER|KICKER|CROWD|OPEN|LAUNCH|FLIGHT) ' | ForEach-Object { $_.Split(' ')[1] })
    $sequence="CONTACT PITCHER KICKER CROWD OPEN LAUNCH FLIGHT"
    Test-KickCut (($order -join ' ') -eq "$sequence $sequence") "Missing, repeated or reordered effect"
    $target = @{PITCHER=.19; KICKER=.433; CROWD=.68; OPEN=1.485; LAUNCH=1.70; FLIGHT=1.975}
    $flights=@($log -match '^KB02 FLIGHT ')
    Test-KickCut ($flights.Count -eq 2 -and $flights[0].EndsWith("compact=False") -and $flights[1].EndsWith("compact=True")) "Full and repeat sequences expected"
    foreach($line in $log) {
        if($line -match '^KB02 (PITCHER|KICKER|CROWD|OPEN|LAUNCH|FLIGHT) beat=([\d.]+)'){
            $name=$Matches[1]
            $desired=$target[$name]
            if($line.EndsWith("compact=True")){
                $desired=@{PITCHER=.19; KICKER=.361096; CROWD=.535; OPEN=.945; LAUNCH=1.16; FLIGHT=1.435}[$name]
            }
            Test-KickCut ($line -match 'actual=([\d.]+) ') "Missing real time"
            $delta=[double]$Matches[1]-$desired
            Test-KickCut ($delta -ge -.001 -and $delta -le 1/$fps+.001) "Off-beat cue $line"
        }
    }
    $stamps=@($log -match '^KB02 (PAUSE|CONTINUE) beat='|ForEach-Object{ $_.Split(' ')[2] })
    Test-KickCut ($stamps.Count -eq 2 -and $stamps[0] -eq $stamps[1]) "Pause changed time"
    if($case -eq 'slow_15' -or $log -match '^KB02 SUSPEND'){
        foreach($i in 0,1){
            $trace=@($log -match "^KB02 (SUSPEND|RESUME) $i " |ForEach-Object { ($_.Split(' ')[3,4]) -join ' ' })
            Test-KickCut ($trace.Count -eq 2 -and $trace[0] -eq $trace[1]) "Contact moved during pause $i"
        }
    }
    $hash=(Get-FileHash -LiteralPath "$root/strike.png").Hash
    $stills=@(Get-ChildItem "$root/freeze*.png" -File)
    Test-KickCut ($stills.Count -ge [math]::Min(4,[int][math]::Floor($fps*.19))) "Too few frames"
    foreach ($still in $stills) {
        Test-KickCut ((Get-FileHash $still.FullName).Hash -eq $hash) "Motion before cut"
    }
    foreach ($img in "pitcher","pair","triple","silent","landed"){
        Test-KickCut ((Get-Item "$root/$img.png").Length -gt 30000) "Snapshot missing"
    }
    "$case PASS - contact + $($stills.Count) identical stills, $($stamps[0]) held, 1 full HR + 1 compact HR + 1 ordinary hit, double pulse once (simulation), SHA256 $hash"
}
