using UnityEngine;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        const int BranchCount=3;
        static readonly string[] BranchNames={"Mahalle Marketi","Şehir Marketi","Premium Market"};
        static readonly int[] BranchCosts={900,1800,3200},BranchManagerCosts={250,400,600};
        static readonly float[] BranchIntervals={8f,6f,4.5f};
        int branchCount,branchPage,branchRevenue,branchUnits,economyBranchStart;
        readonly int[] branchLevel=new int[BranchCount],branchProduct=new int[BranchCount],branchStock=new int[BranchCount],branchSales=new int[BranchCount],branchIncome=new int[BranchCount];
        readonly bool[] branchManager=new bool[BranchCount],branchAuto=new bool[BranchCount];
        readonly float[] branchClock=new float[BranchCount],branchSupplyClock=new float[BranchCount];
        int BranchCapacity(int id)=>12+branchLevel[id]*6;
        int BranchPayroll()=> (branchCount>0&&branchManager[0]?12:0)+(branchCount>1&&branchManager[1]?18:0)+(branchCount>2&&branchManager[2]?24:0)+BranchCashierPayroll();
        int BranchUtilities(){int total=0;for(int id=0;id<branchCount;id++)total+=6+id*4+branchLevel[id]*2;return total;}
        bool BranchPrerequisite(int id)=>warehouseOpen&&(id==0?businessWing:id==1?factoryOpen:megaLevel>=1);
        // A bounded regional demand multiplier affects the existing sale clock only.
        static float RegionalDemand(int branch,int state,int department,bool promotion){
            float factor=state==2?1.18f:state==3?.84f:state==1?.94f:state==4?1.06f:1f;
            if(branch==0)factor*=department==0||department==1||department==5||department==6?1.10f:.94f;
            else if(branch==1)factor*=department==2||department==3||department==4?1.12f:1f;
            else factor*=department==7||department==8?1.14f:1f;
            if(promotion)factor*=.90f;
            return Mathf.Clamp(factor,.72f,1.35f);
        }
        float BranchDemand(int id)=>RegionalDemand(id,economyState,ShelfDepartment(branchProduct[id]),RivalPromotion(id==2?1:0));
        float BranchBaseInterval(int id)=>BranchIntervals[id]/(1f+branchLevel[id]*.20f);
        float BranchSaleInterval(int id)=>BranchBaseInterval(id)/BranchDemand(id);
        readonly int[] branchTodayRevenue=new int[BranchCount],branchTodayReplacement=new int[BranchCount],branchLastContribution=new int[BranchCount];
        int branchMetricsDay,branchMetricsLastDay;
        static int BranchContribution(int revenue,int replacement,int overhead)=>EmpireInt((long)Mathf.Max(0,revenue)-Mathf.Max(0,replacement)-Mathf.Max(0,overhead));
        int BranchDailyOverhead(int id)=>BranchOverhead(id,branchLevel[id],branchManager[id],branchCashier[id]);
        void LoadBranchMetrics(){
            branchMetricsDay=PlayerPrefs.GetInt("MM.branchMetricsDay",0);
            branchMetricsLastDay=Mathf.Clamp(PlayerPrefs.GetInt("MM.branchMetricsLastDay",0),0,economyDay);
            for(int id=0;id<BranchCount;id++){
                branchTodayRevenue[id]=branchMetricsDay==economyDay?Mathf.Max(0,PlayerPrefs.GetInt("MM.branchTodayRevenue"+id,0)):0;
                branchTodayReplacement[id]=branchMetricsDay==economyDay?Mathf.Max(0,PlayerPrefs.GetInt("MM.branchTodayReplacement"+id,0)):0;
                branchLastContribution[id]=PlayerPrefs.GetInt("MM.branchLastContribution"+id,0);
            }
            branchMetricsDay=economyDay;
        }
        void SaveBranchMetrics(){
            PlayerPrefs.SetInt("MM.branchMetricsDay",branchMetricsDay);PlayerPrefs.SetInt("MM.branchMetricsLastDay",branchMetricsLastDay);
            for(int id=0;id<BranchCount;id++){
                PlayerPrefs.SetInt("MM.branchTodayRevenue"+id,branchTodayRevenue[id]);
                PlayerPrefs.SetInt("MM.branchTodayReplacement"+id,branchTodayReplacement[id]);
                PlayerPrefs.SetInt("MM.branchLastContribution"+id,branchLastContribution[id]);
            }
        }
        void TrackBranchSale(int id,int paid){
            branchTodayRevenue[id]=EmpireInt((long)branchTodayRevenue[id]+paid);
            branchTodayReplacement[id]=EmpireInt((long)branchTodayReplacement[id]+SupplyUnitCost(branchProduct[id],0));
        }
        void CloseBranchMetrics(){
            branchMetricsLastDay=economyDay;
            for(int id=0;id<BranchCount;id++){
                branchLastContribution[id]=id<branchCount?BranchContribution(branchTodayRevenue[id],branchTodayReplacement[id],BranchDailyOverhead(id)):0;
                branchTodayRevenue[id]=branchTodayReplacement[id]=0;
            }
            branchMetricsDay=EmpireInt((long)economyDay+1);
        }
        void LoadFranchise(){
            branchCount=warehouseOpen?Mathf.Clamp(PlayerPrefs.GetInt("MM.branchCount",0),0,BranchCount):0;
            while(branchCount>0&&!BranchPrerequisite(branchCount-1))branchCount--;
            branchRevenue=Mathf.Max(0,PlayerPrefs.GetInt("MM.branchRevenue",0));branchUnits=Mathf.Max(0,PlayerPrefs.GetInt("MM.branchUnits",0));
            for(int id=0;id<branchCount;id++){
                branchLevel[id]=Mathf.Clamp(PlayerPrefs.GetInt("MM.branchLevel"+id,0),0,3);
                branchProduct[id]=Mathf.Clamp(PlayerPrefs.GetInt("MM.branchProduct"+id,0),0,ProductCount-1);
                if(!IsUnlocked(branchProduct[id]))branchProduct[id]=0;
                branchStock[id]=Mathf.Clamp(PlayerPrefs.GetInt("MM.branchStock"+id,0),0,BranchCapacity(id));
                branchSales[id]=Mathf.Max(0,PlayerPrefs.GetInt("MM.branchSales"+id,0));
                branchIncome[id]=Mathf.Max(0,PlayerPrefs.GetInt("MM.branchIncome"+id,0));
                branchManager[id]=PlayerPrefs.GetInt("MM.branchManager"+id,0)==1;
                branchAuto[id]=branchManager[id]&&PlayerPrefs.GetInt("MM.branchAuto"+id,1)==1;
                branchClock[id]=Mathf.Clamp(PlayerPrefs.GetFloat("MM.branchClock"+id,0),0,BranchBaseInterval(id)/.72f);
            }
            LoadFranchisePro();
        }
        void SaveFranchise(){
            PlayerPrefs.SetInt("MM.branchCount",branchCount);PlayerPrefs.SetInt("MM.branchRevenue",branchRevenue);PlayerPrefs.SetInt("MM.branchUnits",branchUnits);
            for(int id=0;id<BranchCount;id++){
                PlayerPrefs.SetInt("MM.branchLevel"+id,branchLevel[id]);PlayerPrefs.SetInt("MM.branchProduct"+id,branchProduct[id]);
                PlayerPrefs.SetInt("MM.branchStock"+id,branchStock[id]);PlayerPrefs.SetInt("MM.branchSales"+id,branchSales[id]);PlayerPrefs.SetInt("MM.branchIncome"+id,branchIncome[id]);
                PlayerPrefs.SetInt("MM.branchManager"+id,branchManager[id]?1:0);PlayerPrefs.SetInt("MM.branchAuto"+id,branchAuto[id]?1:0);
                PlayerPrefs.SetFloat("MM.branchClock"+id,branchClock[id]);
            }
            SaveFranchisePro();
        }
        static int BranchTransferQuantity(int reserveStock,int space,int requested,int floor)=>
            Mathf.Max(0,Mathf.Min(requested,Mathf.Min(Mathf.Max(0,reserveStock-floor),space)));
        int TransferBranchStock(int id,int requested,bool automatic){
            if(id<0||id>=branchCount||!warehouseOpen||requested<=0)return 0;
            int product=branchProduct[id];if(!IsUnlocked(product))return 0;
            int amount=BranchTransferQuantity(reserve[product],BranchCapacity(id)-branchStock[id],requested,automatic?EmpireReserveFloor(empireSupplyPolicy):0);
            if(amount<=0)return 0;
            reserve[product]-=amount;branchStock[id]+=amount;return amount;
        }
        int ReturnBranchStock(int id){
            if(id<0||id>=branchCount||!warehouseOpen)return 0;
            int product=branchProduct[id],amount=Mathf.Min(branchStock[id],OrderSpace(product));
            if(amount<=0)return 0;
            branchStock[id]-=amount;reserve[product]+=amount;return amount;
        }
        int branchSupplyCursor;
        void TickFranchise(float dt){
            TickFleet(dt);bool changed=false;
            for(int n=0;n<branchCount;n++){
                int id=(branchSupplyCursor+n)%branchCount;
                if(branchManager[id]&&branchAuto[id]){
                    branchSupplyClock[id]+=dt;
                    if(branchSupplyClock[id]>=3f){
                        branchSupplyClock[id]=0;
                        if(branchStock[id]<=BranchCapacity(id)/2&&TransferBranchStock(id,4,true)>0){changed=true;Refresh();}
                    }
                }
                if(id==insideBranch){TickBranchInterior(dt);continue;}
                if(branchStock[id]==0){branchClock[id]=0;continue;}
                branchClock[id]+=dt;
                if(branchClock[id]<BranchSaleInterval(id))continue;
                branchClock[id]=0;
                RecordBranchSale(id,false);
                changed=true;
            }
            if(branchCount>0)branchSupplyCursor=(branchSupplyCursor+1)%branchCount;
            if(changed)QueueCheckpoint();
        }
        void FranchiseGUI(float x,float y,float width){
            float left=x+20,area=width-40;
            GUI.Label(new Rect(left,y+99,area,30),$"MARKET ZİNCİRİ • {1+branchCount}/4 market",heading);
            GUI.Label(new Rect(left,y+133,area,28),$"Şube geliri: {branchRevenue:N0} ₺ • {branchUnits} ürün • Maaş {BranchPayroll()} ₺/gün",small);
            for(int id=0;id<BranchCount;id++){
                if(PremiumNav(new Rect(left+id*area/3,y+168,area/3-5,36),BranchNames[id],branchPage==id))branchPage=id;
            }
            int b=branchPage;
            if(b>=branchCount){
                GUI.Label(new Rect(left,y+220,area,32),BranchNames[b]+" • "+BranchCosts[b]+" ₺",heading);
                string requirement=b==0?"Rezerv depo ve yeni market bölgesi":b==1?"Fabrika":"İlk Mega reyon";
                GUI.Label(new Rect(left,y+258,area,46),"Gerekli: "+requirement+". Şubeler sırayla açılır.",uiMuted);
                GUI.enabled=b==branchCount&&BranchPrerequisite(b)&&money>=BranchCosts[b];
                if(GUI.Button(new Rect(left,y+316,area,52),"ŞUBEYİ AÇ",btn)){
                    Spend(BranchCosts[b]);branchCount++;message=BranchNames[b]+" açıldı!";SmartSound(false);Save();
                }
                GUI.enabled=true;
                GUI.Label(new Rect(left,y+392,area,55),"Şubeler bağımsız stokla, aktif oyun sırasında satış yapar. Ana markette oynamaya devam edebilirsin.",uiMuted);return;
            }
            GUI.Label(new Rect(left,y+210,area,28),$"Stok {branchStock[b]}/{BranchCapacity(b)} • Talep %{BranchDemand(b)*100f:0} • Bugün {branchTodayRevenue[b]:N0} ₺",small);
            DrawToneMeter(new Rect(left,y+241,area,9),(float)branchStock[b]/BranchCapacity(b),branchStock[b]<=BranchCapacity(b)/2?premiumAmberTex:premiumAccentTex);
            int product=branchProduct[b];
            GUI.enabled=branchStock[b]==0&&(insideBranch!=b||branchCustomerPhase==0);
            if(GUI.Button(new Rect(left,y+262,area*.5f-4,38),ProductName(product)+" >",secondaryButton)){
                for(int j=1;j<=ProductCount;j++){int next=(product+j)%ProductCount;if(IsUnlocked(next)){branchProduct[b]=next;branchClock[b]=0;Save();break;}}
            }
            GUI.enabled=reserve[product]>0&&branchStock[b]<BranchCapacity(b);
            float transferWidth=(area*.5f-8)*.5f;
            if(GUI.Button(new Rect(left+area*.5f+4,y+262,transferWidth,38),"+4",btn)){if(TransferBranchStock(b,4,false)>0){Refresh();if(insideBranch==b)SyncBranchVisuals(b);Save();}}
            if(GUI.Button(new Rect(left+area*.5f+8+transferWidth,y+262,transferWidth,38),"DOLDUR",secondaryButton)){if(TransferBranchStock(b,BranchCapacity(b),false)>0){Refresh();if(insideBranch==b)SyncBranchVisuals(b);Save();}}
            GUI.enabled=branchStock[b]>0&&OrderSpace(product)>0;
            if(GUI.Button(new Rect(left,y+307,area*.5f-4,38),"STOĞU GERİ AL",secondaryButton)){if(ReturnBranchStock(b)>0)Save();}
            int upgrade=180*(b+1)*(branchLevel[b]+1);
            GUI.enabled=branchLevel[b]<3&&money>=upgrade;
            if(GUI.Button(new Rect(left+area*.5f+4,y+307,area*.5f-4,38),branchLevel[b]==3?"ŞUBE MAX":$"GELİŞTİR • {upgrade} ₺",btn)){Spend(upgrade);branchLevel[b]++;Save();}
            GUI.enabled=branchManager[b]||money>=BranchManagerCosts[b];
            if(GUI.Button(new Rect(left,y+353,area,40),branchManager[b]?(branchAuto[b]?"YÖNETİCİ • OTO TEDARİK AÇIK":"YÖNETİCİ • OTO TEDARİK KAPALI"):$"YÖNETİCİ İŞE AL • {BranchManagerCosts[b]} ₺",btn)){
                if(branchManager[b])branchAuto[b]=!branchAuto[b];else{Spend(BranchManagerCosts[b]);branchManager[b]=true;branchAuto[b]=true;}
                Save();
            }
            GUI.enabled=true;
            int clerkCost=BranchCashierCost(b);
            GUI.enabled=!branchCashier[b]&&money>=clerkCost;
            if(GUI.Button(new Rect(left,y+402,area*.5f-4,38),branchCashier[b]?"KASİYER HAZIR":"KASİYER AL "+clerkCost+" ₺",secondaryButton)){Spend(clerkCost);branchCashier[b]=true;Save();}
            GUI.enabled=true;
            GUI.Label(new Rect(left+area*.5f+4,y+400,area*.5f-4,43),$"Fiyat {prices[branchProduct[b]]} ₺ • Tahmini katkı {BranchContribution(branchTodayRevenue[b],branchTodayReplacement[b],BranchDailyOverhead(b)):+0;-0;0} ₺\n{(branchMetricsLastDay>0?"Önceki gün "+branchLastContribution[b]+" ₺":"İlk ölçüm günü")} • Net kâr değil",uiMuted);
        }
    }
}
