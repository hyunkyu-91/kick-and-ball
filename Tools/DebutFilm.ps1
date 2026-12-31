# The highlight is a straight cut of the two recorded player runs.
# Each source frame and each audio sample keeps its original speed.
[CmdletBinding()]
param([ValidatePattern('^[a-zA-Z0-9_]+$')][string]$Batter="Story03",
      [ValidatePattern('^[a-zA-Z0-9_]+$')][string]$Pitcher="Pitch03")
$ErrorActionPreference="Stop"
$root=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$qa=Join-Path $root 'QA/KB18'
$bin=(Get-ChildItem -LiteralPath (Join-Path $root '../.capture_tools/imageio_ffmpeg/binaries') -Filter "ffmpeg*.exe"|Select-Object -First 1).FullName
$file=Join-Path $qa 'KB18-Preview.mp4'
if(Test-Path -LiteralPath $file){throw 'Keep the existing highlight'}
$parts=@()
$movie=@()
$filters=@()
$totals=@()
$exports=@()
function Find-Time([string]$from,[string]$pattern) {
    $hit=[Regex]::Match($from,'(?m)^'+$pattern)
    if(!$hit.Success){throw "Missing cue $pattern"}
    return [double]::Parse($hit.Groups[1].Value,[Globalization.CultureInfo]::InvariantCulture)
}
$i=0
foreach($folder in $Batter,$Pitcher){
    $dir=Join-Path $qa $folder
    $log=[IO.File]::ReadAllText((Join-Path $dir 'editor.log'))
    if($log -notmatch 'KB03 PASS debut' -or $log -notmatch 'KB EDITOR Play Mode result 0' -or $log -match 'KB03 ASSERT|KB03 FAIL'){throw "Failed QA $folder"}
    $film=(Resolve-Path -LiteralPath (Join-Path $dir 'KickAndBall-Editor.mp4')).Path
    $movie+=@('-i',$film)
    $scene=@{Rewind=0.0}
    foreach($word in 'Title','Create','Pass','Brief','KickLesson','PitchLesson','Choose','Test','Report','Draft','Market','Offer','Signature','Welcome','Meeting','Locker','Tunnel','Lineup','Career','Ledger'){
        $scene[$word]=Find-Time $log ("KB18 SCENE ([0-9.]+) "+$word+"\b")
    }
    $scene['Final']=Find-Time $log 'KB ([0-9.]+) Final 9 '
    $who=@('지우','서하')[$i]
    $exportName=$who+'.jpg'
    $pic=Join-Path $qa $exportName
    if(Test-Path -LiteralPath $pic){throw "Existing still $pic"}
    $ts=($scene.Lineup+1.23).ToString('F2',[Globalization.CultureInfo]::InvariantCulture)
    & $bin -v error -nostdin -n -ss $ts -i $film -an -frames:v 1 -q:v 1 $pic
    if($LASTEXITCODE){throw 'Poster capture failed'}
    $marks=@(0)
    foreach($step in 'Create','KickLesson','Choose','Report','Market','Signature','Meeting','Lineup','Final'){
       $marks+=[Math]::Round($scene[$step]+.19,2)
    }
    $exports+=[pscustomobject]@{ name=$who;poster=$exportName;file="$folder/KickAndBall-Editor.mp4";at=$marks }
    if($i -eq 0){
        $scene['Drive']=Find-Time $log 'KB ([0-9.]+) Impact [^\r\n]+ HomeRun'
        $scene['Double']=Find-Time $log 'KB ([0-9.]+) Field [^\r\n]+ Double'
        $plan=@(
        @('Rewind',1.5,3.0),@('Title',.31,1.08),@('Create',1.27,3.62),
        @('KickLesson',.55,2.2),@('Choose',.34,1.02),@('Report',.42,1.65),
        @('Draft',.7,2.33),@('Market',.35,1.50),@('Offer',.34,1.91),
        @('Signature',.78,1.47),@('Welcome',.44,1.46),@('Meeting',.37,1.53),
        @('Tunnel',.89,1.38),@('Lineup',.4,1.55),@('Drive',-1.94,7.18),
        @('Double',.04,2.68),@('Final',.35,1.92))
    }else{
        $scene['Strikeout']=Find-Time $log 'KB ([0-9.]+) Recap [^\r\n]+ Strikeout'
        $plan=@(
        @('Choose',.32,1.03),@('Test',.36,2.08),@('Offer',.50,1.76),
        @('Meeting',.29,1.54),@('Lineup',.34,1.61),@('Career',.08,4.1),
        @('Strikeout',-1.5,2.62),@('Final',.39,1.94),@('Ledger',.31,1.47))
    }
    $selected=@()
    $last=-1
    $total=0
    foreach($c in $plan){
        $start=[int][Math]::Round(($scene[$c[0]]+$c[1])*30)
        $count=[int][Math]::Round($c[2]*30)
        if($start -le $last -or $count -lt 1){throw "clashing intervals $start $last"}
        $last=$start+$count-1
        $selected+="between(n,$start,$last)"
        $parts+=[pscustomobject]@{source=$folder;scene=$c[0];frame=$start;count=$count}
        $total+=$count
    }
    $totals+=$total
    $pick=($selected -join '+')
    $filters+="[$i`:v]select='$pick',setpts=N/(30*TB),setsar=1[v$i]"
    $filters+="[$i`:a]aresample=48000,asetnsamples=n=1600:p=1,aselect='$pick',asetpts=N/SR/TB[a$i]"
    $i++
}
$filters+='[v0][a0][v1][a1]concat=n=2:v=1:a=1[v][a]'
$all=($filters -join ';')
& $bin -hide_banner -nostdin -loglevel error -n @movie -filter_complex $all -map '[v]' -map '[a]' -c:v libx264 -profile:v main -preset veryfast -threads 3 -crf 17 -pix_fmt yuv420p -c:a aac -b:a 128k -ar 48000 -movflags +faststart $file
if($LASTEXITCODE){throw 'video assembly failed'}
& $bin -v error -xerror -i $file -f null -
if($LASTEXITCODE){throw 'preview decode failed'}
$parts|Export-Csv -LiteralPath (Join-Path $qa 'chapters.csv') -NoTypeInformation -Encoding utf8
$exports|ConvertTo-Json -Depth 4|Set-Content -LiteralPath (Join-Path $qa 'timings.json') -Encoding utf8
"Expected frames $($totals[0]+$totals[1]) size $((Get-Item -LiteralPath $file).Length)"
