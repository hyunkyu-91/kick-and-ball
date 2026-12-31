param([ValidateSet('Windows','Android','Web')][string]$Target='Windows',[string]$Label='local',
[string]$Editor='C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe',
[string]$Stage='C:\DevTools\KickballBuild\KickAndBall-KB01')
$ErrorActionPreference='Stop'
if($Label -notmatch '^[a-zA-Z0-9_-]+$'){throw 'Invalid build label'}
$root=Split-Path $PSScriptRoot
if(!(Test-Path -LiteralPath $Editor)){throw 'Unity 6000.6.12f1 required'}
$log=Join-Path $root "QA\KB09\$Label.log"
New-Item -ItemType Directory -Force -Path (Split-Path $log) | Out-Null
$project=$root
$targetName='Win64'
if($Target -eq 'Android' -or $Target -eq 'Web'){
    $targetName=if($Target -eq 'Android'){'Android'}else{'WebGL'}
    if($Target -eq 'Web' -and !$PSBoundParameters.ContainsKey('Stage')){$Stage='C:\DevTools\KickballBuild\KickAndBall-KB03-Web'}
    $project=[IO.Path]::GetFullPath($Stage)
    if($project -match '[^\x00-\x7F]' -or $project -eq $root){throw 'Use a separate ASCII Android build directory'}
    $marker=Join-Path $project '.kickandball-01'
    if(!(Test-Path -LiteralPath $project)){
        New-Item -ItemType Directory -Path $project | Out-Null
        Set-Content -LiteralPath $marker -Value $root
    }
    if(!(Test-Path -LiteralPath $marker) -or (Get-Content -LiteralPath $marker -Raw).Trim() -ne $root){throw 'Use an empty new staging directory'}
    $android=Join-Path (Split-Path $Editor) 'Data\PlaybackEngines\AndroidPlayer'
    $env:JAVA_HOME=Join-Path $android 'OpenJDK'
    $env:ANDROID_HOME=Join-Path $android 'SDK'
    $env:ANDROID_SDK_ROOT=$env:ANDROID_HOME
    $env:ANDROID_NDK_ROOT=Join-Path $android 'NDK'
    $env:TEMP=$env:TMP=(New-Item -ItemType Directory -Path (Join-Path $project 'BuildTemp') -Force).FullName
    $env:JAVA_TOOL_OPTIONS="-Djava.io.tmpdir=$env:TEMP -Dfile.encoding=UTF-8"
    $env:GRADLE_OPTS="-Dorg.gradle.daemon=false -Djava.io.tmpdir=$env:TEMP"
    foreach($name in 'Assets','Packages','ProjectSettings'){
        $src=Join-Path $root $name
        foreach($file in Get-ChildItem -LiteralPath $src -Recurse -File){
            $targetPath=Join-Path $project ([IO.Path]::GetRelativePath($root,$file.FullName))
            if((Test-Path -LiteralPath $targetPath) -and (Get-FileHash -LiteralPath $targetPath).Hash -eq (Get-FileHash -LiteralPath $file.FullName).Hash){continue}
            New-Item -ItemType Directory -Force -Path (Split-Path $targetPath) | Out-Null
            Copy-Item -LiteralPath $file.FullName -Destination $targetPath -Force
        }
    }
}
if(Test-Path -LiteralPath "$project/Temp/UnityLockfile"){
    # Batch-mode script errors can leave the file on disk after Unity exits.
    # Test ownership without removing anyone's lock. Unity acquires the real
    # project lock again when it starts.
    try{$probe=[IO.File]::Open("$project/Temp/UnityLockfile",'Open','Read','None');$probe.Dispose()}
    catch{throw 'Unity is already working on this project'}
}
$flags=@('-batchmode','-nographics','-quit','-projectPath',('"'+$project+'"'),'-buildTarget',$targetName,'-logFile',('"'+$log+'"'),'-executeMethod',"KBBuild.$Target")
$worker=Start-Process -FilePath $Editor -ArgumentList $flags -PassThru -WindowStyle Hidden
$worker.WaitForExit()
if($worker.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -Pattern 'KICK BUILD OK' -Quiet)){
    Select-String -LiteralPath $log -Pattern 'error CS|error:|Exception|FAILURE:|What went wrong|^Error|^BuildFailed' | Select-Object -Last 12
    throw "Build failed. See $log"
}
if($Target -eq 'Android'){
    New-Item -ItemType Directory -Force -Path "$root/Build/Android" | Out-Null
    Copy-Item -LiteralPath "$project/Build/Android/KickAndBall.apk" -Destination "$root/Build/Android/KickAndBall.apk" -Force
}
if($Target -eq 'Web'){
    $dest=New-Item -ItemType Directory -Force -Path "$root/Build/KickWeb"
    Copy-Item -Path "$project/Build/KickWeb/*" -Destination $dest -Recurse -Force
}
Write-Output "KB09 $Target build OK"
