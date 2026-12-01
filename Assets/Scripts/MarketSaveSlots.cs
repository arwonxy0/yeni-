using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        const int SaveSlotCount=3;
        const string ActiveSlotKey="MM.activeSaveSlot",PendingSlotKey="MM.pendingSaveSlot",SourceSlotKey="MM.sourceSaveSlot";
        static int ActiveSaveSlot=>Mathf.Clamp(PlayerPrefs.GetInt(ActiveSlotKey,1),1,SaveSlotCount);
        static bool enterSlotAfterReload;
        string slotMessage="";
        sealed class SlotInfo {public bool exists,valid;public long stamp;public int cash,day,sales;}
        readonly SlotInfo[] slotInfos=new SlotInfo[SaveSlotCount];
        static string SaveSlotFolder=>Path.Combine(MarketBackupRoot,"KayitliOyunlar");
        static string SaveSlotFile(int slot)=>Path.Combine(SaveSlotFolder,"oyun-"+slot+".mmbackup");
        static bool SlotExists(int slot){
            string p=SaveSlotFile(slot);
            return File.Exists(p)||File.Exists(p+".tmp")||File.Exists(p+".previous");
        }
        static bool ReadSaveSlot(int slot,out long stamp,out List<BackupEntry> entries){
            stamp=0;entries=null;
            if(slot<1||slot>SaveSlotCount)return false;
            string p=SaveSlotFile(slot);
            // Prefer the newest verified generation; ties prefer the committed file.
            foreach(string candidate in new[]{p,p+".tmp",p+".previous"}){
                if(ReadBackup(candidate,out long candidateStamp,out var candidateEntries)&&candidateStamp>stamp){stamp=candidateStamp;entries=candidateEntries;}
            }
            return entries!=null;
        }
        static List<BackupEntry> EmptySlot()=>new List<BackupEntry>{
            new BackupEntry{key="MM.money",type=0,value="0"},
            new BackupEntry{key="MM.sales",type=0,value="0"}
        };
        static void FinishSlotSwitch(int target,List<BackupEntry> entries){
            ApplyBackupEntries(BackupKeys(),entries);
            // Commit data before removing the journal. If interrupted, the same validated snapshot is replayed.
            PlayerPrefs.Save();
            PlayerPrefs.SetInt(ActiveSlotKey,target);
            PlayerPrefs.Save();
            PlayerPrefs.DeleteKey(PendingSlotKey);PlayerPrefs.DeleteKey(SourceSlotKey);PlayerPrefs.Save();
        }
        static bool RecoverSaveSlotSwitch(){
            if(!PlayerPrefs.HasKey(PendingSlotKey))return true;
            int target=PlayerPrefs.GetInt(PendingSlotKey,0),source=PlayerPrefs.GetInt(SourceSlotKey,0);
            try{
                if(ReadSaveSlot(target,out _,out var entries)){FinishSlotSwitch(target,entries);return true;}
                if(ReadSaveSlot(source,out _,out entries)){FinishSlotSwitch(source,entries);return true;}
            }catch(Exception e){Debug.LogError("Save slot recovery: "+e.Message);}
            return false;
        }
        static int SlotInt(List<BackupEntry> entries,string key,int fallback){
            foreach(var e in entries)if(e.key=="MM."+key&&e.type==0&&int.TryParse(e.value,NumberStyles.Integer,CultureInfo.InvariantCulture,out int v))return v;
            return fallback;
        }
        void RefreshSlotInfos(){
            for(int i=1;i<=SaveSlotCount;i++){
                var info=new SlotInfo();slotInfos[i-1]=info;
                if(i==ActiveSaveSlot){info.exists=true;info.valid=true;info.cash=money;info.sales=sales;info.day=economyDay;continue;}
                info.exists=SlotExists(i);
                if(ReadSaveSlot(i,out long stamp,out var entries)){
                    info.valid=true;info.stamp=stamp;info.cash=SlotInt(entries,"money",0);info.sales=SlotInt(entries,"sales",0);info.day=SlotInt(entries,"economyDay",1);
                }
            }
        }
        void OpenSaveSlots(int returnPage){
            menuReturn=returnPage;mobilePage=7;slotMessage="";RefreshSlotInfos();
        }
        void SwitchSaveSlot(int target){
            if(target<1||target>SaveSlotCount||skipMobileSave||LanRunning)return;
            int source=ActiveSaveSlot;
            if(target==source){mobilePage=0;ClearPointer();return;}
            Scene scene=SceneManager.GetActiveScene();
            if(string.IsNullOrEmpty(scene.name)||!Application.CanStreamedLevelBeLoaded(scene.name)){slotMessage="Oyun sahnesi derleme listesinde yok.";return;}
            List<BackupEntry> previous=null;bool journal=false;
            try{
                Save();
                if(saveWarning)throw new IOException("Mevcut oyun kaydedilemedi.");
                Directory.CreateDirectory(SaveSlotFolder);
                // Current live preferences are authoritative. Never overwrite another slot.
                ReadSaveSlot(source,out long oldStamp,out _);
                WriteBackupSnapshot(SaveSlotFile(source),Math.Max(DateTime.UtcNow.Ticks,oldStamp+1));
                if(!ReadBackup(SaveSlotFile(source),out _,out previous))throw new IOException("Mevcut kayıt doğrulanamadı.");
                if(!ReadSaveSlot(target,out _,out var next)){
                    if(SlotExists(target))throw new IOException("Seçilen kayıt bozuk; üzerine yazılmadı.");
                    next=EmptySlot();WriteBackupEntries(SaveSlotFile(target),DateTime.UtcNow.Ticks,next);
                    if(!ReadBackup(SaveSlotFile(target),out _,out next))throw new IOException("Yeni kayıt doğrulanamadı.");
                }
                // Crash recovery has both source and target snapshots before touching live keys.
                journal=true;
                PlayerPrefs.SetInt(SourceSlotKey,source);PlayerPrefs.SetInt(PendingSlotKey,target);PlayerPrefs.Save();
                skipMobileSave=true;
                FinishSlotSwitch(target,next);
                enterSlotAfterReload=true;
                SceneManager.LoadScene(scene.name);
            }catch(Exception e){
                enterSlotAfterReload=false;
                if(journal&&previous!=null){
                    try{
                        PlayerPrefs.SetInt(SourceSlotKey,target);PlayerPrefs.SetInt(PendingSlotKey,source);PlayerPrefs.Save();
                        FinishSlotSwitch(source,previous);skipMobileSave=false;
                    }catch(Exception rollback){skipMobileSave=true;slotMessage="Geri alma hatası. Oyunu yeniden aç; kayıt dosyaları korunuyor.";Debug.LogError(rollback.Message);return;}
                }
                slotMessage="Geçiş başarısız: "+e.Message;RefreshSlotInfos();
            }
        }
        void SaveSlotsGUI(float w,float h){
            float width=Mathf.Min(800f,w-24f),height=390f,x=(w-width)*.5f,y=(h-height)*.5f;
            GUI.Box(new Rect(x,y,width,height),"",panel);
            GUI.Label(new Rect(x+18,y+12,width-115,32),"KAYITLI OYUNLAR",heading);
            if(GUI.Button(new Rect(x+width-90,y+12,72,32),"Geri",secondaryButton)){mobilePage=menuReturn;return;}
            if(slotInfos[0]==null)RefreshSlotInfos();
            for(int i=1;i<=SaveSlotCount;i++){
                SlotInfo info=slotInfos[i-1];bool current=i==ActiveSaveSlot;
                float rowY=y+58+(i-1)*94;
                GUI.DrawTexture(new Rect(x+16,rowY,width-32,86),premiumDarkTex);
                GUI.DrawTexture(new Rect(x+22,rowY+10,4,66),current?premiumAccentTex:info.exists&&!info.valid?premiumDangerTex:premiumTrackTex);
                GUI.Label(new Rect(x+36,rowY+4,width-190,26),"Kayıtlı Oyun "+i+(current?"  •  AKTİF":""),heading);
                string detail=info.valid?$"Gün {info.day}  •  {info.cash:N0} ₺  •  {info.sales:N0} satış":info.exists?"Kayıt hasarlı — korunuyor":"Boş kayıt yuvası";
                GUI.Label(new Rect(x+36,rowY+33,width-190,24),detail,small);
                string status=current?"Şu an etkin":info.valid?"Doğrulanmış kayıt":info.exists?"Üzerine yazılmayacak":"Yeni kariyer başlat";
                GUI.Label(new Rect(x+36,rowY+58,width-190,20),status,info.exists&&!info.valid?uiStockCritical:current?uiStockGood:uiMicro);
                GUI.enabled=(!info.exists||info.valid)&&!skipMobileSave&&!LanRunning;
                if(GUI.Button(new Rect(x+width-146,rowY+22,116,42),info.valid?"Devam et":info.exists?"Hasarlı":"Yeni oyun",current?btn:secondaryButton)){
                    SwitchSaveSlot(i);GUI.enabled=true;return;
                }
                GUI.enabled=true;
            }
            GUI.Label(new Rect(x+20,y+345,width-40,36),string.IsNullOrEmpty(slotMessage)?"Her kayıt bağımsızdır. Geçişte mevcut oyun otomatik kaydedilir.":slotMessage,small);
        }
    }
}
