# Original Unity footage on both sides, aligned to matching game events.
[CmdletBinding()]
param([Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_]+$')][string]$Take,
      [ValidatePattern('^[A-Za-z0-9_]+$')][string]$Pitch='Arm02')
$ErrorActionPreference='Stop'
$project=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$ff=(Get-ChildItem -LiteralPath (Join-Path $project '../.capture_tools/imageio_ffmpeg/binaries') -Filter 'ffmpeg*.exe'|Select-Object -First 1).FullName
Push-Location -LiteralPath $project
try{
    $folders='QA/KB20/Scene02',('QA/KB21/'+$Take)
    $logs=foreach($src in $folders){
        $log=Get-Content -LiteralPath ($src+'/editor.log') -Raw
        if(!$log.Contains('KB03 PASS debut ') -or !$log.Contains('KB EDITOR Play Mode result 0')){throw "Incomplete $src"}
        $log
    }
    $dest='QA/KB21/Review-'+$Take
    if(Test-Path -LiteralPath $dest){throw 'Existing review'}
    [void](New-Item -ItemType Directory -Path $dest)
    $file=$dest+'/KB21-Comparison.mp4'
    # Full-height portrait pairs. No synthetic in-between frames and no re-timed audio.
    $parts=@(
       @('Ready 1 0-0 0PA',-19,57,'01     전광판에 있던 3번이 1루에 섭니다'),
       @('Recap 1 2-0 1PA HomeRun',-10,44,'02     3번이 먼저, 이어서 내 선수가 홈인합니다'),
       @('Field 3 2-2 1PA Single',34,57,'03     발이 1루에 닿고 루심이 세이프를 선언합니다'),
       @('Ready 6 2-2 3PA FlyOut',0,60,'04     6회 초 2사 만루, 세 주자와 내 타석 기록'),
       @('Recap 6 2-2 3PA Ball',-8,40,'05     놓친 공의 위치와 구종, 구속을 함께 봅니다'),
       @('Field 6 2-2 3PA Double',0,48,'06     홈 뒤 주심과 2루심이 타구를 지켜봅니다'),
       @('Field 6 2-2 3PA Double',48,68,'07     2루 세이프와 함께 4대2로 바뀝니다'),
       @('Auto 6 4-2 4PA Double',-2,25,'08     2루에 남은 내 선수와 다음 타자의 결과')
    )
    $filters=@()
    $inputs=@()
    $merge=''
    $elapsed=0
    $chapters=@()
    $font='fontfile=Assets/Resources/Pretendard-ExtraBold.ttf:'
    $labels="pad=iw:ih+126:0:62:color=0x0d2037,drawbox=x=484:y=62:w=4:h=864:color=0x0d2037:t=fill,drawtext=$($font)text='KB20.1    이전':fontcolor=0xc9d6e2:fontsize=25:x=26:y=18,drawtext=$($font)text='KB21.2    수정':fontcolor=0x69f6c4:fontsize=25:x=510:y=18,drawtext=$($font)text='0.5x':fontcolor=0xc9d6e2:fontsize=20:x=w-74:y=h-40"
    $idx=0
    for($i=0;$i -lt $parts.Count;$i++){
        $part=$parts[$i]
        $stamps=@()
        $pair=''
        for($j=0;$j -lt 2;$j++){
            $m=[regex]::Match($logs[$j],'(?m)^KB ([0-9.]+) '+$part[0]+'\b')
            if(!$m.Success){throw "Missing $($part[0]) in $($folders[$j])"}
            $a=[math]::Round(30*[double]$m.Groups[1].Value)+$part[1]
            $stamps+=$a
            $stamp=($a/30.0).ToString('F6',[Globalization.CultureInfo]::InvariantCulture)
            $inputs+=@('-ss',$stamp,'-t','3','-threads','1','-i',($folders[$j]+'/KickAndBall-Editor.mp4'))
            $pair+="[$($idx):v]"
            $idx++
        }
        $filters+=$pair+"hstack=inputs=2:shortest=1,trim=end_frame=$($part[2]),setpts=2*(PTS-STARTPTS),$labels,drawtext=$($font)text='$($part[3])':fontcolor=white:fontsize=24:x=26:y=h-43[v$i]"
        $merge+="[v$i]"
        $chapters+=(@(($elapsed/15.0),$part[3])+$stamps -join [char]9)
        $elapsed+=$part[2]
    }
    $filters+=$merge+'concat=n=8:v=1:a=0,fps=30[v]'
    & $ff -v error -n -nostdin @inputs -an -filter_complex_threads 3 -filter_complex ($filters -join ';') -map '[v]' -c:v libx264 -pix_fmt yuv420p -crf 17 -threads 4 -preset fast -movflags '+faststart' $file
    if($LASTEXITCODE){throw 'Render failed'}
    $chapters|Set-Content -LiteralPath ($dest+'/chapters.tsv') -Encoding UTF8
    & $ff -nostdin -v error -xerror -i $file -f null -
    if($LASTEXITCODE){throw 'Decode failed'}
    & $ff -v error -nostdin -n -ss '11.4' -i $file -frames:v 1 -q:v 1 ($dest+'/loaded.jpg')
    & $ff -v error -nostdin -n -ss '22.34' -i $file -frames:v 1 -q:v 1 ($dest+'/decision.jpg')
    & $ff -v error -nostdin -n -ss '0.68' -i $file -frames:v 1 -q:v 1 ($dest+'/broadcast.jpg')
    & $ff -v error -nostdin -n -ss '5.96' -i $file -frames:v 1 -q:v 1 ($dest+'/home.jpg')
    & $ff -v error -nostdin -n -ss '15.81' -i $file -frames:v 1 -q:v 1 ($dest+'/roll.jpg')
    & $ff -v error -nostdin -n -ss '25.48' -i $file -frames:v 1 -q:v 1 ($dest+'/next.jpg')
    $clip=$dest+'/KB21-Play.mp4'
    & $ff -v error -nostdin -n -ss '85.56' -i ($folders[1]+'/KickAndBall-Editor.mp4') -c:v libx264 -pix_fmt yuv420p -threads 4 -crf 17 -preset fast -c:a aac -b:a 128k -movflags '+faststart' $clip
    if($LASTEXITCODE){throw 'Clip failed'}
    & $ff -v error -nostdin -xerror -i $clip -f null -
    if($LASTEXITCODE){throw 'Clip decode failed'}
    $armRoot='QA/KB21/'+$Pitch
    $pitchLog=Get-Content -LiteralPath ($armRoot+'/editor.log') -Raw
    if(!$pitchLog.Contains('KB03 PASS debutArm ') -or !$pitchLog.Contains('KB EDITOR Play Mode result 0')){throw "Incomplete $armRoot"}
    $clip=$dest+'/KB21-Pitch.mp4'
    & $ff -v error -nostdin -n -ss '80.25' -i ($armRoot+'/KickAndBall-Editor.mp4') -c:v libx264 -pix_fmt yuv420p -threads 4 -crf 17 -preset fast -c:a aac -b:a 128k -movflags '+faststart' $clip
    if($LASTEXITCODE){throw 'Pitch clip failed'}
    & $ff -v error -nostdin -xerror -i $clip -f null -
    if($LASTEXITCODE){throw 'Pitch clip decode failed'}
    $hashes=Get-ChildItem -LiteralPath $dest -File|Sort-Object Name|ForEach-Object { (Get-FileHash -LiteralPath $_.FullName).Hash+'  '+$_.Name }
    $hashes|Set-Content -LiteralPath ($dest+'/media.sha256') -Encoding ascii
    Get-ChildItem -LiteralPath $dest|Select-Object Name,Length
}finally{Pop-Location}
