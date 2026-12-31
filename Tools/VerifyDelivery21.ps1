# Check the PC binary against the exact QA evidence, without starting a game
# or consulting any profile. The delivered archive excludes the Build tree.
[CmdletBinding()]
param([switch]$IncludeMedia)
$ErrorActionPreference='Stop'
$project=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$q=Join-Path $project 'QA/KB21'
$build=Join-Path $project 'Build/Windows-KB21.2'
$records=[Collections.Generic.List[string]]::new()
function Confirm-KickEvidence([bool]$holds,[string]$what){
    if(!$holds){throw "Failed evidence check $what"}
    $records.Add($what)
}
$exe=(Get-FileHash -LiteralPath (Join-Path $build 'KickAndBall.exe')).Hash
$dll=(Get-FileHash -LiteralPath (Join-Path $build 'KickAndBall_Data/Managed/Assembly-CSharp.dll')).Hash
$tested=Get-Content -LiteralPath (Join-Path $q 'Final04/tested.sha256')
Confirm-KickEvidence ($tested[0] -ceq "$exe  KickAndBall.exe" -and $tested[1] -ceq "$dll  Assembly-CSharp.dll") "PC 0.21.2 executable and game assembly match the tested files"
$all=@(Get-Content -LiteralPath (Join-Path $q 'Final04/audit.txt'))
$cases='debutStore21 debutClash coastIo cross call21 callOut21 callArm21 callHomer21 callArmHR21 skipKick21 skipArm21 crossKick21 crossArm21 callArmOut21 callArmFly21 callFly21 callThrough21 beforeKick21 beforeArm21 pauseKick21 pauseArm21 board debutReplay debutStudio debut debutArm game debutLegacy debutOldNew debutHold3 debutHoldSignature debutHoldWelcome debutHoldRound debutNoKick debutRefuse3 debutHoldArm debutSettle debutRetry3 debutMid debutClose debutLow arm debutPitch3'.Split(' ')
$details=[Collections.Generic.List[string]]::new()
foreach($name in $cases){
    $match=@($all | Where-Object {$_.StartsWith($name+' 0 ') -and $_.Contains('KB03 PASS '+$name+' ')})
    if($match.Count -ne 1){throw "Missing $name"}
    $lines=Get-Content -LiteralPath (Join-Path $q "Final04/$name/runtime.log")
    if($lines -match 'KB03 (ASSERT|FAIL)|Exception:|error CS\d+'){throw "Unexpected errors $name"}
    foreach($x in ($lines | Where-Object {$_ -match '^KB21 (REGIST|LINEUP|DEAD|SCORE|CROSS|BEFORE|RESUME)|^KB03 BOARD games=|^KB18 FINISH'})){
        $details.Add("$name $x")
    }
}
Confirm-KickEvidence ($all.Count -eq $cases.Count -and !($all -match 'FAIL|ASSERT|DIFF')) "PC $($cases.Count) unique test cases, no failed assertions"
$register=Get-Content -LiteralPath (Join-Path $q 'Final04/debutStore21/runtime.log') -Raw
Confirm-KickEvidence ($register.Contains('heldRefused=True afterMove=1 confirmRead=1 wrongDenied=True permissionDenied=True') -and $register.Contains('refusedAttempts=4 transient=2 prev=21 next=22 stale=True fullPayload=True')) "Exclusive handles, denied writes, exact confirmation, stale writer, one generation advance"
foreach($row in @(@('Resume04',11),@('Sibling04',13))){
    $run=$row[0]
    $a=@(Get-Content -LiteralPath (Join-Path $q "$run/audit.txt"))
    $b=(Get-Content -LiteralPath (Join-Path $q "$run/tested.sha256") -Raw).Trim()
    Confirm-KickEvidence ($b -ceq $dll -and $a.Count -eq $row[1] -and !($a -notmatch 'ok=True')) "$run $($row[1]) checks with identical assembly"
}
$meeting=Get-Content -LiteralPath (Join-Path $q 'Meeting03/audit.txt') -Raw
Confirm-KickEvidence ($meeting.Contains($dll) -and $meeting.Contains('page=Meeting') -and $meeting.Contains('page=Locker seq=22') -and $meeting.Contains('games=1 paid=480') -and $meeting.Contains('KB03 PASS debutResume')) "Recovered the interrupted QA meeting with preserved identity, test results and contract"
$compare=(Get-Content -LiteralPath (Join-Path $q 'legacy-build05.txt') -Raw).Trim()
Confirm-KickEvidence ($compare -ceq 'KB21 LEGACY PASS games=4096 turns=368099 walkoffs=107 roles=4 seats=9') $compare
if($IncludeMedia){
    foreach($take in 'Lens04','Scene05','Arm02'){
        $info=Get-Content -LiteralPath (Join-Path $q "$take/movie-check.txt") -Raw
        $hash=(Get-FileHash -LiteralPath (Join-Path $q "$take/KickAndBall-Editor.mp4")).Hash
        Confirm-KickEvidence ($info.StartsWith('PASS ') -and $info.Trim().EndsWith($hash)) "$take video hash and full decode"
    }
    $dir=Join-Path $q 'Review-Scene05'
    $files=Get-Content -LiteralPath (Join-Path $dir 'media.sha256')
    foreach($row in $files){
        $sum,$file=$row -split '  ',2
        if($file -notmatch '^[A-Za-z0-9_.-]+$' -or (Get-FileHash -LiteralPath (Join-Path $dir $file)).Hash -cne $sum){throw "Media mismatch $file"}
    }
    $watch=Get-Content -LiteralPath (Join-Path $q 'watch-check.txt')
    Confirm-KickEvidence ($files.Count -eq 10 -and $watch[-1].StartsWith('PASS ') -and @($watch -match 'play/seek=ok').Count -eq 4) 'Live local playback, paired comparison and chapter menu'
}
$out=if($IncludeMedia){'delivery.txt'}else{'pc-proof.txt'}
[IO.File]::WriteAllLines((Join-Path $q $out),[string[]](@('PASS KB21.2')+$records.ToArray()+@('','Selected lines from the isolated runtime logs')+$details.ToArray()),[Text.UTF8Encoding]::new($false))
$records
