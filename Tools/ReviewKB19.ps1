# Match Unity scene entry frames for both takes. Half speed. No interpolated art.
[CmdletBinding()]
param([Parameter(Mandatory)][ValidatePattern('^\w+$')][string]$Take)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$ff=(Get-ChildItem -LiteralPath (Join-Path $root '../.capture_tools/imageio_ffmpeg/binaries') -Filter 'ffmpeg*.exe'|Select-Object -First 1).FullName
Push-Location $root
try{
    $folders='QA/KB18/Story03',('QA/KB19/'+$Take)
    $logs=foreach($src in $folders){
        $log=[IO.File]::ReadAllText((Resolve-Path "$src/editor.log"))
        if(!$log.Contains('KB03 PASS debut ') -or !$log.Contains('KB EDITOR Play Mode result 0')){throw "Incomplete $src"}
        $log
    }
    $export=$folders[1]+'/Replay'
    [void][IO.Directory]::CreateDirectory((Join-Path $root $export))
    $output=$export+'/KB19-Compare.mp4'
    if (Test-Path $output){throw 'Existing film'}
    $parts=@(@('Field 5 2-2 2PA FlyOut',0,64,'5회   ·   1루 커버'),@('Field 3 2-2 1PA Single',0,85,'3회   ·   수비 분담과 1루 통과'),@('Field 6 2-2 3PA Double',35,59,'6회   ·   2루 슬라이딩'),@('Impact 1 0-0 0PA HomeRun',0,65,'홈런'),@('Create',58,52,'신인 등록'))
    $filters=@()
    $inputs=@()
    $merge=''
    $dur=0
    $chapters=@()
    $font='fontfile=Assets/Resources/Pretendard-ExtraBold.ttf:'
    $labels="pad=iw:ih+110:0:62:color=0x10233a,drawtext=$($font)text='KB18    이전':fontcolor=0xc6d5e4:fontsize=27:x=28:y=18,drawtext=$($font)text='KB19    수정':fontcolor=0x61f6cf:fontsize=27:x=514:y=18,drawtext=$($font)text='0.5x':fontcolor=0xc6d5e4:fontsize=22:x=w-84:y=h-35"
    $idx=0
    for($i=0;$i -lt $parts.Count;$i++){
        $part=$parts[$i]
        $stamps=@()
        $pair=''
        for($j=0;$j -lt 2;$j++){
            $m=[regex]::Match($logs[$j],'(?m)^KB(?:18 SCENE)? ([0-9.]+) '+$part[0]+'\b')
            if(!$m.Success){throw "Missing $($part[0])"}
            $a=[math]::Round(30*[double]$m.Groups[1].Value)+$part[1]
            $stamps+=$a
            $stamp=($a/30.0).ToString('F6',[Globalization.CultureInfo]::InvariantCulture)
            $inputs+=@('-ss',$stamp,'-t','4','-threads','1','-i',($folders[$j]+'/KickAndBall-Editor.mp4'))
            $pair+="[$($idx):v]"
            $idx++
        }
        $filters+=$pair+"hstack=inputs=2:shortest=1,trim=end_frame=$($part[2]),setpts=2*(PTS-STARTPTS),$labels,drawtext=$($font)text='$($part[3])':fontcolor=white:fontsize=23:x=30:y=h-36[v$i]"
        $merge+="[v$i]"
        $chapters+=(@(($dur/15.0),$part[3])+$stamps -join [char]9)
        $dur+=$part[2]
    }
    $filters+=$merge+'concat=n=5:v=1:a=0,fps=30[v]'
    & $ff -v error -n -nostdin @inputs -an -filter_complex ($filters -join ';') -map '[v]' -c:v libx264 -pix_fmt yuv420p -crf 16 -threads 5 -preset fast -movflags '+faststart' $output
    if($LASTEXITCODE){throw 'Failed comparison'}
    $chapters|Set-Content -LiteralPath ($export+"/replay.tsv") -Encoding UTF8
    & $ff -nostdin -v error -xerror -i $output -f null -
    if($LASTEXITCODE){throw 'Decode error'}
    foreach($st in @(@(.86,'Start'),@(1.96,'Cover'),@(8.23,'First'),@(15.85,'Impact'))){
        & $ff -v error -n -nostdin -ss $st[0] -i $output -frames:v 1 -q:v 1 "$export/$($st[1]).jpg"
        if($LASTEXITCODE){throw 'Failed frame extraction'}
    }
    Get-Item $output|Select-Object Length
}finally{Pop-Location}
