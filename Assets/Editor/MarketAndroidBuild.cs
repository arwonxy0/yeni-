using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MarketMVP.EditorTools
{
    public static class MarketAndroidBuild
    {
        const string ScenePath="Assets/Scenes/Market.unity";
        static string OutputFolder(){
            string desktop=System.Environment.GetFolderPath(System.Environment.SpecialFolder.DesktopDirectory);
            if(string.IsNullOrEmpty(desktop))desktop=Path.GetFullPath(".");
            return Path.Combine(desktop,"MiniMarket-APK");
        }
        [MenuItem("Mini Market/4 - APK klasorunu ac")]
        public static void OpenOutputFolder(){
            string folder=OutputFolder();Directory.CreateDirectory(folder);EditorUtility.RevealInFinder(folder);
        }
        static bool ValidApk(string file){
            if(!File.Exists(file)||new FileInfo(file).Length<4)return false;
            using(var stream=File.OpenRead(file)){
                return stream.ReadByte()==0x50&&stream.ReadByte()==0x4b&&stream.ReadByte()==3&&stream.ReadByte()==4;
            }
        }
        [MenuItem("Mini Market/3 - Android test APK olustur")]
        public static void BuildTestApk(){
            if(EditorApplication.isPlayingOrWillChangePlaymode){EditorUtility.DisplayDialog("Android APK","Önce Play modundan çık.","Tamam");return;}
            if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android,BuildTarget.Android)){
                EditorUtility.DisplayDialog("Android modülleri gerekli","Unity Hub > Installs > Add modules: Android Build Support, Android SDK & NDK Tools ve OpenJDK kur.","Tamam");return;
            }
            if(!File.Exists(ScenePath)){EditorUtility.DisplayDialog("Sahne yok","Önce Mini Market > 1 - Oyun sahnesini hazirla ve ac.","Tamam");return;}
            if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.Android){
                if(EditorUtility.DisplayDialog("Android platformu","Android platformuna geçilsin mi? Geçiş tamamlanınca APK menüsünü yeniden seç.","Geç","Vazgeç")){
                    if(!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android,BuildTarget.Android))Debug.LogError("Android platformuna geçilemedi.");
                }return;
            }
            string folder=OutputFolder();
            string output=Path.Combine(folder,"MiniMarket-8.8.9-test-"+System.DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+System.Guid.NewGuid().ToString("N").Substring(0,6)+".apk");
            if(!EditorUtility.DisplayDialog("Test APK","APK şu klasöre kaydedilecek:\n"+folder+"\n\nCihaz testi için debug imzalı APK.","APK oluştur","Vazgeç"))return;
            bool previousBundle=EditorUserBuildSettings.buildAppBundle,previousSigning=PlayerSettings.Android.useCustomKeystore,previousExport=EditorUserBuildSettings.exportAsGoogleAndroidProject,previousSplit=PlayerSettings.Android.buildApkPerCpuArchitecture;
            string diagnostic=Path.Combine(folder,"Build-report.txt");
            try{
                Directory.CreateDirectory(folder);
                File.WriteAllText(diagnostic,"Build started\nExpected APK: "+output);
                PlayerSettings.productName="Mini Market MVP";PlayerSettings.companyName="Indie Market";
                PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android,"com.indiemarket.marketmvp");
                PlayerSettings.bundleVersion="8.8.9";PlayerSettings.Android.bundleVersionCode=80809;
                PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
                EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
                EditorUserBuildSettings.buildAppBundle=false;EditorUserBuildSettings.exportAsGoogleAndroidProject=false;
                PlayerSettings.Android.buildApkPerCpuArchitecture=false;PlayerSettings.Android.useCustomKeystore=false;
                var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{ScenePath},locationPathName=output,target=BuildTarget.Android,options=BuildOptions.Development});
                bool verified=report.summary.result==BuildResult.Succeeded&&ValidApk(output);
                string info="Result: "+report.summary.result+"\nErrors: "+report.summary.totalErrors+"\nReported output: "+report.summary.outputPath+"\nExpected APK: "+output+"\nFile exists: "+File.Exists(output)+"\nAPK header verified: "+verified;
                if(File.Exists(output))info+="\nBytes: "+new FileInfo(output).Length;
                foreach(var step in report.steps)foreach(var message in step.messages)if(message.type==LogType.Error||message.type==LogType.Exception||message.type==LogType.Assert)info+="\n"+message.content;
                File.WriteAllText(diagnostic,info);
                if(verified){
                    Debug.Log("Android test APK: "+output);
                    EditorUtility.DisplayDialog("APK oluşturuldu","Dosya doğrulandı:\n"+output+"\nBoyut: "+(new FileInfo(output).Length/1048576.0).ToString("F1")+" MB","Klasörü aç");
                    EditorUtility.RevealInFinder(output);
                }else{
                    Debug.LogError(info);
                    EditorUtility.DisplayDialog("APK doğrulanamadı","APK oluşturulamadı veya dosya bulunamadı. Rapor:\n"+diagnostic,"Klasörü aç");
                    EditorUtility.RevealInFinder(diagnostic);
                }
            }catch(System.Exception ex){
                Debug.LogException(ex);
                try{File.AppendAllText(diagnostic,"\n"+ex);}catch(System.Exception logError){Debug.LogException(logError);}
                EditorUtility.DisplayDialog("APK hatası",ex.Message+"\nRapor: "+diagnostic,"Tamam");
            }finally{
                EditorUserBuildSettings.buildAppBundle=previousBundle;EditorUserBuildSettings.exportAsGoogleAndroidProject=previousExport;PlayerSettings.Android.buildApkPerCpuArchitecture=previousSplit;PlayerSettings.Android.useCustomKeystore=previousSigning;AssetDatabase.SaveAssets();
            }
        }
    }
}
