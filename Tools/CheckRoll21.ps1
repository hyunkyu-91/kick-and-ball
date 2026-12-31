# Decode the whole QA take, check the number of presented frames and index the source.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9]+$')][string]$Take
)
$ErrorActionPreference='Stop'
$base=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../QA/KB21')).Path
$root=(Resolve-Path -LiteralPath (Join-Path $base $Take)).Path
if((Split-Path -Parent $root) -cne $base){throw 'Invalid take'}
$ff=(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot '../../.capture_tools/imageio_ffmpeg/binaries') -Filter 'ffmpeg*.exe'|Select-Object -First 1).FullName
$movie=(Resolve-Path -LiteralPath (Join-Path $root 'KickAndBall-Editor.mp4')).Path
$log=Get-Content -LiteralPath (Join-Path $root 'editor.log') -Raw
$m=[regex]::Match($log,'(?m)^KB03 PASS (\S+).*frames=(\d+)')
if(!$m.Success -or !$log.Contains('KB EDITOR Play Mode result 0') -or $log -match '(?m)^KB03 (FAIL|ASSERT)|error CS\d+'){throw "Failed take $Take"}
# The final control tick stops capture. It has no associated presentation.
$expected=[int]$m.Groups[2].Value-1
$v=& $ff -v error -nostdin -xerror -progress pipe:1 -i $movie -map 0:v:0 -map 0:a:0 -threads 2 -f null -
if($LASTEXITCODE -ne 0 -or $v[-1] -ne 'progress=end'){throw "decode error $Take"}
$decoded=[int](($v|Where-Object { $_.StartsWith('frame=') }|Select-Object -Last 1).Split('=')[1])
if($expected -ne $decoded){throw "Frames $Take $expected/$decoded"}
$f=(Get-Item -LiteralPath $movie)
$h=(Get-FileHash -LiteralPath $movie).Hash
$hz=[int](Get-Content -LiteralPath (Join-Path $root 'fps.txt') -Raw)
$info="PASS "+$m.Groups[1].Value+" frames=$decoded fps=$hz audio=present bytes=$($f.Length) seconds="+([math]::Round($decoded/$hz,3))+" sha256=$h"
$info|Set-Content -LiteralPath (Join-Path $root 'movie-check.txt') -Encoding ascii
"$Take $info"
