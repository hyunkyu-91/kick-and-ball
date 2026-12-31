$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$dir=Join-Path $root 'QA/KB09'
$sdk='C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Data\PlaybackEngines\AndroidPlayer'
$java=Join-Path $sdk 'OpenJDK\bin\java.exe'
$tools=Join-Path $sdk 'SDK\build-tools\36.0.0'
$file=Join-Path $root 'Build/Android/KickAndBall.apk'
$sign=& $java -jar "$tools/lib/apksigner.jar" verify --verbose --print-certs $file
if($LASTEXITCODE){throw 'Signature failure'}
$previous=Join-Path $root 'Release/0.7.0/KickAndBall.apk'
$compat=@()
if(Test-Path $previous){
    $older=& $java -jar "$tools/lib/apksigner.jar" verify --print-certs $previous
    if($LASTEXITCODE -or !(($sign -match 'certificate SHA-256 digest') -eq ($older -match 'certificate SHA-256 digest')[0])){throw 'Previous version certificate mismatch'}
    $compat+='Same signer as 0.7.0'
}
Push-Location -LiteralPath (Split-Path $file)
try {
$manifest=& "$tools/aapt.exe" dump badging 'KickAndBall.apk'
if($LASTEXITCODE -or !($manifest -match "name='kr.mintpark.kickandball'") -or !($manifest -match "arm64-v8a")){throw 'APK manifest or architecture check failed'}
$xml=& "$tools/aapt.exe" dump xmltree 'KickAndBall.apk' AndroidManifest.xml
}finally{Pop-Location}
$rows=$xml|Where-Object {$_ -match 'screenOrientation'}
if(!($rows -match '0x1$')){throw 'Portrait orientation missing'}
if(!($manifest -match "versionCode='800' versionName='0.8.0'")){throw 'Not KB09'}
if(!($manifest -match 'android.permission.VIBRATE')){throw 'No vibration permission'}
$zip=[IO.Compression.ZipFile]::OpenRead($file)
try{
    $found=$false
    foreach($e in $zip.Entries|Where-Object FullName -Match '^classes\d*\.dex$'){
        $d=[IO.StreamReader]::new($e.Open(),[Text.Encoding]::ASCII)
        try{$dex=$d.ReadToEnd()}finally{$d.Dispose()}
        if(!$dex.Contains('Lkr/mintpark/kickandball/KickPulse;')){continue}
        foreach($token in 'prepare','play','cancel','createWaveform','createOneShot','getDefaultVibrator','createForUsage','Landroid/os/VibrationEffect;'){
            if(!$dex.Contains($token)){throw "Missing Android code: $token"}
        }
        $compat+="DEX symbols present in $($e.FullName) - KickPulse, waveform, default vibrator and vibration attributes"
        $found=$true
    }
    if(!$found){throw 'Game haptics plugin missing'}
    if(!$zip.GetEntry('lib/arm64-v8a/libil2cpp.so')){throw 'IL2CPP missing'}
}finally{$zip.Dispose()}
$log=@($sign)+@($manifest|Where-Object {$_ -match 'package:|^application-label:|^native-code:|^sdkVersion:|^targetSdkVersion:|^uses-permission:|^uses-feature.*portrait'})+@($rows)+@($compat)+@((Get-FileHash -LiteralPath $file).Hash)
$log | Tee-Object -FilePath "$dir/apk.txt"
