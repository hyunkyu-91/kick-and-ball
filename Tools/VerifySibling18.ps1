# Re-open an independently written rookie B with simulated damage to A.
# Only uses throwaway copies from VerifyCareer18.ps1, never a live profile.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_-]{1,32}$')][string]$Run,
    [ValidatePattern('^[A-Za-z0-9_-]{1,32}$')][string]$Base='Resets05',
    [ValidateSet('18','20','20.1','21','21.1','21.2')][string]$Version='18'
)
$ErrorActionPreference='Stop'
$project=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$qa=Join-Path $project ("QA/KB"+$Version.Split(".")[0])
$source=Join-Path $qa $Base
$folder=Join-Path $qa $Run
$binaries=Join-Path $project "Build/Windows-KB$Version"
$dll=(Get-FileHash -LiteralPath (Join-Path $binaries 'KickAndBall_Data/Managed/Assembly-CSharp.dll')).Hash
if($dll -cne (Get-Content -LiteralPath (Join-Path $source 'tested.sha256') -Raw).Trim()){throw 'Version mismatch'}
if(!(Select-String -LiteralPath (Join-Path $source 'audit.txt') -SimpleMatch 'shield ok=True')){throw 'Missing completed shield run'}
if(Test-Path -LiteralPath $folder){throw 'Use a new run folder'}
[void](New-Item -ItemType Directory -Path $folder)
$dll|Set-Content -LiteralPath (Join-Path $folder 'tested.sha256')
$evidence=Join-Path $folder 'audit.txt'
function Assert-Slot([bool]$check,[string]$text){
    "ok=$check $text"|Tee-Object -FilePath $evidence -Append
    if(!$check){throw $text}
}
function Compare-Input([string]$inputDir) {
    $files=Get-ChildItem -LiteralPath $inputDir -Recurse -File|Sort-Object FullName
    ($files|ForEach-Object{[IO.Path]::GetRelativePath($inputDir,$_.FullName)+' '+(Get-FileHash -LiteralPath $_.FullName).Hash}) -join ';'
}
function Read-LastRecord([string]$path,[string]$pattern) {
    $all=Get-ChildItem -LiteralPath $path -Filter $pattern -File|ForEach-Object{
        $record=Get-Content -LiteralPath $_.FullName -Encoding UTF8 -Raw|ConvertFrom-Json
        if($record.payload){$record.payload|ConvertFrom-Json}else{$record.data|ConvertFrom-Json}
    }
    $all|Sort-Object -Property @{Expression={[int]$_.seq};Descending=$true},@{Expression={[int]$_.revision};Descending=$true}|Select-Object -First 1
}
foreach($slot in 'Rookie18','Rookie18B'){
    $from=(Resolve-Path -LiteralPath (Join-Path $source ('shield/'+$slot))).Path
    Copy-Item -LiteralPath $from -Destination $folder -Recurse
    Assert-Slot ((Compare-Input $from) -ceq (Compare-Input (Join-Path $folder $slot))) "$slot copied byte-for-byte"
}
$a=Join-Path $folder 'Rookie18'
$b=Join-Path $folder 'Rookie18B'
$damage=@(Get-ChildItem -LiteralPath (Join-Path $a 'Registration') -File -Filter 'pass?.json')
Assert-Slot ($damage.Count -eq 2 -and @($damage | Where-Object {[IO.File]::ReadAllText($_.FullName) -cne '{"fault":"simulated interrupted write"'}).Count -eq 0) 'A both generations contain known truncated test input'
$history=@(Get-ChildItem -LiteralPath (Join-Path $a 'Running05') -File -Filter 'field?.json'|ForEach-Object {
    $packet=Get-Content -LiteralPath $_.FullName -Raw -Encoding UTF8|ConvertFrom-Json
    $packet.payload|ConvertFrom-Json
}|Sort-Object generation)
Assert-Slot ($history.Count -eq 2 -and $history[1].generation -gt $history[0].generation -and $history[1].tape.Length -gt 0 -and $history[1].tag -and $history[1].tag -ceq $history[0].tag) 'A live journal has two entries with one tag and nonempty tape'
$before=Compare-Input $a
$opening=Read-LastRecord (Join-Path $b 'Registration') 'pass?.json'
Assert-Slot ($opening.seq -eq 1 -and $opening.seed -eq 18032 -and $opening.club -eq -1) 'B independent creation seq=1 seed=18032 club=-1'
# Copy-Item retains the source modification times which determine the most recent player.
$log=Join-Path $folder 'runtime.log'
$arguments=@('-batchmode','-kbLogic','yes','-kbQA',('"{0}"' -f $folder),'-kb03','debutResume','-fps','30','-logFile',('"{0}"' -f $log))
$p=Start-Process -FilePath (Join-Path $binaries 'KickAndBall.exe') -ArgumentList $arguments -WorkingDirectory $binaries -PassThru -WindowStyle Hidden
if(!$p.WaitForExit(234000)){throw 'Timeout'}
Assert-Slot ($p.ExitCode -eq 0 -and !!(Select-String -LiteralPath $log -SimpleMatch 'KB03 PASS debutResume ')) 'Fresh process reached end of debut'
Assert-Slot ($before -ceq (Compare-Input $a)) 'A all files unchanged, including damaged registration and live match journal'
$end=Read-LastRecord (Join-Path $b 'Registration') 'pass?.json'
$score=Read-LastRecord (Join-Path $b 'Player02') 'wings?.json'
$generations=@(Get-ChildItem -LiteralPath (Join-Path $b 'Registration') -Filter 'pass?.json' -File|ForEach-Object {
    $packet=Get-Content -LiteralPath $_.FullName -Raw -Encoding UTF8|ConvertFrom-Json
    $packet.payload|ConvertFrom-Json
}|Sort-Object seq)
Assert-Slot ($generations.Count -eq 2 -and $generations[1].seq -eq (1+$generations[0].seq) -and $generations[0].seq -gt $opening.seq -and $generations[1].seed -eq $generations[0].seed) "B two consecutive versions after opening $($generations[0].seq) $($generations[1].seq)"
Assert-Slot ($end.seed -eq $opening.seed -and $end.results.Count -eq 5 -and $end.signing -gt 0 -and $end.club -eq 5 -and $end.ink.Length -gt 1) 'B same seed, five results, signed contract and signature'
Assert-Slot ($score.games -eq 1 -and $score.pitchGames -eq 0 -and $score.xp -gt 0 -and $score.sealedGame -and $score.revision -eq 1) "B first game persisted, XP=$($score.xp)"
$regBefore=Compare-Input $b
$log2=Join-Path $folder 'after.log'
$arguments[-1]='"{0}"' -f $log2
$p=Start-Process -FilePath (Join-Path $binaries 'KickAndBall.exe') -ArgumentList $arguments -WorkingDirectory $binaries -PassThru -WindowStyle Hidden
if(!$p.WaitForExit(234000)){throw 'Timeout in final reopen'}
Assert-Slot ($p.ExitCode -eq 0 -and !!(Select-String -LiteralPath $log2 -SimpleMatch 'KB03 PASS debutResume ') -and !!(Select-String -LiteralPath $log2 -Pattern '^KB18 RESUME page=Career tests=5 club=5 .*signed=True settled=False games=1 resume=False')) 'Relaunch selected B and loaded its saved first game in the normal game reader'
Assert-Slot ($before -ceq (Compare-Input $a) -and $regBefore -ceq (Compare-Input $b)) 'Reopening the contract did not write to either player'
$outside=@(Get-ChildItem -LiteralPath $folder -Recurse -Filter '*.json' -File|Where-Object{!$_.FullName.StartsWith($a+'\') -and !$_.FullName.StartsWith($b+'\')})
Assert-Slot ($outside.Count -eq 0) 'No third profile JSON in isolated test directory'
