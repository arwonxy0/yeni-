using UnityEngine;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        string rewardDate;
        int rewardUnitsStart,rewardGrossStart,rewardDailyMask,rewardAchievementMask,rewardRankMask,rewardTab;
        float rewardClock;
        // Lifetime sales are retained from older releases. This rank is independent of movement upgrades.
        static readonly int[] RankSales={0,10,30,75,150,300,600};
        static readonly int[] RankCash={0,40,90,160,260,450,800};
        static readonly string[] RankNames={"Çırak","Esnaf","Marketçi","Uzman","Yönetici","Girişimci","Market Kralı"};
        static readonly string[] AchievementNames={"İlk alışveriş","50 alışveriş","İlk çalışan","Otomatik kasa","İlk genişleme","Atölye sahibi","Yeni market bölgesi","Fabrika sahibi","100 ürün sat","Tam fabrika seviyesi"};
        static readonly int[] AchievementGoals={1,50,1,1,1,1,1,1,100,3};
        static readonly int[] AchievementCash={20,90,40,60,55,80,120,180,120,240};
        int achievementPage;
        // Game-calendar events are separate from existing real-calendar daily rewards.
        int eventClaimDay,eventFestivalClaimDay,eventWeek,eventWeekUnitsStart,eventWeekClaimed;
        static readonly string[] GameEventNames={"Satış maratonu","Dolu sepetler","Ciro hedefi"};
        static readonly int[] GameEventGoals={6,10,120},GameEventCash={35,45,50};
        const int EventWeekGoal=40,EventWeekCash=160,EventFestivalGoal=14,EventFestivalCash=100;
        static int EventWeekNumber(int day)=>1+(Mathf.Max(1,day)-1)/7;
        static int GameEventKind(int day)=>(Mathf.Max(1,day)-1)%3;
        static bool EventRewardAvailable(int period,int claimed,int progress,int goal)=>period>0&&claimed<period&&progress>=goal;
        static float GameEventDemandFactor(int day){
            int d=1+(Mathf.Max(1,day)-1)%7;
            return d==3?.94f:d==5?.93f:1f;
        }
        int EventDailyUnits(){
            long sum=0;for(int id=0;id<ProductCount;id++)sum+=dailyProductSales[id];
            return EmpireInt(sum);
        }
        int GameEventProgress(int kind)=>kind==0?Mathf.Max(0,sales-marketSaleStart):kind==1?EventDailyUnits():Mathf.Max(0,gross-economyGrossStart);
        void LoadGameEvents(){
            eventClaimDay=Mathf.Clamp(PlayerPrefs.GetInt("MM.eventClaimDay",0),0,economyDay);
            eventFestivalClaimDay=Mathf.Clamp(PlayerPrefs.GetInt("MM.eventFestivalClaimDay",0),0,economyDay);
            eventWeek=Mathf.Clamp(PlayerPrefs.GetInt("MM.eventWeek",0),0,EventWeekNumber(economyDay));
            eventWeekUnitsStart=Mathf.Clamp(PlayerPrefs.GetInt("MM.eventWeekUnitsStart",unitsSold),0,unitsSold);
            eventWeekClaimed=Mathf.Clamp(PlayerPrefs.GetInt("MM.eventWeekClaimed",0),0,EventWeekNumber(economyDay));
            SyncGameEventWeek();
        }
        void SaveGameEvents(){
            PlayerPrefs.SetInt("MM.eventClaimDay",eventClaimDay);
            PlayerPrefs.SetInt("MM.eventFestivalClaimDay",eventFestivalClaimDay);
            PlayerPrefs.SetInt("MM.eventWeek",eventWeek);
            PlayerPrefs.SetInt("MM.eventWeekUnitsStart",eventWeekUnitsStart);
            PlayerPrefs.SetInt("MM.eventWeekClaimed",eventWeekClaimed);
        }
        void SyncGameEventWeek(){
            int week=EventWeekNumber(economyDay);
            if(eventWeek==week)return;
            eventWeek=week;eventWeekUnitsStart=unitsSold;
        }
        void ClaimGameEvent(int type){
            if(LanRunning)return;
            SyncGameEventWeek();
            if(type==0){
                int kind=GameEventKind(economyDay);
                if(!EventRewardAvailable(economyDay,eventClaimDay,GameEventProgress(kind),GameEventGoals[kind]))return;
                eventClaimDay=economyDay;AwardReward(GameEventCash[kind],"Oyun günü etkinliği!");
            }else if(type==1){
                if(!EventRewardAvailable(eventWeek,eventWeekClaimed,unitsSold-eventWeekUnitsStart,EventWeekGoal))return;
                eventWeekClaimed=eventWeek;AwardReward(EventWeekCash,"Haftalık etkinlik!");
            }else if(type==2&&LifeFestival){
                if(!EventRewardAvailable(economyDay,eventFestivalClaimDay,EventDailyUnits(),EventFestivalGoal))return;
                eventFestivalClaimDay=economyDay;AwardReward(EventFestivalCash,"Festival ödülü!");
            }
        }
        void GameEventsGUI(float x,float y,float width){
            float left=x+20,area=width-40;
            int kind=GameEventKind(economyDay);
            GUI.Label(new Rect(left,y+145,area,28),$"OYUN GÜNÜ {economyDay} • HAFTA {eventWeek}",heading);
            if(RewardRow(left,y+187,area,GameEventNames[kind],GameEventProgress(kind),GameEventGoals[kind],GameEventCash[kind],eventClaimDay>=economyDay))ClaimGameEvent(0);
            if(RewardRow(left,y+249,area,"Haftalık ürün satışı",unitsSold-eventWeekUnitsStart,EventWeekGoal,EventWeekCash,eventWeekClaimed>=eventWeek))ClaimGameEvent(1);
            if(LifeFestival){
                if(RewardRow(left,y+311,area,FestivalNames[LifeSeason],EventDailyUnits(),EventFestivalGoal,EventFestivalCash,eventFestivalClaimDay>=economyDay))ClaimGameEvent(2);
            }else GUI.Label(new Rect(left,y+311,area,44),$"Yaklaşan festival: {FestivalNames[LifeSeason]} • {7-LifeDay} oyun günü",small);
            GUI.Label(new Rect(left,y+370,area,28),LifeDay==3?"Bugün hareketli alışveriş":LifeDay==5?"Bugün yoğun alışveriş":"Etkinlik takvimi: 3, 5 ve 7. gün",small);
            GUI.Label(new Rect(left,y+406,area,45),"Hedefler ana market satışlarını sayar. Ödülü gün/hafta bitmeden al. Eski görevler ayrı çalışır.",uiMuted);
        }
        int RankIndex{
            get{int rank=0;for(int i=1;i<RankSales.Length;i++)if(sales>=RankSales[i])rank=i;return rank;}
        }
        void LoadRewards(){
            rewardDate=PlayerPrefs.GetString("MM.rewardDate","");
            rewardUnitsStart=Mathf.Clamp(PlayerPrefs.GetInt("MM.rewardUnitsStart",unitsSold),0,unitsSold);
            rewardGrossStart=Mathf.Clamp(PlayerPrefs.GetInt("MM.rewardGrossStart",gross),0,gross);
            rewardDailyMask=PlayerPrefs.GetInt("MM.rewardDailyMask",0)&3;
            rewardAchievementMask=PlayerPrefs.GetInt("MM.rewardAchievementMask",0)&1023;
            rewardRankMask=PlayerPrefs.GetInt("MM.rewardRankMask",0)&126;
            CheckRewardDay();
        }
        void SaveRewards(){
            PlayerPrefs.SetString("MM.rewardDate",rewardDate??Today());
            PlayerPrefs.SetInt("MM.rewardUnitsStart",rewardUnitsStart);PlayerPrefs.SetInt("MM.rewardGrossStart",rewardGrossStart);
            PlayerPrefs.SetInt("MM.rewardDailyMask",rewardDailyMask);PlayerPrefs.SetInt("MM.rewardAchievementMask",rewardAchievementMask);
            PlayerPrefs.SetInt("MM.rewardRankMask",rewardRankMask);
        }
        void CheckRewardDay(){
            string today=Today();
            // Forward dates only; changing the clock backward cannot reset completed tasks.
            if(string.IsNullOrEmpty(rewardDate)||string.CompareOrdinal(today,rewardDate)>0){
                rewardDate=today;rewardUnitsStart=unitsSold;rewardGrossStart=gross;rewardDailyMask=0;
            }
        }
        void TickRewards(float dt){
            rewardClock+=dt;if(rewardClock<5f)return;rewardClock=0;
            string previous=rewardDate;CheckRewardDay();if(previous!=rewardDate)Save();
        }
        bool RewardBit(int mask,int index)=>(mask&(1<<index))!=0;
        void AwardReward(int cash,string label){
            money=EmpireInt((long)money+cash);bonuses=EmpireInt((long)bonuses+cash);message=label+" +"+cash+" ₺";SmartSound(false);Save();
        }
        void ClaimDailySales(){
            CheckDay();
            if(dailyClaimed||DailyProgress<DailyTarget)return;
            dailyClaimed=true;AwardReward(DailyReward,"Günlük satış ödülü!");
        }
        void ClaimDailyExtra(int id){
            if(id<0||id>1)return;
            CheckRewardDay();
            int progress=id==0?unitsSold-rewardUnitsStart:gross-rewardGrossStart;
            int goal=id==0?24:500;
            if(RewardBit(rewardDailyMask,id)||progress<goal)return;
            rewardDailyMask|=1<<id;AwardReward(id==0?110:130,"Günlük görev tamamlandı!");
        }
        int AchievementValue(int id){
            switch(id){
                case 0:case 1:return sales;
                case 2:return restockerHired||cashierHired?1:0;
                case 3:return cashierHired?1:0;
                case 4:return expanded?1:0;
                case 5:return production?1:0;
                case 6:return businessWing?1:0;
                case 7:return factoryOpen?1:0;
                case 8:return unitsSold;
                case 9:return factoryLevel;
                default:return 0;
            }
        }
        void ClaimAchievement(int id){
            if(id<0||id>=AchievementGoals.Length||RewardBit(rewardAchievementMask,id)||AchievementValue(id)<AchievementGoals[id])return;
            rewardAchievementMask|=1<<id;AwardReward(AchievementCash[id],"Başarım ödülü!");
        }
        void ClaimRank(int id){
            if(id<=0||id>=RankSales.Length||RewardBit(rewardRankMask,id)||sales<RankSales[id])return;
            rewardRankMask|=1<<id;AwardReward(RankCash[id],"Rütbe ödülü!");
        }
        bool RewardRow(float x,float y,float width,string label,int progress,int target,int cash,bool claimed){
            GUI.Label(new Rect(x,y,245,25),label,small);
            float barWidth=150,fill=Mathf.Clamp01((float)progress/Mathf.Max(1,target));
            GUI.DrawTexture(new Rect(x+255,y+6,barWidth,12),markerTex);
            if(fill>0)GUI.DrawTexture(new Rect(x+255,y+6,barWidth*fill,12),buttonTex);
            GUI.Label(new Rect(x+255,y+19,barWidth,19),$"{Mathf.Clamp(progress,0,target)}/{target}",small);
            GUI.enabled=!claimed&&progress>=target;
            bool clicked=GUI.Button(new Rect(x+width-148,y,128,34),claimed?"ALINDI":$"{cash} ₺ • AL",btn);
            GUI.enabled=true;return clicked;
        }
        int ClaimableDailyCount(){
            return (!dailyClaimed&&DailyProgress>=DailyTarget?1:0)+(!RewardBit(rewardDailyMask,0)&&unitsSold-rewardUnitsStart>=24?1:0)+(!RewardBit(rewardDailyMask,1)&&gross-rewardGrossStart>=500?1:0);
        }
        void ClaimAllDaily(){
            CheckDay();CheckRewardDay();int count=ClaimableDailyCount();if(count==0)return;
            // Each original claim path checks its own flag and saves; no duplicate awards.
            ClaimDailySales();ClaimDailyExtra(0);ClaimDailyExtra(1);
            message=count+" günlük görev ödülü alındı.";
        }
        // Career milestones are separate from the original achievements and rank rewards.
        static readonly string[] CareerNames={"İlk 25 alışveriş","250 ürün sat","İlk rezerv depo","İlk fabrika","20 ürün kategorisi","40 ürün kategorisi","60 ürün kategorisi","İlk şube","3 şube aç","50 filo teslimatı","10 özel sipariş","1000 alışveriş"};
        static readonly int[] CareerGoals={25,250,1,1,20,40,60,1,3,50,10,1000};
        static readonly int[] CareerCash={100,250,120,300,350,550,850,400,1000,350,200,1500};
        int careerMask,careerPage,localOrderDay,localOrderMask,localOrderCompleted,localOrderUnits,localOrderRevenue;
        readonly int[] localOrderProduct=new int[2];
        int UnlockedCareerProducts(){int count=0;for(int id=0;id<ProductCount;id++)if(IsUnlocked(id))count++;return count;}
        int CareerValue(int id){
            switch(id){
                case 0:case 11:return sales;
                case 1:return unitsSold;
                case 2:return warehouseOpen?1:0;
                case 3:return factoryOpen?1:0;
                case 4:case 5:case 6:return UnlockedCareerProducts();
                case 7:case 8:return branchCount;
                case 9:return fleetUnits;
                case 10:return localOrderCompleted;
                default:return 0;
            }
        }
        static bool CareerCanClaim(int mask,int id,int progress,int goal)=>id>=0&&id<12&&(mask&(1<<id))==0&&progress>=goal;
        void ClaimCareer(int id){
            if(LanRunning||id<0||id>=CareerGoals.Length||!CareerCanClaim(careerMask,id,CareerValue(id),CareerGoals[id]))return;
            int cash=CareerCash[id];if(money>int.MaxValue-cash||bonuses>int.MaxValue-cash)return;
            careerMask|=1<<id;AwardReward(cash,"Kariyer hedefi: "+CareerNames[id]);
        }
        int CareerClaimedCount(){int count=0;for(int i=0;i<CareerGoals.Length;i++)if(RewardBit(careerMask,i))count++;return count;}
        void CareerGUI(float x,float y,float width){
            float left=x+24,area=width-48;
            int claimed=CareerClaimedCount();
            GUI.Label(new Rect(left,y+143,area,28),$"KARİYER YOLCULUĞU • {claimed}/{CareerGoals.Length} ödül",heading);
            DrawMeter(new Rect(left,y+175,area,7),claimed/(float)CareerGoals.Length);
            for(int i=careerPage*4;i<Mathf.Min(CareerGoals.Length,careerPage*4+4);i++){
                float yy=y+192+(i-careerPage*4)*48;
                if(RewardRow(left,yy,area,CareerNames[i],CareerValue(i),CareerGoals[i],CareerCash[i],RewardBit(careerMask,i)))ClaimCareer(i);
            }
            if(GUI.Button(new Rect(left,y+402,110,35),"< ÖNCEKİ",secondaryButton))careerPage=(careerPage+2)%3;
            GUI.Label(new Rect(left+120,y+402,90,35),$"{careerPage+1}/3",uiCentered);
            if(GUI.Button(new Rect(left+220,y+402,110,35),"SONRAKİ >",secondaryButton))careerPage=(careerPage+1)%3;
            GUI.Label(new Rect(left+345,y+402,area-345,35),"Kalıcı, tek seferlik ödüller.",uiMuted);
        }
        // Local pickup orders use shelf inventory, not the wholesale depot.
        static int LocalOrderQuantity(int slot)=>slot==0?3:5;
        static int LocalOrderQuote(int basePrice,int quantity)=>Mathf.Max(1,EmpireInt((long)Mathf.Max(1,basePrice)*quantity*115/100));
        static bool LocalOrderAllowed(int mask,int slot,int stock,int quantity,int cash,int gross,int quote)=>
            slot>=0&&slot<2&&(mask&(1<<slot))==0&&quantity>0&&stock>=quantity&&quote>0&&cash<=int.MaxValue-quote&&gross<=int.MaxValue-quote;
        void SyncLocalOrders(){
            if(localOrderDay==economyDay)return;
            localOrderDay=economyDay;localOrderMask=0;
            int count=UnlockedCareerProducts();
            for(int slot=0;slot<2;slot++){
                int wanted=(int)(((long)Mathf.Max(1,economyDay)*3+slot)%Mathf.Max(1,count));
                int found=0;
                for(int id=0;id<ProductCount;id++)if(IsUnlocked(id)){if(wanted--==0){found=id;break;}}
                localOrderProduct[slot]=found;
            }
        }
        void LoadCareerContent(){
            careerMask=PlayerPrefs.GetInt("MM.careerMask",0)&4095;
            localOrderDay=PlayerPrefs.GetInt("MM.localOrderDay",0);
            localOrderMask=PlayerPrefs.GetInt("MM.localOrderMask",0)&7;
            localOrderCompleted=Mathf.Max(0,PlayerPrefs.GetInt("MM.localOrderCompleted",0));
            localOrderUnits=Mathf.Max(0,PlayerPrefs.GetInt("MM.localOrderUnits",0));
            localOrderRevenue=Mathf.Max(0,PlayerPrefs.GetInt("MM.localOrderRevenue",0));
            for(int i=0;i<2;i++){int id=PlayerPrefs.GetInt("MM.localOrderProduct"+i,0);localOrderProduct[i]=IsUnlocked(id)?id:0;}
            SyncLocalOrders();
        }
        void SaveCareerContent(){
            PlayerPrefs.SetInt("MM.careerMask",careerMask);
            PlayerPrefs.SetInt("MM.localOrderDay",localOrderDay);PlayerPrefs.SetInt("MM.localOrderMask",localOrderMask);
            PlayerPrefs.SetInt("MM.localOrderCompleted",localOrderCompleted);PlayerPrefs.SetInt("MM.localOrderUnits",localOrderUnits);PlayerPrefs.SetInt("MM.localOrderRevenue",localOrderRevenue);
            for(int i=0;i<2;i++)PlayerPrefs.SetInt("MM.localOrderProduct"+i,localOrderProduct[i]);
        }
        bool CanDeliverLocalOrder(int slot){
            if(LanRunning||localOrderDay!=economyDay||slot<0||slot>=2)return false;
            int id=localOrderProduct[slot],quantity=LocalOrderQuantity(slot);
            return IsUnlocked(id)&&LocalOrderAllowed(localOrderMask,slot,StockCount(id),quantity,money,gross,LocalOrderQuote(prices[id],quantity));
        }
        void DeliverLocalOrder(int slot){
            if(!CanDeliverLocalOrder(slot))return;
            int id=localOrderProduct[slot],quantity=LocalOrderQuantity(slot),quote=LocalOrderQuote(prices[id],quantity);
            ChangeStock(id,-quantity);localOrderMask|=1<<slot;
            money+=quote;gross+=quote;
            unitsSold=EmpireInt((long)unitsSold+quantity);dailyProductSales[id]=EmpireInt((long)dailyProductSales[id]+quantity);
            localOrderCompleted=EmpireInt((long)localOrderCompleted+1);localOrderUnits=EmpireInt((long)localOrderUnits+quantity);localOrderRevenue=EmpireInt((long)localOrderRevenue+quote);
            message="Özel sipariş teslim edildi • "+quantity+" ürün • +"+quote+" ₺";Refresh();SmartSound(true);Save();
        }
        // A daily multi-product order reuses the saved product IDs and adds a third claim bit.
        const int BundleQuantity=2;
        static bool BundleStockReady(bool same,int first,int second)=>same?first>=BundleQuantity*2:first>=BundleQuantity&&second>=BundleQuantity;
        static int LocalBundleQuote(int firstPrice,int secondPrice)=>Mathf.Max(1,EmpireInt(((long)Mathf.Max(1,firstPrice)+Mathf.Max(1,secondPrice))*BundleQuantity*125/100));
        bool CanDeliverLocalBundle(){
            if(LanRunning||localOrderDay!=economyDay||RewardBit(localOrderMask,2))return false;
            int a=localOrderProduct[0],b=localOrderProduct[1];
            if(!IsUnlocked(a)||!IsUnlocked(b)||!BundleStockReady(a==b,StockCount(a),StockCount(b)))return false;
            int quote=LocalBundleQuote(prices[a],prices[b]);
            return money<=int.MaxValue-quote&&gross<=int.MaxValue-quote;
        }
        void DeliverLocalBundle(){
            if(!CanDeliverLocalBundle())return;
            int a=localOrderProduct[0],b=localOrderProduct[1],quote=LocalBundleQuote(prices[a],prices[b]);
            ChangeStock(a,-BundleQuantity);ChangeStock(b,-BundleQuantity);
            localOrderMask|=4;money+=quote;gross+=quote;
            unitsSold=EmpireInt((long)unitsSold+BundleQuantity*2);
            dailyProductSales[a]=EmpireInt((long)dailyProductSales[a]+BundleQuantity);
            dailyProductSales[b]=EmpireInt((long)dailyProductSales[b]+BundleQuantity);
            localOrderCompleted=EmpireInt((long)localOrderCompleted+1);localOrderUnits=EmpireInt((long)localOrderUnits+BundleQuantity*2);localOrderRevenue=EmpireInt((long)localOrderRevenue+quote);
            message="Alışveriş paketi teslim edildi! +"+quote+" ₺";Refresh();SmartSound(true);Save();
        }
        void LocalBundleGUI(float x,float y,float width){
            SyncLocalOrders();
            float left=x+24,area=width-48;
            int a=localOrderProduct[0],b=localOrderProduct[1],quote=LocalBundleQuote(prices[a],prices[b]);
            GUI.Label(new Rect(left,y+145,area,30),"GÜNLÜK ALIŞVERİŞ PAKETİ • %25 PRİM",heading);
            GUI.Label(new Rect(left,y+177,area,28),$"Gün {economyDay} • 4 ürün • Teklif {quote:N0} ₺",small);
            int rows=a==b?1:2;
            for(int i=0;i<rows;i++){
                int id=i==0?a:b,need=rows==1?4:2;
                float yy=y+218+i*60;
                GUI.DrawTexture(new Rect(left,yy,area,54),premiumDarkTex);
                GUI.Label(new Rect(left+12,yy+4,area*.58f,28),ProductName(id),heading);
                GUI.Label(new Rect(left+area*.60f,yy+4,area*.38f,28),$"Raf {StockCount(id)}/{need}",StockCount(id)>=need?uiStockGood:uiStockWarning);
                DrawToneMeter(new Rect(left+12,yy+38,area-24,6),StockCount(id)/(float)need,StockCount(id)>=need?premiumAccentTex:premiumAmberTex);
            }
            GUI.enabled=CanDeliverLocalBundle();
            if(GUI.Button(new Rect(left,y+350,area,48),RewardBit(localOrderMask,2)?"TESLİM EDİLDİ":$"PAKETİ TESLİM ET • {quote:N0} ₺",btn))DeliverLocalBundle();
            GUI.enabled=true;
            GUI.Label(new Rect(left,y+409,area,38),"Tüm ürünler hazır olmalı. Günlük tek teslimat; normal siparişlerden bağımsızdır.",uiMuted);
        }
        void LocalOrdersGUI(float x,float y,float width){
            SyncLocalOrders();
            float left=x+24,area=width-48;
            GUI.Label(new Rect(left,y+145,area,30),$"MAHALLE SİPARİŞLERİ • Gün {economyDay}",heading);
            GUI.Label(new Rect(left,y+179,area,26),$"Tamamlanan {localOrderCompleted} • {localOrderUnits} ürün • {localOrderRevenue:N0} ₺",small);
            for(int i=0;i<2;i++){
                float yy=y+215+i*90;int id=localOrderProduct[i],quantity=LocalOrderQuantity(i),quote=LocalOrderQuote(prices[id],quantity);
                bool done=RewardBit(localOrderMask,i);
                GUI.DrawTexture(new Rect(left,yy,area,82),premiumDarkTex);
                GUI.Label(new Rect(left+12,yy+5,area-190,28),(i==0?"Mahalle müşterisi":"Aile alışverişi")+" • "+ProductName(id),heading);
                GUI.Label(new Rect(left+12,yy+36,area-190,27),$"Raf {StockCount(id)}/{quantity} • Teklif {quote} ₺",small);
                GUI.enabled=CanDeliverLocalOrder(i);
                if(GUI.Button(new Rect(left+area-165,yy+17,153,46),done?"TESLİM EDİLDİ":"TESLİM ET",btn))DeliverLocalOrder(i);
                GUI.enabled=true;
            }
            GUI.Label(new Rect(left,y+408,area-220,40),"Ürünler raftan düşer; teklifler gün sonunda yenilenir.",uiMuted);
            if(GUI.Button(new Rect(left+area-210,y+408,210,40),CanDeliverLocalBundle()?"PAKET • HAZIR":"ALIŞVERİŞ PAKETİ >",secondaryButton))rewardTab=6;
        }
        void RewardsGUI(float x,float y,float width){
            CheckDay();CheckRewardDay();
            string[] sections={"GÜNLÜK","BAŞARIMLAR","RÜTBE","ETKİNLİK","KARİYER","SİPARİŞLER"};
            for(int i=0;i<sections.Length;i++){
                if(PremiumNav(new Rect(x+20+i*(width-40)/sections.Length,y+99,(width-40)/sections.Length-5,36),sections[i],rewardTab==i))rewardTab=i;
            }
            GUI.enabled=true;
            if(rewardTab==3){GameEventsGUI(x,y,width);return;}
            if(rewardTab==4){CareerGUI(x,y,width);return;}
            if(rewardTab==5){LocalOrdersGUI(x,y,width);return;}
            if(rewardTab==6){LocalBundleGUI(x,y,width);if(GUI.Button(new Rect(x+width-165,y+145,141,30),"SİPARİŞLERE DÖN",secondaryButton))rewardTab=5;return;}
            if(rewardTab==0){
                GUI.Label(new Rect(x+20,y+145,width-40,28),"Günlük görevler • "+rewardDate,small);
                if(RewardRow(x+20,y+190,width-40,"12 alışveriş",DailyProgress,DailyTarget,DailyReward,dailyClaimed))ClaimDailySales();
                if(RewardRow(x+20,y+251,width-40,"24 ürün sat",unitsSold-rewardUnitsStart,24,110,RewardBit(rewardDailyMask,0)))ClaimDailyExtra(0);
                if(RewardRow(x+20,y+312,width-40,"500 ₺ satış geliri",gross-rewardGrossStart,500,130,RewardBit(rewardDailyMask,1)))ClaimDailyExtra(1);
                int claimable=ClaimableDailyCount();
                GUI.Label(new Rect(x+20,y+400,width-250,35),"Görevler takvim gününde yenilenir.",small);
                GUI.enabled=claimable>0;
                if(GUI.Button(new Rect(x+width-210,y+396,190,40),$"HEPSİNİ AL ({claimable})",btn))ClaimAllDaily();
                GUI.enabled=true;
            }else if(rewardTab==1){
                for(int id=achievementPage*5;id<Mathf.Min(AchievementGoals.Length,achievementPage*5+5);id++){
                    float yy=y+148+(id-achievementPage*5)*47;
                    if(RewardRow(x+20,yy,width-40,AchievementNames[id],AchievementValue(id),AchievementGoals[id],AchievementCash[id],RewardBit(rewardAchievementMask,id)))ClaimAchievement(id);
                }
                if(GUI.Button(new Rect(x+20,y+408,175,34),achievementPage==0?"SONRAKİ 2/2":"ÖNCEKİ 1/2",btn))achievementPage=1-achievementPage;
                GUI.Label(new Rect(x+210,y+408,width-240,30),"Başarımlar tek seferliktir.",small);
            }else{
                int rank=RankIndex;GUI.Label(new Rect(x+20,y+144,width-40,26),$"{RankNames[rank]} • {((long)sales)*10} XP",heading);
                for(int id=1;id<RankSales.Length;id++){
                    float yy=y+180+(id-1)*43;
                    if(RewardRow(x+20,yy,width-40,RankNames[id],sales,RankSales[id],RankCash[id],RewardBit(rewardRankMask,id)))ClaimRank(id);
                }
            }
        }
    }
}
