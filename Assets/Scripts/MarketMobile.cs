using UnityEngine;
using UnityEngine.SceneManagement;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        // 0 gameplay, 1 home, 2 pause, 3 options, 4 reset confirmation.
        int mobilePage=1,menuReturn=1,frameChoice=60,graphicsChoice=1,tutorialStep;
        bool mobileReady,skipMobileSave,tutorialEnabled;
        float musicVolume=.30f,effectsVolume=.65f,joystickSensitivity=1f;
        int optionsTab;
        AudioSource musicSource;
        AudioClip marketMusic;
        static Rect MobileSafe(){
            Rect r=Screen.safeArea;
            return r.width>0&&r.height>0?r:new Rect(0,0,Screen.width,Screen.height);
        }
        static float MobileScale(){Rect r=MobileSafe();return Mathf.Max(.01f,Mathf.Min(r.width/980f,r.height/620f));}
        void SetupMobile(){
            bool existing=sales>0||money>0||restockerHired||expanded||bag>0||stock>0;
            tutorialStep=Mathf.Clamp(PlayerPrefs.GetInt("MM.tutorialStep",existing?3:0),0,3);
            tutorialEnabled=PlayerPrefs.GetInt("MM.tutorialEnabled",existing?0:1)==1;
            frameChoice=NormalizeFrameChoice(PlayerPrefs.GetInt("MM.fps",60));
            graphicsChoice=Mathf.Clamp(PlayerPrefs.GetInt("MM.graphics",1),0,2);
            dynamicLighting=PlayerPrefs.GetInt("MM.dynamicLighting",1)==1;
            showPerformance=PlayerPrefs.GetInt("MM.performanceHUD",0)==1;
            joystickSensitivity=Mathf.Clamp(PlayerPrefs.GetFloat("MM.joystickSensitivity",1f),.75f,1.35f);
            if(float.IsNaN(joystickSensitivity))joystickSensitivity=1f;
            musicVolume=Mathf.Clamp01(PlayerPrefs.GetFloat("MM.musicVolume",.30f));
            effectsVolume=Mathf.Clamp01(PlayerPrefs.GetFloat("MM.effectsVolume",.65f));
            musicSource=gameObject.AddComponent<AudioSource>();musicSource.playOnAwake=false;musicSource.loop=true;musicSource.spatialBlend=0;
            marketMusic=CreatePolishedMusic();musicSource.clip=marketMusic;SetupAudioRevolution();
            mobileReady=true;ApplyMobileOptions();musicSource.Play();
        }
        static int NormalizeFrameChoice(int fps)=>fps==30||fps==120?fps:60;
        static int PresetFrameRate(int preset)=>preset==0?30:60;
        static int PresetGraphics(int preset)=>Mathf.Clamp(preset,0,2);
        void ApplyPerformancePreset(int preset){frameChoice=PresetFrameRate(preset);graphicsChoice=PresetGraphics(preset);dynamicLighting=preset!=0;ApplyMobileOptions();SaveMobileOptions();}
        void ApplyMobileOptions(){
            Application.targetFrameRate=frameChoice;QualitySettings.vSyncCount=0;
            QualitySettings.shadows=graphicsChoice==0?ShadowQuality.Disable:graphicsChoice==1?ShadowQuality.HardOnly:ShadowQuality.All;
            QualitySettings.shadowDistance=graphicsChoice==2?45f:graphicsChoice==1?22f:0f;
            QualitySettings.shadowCascades=graphicsChoice==2?2:0;
            QualitySettings.pixelLightCount=1;
            QualitySettings.antiAliasing=graphicsChoice==2?4:graphicsChoice==1?2:0;
            ApplyUltraOptions();ApplySoundOptions();
        }
        void ApplySoundOptions(){
            if(musicSource!=null)musicSource.volume=muted?0:musicVolume*.22f;
            if(smartAudio!=null)smartAudio.volume=muted?0:effectsVolume*.46f;
            ApplyAudioRevolution();
        }
        void SaveMobileOptions(){
            PlayerPrefs.SetInt("MM.dynamicLighting",dynamicLighting?1:0);PlayerPrefs.SetInt("MM.fps",frameChoice);PlayerPrefs.SetInt("MM.graphics",graphicsChoice);PlayerPrefs.SetInt("MM.performanceHUD",showPerformance?1:0);
            PlayerPrefs.SetFloat("MM.joystickSensitivity",joystickSensitivity);
            PlayerPrefs.SetFloat("MM.musicVolume",musicVolume);PlayerPrefs.SetFloat("MM.effectsVolume",effectsVolume);
            PlayerPrefs.SetInt("MM.muted",muted?1:0);SaveAudioRevolution();PlayerPrefs.Save();
        }
        void SaveMobileProgress(){
            PlayerPrefs.SetInt("MM.tutorialStep",tutorialStep);PlayerPrefs.SetInt("MM.tutorialEnabled",tutorialEnabled?1:0);
        }
        void ClearPointer(){if(buildMode)ExitBuild();ResetCityPointer();businessPanel=false;}
        void OpenPause(){mobilePage=2;ClearPointer();Save();if(!saveWarning)TryMarketBackup(true);}
        bool TickMobile(){
#if ENABLE_LEGACY_INPUT_MANAGER
            if(Input.GetKeyDown(KeyCode.Escape)){
                if(mobilePage==0){if(branchLocalPanel){branchLocalPanel=false;ResetCityPointer();}else if(insideBranch>=0)ExitBranch();else if(cityBranchPanel){cityBranchPanel=false;cityMapOpen=false;cityEmpireOpen=false;cityGarageOpen=false;cityInspectRival=-1;UpdateCityStatus();ResetCityPointer();}else if(cityMode)ExitCity();else if(depotView)ExitDepotView();else if(buildMode)ExitBuild();else if(businessPanel)ClearPointer();else OpenPause();}
                else if(mobilePage==2){mobilePage=0;ClearPointer();}
                else if(mobilePage==6){CloseLookStudio();}
                else if(mobilePage==7){mobilePage=menuReturn;}
                else if(mobilePage==3||mobilePage==4){mobilePage=menuReturn;SaveMobileOptions();}
                return false;
            }
#endif
            if(mobilePage!=0)return false;
            if(tutorialEnabled&&tutorialStep<3){
                int previous=tutorialStep;
                if(sales>0)tutorialStep=3;
                else if(stock>0)tutorialStep=Mathf.Max(tutorialStep,2);
                else if(TotalBag>0)tutorialStep=Mathf.Max(tutorialStep,1);
                if(previous!=tutorialStep)Save();
            }
            return true;
        }
        public static void ClearMarketProgress(){
            // Settings are deliberately retained when starting a new game.
            foreach(string key in new[]{"money","sales","level","stock","bag","restocker","cashier","workerBag","pending","expanded","nextProduct","production","cheeseInput","workerProduct","workerNext","workerLevel","cashierLevel","wheatReady","wheatInput","dailyDate","dailyStart","dailyClaimed","businessWing","warehouseOpen","secondHired","secondProduct","secondBag","gross","investments","bonuses","ratingPoints","ratingVotes","lostCustomers","tutorialStep","tutorialEnabled","unitsSold","basketOrders","rewardDate","rewardUnitsStart","rewardGrossStart","rewardDailyMask","rewardAchievementMask","rewardRankMask","economyDay","economyElapsed","economyGrossStart","economyBonusStart","economyInvestmentStart","economyOpeningCash","economyPaidTotal","economyWaivedTotal","economyLastDay","economyLastRevenue","economyLastBonus","economyLastInvestment","economyLastPayroll","economyLastUtilities","economyLastPaid","economyLastWaived","economyLastOpening","economyLastClosing","factoryOpen","factoryLevel","warehouseLevel","factoryAuto","megaLevel","construction","constructionBackup","buildRefunds","economyRefundStart","thirdHired","specialistHired","thirdLevel","specialistLevel","firstAssignment","secondAssignment","thirdAssignment","thirdProduct","thirdBag","thirdNext","thirdDelivered","logisticsLevel","logisticsBackup","orderProduct","orderSupplier","orderOriginal","orderRemaining","orderUnitCost","orderTime","logisticsPurchased","logisticsRefunded","logisticsDelivered","logisticsOrders","economyLogisticsStart","satisfactionScore","vipTips","specialOrders","specialUnits","wallOwned","floorOwned","brandOwned","wallTheme","floorTheme","brandTheme","branchCount","branchRevenue","branchUnits","economyBranchStart","cityVisited","vehicleOwned","vehicleLevel","vehicleCargo","vehicleProduct","vehicleTarget","vehicleDelivered","vehicleX","vehicleZ","primaryLayout","primaryLayoutBackup","cleanerHired","guardHired","cleanerLevel","guardLevel","staffShift","dirtyMask","cleanedTotal","guardRounds","staffEnergy","loyalVisits","loyalSales","loyalPool","budgetLimited","fulfilledLists","partialLists","inflationIndex","economyState","rivalSales","rivalDiscountSales","rivalDayStart","marketSaleStart","rivalLastSales","marketLastSales","rivalClock","extraDeliveries","deliveryRecovery","depotWorkerHired","depotWorkerLevel","autoSupplyCursor","autoSupplyFlags","adKind","adRemaining","brandAwareness","adSpend","adStarts","adVisits","adSales","adRevenue","loyaltyCards","couponEnabled","specialDays","couponSales","couponSavings","cardSales","cardPoints","selfCheckoutOwned","staffRoomOwned","selfCheckoutSales"})PlayerPrefs.DeleteKey("MM."+key);
            foreach(string key in new[]{"shelfThemes","smartSupply","empireSupplyPolicy","eventClaimDay","eventFestivalClaimDay","eventWeek","eventWeekUnitsStart","eventWeekClaimed"})PlayerPrefs.DeleteKey("MM."+key);
            foreach(string key in new[]{"tradeDay","tradeCompleted","tradeUnits","tradeRevenue","tradeExpired"})PlayerPrefs.DeleteKey("MM."+key);
            for(int i=0;i<TradeContractCount;i++)foreach(string prefix in new[]{"tradeProduct","tradeQuantity","tradeState"})PlayerPrefs.DeleteKey("MM."+prefix+i);
            foreach(string key in new[]{"bankPlan","bankOriginal","bankDebt","bankMissed","bankTotalBorrowed","bankTotalPaid","bankTodayBorrowed","bankTodayPaid","bankLastBorrowed","bankLastPaid"})PlayerPrefs.DeleteKey("MM."+key);
            foreach(string key in new[]{"truckOwned","truckActive","fleetHired","fleetEnabled","fleetLevel","fleetTrips","fleetUnits","fleetCursor"})PlayerPrefs.DeleteKey("MM."+key);
            foreach(string key in new[]{"familyOrders","vipFullOrders","exactLists","missedLists","careerMask","localOrderDay","localOrderMask","localOrderCompleted","localOrderUnits","localOrderRevenue","localOrderProduct0","localOrderProduct1","branchMetricsDay","branchMetricsLastDay","serviceDay","serviceLastDay","serviceToday0","serviceToday1","serviceToday2","serviceToday3","serviceYesterday0","serviceYesterday1","serviceYesterday2","serviceYesterday3","depotLayout"})PlayerPrefs.DeleteKey("MM."+key);
            for(int i=0;i<EmployeeSlots;i++)foreach(string prefix in new[]{"employeeTraining","employeeShift"})PlayerPrefs.DeleteKey("MM."+prefix+i);
            for(int i=0;i<4;i++)PlayerPrefs.DeleteKey("MM.empireLevel"+i);
            for(int i=0;i<7;i++)foreach(string prefix in new[]{"empireDay","empireRevenue","empireExpense","empireNet"})PlayerPrefs.DeleteKey("MM."+prefix+i);
            for(int id=0;id<ProductCount;id++){
                PlayerPrefs.DeleteKey("MM.reserve"+id);PlayerPrefs.DeleteKey("MM.ready"+id);PlayerPrefs.DeleteKey("MM.stock"+id);PlayerPrefs.DeleteKey("MM.bag"+id);PlayerPrefs.DeleteKey("MM.pendingProduct"+id);PlayerPrefs.DeleteKey("MM.pendingCount"+id);PlayerPrefs.DeleteKey("MM.pendingProfile"+id);PlayerPrefs.DeleteKey("MM.pendingWait"+id);PlayerPrefs.DeleteKey("MM.pendingCheckoutWait"+id);DeleteCustomerProPending(id);for(int slot=0;slot<MaxBasket;slot++){PlayerPrefs.DeleteKey("MM.pendingItem"+id+"_"+slot);PlayerPrefs.DeleteKey("MM.pendingPrice"+id+"_"+slot);}PlayerPrefs.DeleteKey("MM.economyDemand"+id);PlayerPrefs.DeleteKey("MM.priceAdjustment"+id);PlayerPrefs.DeleteKey("MM.productDiscount"+id);PlayerPrefs.DeleteKey("MM.factoryInput"+id);foreach(string key in new[]{"factoryLineLevel","factoryProduced","factoryLineAuto","factoryDispatch","factoryProgress"})PlayerPrefs.DeleteKey("MM."+key+id);
            }
            for(int k=0;k<BranchCount;k++)foreach(string prefix in BranchProKeys)PlayerPrefs.DeleteKey("MM."+prefix+k);
            for(int k=0;k<BranchCount;k++)foreach(string prefix in new[]{"branchLevel","branchProduct","branchStock","branchSales","branchIncome","branchManager","branchAuto","branchClock","branchTodayRevenue","branchTodayReplacement","branchLastContribution"})PlayerPrefs.DeleteKey("MM."+prefix+k);
            for(int k=0;k<BuyerNames.Length;k++){PlayerPrefs.DeleteKey("MM.profileSales"+k);PlayerPrefs.DeleteKey("MM.profileLost"+k);}
            PlayerPrefs.Save();
        }
        void RestartMarket(){
            Scene scene=SceneManager.GetActiveScene();
            if(string.IsNullOrEmpty(scene.name)||!Application.CanStreamedLevelBeLoaded(scene.name)){
                message="Önce Mini Market menüsünden oyun sahnesini hazırla.";mobilePage=1;return;
            }
            if(skipMobileSave)return;
            Save();
            if(saveWarning){message="Kayıt başarısız; yeni oyun başlatılmadı.";return;}
            if(!ArchiveCurrentProgress("yeni-oyun-oncesi",out string archive)){message=archive;return;}
            skipMobileSave=true;ClearMarketProgress();SceneManager.LoadScene(scene.name);
        }
        static AudioClip CreateMarketMusic(){
            // Original short instrumental loop: no imported audio or external license.
            const int rate=22050;const float beat=.50f;int samples=Mathf.RoundToInt(rate*beat*16);
            float[] data=new float[samples];
            int[] melody={60,64,67,64,62,65,69,65,64,67,71,67,62,65,67,59};
            int[] bass={48,48,48,48,50,50,50,50,52,52,52,52,55,55,55,55};
            for(int i=0;i<samples;i++){
                float t=(float)i/rate;int n=Mathf.Min(15,(int)(t/beat));float local=t-n*beat;
                float env=Mathf.Clamp01(local/.018f)*Mathf.Clamp01((beat-local)/.07f)*Mathf.Exp(-local*3f);
                float hz=440f*Mathf.Pow(2f,(melody[n]-69)/12f),low=440f*Mathf.Pow(2f,(bass[n]-69)/12f);
                float phase=2f*Mathf.PI*local;
                data[i]=env*(Mathf.Sin(phase*hz)*.36f+Mathf.Sin(phase*hz*2f)*.075f+Mathf.Sin(phase*low)*.22f);
            }
            AudioClip clip=AudioClip.Create("Market original loop",samples,1,rate,false);clip.SetData(data,0);return clip;
        }
        void DestroyMobileAudio(){if(marketMusic!=null)Destroy(marketMusic);}
        void TutorialGUI(float w,float h){
            if(!tutorialEnabled||tutorialStep>=3||businessPanel||showManagement)return;
            float width=Mathf.Min(400,w-460),x=(w-width)*.5f,y=68;
            GUI.Box(new Rect(x,y,width,72),"",panel);
            string instruction=tutorialStep==0?"Joystick ile tarlaya yaklaş, domates topla.":tutorialStep==1?"Domates rafına yaklaş ve ürünleri bırak.":"Müşteri kasaya gelince kasaya yaklaş.";
            GUI.Label(new Rect(x+10,y+3,width-85,23),$"İLK ADIMLAR {tutorialStep+1}/3",small);
            if(GUI.Button(new Rect(x+width-68,y+5,58,25),"ATLA",btn)){tutorialEnabled=false;Save();}
            GUI.Label(new Rect(x+10,y+27,width-20,40),instruction,tip);
        }
        void MobileMenu(float w,float h){
            DrawPremiumBackdrop(w,h);
            if(mobilePage==1){PremiumHome(w,h);return;}
            if(mobilePage==6){LookStudioGUI(w,h);return;}
            if(mobilePage==7||mobilePage==4){SaveSlotsGUI(w,h);return;}
            float width=540,height=mobilePage==3?500:430,x=(w-width)*.5f,y=(h-height)*.5f;
            GUI.Box(new Rect(x,y,width,height),"",panel);
            GUI.Label(new Rect(x+24,y+12,width-48,40),mobilePage==3?"AYARLAR":mobilePage==4?"YENİ OYUN":mobilePage==2?"OYUN DURAKLATILDI":"MINI MARKET",heading);
            GUI.DrawTexture(new Rect(x+24,y+60,width-48,3),premiumAccentTex);
            if(mobilePage==3)GUI.DrawTexture(new Rect(x+16,y+70,width-32,351),premiumDarkTex);
            if(mobilePage==2){
                if(GUI.Button(new Rect(x+24,y+90,width-48,58),"Devam et",btn)){mobilePage=0;ClearPointer();}
                if(GUI.Button(new Rect(x+24,y+160,width-48,48),"Ayarlar",secondaryButton)){menuReturn=2;mobilePage=3;}
                if(GUI.Button(new Rect(x+24,y+220,width-48,48),"Kaydet ve ana menü",secondaryButton)){Save();mobilePage=1;ClearPointer();}
                if(GUI.Button(new Rect(x+24,y+280,(width-56)*.5f,48),"Karakter stüdyosu",secondaryButton)){OpenLookStudio(2);return;}
                if(GUI.Button(new Rect(x+32+(width-56)*.5f,y+280,(width-56)*.5f,48),"Kayıtlı oyunlar",secondaryButton)){OpenSaveSlots(2);return;}
                if(GUI.Button(new Rect(x+24,y+340,width-48,48),"Kaydet ve çık",secondaryButton)){Save();Application.Quit();message="Editörde Play modunu durdurabilirsin.";}
            }else if(mobilePage==4){
                GUI.Label(new Rect(x+24,y+85,width-48,90),"Mevcut market ilerlemen sıfırlanacak. Önce kurtarma yedeği alınır. Ses ve grafik ayarların korunur. Emin misin?",tip);
                if(!string.IsNullOrEmpty(message))GUI.Label(new Rect(x+24,y+175,width-48,45),message,tip);
                if(GUI.Button(new Rect(x+24,y+230,width-48,52),"EVET, YENİ OYUN",dangerButton))RestartMarket();
                if(GUI.Button(new Rect(x+24,y+295,width-48,52),"VAZGEÇ",secondaryButton))mobilePage=menuReturn;
            }else{
                for(int i=0;i<3;i++)if(PremiumNav(new Rect(x+24+i*(width-48)/3,y+76,(width-48)/3-5,38),i==0?"GÖRÜNTÜ":i==1?"SES":"KONTROL",optionsTab==i))optionsTab=i;
                if(optionsTab==0){
                    GUI.Label(new Rect(x+24,y+122,width-48,24),"HAZIR PROFİLLER",uiMicro);
                    for(int i=0;i<3;i++)if(PremiumNav(new Rect(x+24+i*(width-48)/3,y+148,(width-48)/3-5,36),i==0?"EKONOMİK":i==1?"DENGELİ":"KALİTELİ",frameChoice==PresetFrameRate(i)&&graphicsChoice==PresetGraphics(i)&&dynamicLighting==(i!=0)))ApplyPerformancePreset(i);
                    GUI.Label(new Rect(x+24,y+190,width-48,23),"KARE HIZI HEDEFİ",uiMicro);
                    for(int i=0;i<3;i++){int fps=i==0?30:i==1?60:120;if(PremiumNav(new Rect(x+24+i*(width-48)/3,y+215,(width-48)/3-5,34),fps+" FPS",frameChoice==fps)){frameChoice=fps;ApplyMobileOptions();SaveMobileOptions();}}
                    GUI.Label(new Rect(x+24,y+255,width-48,23),"GRAFİK KALİTESİ",uiMicro);
                    for(int i=0;i<3;i++){if(PremiumNav(new Rect(x+24+i*(width-48)/3,y+280,(width-48)/3-5,34),i==0?"DÜŞÜK":i==1?"ORTA":"YÜKSEK",graphicsChoice==i)){graphicsChoice=i;ApplyMobileOptions();SaveMobileOptions();}}
                    if(PremiumNav(new Rect(x+24,y+328,(width-56)*.5f,40),showPerformance?"FPS: AÇIK":"FPS: KAPALI",showPerformance)){showPerformance=!showPerformance;SaveMobileOptions();}
                    if(PremiumNav(new Rect(x+32+(width-56)*.5f,y+328,(width-56)*.5f,40),dynamicLighting?"IŞIK: DİNAMİK":"IŞIK: SABİT",dynamicLighting)){dynamicLighting=!dynamicLighting;ApplyUltraOptions();SaveMobileOptions();}
                    GUI.Label(new Rect(x+24,y+380,width-48,38),"FPS seçimi hedeftir. Gerçek performans donanım ve sahneye bağlıdır.",uiMuted);
                }else if(optionsTab==1){
                    GUI.Label(new Rect(x+24,y+135,205,29),$"Müzik  %{Mathf.RoundToInt(musicVolume*100)}",small);
                    float mv=GUI.HorizontalSlider(new Rect(x+235,y+145,width-265,24),musicVolume,0,1);
                    GUI.Label(new Rect(x+24,y+190,205,29),$"Efekt  %{Mathf.RoundToInt(effectsVolume*100)}",small);
                    float ev=GUI.HorizontalSlider(new Rect(x+235,y+200,width-265,24),effectsVolume,0,1);
                    GUI.Label(new Rect(x+24,y+245,205,29),$"Atmosfer  %{Mathf.RoundToInt(ambienceVolume*100)}",small);
                    float av=GUI.HorizontalSlider(new Rect(x+235,y+255,width-265,24),ambienceVolume,0,1);
                    if(!Mathf.Approximately(mv,musicVolume)||!Mathf.Approximately(ev,effectsVolume)||!Mathf.Approximately(av,ambienceVolume)){musicVolume=mv;effectsVolume=ev;ambienceVolume=av;ApplySoundOptions();}
                    if(GUI.Button(new Rect(x+24,y+301,width-48,40),muted?"TÜM SESLER: KAPALI":"TÜM SESLER: AÇIK",btn)){muted=!muted;ApplySoundOptions();SaveMobileOptions();}
                    if(GUI.Button(new Rect(x+24,y+350,width-48,40),dynamicMusic?"DİNAMİK MÜZİK: AÇIK":"DİNAMİK MÜZİK: KAPALI",secondaryButton)){dynamicMusic=!dynamicMusic;ApplyAudioRevolution();SaveMobileOptions();}
                }else{
                    GUI.Label(new Rect(x+24,y+138,width-48,32),$"JOYSTICK HASSASİYETİ  %{Mathf.RoundToInt(joystickSensitivity*100)}",heading);
                    joystickSensitivity=GUI.HorizontalSlider(new Rect(x+28,y+187,width-56,26),joystickSensitivity,.75f,1.35f);
                    GUI.Label(new Rect(x+24,y+215,width-48,40),"Düşük: daha hassas adım kontrolü. Yüksek: kısa sürüklemeyle tam hız.",uiMuted);
                    if(GUI.Button(new Rect(x+24,y+270,width-48,40),"VARSAYILAN HASSASİYET",secondaryButton))joystickSensitivity=1f;
                    if(GUI.Button(new Rect(x+24,y+322,width-48,40),tutorialEnabled?"EĞİTİM: AÇIK":"EĞİTİM: KAPALI",btn)){tutorialEnabled=!tutorialEnabled;if(tutorialEnabled)tutorialStep=sales>0?3:0;Save();}
                    GUI.Label(new Rect(x+24,y+374,width-48,36),"Dokunmatik / fare ile sürükle; klavye: WASD veya yön tuşları.",uiMuted);
                }
                if(GUI.Button(new Rect(x+24,y+437,width-48,42),"KAYDET VE GERİ",btn)){SaveMobileOptions();mobilePage=menuReturn;}
            }
        }
    }
}
