using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;

namespace MarketMVP.EditorTools
{
    public static class MarketSetup
    {
        const string ScenePath = "Assets/Scenes/Market.unity";
        [MenuItem("Mini Market/1 - Oyun sahnesini hazirla ve ac")]
        public static void Setup()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            Directory.CreateDirectory("Assets/Scenes");
            if(!File.Exists(ScenePath)) {
                var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                new GameObject("Market Game").AddComponent<MarketGame>();
                EditorSceneManager.SaveScene(scene,ScenePath);
            } else EditorSceneManager.OpenScene(ScenePath);
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
            PlayerSettings.productName="Mini Market MVP";
            PlayerSettings.companyName="Indie Market";
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android,"com.indiemarket.marketmvp");
            PlayerSettings.bundleVersion="12.2.4";
            // Legacy pointer/keyboard API; both also allows later migration.
            var objs=AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if(objs.Length>0){var so=new SerializedObject(objs[0]);var p=so.FindProperty("activeInputHandler");if(p!=null&&p.intValue==1){p.intValue=0;so.ApplyModifiedProperties();Debug.LogWarning("Input Manager etkinleştirildi. Unity yeniden başlatma isterse kabul edin.");}}
            AssetDatabase.SaveAssets();
            Debug.Log("Mini Market hazir. Play tusuna basin.");
        }
        [MenuItem("Mini Market/2 - Prototip kaydini sifirla")]
        public static void ResetSave(){if(EditorApplication.isPlayingOrWillChangePlaymode)return;if(!EditorUtility.DisplayDialog("Kaydı sıfırla","Bu prototipin yerel ilerlemesi silinecek.","Sıfırla","Vazgeç"))return;if(!MarketGame.ArchiveCurrentProgress("editor-sifirlama-oncesi",out string result)){EditorUtility.DisplayDialog("Kayıt",result,"Tamam");return;}MarketGame.ClearMarketProgress();}
    }
}
