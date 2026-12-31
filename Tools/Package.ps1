param([string]$Version="0.8.0")
$ErrorActionPreference="Stop"
$root=Split-Path $PSScriptRoot
$dest=Join-Path $root ('Release/'+$Version)
if($Version -notmatch '^\d+\.\d+\.\d+(-[a-zA-Z0-9]+)?$'){throw 'Invalid release name'}
$proof=@(
  '검수.md','개선근거.md','rules.txt','rally.txt','apk.txt','cuts9.txt','session9-complete.txt','session7.txt','media.txt','sizes.txt','arcs9.txt',
  'filmHodu9/sync.txt','filmBend9/sync.txt','filmHodu9/render-check.txt','filmBend9/render-check.txt',
  'alt9/pitchmodel.csv','tempo9/role-times.csv','paths4/arcs.csv','arc9/arcs.csv','move9/motion.csv','rest8/rest.csv','rest9/rest.csv',
  'rest8/runtime-restprobe.log','rest9/runtime-rest.log','limits9/runtime-keys.log','holdarm9/runtime-seedarm.log',
  'webArm9/web.log','webArm9/firstRoll.png','webArm9/afterRoll.png','webArm9/rejoin.png','webArm9/secondReady.png','webArm9/restoredAgain.png',
  'webTour9/web.log','webTour9/kick-events.json','webTour9/kick1640.png','webTour9/kick3450.png','webTour9/kick6950.png','webTour9/retry.png',
  'webTap9/web.log','webTap9/kick-events.json','webTap9/secondTry.png','webTap9/grip.png','webTap9/after280.png','webTap9/after1340.png','webTap9/after3500.png','webTap9/after6430.png',
  'webHook9/web.log','webHook9/kick-events.json','webHook9/after280.png','webHook9/after3500.png','webHook9/after6430.png',
  'arm9/aim3.png','arm9/armTrain.png','arm9/final.png','game9/redoResult.png','game9/final.png','short9/after0.png','short9/after1.png','short9/after2.png','short9/after3.png',
  'meter9/continuous.png','meter9/restart.png','meter9/boost.png','meter9/boostAfter.png','align9/foul0.png','align9/foul1.png',
  'label9/detail0.png','label9/detail1.png','label9/detail2.png','label9/detail3.png',
  'filmHodu9/finish2.png','filmBend9/finish1.png','filmHodu9/storyAgain.png','filmBend9/storyAgain.png','match-sheet.png','arm-sheet.png'
) | ForEach-Object { 'QA/KB09/'+$_ }
$published=@(
  'Build/Android/KickAndBall.apk','Build/KickAndBall.html','Build/KickAndBall.mp4','Build/KickAndBall-mobile.mp4',
  'Build/HomeRun.mp4','Build/HomeRun-mobile.mp4','Build/Armlast.mp4','Build/Armlast-mobile.mp4',
  'Build/Review.png','Build/ThreeCuts.png','Build/Impact.gif','플레이_안내.md','QA/KB09/검수.md','QA/KB09/개선근거.md'
)
$preflight=Test-Path -LiteralPath $dest
if($preflight){
    $listed=@(Get-ChildItem -LiteralPath $dest -Force)
    if($listed.Count -ne 1 -or $listed[0].Name -ne 'KickAndBall.apk' -or
        (Get-FileHash -LiteralPath $listed[0].FullName).Hash -ne (Get-FileHash -LiteralPath (Join-Path $root 'Build/Android/KickAndBall.apk')).Hash){
        throw 'Preserve the existing release'
    }
}
foreach($file in $proof+$published+@('Build/Windows/KickAndBall.exe','다음_작업.md')){
    if(!(Test-Path -LiteralPath (Join-Path $root $file) -PathType Leaf)){throw "Missing file $file"}
}
if(!$preflight){New-Item -ItemType Directory -Path $dest | Out-Null}
function Write-KickArchive([string]$archive,[string[]]$files){
    $out=Join-Path $dest $archive
    if(Test-Path -LiteralPath $out){throw "New archive expected: $out"}
    $pack=[System.IO.Compression.ZipFile]::Open($out,'Create')
    $entries=@{}
    try{
        foreach($item in $files){
            foreach($file in Get-ChildItem -File -LiteralPath (Join-Path $root $item) -Recurse){
                $key=[IO.Path]::GetRelativePath($root,$file.FullName).Replace('\','/')
                if($key -eq "Tools/plates.cjs"){continue}
                if($archive -eq 'KickAndBall-Windows.zip' -and $key.StartsWith("Build/Windows/")){$key=$key.Substring(14)}
                $entries[$key]=(Get-FileHash -LiteralPath $file.FullName).Hash
                [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($pack,$file.FullName,$key,'Fastest') | Out-Null
            }
        }
    }finally{$pack.Dispose()}
    $test=[System.IO.Compression.ZipFile]::OpenRead($out)
    try{
        if($entries.Count -ne $test.Entries.Count){throw 'File count mismatch'}
        foreach($e in $test.Entries){
            $s=$e.Open()
            try{if((Get-FileHash -InputStream $s).Hash -ne $entries[$e.FullName]){throw ('Hash mismatch '+$e.FullName)}}finally{$s.Dispose()}
        }
        "$archive verified " + $test.Entries.Count
    }finally{$test.Dispose()}
}
Write-KickArchive "KickAndBall-Windows.zip" @("Build/Windows","플레이_안내.md")
Write-KickArchive "KickAndBall-Unity.zip" (@("Assets","ProjectSettings","Packages","Tools","플레이_안내.md","다음_작업.md")+$proof)
foreach($file in $published){
    if($preflight -and $file -eq 'Build/Android/KickAndBall.apk'){continue}
    Copy-Item -LiteralPath (Join-Path $root $file) -Destination $dest
}
Get-ChildItem -LiteralPath $dest -File |Sort-Object Name|Get-FileHash | ForEach-Object { $_.Hash+"  "+(Split-Path $_.Path -Leaf) } | Set-Content -Encoding utf8 (Join-Path $dest 'SHA256SUMS.txt')
Get-ChildItem -LiteralPath $dest|Select-Object Name,Length
