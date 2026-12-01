using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        AudioClip harvestTone,stockTone,deliveryTone,dayTone;
        float lastActionSound=-10f,lastBackupAttempt=-60f;
        bool backupWarning;
        static readonly string[] BackupScalarKeys={"money","sales","level","stock","bag","restocker","cashier","workerBag","pending","expanded","nextProduct","production","cheeseInput","workerProduct","workerNext","workerLevel","cashierLevel","wheatReady","wheatInput","dailyDate","dailyStart","dailyClaimed","businessWing","warehouseOpen","secondHired","secondProduct","secondBag","gross","investments","bonuses","ratingPoints","ratingVotes","lostCustomers","tutorialStep","tutorialEnabled","unitsSold","basketOrders","rewardDate","rewardUnitsStart","rewardGrossStart","rewardDailyMask","rewardAchievementMask","rewardRankMask","eventClaimDay","eventFestivalClaimDay","eventWeek","eventWeekUnitsStart","eventWeekClaimed","economyDay","economyElapsed","economyGrossStart","economyBonusStart","economyInvestmentStart","economyOpeningCash","economyPaidTotal","economyWaivedTotal","economyLastDay","economyLastRevenue","economyLastBonus","economyLastInvestment","economyLastPayroll","economyLastUtilities","economyLastPaid","economyLastWaived","economyLastOpening","economyLastClosing","factoryOpen","factoryLevel","warehouseLevel","factoryAuto","megaLevel","construction","constructionBackup","buildRefunds","economyRefundStart","thirdHired","specialistHired","thirdLevel","specialistLevel","firstAssignment","secondAssignment","thirdAssignment","thirdProduct","thirdBag","thirdNext","thirdDelivered","logisticsLevel","logisticsBackup","orderProduct","orderSupplier","orderOriginal","orderRemaining","orderUnitCost","orderTime","logisticsPurchased","logisticsRefunded","logisticsDelivered","logisticsOrders","economyLogisticsStart","satisfactionScore","vipTips","specialOrders","specialUnits","wallOwned","floorOwned","brandOwned","wallTheme","floorTheme","brandTheme","shelfThemes","branchCount","branchRevenue","branchUnits","economyBranchStart","cityVisited","primaryLayout","primaryLayoutBackup","cleanerHired","guardHired","cleanerLevel","guardLevel","staffShift","dirtyMask","cleanedTotal","guardRounds","staffEnergy","loyalVisits","loyalSales","loyalPool","budgetLimited","fulfilledLists","partialLists","inflationIndex","economyState","rivalSales","rivalDayStart","marketSaleStart","rivalLastSales","marketLastSales","rivalClock","extraDeliveries","deliveryRecovery","depotWorkerHired","depotWorkerLevel","autoSupplyCursor","autoSupplyFlags","smartSupply","empireSupplyPolicy","adKind","adRemaining","brandAwareness","adSpend","adStarts","adVisits","adSales","adRevenue","loyaltyCards","couponEnabled","specialDays","couponSales","couponSavings","cardSales","cardPoints","selfCheckoutOwned","staffRoomOwned","selfCheckoutSales","vehicleOwned","vehicleLevel","vehicleCargo","vehicleProduct","vehicleTarget","vehicleDelivered","vehicleX","vehicleZ","truckOwned","truckActive","fleetHired","fleetEnabled","fleetLevel","fleetTrips","fleetUnits","fleetCursor","tradeDay","tradeCompleted","tradeUnits","tradeRevenue","tradeExpired","familyOrders","vipFullOrders","exactLists","missedLists","bankPlan","bankOriginal","bankDebt","bankMissed","bankTotalBorrowed","bankTotalPaid","bankTodayBorrowed","bankTodayPaid","bankLastBorrowed","bankLastPaid","rivalDiscountSales","careerMask","localOrderDay","localOrderMask","localOrderCompleted","localOrderUnits","localOrderRevenue","localOrderProduct0","localOrderProduct1","branchMetricsDay","branchMetricsLastDay","serviceDay","serviceLastDay","serviceToday0","serviceToday1","serviceToday2","serviceToday3","serviceYesterday0","serviceYesterday1","serviceYesterday2","serviceYesterday3","depotLayout"};
        static readonly HashSet<string> BackupStrings=new HashSet<string>{"dailyDate","rewardDate","construction","constructionBackup","logisticsBackup","primaryLayout","primaryLayoutBackup","staffEnergy","extraDeliveries","deliveryRecovery","autoSupplyFlags","shelfThemes"};
        static readonly HashSet<string> BackupFloats=new HashSet<string>{"economyElapsed","orderTime","satisfactionScore","rivalClock","adRemaining","vehicleX","vehicleZ"};
        sealed class BackupEntry {public string key,value;public byte type;}
        static Dictionary<string,byte> cachedBackupKeys;
        static Dictionary<string,byte> BackupKeys(){
            if(cachedBackupKeys!=null)return cachedBackupKeys;
            var keys=new Dictionary<string,byte>();
            foreach(string k in BackupScalarKeys)keys.Add("MM."+k,BackupStrings.Contains(k)?(byte)2:BackupFloats.Contains(k)?(byte)1:(byte)0);
            for(int id=0;id<ProductCount;id++){
                foreach(string k in new[]{"reserve","ready","stock","bag","pendingProduct","pendingCount","pendingProfile","economyDemand","factoryInput","priceAdjustment","productDiscount"})keys.Add("MM."+k+id,0);
                foreach(string k in PendingProKeys)keys.Add("MM."+k+id,0);
                keys.Add("MM.pendingPersonalCount"+id,0);
                foreach(string k in new[]{"factoryLineLevel","factoryProduced","factoryLineAuto","factoryDispatch"})keys.Add("MM."+k+id,0);
                keys.Add("MM.factoryProgress"+id,1);
                keys.Add("MM.pendingWait"+id,1);keys.Add("MM.pendingCheckoutWait"+id,1);
                for(int slot=0;slot<MaxBasket;slot++){keys.Add("MM.pendingItem"+id+"_"+slot,0);keys.Add("MM.pendingPrice"+id+"_"+slot,0);keys.Add("MM.pendingPersonal"+id+"_"+slot,0);}
            }
            for(int k=0;k<BranchCount;k++){
                foreach(string prefix in new[]{"branchLevel","branchProduct","branchStock","branchSales","branchIncome","branchManager","branchAuto","branchTodayRevenue","branchTodayReplacement","branchLastContribution"})keys.Add("MM."+prefix+k,0);
                foreach(string prefix in BranchProKeys)keys.Add("MM."+prefix+k,0);
                keys.Add("MM.branchClock"+k,1);
            }
            for(int k=0;k<BuyerNames.Length;k++){keys.Add("MM.profileSales"+k,0);keys.Add("MM.profileLost"+k,0);}
            for(int i=0;i<EmployeeSlots;i++)foreach(string prefix in new[]{"employeeTraining","employeeShift"})keys.Add("MM."+prefix+i,0);
            for(int i=0;i<4;i++)keys.Add("MM.empireLevel"+i,0);
            for(int i=0;i<7;i++)foreach(string prefix in new[]{"empireDay","empireRevenue","empireExpense","empireNet"})keys.Add("MM."+prefix+i,0);
            for(int i=0;i<TradeContractCount;i++)foreach(string prefix in new[]{"tradeProduct","tradeQuantity","tradeState"})keys.Add("MM."+prefix+i,0);
            cachedBackupKeys=keys;return keys;
        }
        static string MarketBackupRoot {
            get {
#if UNITY_EDITOR
                return Path.GetFullPath(Path.Combine(Application.dataPath,"..","YEDEKLER","OyunKayitlari"));
#else
                return Path.Combine(Application.persistentDataPath,"YEDEKLER","OyunKayitlari");
#endif
            }
        }
        public static string MarketBackupFolder=>ActiveSaveSlot==1?MarketBackupRoot:Path.Combine(MarketBackupRoot,"Kayitli-Oyun-"+ActiveSaveSlot);
        public static void PrepareMarketBackupFolder(){
            Directory.CreateDirectory(MarketBackupFolder);
            for(int i=0;i<2;i++){
                string dest=BackupFile(i);
                if(ReadBackup(dest,out _,out _))continue;
                // Interrupted replacement: prefer a fully validated new snapshot, then the previous slot.
                string recovery=ReadBackup(dest+".tmp",out _,out _)?dest+".tmp":ReadBackup(dest+".previous",out _,out _)?dest+".previous":null;
                if(recovery!=null){
                    File.Copy(recovery,dest,true);
                    if(!ReadBackup(dest,out _,out _))throw new IOException("Backup recovery validation failed");
                }
            }
            if(ActiveSaveSlot!=1)return;
            string legacy=Path.Combine(Application.persistentDataPath,"MarketBackups");
            if(!Directory.Exists(legacy))return;
            string archive=Path.Combine(MarketBackupFolder,"EskiYedekler");
            for(int i=0;i<2;i++){
                string name="market-"+i+".mmbackup",source=Path.Combine(legacy,name);
                if(!File.Exists(source))continue;
                Directory.CreateDirectory(archive);
                string copy=Path.Combine(archive,name);
                if(!File.Exists(copy))File.Copy(source,copy,false);
                string dest=BackupFile(i);
                if(!File.Exists(dest)&&ReadBackup(source,out _,out _)){
                    string temp=dest+".migration.tmp";
                    File.Copy(source,temp,true);
                    if(!ReadBackup(temp,out _,out _))throw new IOException("Backup migration validation failed");
                    File.Move(temp,dest);
                }
            }
        }
        static string BackupFile(int slot)=>Path.Combine(MarketBackupFolder,"market-"+slot+".mmbackup");
        static byte[] HashBackup(byte[] data){using(var sha=SHA256.Create())return sha.ComputeHash(data);}
        static bool ReadBackup(string path,out long stamp,out List<BackupEntry> entries){
            stamp=0;entries=null;
            try{
                if(!File.Exists(path))return false;
                var info=new FileInfo(path);if(info.Length<48||info.Length>1024*1024)return false;
                byte[] all=File.ReadAllBytes(path);if(all.Length<48||all.Length>1024*1024)return false;
                byte[] payload=new byte[all.Length-32];
                Buffer.BlockCopy(all,0,payload,0,payload.Length);
                byte[] hash=HashBackup(payload);for(int j=0;j<32;j++)if(hash[j]!=all[payload.Length+j])return false;
                var allowed=BackupKeys();var list=new List<BackupEntry>();var seen=new HashSet<string>();
                using(var stream=new MemoryStream(payload))using(var reader=new BinaryReader(stream)){
                    if(reader.ReadString()!="MMBACKUP1")return false;
                    long candidateStamp=reader.ReadInt64();int count=reader.ReadInt32();
                    if(candidateStamp<=0||candidateStamp>=long.MaxValue-1||count<1||count>allowed.Count)return false;
                    for(int i=0;i<count;i++){
                        string key=reader.ReadString();byte type=reader.ReadByte();
                        if(!allowed.TryGetValue(key,out byte expected)||expected!=type||!seen.Add(key))return false;
                        string value=reader.ReadString();
                        if(type==0&&!int.TryParse(value,System.Globalization.NumberStyles.Integer,System.Globalization.CultureInfo.InvariantCulture,out _))return false;
                        if(type==1&&(!float.TryParse(value,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out float f)||float.IsNaN(f)||float.IsInfinity(f)))return false;
                        list.Add(new BackupEntry{key=key,type=type,value=value});
                    }
                    if(stream.Position!=stream.Length||!seen.Contains("MM.money")||!seen.Contains("MM.sales"))return false;
                    stamp=candidateStamp;
                }
                entries=list;return true;
            }catch{stamp=0;entries=null;return false;}
        }
        static void WriteMarketBackup(){
            PrepareMarketBackupFolder();
            bool a=ReadBackup(BackupFile(0),out long t0,out _),b=ReadBackup(BackupFile(1),out long t1,out _);
            int slot=!a?0:!b?1:t0<=t1?0:1;
            WriteBackupSnapshot(BackupFile(slot),Math.Max(DateTime.UtcNow.Ticks,Math.Max(t0,t1)+1));
        }
        static void WriteBackupSnapshot(string dest,long stamp){
            var keys=BackupKeys();var list=new List<BackupEntry>();
            foreach(var pair in keys){
                if(!PlayerPrefs.HasKey(pair.Key))continue;
                string val=pair.Value==2?PlayerPrefs.GetString(pair.Key):pair.Value==1?PlayerPrefs.GetFloat(pair.Key).ToString("R",System.Globalization.CultureInfo.InvariantCulture):PlayerPrefs.GetInt(pair.Key).ToString(System.Globalization.CultureInfo.InvariantCulture);
                list.Add(new BackupEntry{key=pair.Key,type=pair.Value,value=val});
            }
            WriteBackupEntries(dest,stamp,list);
        }
        static void WriteBackupEntries(string dest,long stamp,List<BackupEntry> list){
            byte[] data;
            using(var stream=new MemoryStream()){
                using(var writer=new BinaryWriter(stream,System.Text.Encoding.UTF8,true)){
                    writer.Write("MMBACKUP1");writer.Write(stamp);writer.Write(list.Count);
                    foreach(var e in list){writer.Write(e.key);writer.Write(e.type);writer.Write(e.value);}
                }data=stream.ToArray();
            }
            byte[] hash=HashBackup(data);
            string temp=dest+".tmp";
            using(var file=new FileStream(temp,FileMode.Create,FileAccess.Write,FileShare.None)){file.Write(data,0,data.Length);file.Write(hash,0,hash.Length);file.Flush(true);}
            if(!ReadBackup(temp,out _,out _)){File.Delete(temp);throw new IOException("Backup validation failed");}
            if(!File.Exists(dest)){File.Move(temp,dest);return;}
            // Retain a verified prior generation even on filesystems without atomic replacement.
            string previous=dest+".previous";
            if(ReadBackup(dest,out _,out _)){
                File.Copy(dest,previous,true);
                if(!ReadBackup(previous,out _,out _))throw new IOException("Previous backup validation failed");
            }
            try{File.Replace(temp,dest,null);}
            catch(PlatformNotSupportedException){File.Copy(temp,dest,true);}
            catch(IOException){
                // Some Android filesystems do not implement Replace. Both source copies remain available.
                if(!ReadBackup(temp,out _,out _))throw;
                File.Copy(temp,dest,true);
            }
            if(!ReadBackup(dest,out _,out _))throw new IOException("Published backup validation failed");
            if(File.Exists(temp))File.Delete(temp);
        }
        public static bool ArchiveCurrentProgress(string reason,out string result){
            result="";
            if(!PlayerPrefs.HasKey("MM.money")&&!PlayerPrefs.HasKey("MM.sales"))return true;
            try{
                PrepareMarketBackupFolder();
                string folder=Path.Combine(MarketBackupFolder,"Kurtarma");Directory.CreateDirectory(folder);
                string dest=Path.Combine(folder,reason+"-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff")+"-"+Guid.NewGuid().ToString("N")+".mmbackup");
                WriteBackupSnapshot(dest,DateTime.UtcNow.Ticks);
                result=dest;return true;
            }catch(Exception e){result="Kurtarma yedeği oluşturulamadı: "+e.Message;return false;}
        }
        public static bool RestoreArchivedProgress(string path,out string result){
            if(!ReadBackup(path,out _,out var entries)){result="Geçerli kurtarma dosyası değil.";return false;}
            return RestoreValidatedEntries(entries,out result);
        }
        void TryMarketBackup(bool force=false){
            if(Time.unscaledTime-lastBackupAttempt<(force?5f:30f))return;
            lastBackupAttempt=Time.unscaledTime;
            try{WriteMarketBackup();backupWarning=false;}
            catch(Exception e){backupWarning=true;Debug.LogWarning("Market backup: "+e.Message);}
        }
        public static string MarketBackupStatus(){
            try{PrepareMarketBackupFolder();}
            catch(Exception e){return "Yedek klasörü hatası: "+e.Message;}
            bool a=ReadBackup(BackupFile(0),out long t0,out _),b=ReadBackup(BackupFile(1),out long t1,out _);
            return "Geçerli yedek: "+((a?1:0)+(b?1:0))+"/2\n"+MarketBackupFolder;
        }
        public static bool RestoreMarketBackup(bool previous,out string result){
            try{PrepareMarketBackupFolder();}
            catch(Exception e){result="Yedek klasörü hatası: "+e.Message;return false;}
            bool a=ReadBackup(BackupFile(0),out long t0,out var e0),b=ReadBackup(BackupFile(1),out long t1,out var e1);
            if(!a&&!b||previous&&(!a||!b)){result="Uygun sağlam yedek bulunamadı.";return false;}
            var list=a&&b?(previous?(t0<=t1?e0:e1):(t0>=t1?e0:e1)):a?e0:e1;
            return RestoreValidatedEntries(list,out result);
        }
        static bool RestoreValidatedEntries(List<BackupEntry> list,out string result){
            if(!ArchiveCurrentProgress("geri-yukleme-oncesi",out string archive)){result=archive;return false;}
            var old=new List<BackupEntry>();
            var allowed=BackupKeys();
            foreach(var pair in allowed){
                if(!PlayerPrefs.HasKey(pair.Key))continue;
                string val=pair.Value==2?PlayerPrefs.GetString(pair.Key):pair.Value==1?PlayerPrefs.GetFloat(pair.Key).ToString("R",System.Globalization.CultureInfo.InvariantCulture):PlayerPrefs.GetInt(pair.Key).ToString(System.Globalization.CultureInfo.InvariantCulture);
                old.Add(new BackupEntry{key=pair.Key,type=pair.Value,value=val});
            }
            try{
                // Read and validate all entries before touching any existing preferences.
                // Keep the two backup generations intact for manual recovery.
                ApplyBackupEntries(allowed,list);
                PlayerPrefs.Save();result="Yedek geri yüklendi. Play ile kontrol et."+ (string.IsNullOrEmpty(archive)?"":"\nÖnceki ilerleme: "+archive);return true;
            }catch(Exception e){
                try{ApplyBackupEntries(allowed,old);PlayerPrefs.Save();result="Geri yükleme başarısız; önceki kayıt geri alındı: "+e.Message;}
                catch(Exception rollback){result="Geri yükleme ve geri alma hatası. Yedek dosyaları korunuyor: "+rollback.Message;}
                return false;
            }
        }
        static void ApplyBackupEntries(Dictionary<string,byte> allowed,List<BackupEntry> list){
            foreach(var k in allowed.Keys)PlayerPrefs.DeleteKey(k);
            foreach(var e in list){
                if(e.type==2)PlayerPrefs.SetString(e.key,e.value);
                else if(e.type==1)PlayerPrefs.SetFloat(e.key,float.Parse(e.value,System.Globalization.CultureInfo.InvariantCulture));
                else PlayerPrefs.SetInt(e.key,int.Parse(e.value,System.Globalization.CultureInfo.InvariantCulture));
            }
        }
        void SetupPolishAudio(){
            harvestTone=MakeTone("Toplama",380,540,.095f);
            stockTone=MakeTone("Raf",520,410,.10f);
            deliveryTone=MakeTone("Teslimat",330,660,.24f);
            dayTone=MakeTone("Gün sonu",523,784,.33f);
        }
        void ActionAudio(AudioClip clip){
            if(muted||audioBackground||smartAudio==null||clip==null)return;
            bool important=clip==dayTone||clip==deliveryTone;
            if(!important&&Time.unscaledTime-lastActionSound<.10f)return;
            lastActionSound=Time.unscaledTime;
            if(important)audioDuck=Mathf.Max(audioDuck,.22f);
            smartAudio.PlayOneShot(clip,important?.85f:.58f);
        }
        void DestroyPolishAudio(){foreach(var clip in new[]{harvestTone,stockTone,deliveryTone,dayTone})if(clip!=null)Destroy(clip);}
        AudioClip CreatePolishedMusic(){
            const int rate=22050;const float beat=.46f;const int notes=64;
            int[] melody={60,64,67,72,67,64,62,64,62,65,69,74,69,65,64,65,64,67,71,76,71,67,65,67,62,67,71,74,71,67,62,59,
                          60,67,64,72,69,67,64,62,62,69,65,74,72,69,65,64,64,71,67,76,74,71,67,65,62,67,71,74,72,71,67,59};
            int[] bass={48,50,52,55,48,50,52,55};
            var data=new float[Mathf.RoundToInt(rate*beat*notes)];
            for(int n=0;n<notes;n++){
                int start=Mathf.RoundToInt(n*rate*beat),end=Mathf.Min(data.Length,Mathf.RoundToInt((n+1)*rate*beat));
                float hz=440f*Mathf.Pow(2f,(melody[n]-69)/12f),low=440f*Mathf.Pow(2f,(bass[n/8]-69)/12f);
                for(int i=start;i<end;i++){
                    float t=(float)(i-start)/rate,p=2f*Mathf.PI*t;
                    float env=Mathf.Clamp01(t/.016f)*Mathf.Clamp01((beat-t)/.065f)*Mathf.Exp(-t*3.1f);
                    data[i]=env*(Mathf.Sin(p*hz)*.27f+Mathf.Sin(p*hz*2f)*.045f+Mathf.Sin(p*low)*.16f);
                }
            }
            var clip=AudioClip.Create("Market original 64-note loop",data.Length,1,rate,false);clip.SetData(data,0);return clip;
        }

        // Original procedural audio, independent of gameplay RNG and saved economy.
        AudioSource cityMusicSource,cityAmbienceSource,weatherAmbienceSource,engineSource,stepSource;
        AudioClip cityMusicClip,cityAmbienceClip,rainAmbienceClip,windAmbienceClip,engineClip,footstepClip,streetStepClip;
        float ambienceVolume=.55f,audioBlend,footstepDistance,engineMotion,audioDuck;
        int footstepIndex;
        static float AudioCrossfade(float value){float t=Mathf.Clamp01(value);return t*t*(3f-2f*t);}
        bool dynamicMusic=true,audioBackground,audioPositionValid;
        Vector3 audioLastPosition;
        int audioLastContext=-1;
        AudioSource MakeAudioLayer(AudioClip clip,bool loop){
            AudioSource source=gameObject.AddComponent<AudioSource>();source.playOnAwake=false;source.loop=loop;source.spatialBlend=0;
            source.clip=clip;source.volume=0;if(loop)source.Play();return source;
        }
        static AudioClip MakeAtmosphere(string name,int kind){
            const int rate=16000;
            float duration=kind>=4 ? .16f:kind==3?2f:5f;
            int count=Mathf.RoundToInt(duration*rate);float[] data=new float[count];
            var rng=new System.Random(905+kind);float low=0,mid=0;
            for(int i=0;i<count;i++){
                float t=(float)i/rate,n=(float)(rng.NextDouble()*2-1);
                low+=(n-low)*.018f;mid+=(n-mid)*.23f;
                float sample=0;
                if(kind==0)sample=low*.68f+Mathf.Sin(t*2*Mathf.PI*48f)*.035f*(.65f+.35f*Mathf.Sin(t*2*Mathf.PI*.4f));
                else if(kind==1)sample=n*.20f+mid*.28f+low*.17f;
                else if(kind==2)sample=low*.92f+mid*.06f;
                else if(kind==3)sample=Mathf.Sin(t*2*Mathf.PI*48)*.35f+Mathf.Sin(t*2*Mathf.PI*96)*.13f+Mathf.Sin(t*2*Mathf.PI*144)*.08f;
                else {
                    float heel=(mid*.60f+low*.32f+n*(kind==5?.20f:.045f))*Mathf.Exp(-t*36f);
                    float toe=t>.047f?(mid*.38f+low*.22f)*Mathf.Exp(-(t-.047f)*44f):0f;
                    sample=heel+toe;
                }
                float edge=kind==3?1f:Mathf.Clamp01(t/(kind>=4 ? .008f:.045f))*Mathf.Clamp01((duration-t)/(kind>=4 ? .035f:.045f));
                data[i]=Mathf.Clamp(sample*edge,-.95f,.95f);
            }
            AudioClip clip=AudioClip.Create(name,count,1,rate,false);clip.SetData(data,0);return clip;
        }
        static AudioClip CreateCityMusic(){
            const int rate=22050;const float beat=.55f;
            int[] notes={57,60,64,67,64,60,62,64,55,59,62,67,62,59,60,62,57,60,64,69,67,64,60,64,55,59,62,65,64,62,59,57};
            int[] bass={45,43,45,43};
            float[] data=new float[Mathf.RoundToInt(rate*beat*notes.Length)];
            for(int i=0;i<data.Length;i++){
                float t=(float)i/rate;int note=Mathf.Min(notes.Length-1,(int)(t/beat));float local=t-note*beat;
                float hz=440f*Mathf.Pow(2f,(notes[note]-69)/12f),low=440f*Mathf.Pow(2f,(bass[note/8]-69)/12f);
                float env=Mathf.Clamp01(local/.025f)*Mathf.Clamp01((beat-local)/.08f)*Mathf.Exp(-local*2.7f);
                float phase=2f*Mathf.PI*local;
                data[i]=env*(Mathf.Sin(phase*hz)*.23f+Mathf.Sin(phase*hz*2f)*.04f+Mathf.Sin(phase*low)*.16f);
            }
            AudioClip clip=AudioClip.Create("Original city music",data.Length,1,rate,false);clip.SetData(data,0);return clip;
        }
        void SetupAudioRevolution(){
            ambienceVolume=Mathf.Clamp01(PlayerPrefs.GetFloat("MM.ambienceVolume",.55f));
            dynamicMusic=PlayerPrefs.GetInt("MM.dynamicMusic",1)==1;
            cityMusicClip=CreateCityMusic();cityAmbienceClip=MakeAtmosphere("City atmosphere",0);
            rainAmbienceClip=MakeAtmosphere("Rain",1);windAmbienceClip=MakeAtmosphere("Wind",2);
            engineClip=MakeAtmosphere("Van motor",3);footstepClip=MakeAtmosphere("Indoor footsteps",4);streetStepClip=MakeAtmosphere("Street footsteps",5);
            cityMusicSource=MakeAudioLayer(cityMusicClip,true);cityAmbienceSource=MakeAudioLayer(cityAmbienceClip,true);
            weatherAmbienceSource=MakeAudioLayer(rainAmbienceClip,true);engineSource=MakeAudioLayer(engineClip,true);stepSource=MakeAudioLayer(null,false);
        }
        void SaveAudioRevolution(){
            PlayerPrefs.SetFloat("MM.ambienceVolume",ambienceVolume);PlayerPrefs.SetInt("MM.dynamicMusic",dynamicMusic?1:0);
        }
        void AudioBackground(bool paused){
            audioBackground=paused;audioPositionValid=false;footstepDistance=0;audioDuck=0f;
            if(paused&&smartAudio!=null)smartAudio.Stop();
            foreach(AudioSource source in new[]{cityMusicSource,cityAmbienceSource,weatherAmbienceSource,engineSource,stepSource})if(source!=null){
                if(paused){if(source==stepSource)source.Stop();else source.Pause();}
                else if(source!=stepSource)source.UnPause();
            }
        }
        void ApplyAudioRevolution(){
            if(cityMusicSource==null)return;
            if(muted){cityMusicSource.volume=cityAmbienceSource.volume=weatherAmbienceSource.volume=engineSource.volume=stepSource.volume=0;stepSource.Stop();}
            else if(stepSource!=null)stepSource.volume=effectsVolume*.45f;
            if(muted&&smartAudio!=null)smartAudio.Stop();
        }
        float menuMusicGain=1f;
        void TickAudioRevolution(float dt){
            if(cityMusicSource==null||audioBackground||player==null)return;
            bool playing=mobilePage==0&&!buildMode&&!businessPanel&&!cityBranchPanel&&!branchLocalPanel;
            bool outdoors=cityMode&&insideBranch<0,driving=outdoors&&vehicleDriving;
            int context=playing?(driving?3:outdoors?2:depotView?4:1):0;
            Vector3 position=player.position;float distance=0;
            if(audioPositionValid&&context==audioLastContext&&playing){
                float travelled=Vector3.Distance(position,audioLastPosition);
                if(travelled<=1.25f)distance=travelled;else footstepDistance=0f;
            }
            else footstepDistance=0;
            audioLastPosition=position;audioLastContext=context;audioPositionValid=true;
            float targetBlend=dynamicMusic&&playing&&outdoors?1f:0f;
            audioBlend=Mathf.MoveTowards(audioBlend,targetBlend,dt*.8f);
            audioDuck=Mathf.MoveTowards(audioDuck,0f,dt*.65f);
            menuMusicGain=Mathf.MoveTowards(menuMusicGain,playing?1f:.58f,dt*1.6f);
            float music=muted?0:musicVolume*.22f*(1f-audioDuck)*menuMusicGain;
            float blend=AudioCrossfade(audioBlend);
            musicSource.volume=music*(1f-blend);cityMusicSource.volume=music*blend;
            float ambience=muted?0:ambienceVolume;
            float fade=dt*1.8f;
            cityAmbienceSource.volume=Mathf.MoveTowards(cityAmbienceSource.volume,playing&&outdoors?ambience*.34f:0,fade);
            int weather=LifeWeather;AudioClip weatherClip=weather==2?rainAmbienceClip:windAmbienceClip;
            if(weatherAmbienceSource.clip!=weatherClip){
                weatherAmbienceSource.volume=Mathf.MoveTowards(weatherAmbienceSource.volume,0,fade);
                if(weatherAmbienceSource.volume<=.001f){weatherAmbienceSource.Stop();weatherAmbienceSource.clip=weatherClip;weatherAmbienceSource.Play();}
            }else{
                float intensity=weather==2 ? .48f:weather==3 ? .30f:weather==1 ? .11f:0;
                weatherAmbienceSource.volume=Mathf.MoveTowards(weatherAmbienceSource.volume,playing?ambience*intensity*(outdoors||depotView?1f:.22f):0,fade);
            }
            engineMotion=Mathf.MoveTowards(engineMotion,driving&&playing?Mathf.Clamp01(vehicleSpeed/Mathf.Max(.01f,VehicleTopSpeed)):0,dt*3f);
            engineSource.pitch=(truckActive?.70f:.84f)+engineMotion*.48f;
            engineSource.volume=Mathf.MoveTowards(engineSource.volume,driving&&playing?ambience*(.10f+engineMotion*.23f):0,fade);
            if(muted){ApplyAudioRevolution();return;}
            if(playing&&!driving&&!depotView){
                footstepDistance+=distance;
                float stride=Mathf.Lerp(.54f,.74f,Mathf.Clamp01(distance/Mathf.Max(.001f,dt*4.6f)));
                if(footstepDistance>=stride){
                    footstepDistance%=stride;footstepIndex=(footstepIndex+1)%4;
                    stepSource.pitch=.94f+footstepIndex*.035f;
                    stepSource.volume=effectsVolume*.45f;
                    stepSource.PlayOneShot(outdoors?streetStepClip:footstepClip,footstepIndex%2==0?.86f:1f);
                }
            }else footstepDistance=0;
        }
        void DestroyAudioRevolution(){
            foreach(AudioSource source in new[]{cityMusicSource,cityAmbienceSource,weatherAmbienceSource,engineSource,stepSource})if(source!=null){source.Stop();source.clip=null;Destroy(source);}
            foreach(AudioClip clip in new[]{cityMusicClip,cityAmbienceClip,rainAmbienceClip,windAmbienceClip,engineClip,footstepClip,streetStepClip})if(clip!=null)Destroy(clip);
        }
    }
}
