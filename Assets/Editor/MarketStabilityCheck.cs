using UnityEditor;
using UnityEngine;
using MarketMVP;

public static class MarketStabilityCheck
{
    [MenuItem("Mini Market/5 - Guvenli kontrol calistir")]
    public static void Run(){
        try{
            string result=MarketGame.RunStabilityChecks();
            Debug.Log(result);
            EditorUtility.DisplayDialog("Mini Market - Stability",result,"Tamam");
        }catch(System.Exception ex){
            Debug.LogException(ex);
            EditorUtility.DisplayDialog("Mini Market - Stability","FAIL: "+ex.Message,"Tamam");
        }
    }
}
