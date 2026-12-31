using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

class KBImport : AssetPostprocessor {
    public override uint GetVersion()=>9;
    void OnPreprocessModel(){
        if(assetPath!="Assets/Resources/Wind/Seabird.fbx"&&assetPath!="Assets/Resources/Wind/DiamondSD.fbx")return;
        var a=(ModelImporter)assetImporter;
        a.animationType=ModelImporterAnimationType.Generic;
        a.optimizeGameObjects=false;a.optimizeBones=false;
        a.skinWeights=ModelImporterSkinWeights.Standard;
        a.importAnimation=false;a.importCameras=false;a.importLights=false;
        a.importNormals=ModelImporterNormals.Import;a.importTangents=ModelImporterTangents.None;
        a.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
        a.materialName=ModelImporterMaterialName.BasedOnMaterialName;
        a.materialLocation=ModelImporterMaterialLocation.InPrefab;
    }
    void OnPreprocessAudio(){
        if(assetPath!="Assets/Resources/ParkRoar.wav"&&assetPath!="Assets/Resources/Opening/Promise20Score.wav")return;
        var a=(AudioImporter)assetImporter;
        var s=a.defaultSampleSettings;
        s.loadType=AudioClipLoadType.DecompressOnLoad;
        s.compressionFormat=AudioCompressionFormat.PCM;
        s.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;
        a.defaultSampleSettings=s;
    }
    static readonly string[] callouts={"Double","Foul","Good","Hit","Homer","K","Loss","Out","Pass","Perfect","Strike","Tie","Triple","Walk","Win"};
    static int Limit(string path,string id){
        // Three waist-up celebration frames share a single texture in the locker.
        // Limit on the *whole* sheet, independently of the small field players.
        if(path.Contains("/C15/")||path.Contains("/Opening/"))return 2048;
        if(id=="Sideline")return 2048;
        if(id.StartsWith("Fist"))return path.Contains("/Players/")?2048:512;
        if(path.Contains("/Squad/"))return 256;
        if(path.Contains("/Batters/")||path.Contains("/Roll/")||id.StartsWith("Team"))return 256;
        if(id.Contains("Badge")||id=="Flash")return 256;
        if(Array.IndexOf(callouts,id)>=0||id=="Icon")return 512;
        if(id=="Field")return 4096;
        if(path.Contains("/Wind/")||id=="Empty"||id=="PlatePark"||id=="NightPark"||path.Contains("/Rewind/"))return 2048;
        return 1024;
    }
    void OnPreprocessTexture() {
        if (!assetPath.StartsWith("Assets/Resources/")) return;
        var a=(TextureImporter)assetImporter;
        var id=Path.GetFileNameWithoutExtension(assetPath);
        a.textureType=TextureImporterType.Default;
        a.textureCompression=TextureImporterCompression.Uncompressed;
        a.npotScale=TextureImporterNPOTScale.None;
        a.wrapMode=TextureWrapMode.Clamp;
        bool sprite=assetPath.Contains("/Squad/")||assetPath.Contains("/Batters/")||assetPath.Contains("/Roll/");
        // Outfielders can be only 20px high on the ready screen. Filter down
        // from the original drawing, keeping UI type and comic panels at full detail.
        bool shrink=assetPath.Contains("/Opening/")||assetPath.Contains("/C15/")||assetPath.Contains("/Wind/")||sprite||assetPath.Contains("/Players/")||id=="MatchIcons"||id=="HoduPass"||id=="Hodu"||id=="HoduRoll"||id=="Ball"||id=="Boot"||
                    id=="RedChase"||id=="MintChase"||id=="Field";
        a.filterMode=shrink?FilterMode.Trilinear:FilterMode.Bilinear;
        a.mipmapEnabled=shrink; a.maxTextureSize=Limit(assetPath,id);
        a.alphaIsTransparency=true;
        // Keep full-size players on high-DPI phones. Device-native blocks for
        // square frames avoid sending a full 4-byte value for each texel.
        bool park=id=="Empty"||id=="Diamond"||id=="NightPark"||id=="PlatePark"||id=="Board";
        bool hero=id=="Hodu"||id=="HoduRoll"||assetPath.Contains("/Reaction/");
        bool poster=id=="HoduStrike"||id=="HoduSpin"||id=="HoduFocus"||id=="HoduSpark";
        bool strip=id=="StrikeSheet"||id=="SpinSheet"||id=="RedChase"||id=="MintChase";
        if(poster||strip||sprite||park||hero||id=="Field"){
            var opt=a.GetPlatformTextureSettings("Android");
            opt.name="Android";opt.overridden=true;
            opt.maxTextureSize=sprite?256:a.maxTextureSize;
            opt.compressionQuality=64;
            opt.textureCompression=TextureImporterCompression.Compressed;
            opt.format=poster||park||id=="Field"||assetPath.Contains("/Reaction/")?TextureImporterFormat.ETC2_RGB4:TextureImporterFormat.ETC2_RGBA8;
            a.SetPlatformTextureSettings(opt);
            if(sprite){
                var pc=a.GetPlatformTextureSettings("Standalone");
                pc.name="Standalone";pc.overridden=true;pc.maxTextureSize=256;
                pc.compressionQuality=60;
                pc.textureCompression=TextureImporterCompression.Compressed;
                pc.format=TextureImporterFormat.BC7;
                a.SetPlatformTextureSettings(pc);
            }
        }
    }
}
public static class KBBuild {
    static void TextureTotals(BuildReport report){
        var byGroup=new System.Collections.Generic.SortedDictionary<string,long>();
        int count=0;long bytes=0;
        foreach(var archive in report.packedAssets)foreach(var a in archive.contents){
            string path=a.sourceAssetPath;
            if(string.IsNullOrEmpty(path)||!path.StartsWith("Assets/Resources/")||!path.EndsWith(".png",StringComparison.OrdinalIgnoreCase))continue;
            string root=Path.GetDirectoryName(path).Replace('\\','/');
            string group=root=="Assets/Resources"?Path.GetFileNameWithoutExtension(path):Path.GetFileName(root);
            if(!byGroup.ContainsKey(group))byGroup[group]=0;
            byGroup[group]+=(long)a.packedSize;bytes+=(long)a.packedSize;count++;
        }
        Debug.Log($"KB09 PACK PNG entries={count} bytes={bytes}");
        foreach(var entry in byGroup)Debug.Log($"KB09 PACK {entry.Key} bytes={entry.Value}");
    }
    [MenuItem("KickAndBall/Prepare")]
    public static void Prepare() {
        var s=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var go=new GameObject("Seaside Park",typeof(Camera),typeof(AudioListener),typeof(KickAndBall.Game));
        var camera=go.GetComponent<Camera>(); camera.orthographic=true;
        camera.backgroundColor=new Color(.01f,.05f,.12f); camera.clearFlags=CameraClearFlags.SolidColor;camera.allowHDR=false;
        go.tag="MainCamera";
        EditorSceneManager.SaveScene(s,"Assets/Park.unity");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Park.unity",true)};
        PlayerSettings.productName="KickAndBall Rewind";
        PlayerSettings.companyName="MintPark";
        PlayerSettings.defaultScreenWidth=486;PlayerSettings.defaultScreenHeight=864;
        PlayerSettings.resizableWindow=true;PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.Portrait;
        PlayerSettings.allowedAutorotateToLandscapeLeft=false; PlayerSettings.allowedAutorotateToLandscapeRight=false;
        PlayerSettings.SplashScreen.show=false; PlayerSettings.runInBackground=true;
        PlayerSettings.forceSingleInstance=true;
        var android=NamedBuildTarget.Android;
        PlayerSettings.SetApplicationIdentifier(android,"kr.mintpark.kickandball");
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone,"kr.mintpark.kickandball.rewind");
        PlayerSettings.Android.optimizedFramePacing=true;
        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        PlayerSettings.SetScriptingBackend(android,ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion=(AndroidSdkVersions)36;
        PlayerSettings.Android.useCustomKeystore=false;PlayerSettings.Android.bundleVersionCode=800;
        PlayerSettings.bundleVersion="0.21.2";
        var icon=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Wind/AppIcon.png");
        if(icon!=null)PlayerSettings.SetIcons(NamedBuildTarget.Unknown,new[]{icon},IconKind.Application);
        AssetDatabase.SaveAssets();
    }
    [MenuItem("KickAndBall/Windows")]
    public static void Windows()=>Build(false);
    [MenuItem("KickAndBall/Android")]
    public static void Android()=>Build(true);
    [MenuItem("KickAndBall/Web")]
    public static void Web(){
        Prepare();
        PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.template="APPLICATION:Minimal";
        PlayerSettings.WebGL.dataCaching=false;
        PlayerSettings.runInBackground=false;
        var r=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
            scenes=new[]{"Assets/Park.unity"},target=BuildTarget.WebGL,
            locationPathName="Build/KickWeb",options=BuildOptions.None
        });
        if(r.summary.result!=BuildResult.Succeeded)throw new Exception(r.summary.result.ToString());
        TextureTotals(r);
        Debug.Log("KICK BUILD OK "+r.summary.totalSize);
    }
    static void Build(bool phone){
        Prepare();
        EditorUserBuildSettings.buildAppBundle=false;
        EditorUserBuildSettings.exportAsGoogleAndroidProject=false;
        string outPath=phone?"Build/Android/KickAndBall.apk":"Build/Windows-KB21.2/KickAndBall.exe";
        Directory.CreateDirectory(Path.GetDirectoryName(outPath));
        var r=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Park.unity"},target=phone?BuildTarget.Android:BuildTarget.StandaloneWindows64,locationPathName=outPath,options=BuildOptions.CompressWithLz4});
        if(r.summary.result!=BuildResult.Succeeded) throw new Exception(r.summary.result.ToString());
        TextureTotals(r);
        Debug.Log("KICK BUILD OK "+r.summary.totalSize);
    }
}
