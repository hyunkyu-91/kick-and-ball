# Run in the Rewind project. This never reads or writes a real player profile.
[CmdletBinding()]
param([Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_-]{1,40}$')][string]$Run,
    [string]$Cases='cross call21 callOut21 callHomer21 callArm21 callArmHR21 skipKick21 skipArm21 crossKick21 crossArm21 callArmOut21 callArmFly21 callFly21 callThrough21 beforeKick21 beforeArm21 pauseKick21 pauseArm21 stroke debut debutStore21 debutStudio debutReplay debutArm debutMid debutClose debutLow debutSettle debutPitch3 kb12Load grades gradeLoad coastIo compare io settle retry keys deskAfter legacy levels control pitchmodel season lockerCoast game arm middle closer tour armtour readcard seriesmodel',
    [ValidateSet('21','21.1','21.2')][string]$Version='21.2',
    [switch]$WithGraphics)
$ErrorActionPreference='Stop'
$project=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$exe=Join-Path $project "Build/Windows-KB$Version/KickAndBall.exe"
$folder=Join-Path $project "QA/KB21/$Run"
if((Test-Path -LiteralPath $folder) -or !(Test-Path -LiteralPath $exe)){throw "Check new run name or executable"}
[void][IO.Directory]::CreateDirectory($folder)
$fail=0
$hash=(Get-FileHash -LiteralPath $exe).Hash
$assembly=Join-Path (Split-Path -Parent $exe) 'KickAndBall_Data/Managed/Assembly-CSharp.dll'
$hash+'  KickAndBall.exe'|Set-Content -LiteralPath (Join-Path $folder 'tested.sha256') -Encoding ascii
(Get-FileHash -LiteralPath $assembly).Hash+'  Assembly-CSharp.dll'|Add-Content -LiteralPath (Join-Path $folder 'tested.sha256') -Encoding ascii
function Get-RecordDigest([string]$directory){
    $a=foreach($part in @('Player02','Uniform01','single-role.txt')){
        $src=Join-Path $directory $part
        if(Test-Path -LiteralPath $src){
            foreach($f in Get-ChildItem -LiteralPath $src -Recurse -File|Sort-Object Name){
                if($f.Extension -in '.json','.txt'){"$($f.Name) $((Get-FileHash -LiteralPath $f.FullName).Hash)"}
            }
        }
    }
    return $a -join ","
}
foreach($mode in $Cases.Split(" ")){
    if($mode -notmatch '^[a-zA-Z0-9]+$'){throw 'Invalid mode'}
    $qa=Join-Path $folder $mode
    if(Test-Path -LiteralPath $qa){throw 'Duplicate scenario'}
    [void][IO.Directory]::CreateDirectory($qa)
    $seed=switch($mode){
        'legacy' {Join-Path $project '../KickAndBall/QA/KB04/rallies8'}
        'gradeLoad' {Join-Path $folder 'grades'}
        'readcard' {Join-Path $folder 'tour'}
        'kb12Load' {Join-Path $project 'QA/finalCareer'}
        'debutLegacy' {Join-Path $folder 'game'}
        'debutOldNew' {Join-Path $folder 'game'}
        default {''}
    }
    if($seed){
        if(!(Test-Path -LiteralPath (Join-Path $seed 'Player02'))){throw "Missing test fixtures $seed"}
        foreach($part in @('Player02','Uniform01','single-role.txt')){
            $src=Join-Path $seed $part
            if(Test-Path -LiteralPath $src){Copy-Item -LiteralPath $src -Destination $qa -Recurse}
        }
    }
    $checkFile=$mode -in 'kb12Load','gradeLoad','readcard','debutLegacy','debutOldNew'
    if($mode -eq 'debutLegacy'){
        $rookiePath=Join-Path $folder 'debut/Rookie18'
        if(!(Test-Path -LiteralPath $rookiePath)){throw "Need debut first"}
        Copy-Item -LiteralPath $rookiePath -Destination $qa -Recurse
    }
    if($checkFile){$start=Get-RecordDigest $qa}
    $sw=[Diagnostics.Stopwatch]::StartNew()
    $log=Join-Path $qa 'runtime.log'
    $cli=@('-screen-fullscreen','0','-screen-width','486','-screen-height','864','-kbQA',('"{0}"' -f $qa),'-kb03',$mode,'-fps','30','-logFile',('"{0}"' -f $log))
    # Exercise the real graphics path for both roles and atlas validation.
    # Hidden player PNGs can be black. Review the isolated Editor recordings.
    $visual=$mode -in 'game','arm','debutStudio','debutReplay'
    if($visual){$cli+=@('-kbVisual','yes','-kbView','desktop')}
    $gui=$WithGraphics -or $visual -or $mode -in 'lockerCoast','menuedge','stroke','fence'
    $device=$mode -like 'debut*' -or $mode -in 'cross','callArm21','call21','callOut21','callHomer21','callArmHR21','skipKick21','skipArm21','crossKick21','crossArm21','callArmOut21','callArmFly21','callFly21','callThrough21','beforeKick21','beforeArm21','pauseKick21','pauseArm21','board','arm','middle','closer','armtour','defend','bullpen','contact','mix','leadbat'
    if(!$gui){
        $cli=@('-batchmode','-kbLogic','yes')+$cli
        if(!$device){$cli=@('-nographics')+$cli}
    }
    $p=Start-Process -FilePath $exe -WorkingDirectory (Split-Path -Parent $exe) -ArgumentList $cli -WindowStyle Hidden -PassThru
    $p.Id|Set-Content -LiteralPath "$qa/pid.txt"
    if(!$p.WaitForExit(370000)){throw "Time limit $mode"}
    $line=(Select-String -LiteralPath $log -Pattern 'KB03 (PASS|FAIL|ASSERT)|Exception:'|ForEach-Object{$_.Line.Substring(0,[Math]::Min(135,$_.Line.Length))}|Select-Object -First 4) -join '  '
    $unchanged=''
    if($checkFile){
        if((Get-RecordDigest $qa) -eq $start){$unchanged='digest=same'}else{$unchanged='digest=DIFF';$fail++}
    }
    if($p.ExitCode -ne 0 -or $line -notmatch "KB03 PASS $mode "){$fail++}
    "$mode $($p.ExitCode) $([Math]::Round($sw.Elapsed.TotalSeconds,1))s $unchanged $line"|Tee-Object -FilePath (Join-Path $folder 'audit.txt') -Append
}
if($fail){throw "$fail unsuccessful checks"}
