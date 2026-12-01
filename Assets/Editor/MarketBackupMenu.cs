using UnityEditor;
using MarketMVP;

public static class MarketBackupMenu
{
    [MenuItem("Mini Market/9 - Yedek klasorunu ac")]
    public static void OpenFolder(){
        try{MarketGame.PrepareMarketBackupFolder();EditorUtility.RevealInFinder(MarketGame.MarketBackupFolder);}
        catch(System.Exception ex){EditorUtility.DisplayDialog("Market yedekleri",ex.Message,"Tamam");}
    }
    [MenuItem("Mini Market/6 - Yedek durumu")]
    public static void Status(){EditorUtility.DisplayDialog("Market yedekleri",MarketGame.MarketBackupStatus(),"Tamam");}
    [MenuItem("Mini Market/7 - Son yedegi geri yukle")]
    public static void Latest(){Restore(false);}
    [MenuItem("Mini Market/8 - Onceki yedegi geri yukle")]
    public static void Previous(){Restore(true);}
    [MenuItem("Mini Market/10 - Kurtarma dosyasi geri yukle")]
    public static void RestoreArchive(){
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        string path=EditorUtility.OpenFilePanel("Kurtarma yedeği",MarketGame.MarketBackupFolder,"mmbackup");
        if(string.IsNullOrEmpty(path)||!EditorUtility.DisplayDialog("Kurtarma","Mevcut ilerleme değiştirilecek. Emin misin?","Geri yükle","Vazgeç"))return;
        MarketGame.RestoreArchivedProgress(path,out string result);EditorUtility.DisplayDialog("Kurtarma",result,"Tamam");
    }
    static void Restore(bool previous){
        if(EditorApplication.isPlayingOrWillChangePlaymode){EditorUtility.DisplayDialog("Market yedekleri","Once Play modunu durdur.","Tamam");return;}
        if(!EditorUtility.DisplayDialog("Kayit geri yukleme","Mevcut ilerleme secilen yedekle degistirilecek. Emin misin?","Geri yukle","Vazgec"))return;
        MarketGame.RestoreMarketBackup(previous,out string result);EditorUtility.DisplayDialog("Market yedekleri",result,"Tamam");
    }
}
