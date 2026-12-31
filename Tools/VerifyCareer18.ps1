# Restart, damage simulation and pair-slot checks on synthetic QA data only.
[CmdletBinding()]
param(
  [Parameter(Mandatory)][ValidatePattern('^[a-zA-Z0-9_-]{1,42}$')][string]$Run,
  [Parameter(Mandatory)][ValidatePattern('^[a-zA-Z0-9_-]{1,42}$')][string]$Base,
  [ValidateSet("18","20","20.1","21","21.1","21.2")][string]$Version="18"
)
$ErrorActionPreference='Stop'
$here=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$exe=Join-Path $here "Build/Windows-KB$Version/KickAndBall.exe"
$region=Join-Path $here ("QA/KB"+$Version.Split(".")[0])
$out=Join-Path $region $Run
$seed=Join-Path $region $Base
if((Test-Path -LiteralPath $out) -or !(Test-Path -LiteralPath $exe)){throw "Check unique path and player"}
$assembly=Join-Path (Split-Path -Parent $exe) 'KickAndBall_Data/Managed/Assembly-CSharp.dll'
$sha=(Get-FileHash -LiteralPath $assembly).Hash
if(!(Select-String -LiteralPath (Join-Path $seed 'tested.sha256') -SimpleMatch $sha)){throw "Seed suite must use the same build"}
[void][IO.Directory]::CreateDirectory($out)
$sha|Set-Content -LiteralPath (Join-Path $out 'tested.sha256')
$script:errors=0
function Read-RookieHistory([string]$qa) {
   $folder=Join-Path $qa 'Rookie18/Registration'
   $rows=foreach($file in Get-ChildItem -LiteralPath $folder -Filter 'pass?.json'){
       $envData=Get-Content -LiteralPath $file.FullName -Raw -Encoding UTF8|ConvertFrom-Json
       $save=$envData.payload|ConvertFrom-Json
       [pscustomobject]@{Sequence=[int]$save.seq;Save=$save;File=$file.FullName}
   }
   return $rows|Sort-Object Sequence -Descending
}
function Write-AuditLine([string]$s) {
    $s|Tee-Object -FilePath (Join-Path $out 'audit.txt') -Append
}
function Test-RestoredSession([string]$id,[string]$mode,[string]$from,[int]$missing=0){
   $dest=Join-Path $out $id
   if(Test-Path -LiteralPath $dest){throw "Never re-use QA path"}
   [void][IO.Directory]::CreateDirectory($dest)
   $orig=Join-Path $seed $from
   $before=@(Read-RookieHistory $orig)
   $blob=($before[0].Save.results|ConvertTo-Json -Compress -Depth 6)
   Copy-Item -LiteralPath (Join-Path $orig 'Rookie18') -Destination $dest -Recurse
   $saved=@(Read-RookieHistory $dest)
   if($missing -gt 0){
       for($i=0;$i -lt $missing;$i++){
           $f=(Resolve-Path -LiteralPath $saved[$i].File).Path
           $expected=[IO.Path]::GetFullPath((Join-Path $dest 'Rookie18/Registration'))
           if([IO.Path]::GetDirectoryName($f) -ne $expected -or [IO.Path]::GetFileName($f) -notmatch '^pass[01]\.json$'){throw "Target is outside temporary fixture"}
           [IO.File]::WriteAllText($f,'{"fault":"simulated interrupted write"')
       }
   }
   function Read-Digests {
       (Get-ChildItem -LiteralPath (Join-Path $dest 'Rookie18') -Recurse -File -Filter '*.json'|Sort-Object FullName|ForEach-Object{ $_.Name+(Get-FileHash -LiteralPath $_.FullName).Hash }) -join ','
   }
   $beforePlay=Read-Digests
   $log=Join-Path $dest 'runtime.log'
   $cli=@('-batchmode','-kbLogic','yes','-kbQA',('"{0}"' -f $dest),'-kb03',$mode,'-fps','30','-logFile',('"{0}"' -f $log))
   $p=Start-Process -FilePath $exe -ArgumentList $cli -WorkingDirectory (Split-Path -Parent $exe) -PassThru -WindowStyle Hidden
   if(!$p.WaitForExit(234000)){throw "Timeout at $id"}
   $valid=($p.ExitCode -eq 0 -and (Select-String -LiteralPath $log -SimpleMatch "KB03 PASS $mode "))
   $summary=(Select-String -LiteralPath $log -Pattern '^KB18 (RESUME|SWAP|FINISH)|^KB03 (FAIL|ASSERT)|Exception:'|ForEach-Object{$_.Line}|Select-Object -First 3) -join '  '
   if($valid -and $mode -in 'debutResume','debutResumeArm'){
       $after=@(Read-RookieHistory $dest)[0].Save
       $src=$before[0].Save
       $valid=$after.seed -eq $src.seed -and $after.look.name -eq $src.look.name -and $after.results.Count -eq 5
       if($Version -match '^(20|21)'){
           foreach($feature in 'female','left','face','skin','region'){
               if($src.$feature -ne $after.$feature){$valid=$false}
           }
           foreach($feature in 'hair','eyes','style','number'){
               if($src.look.$feature -ne $after.look.$feature){$valid=$false}
           }
       }
       if($src.results.Count -gt 0){
           $now=($after.results[0..($src.results.Count-1)]|ConvertTo-Json -Compress -Depth 6)
           if($blob -cne $now){$valid=$false}
       }
       if($src.club -ge 0 -and ($src.club -ne $after.club -or $src.pin -ne $after.pin)){$valid=$false}
       if($src.signing -gt 0 -and ($src.signing -ne $after.signing -or ($src.ink -join ',') -ne ($after.ink -join ','))){$valid=$false}
   }
   if($valid -and $mode -in 'debutProtect','debutProtectLive'){
       if($beforePlay -cne (Read-Digests)){$valid=$false}
       foreach($item in $saved){if([IO.File]::ReadAllText($item.File) -cne '{"fault":"simulated interrupted write"'){$valid=$false}}
   }
   if(!$valid){$script:errors++}
   Write-AuditLine "$id ok=$valid exit=$($p.ExitCode) $summary"
}
Test-RestoredSession 'third' 'debutResume' 'debutHold3'
Test-RestoredSession 'ink' 'debutResume' 'debutHoldSignature'
Test-RestoredSession 'signed' 'debutResume' 'debutHoldWelcome'
Test-RestoredSession 'live' 'debutResume' 'debutHoldRound'
Test-RestoredSession 'dual' 'debutPair' 'debut'
Test-RestoredSession 'lineup' 'debutResume' 'debutNoKick'
Test-RestoredSession 'unpaid' 'debutResume' 'debutRefuse3'
Test-RestoredSession 'pitch' 'debutResumeArm' 'debutHoldArm'
Test-RestoredSession 'shield' 'debutProtectLive' 'debutHoldRound' 2
Test-RestoredSession 'backup' 'debutRecover' 'debutSettle' 1
Test-RestoredSession 'protect' 'debutProtect' 'debutHoldWelcome' 2
if($script:errors){throw "$script:errors failed restarts"}
