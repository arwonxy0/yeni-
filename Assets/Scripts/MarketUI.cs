using UnityEngine;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        Texture2D premiumAccentTex,premiumSoftTex,premiumDarkTex,premiumDangerTex,premiumShadeTex,premiumTrackTex,premiumAmberTex,premiumBlueTex,premiumLineTex;
        GUIStyle secondaryButton,selectedButton,dangerButton,uiMicro,uiTitle,uiMetric,uiMetricCompact,uiCentered,uiMuted,uiNavCompact,uiNavSelected,uiStockWarning,uiStockCritical,uiStockGood,uiMetricTiny,uiMetricWhite,uiCardTitle,uiCardHint,uiHero;
        string toastText;
        float toastStart;
        void SetupPremiumUI(){
            premiumAccentTex=Rounded(new Color(.36f,.81f,.66f,1),10);
            premiumSoftTex=Rounded(new Color(.12f,.20f,.23f,1),10);
            premiumDarkTex=Rounded(new Color(.071f,.105f,.14f,1),10);
            premiumDangerTex=Rounded(new Color(.63f,.19f,.23f,1),10);
            premiumTrackTex=Rounded(new Color(.19f,.29f,.34f,1),10);
            premiumShadeTex=new Texture2D(1,1,TextureFormat.RGBA32,false);
            premiumShadeTex.hideFlags=HideFlags.HideAndDontSave;premiumShadeTex.SetPixel(0,0,new Color(.025f,.045f,.07f,.74f));premiumShadeTex.Apply();
            premiumAmberTex=Rounded(new Color(.96f,.71f,.31f),5);
            premiumBlueTex=Rounded(new Color(.38f,.68f,.95f),5);
            premiumLineTex=Rounded(new Color(.22f,.31f,.39f),4);
            secondaryButton=PremiumButton(premiumSoftTex,markerTex);
            selectedButton=PremiumButton(buttonTex,premiumAccentTex);
            dangerButton=PremiumButton(premiumDangerTex,premiumDangerTex);
            btn.hover.background=premiumAccentTex;btn.hover.textColor=new Color(.045f,.11f,.09f);btn.active.background=premiumSoftTex;btn.active.textColor=Color.white;
            selectedButton.hover.textColor=btn.hover.textColor;selectedButton.active.textColor=btn.hover.textColor;
            uiMicro=new GUIStyle(small){fontSize=12,fontStyle=FontStyle.Bold};uiMicro.normal.textColor=new Color(.73f,.83f,.85f);
            uiTitle=new GUIStyle(heading){fontSize=32,wordWrap=true};
            uiMetric=new GUIStyle(value){fontSize=27};uiMetricCompact=new GUIStyle(uiMetric){fontSize=19};
            uiCentered=new GUIStyle(small){alignment=TextAnchor.MiddleCenter,fontSize=14};
            uiMuted=new GUIStyle(small){wordWrap=true};uiMuted.normal.textColor=new Color(.70f,.77f,.84f);
            uiNavCompact=new GUIStyle(secondaryButton){fontSize=13};uiNavSelected=new GUIStyle(selectedButton){fontSize=13};
            uiStockWarning=new GUIStyle(small);uiStockWarning.normal.textColor=new Color(.98f,.77f,.39f);
            uiStockCritical=new GUIStyle(small);uiStockCritical.normal.textColor=new Color(1f,.53f,.52f);
            uiStockGood=new GUIStyle(small);uiStockGood.normal.textColor=new Color(.43f,.90f,.71f);
            uiMetricTiny=new GUIStyle(uiMetric){fontSize=16};
            uiMetricWhite=new GUIStyle(uiMetric){normal={textColor=Color.white}};
            uiCardTitle=new GUIStyle(heading){fontSize=17,wordWrap=true};
            uiCardHint=new GUIStyle(uiMuted){fontSize=13,wordWrap=true};
            uiHero=new GUIStyle(uiTitle){fontSize=38};
        }
        GUIStyle PremiumButton(Texture2D normal,Texture2D active){
            var style=new GUIStyle(btn);style.normal.background=normal;style.hover.background=active;style.active.background=active;style.focused.background=normal;return style;
        }
        static int StockTone(int count,int capacity){
            if(capacity<=0||count<=0)return 0;
            return (long)count*4<=capacity?1:2;
        }
        GUIStyle StockStyle(int count,int capacity){
            int state=StockTone(count,capacity);
            return state==0?uiStockCritical:state==1?uiStockWarning:uiStockGood;
        }
        GUIStyle BalanceStyle(int amount){
            return amount>=100000000?uiMetricTiny:amount>=1000000?uiMetricCompact:uiMetric;
        }
        void PremiumRule(Rect rect){GUI.DrawTexture(rect,premiumLineTex);}
        bool PremiumNav(Rect rect,string text,bool selected){
            GUIStyle style=rect.width<108||rect.height<29?(selected?uiNavSelected:uiNavCompact):(selected?selectedButton:secondaryButton);
            bool pressed=GUI.Button(rect,text,style);
            if(selected&&rect.width>20){
                GUI.DrawTexture(new Rect(rect.x+8,rect.yMax-4,rect.width-16,2),premiumAccentTex);
            }
            return pressed;
        }
        void DrawPremiumBackdrop(float w,float h){GUI.DrawTexture(new Rect(0,0,w,h),premiumShadeTex);}
        void PremiumHUD(float w,float h){
            GUI.Box(new Rect(14,14,205,76),"",panel);
            GUI.Label(new Rect(25,19,183,18),$"Gün {economyDay}  •  {MarketTimeText()}",uiMicro);
            GUI.Label(new Rect(25,35,183,34),$"{money:N0} ₺",BalanceStyle(money));
            if(showManagement||businessPanel)GUI.Label(new Rect(25,66,183,17),SeasonNames[LifeSeason]+" • "+WeatherNames[LifeWeather],uiMicro);
            else GUI.Label(new Rect(25,66,183,17),"Kayıtlı Oyun "+ActiveSaveSlot,uiMicro);
            DrawMeter(new Rect(25,84,183,3),economyElapsed/EconomyDaySeconds);
            GUI.DrawTexture(new Rect(19,22,3,58),premiumAccentTex);
            if(showManagement||businessPanel){
            GUI.Box(new Rect(w-243,14,229,76),"",panel);
            GUI.DrawTexture(new Rect(w-238,22,3,58),premiumAccentTex);
            GUI.Label(new Rect(w-232,17,210,22),$"{sales} alışveriş  •  {RankNames[RankIndex]}",small);
            GUI.Label(new Rect(w-232,40,104,19),$"Çanta {TotalBag}/{Capacity+level*2}",uiMicro);
            GUI.Label(new Rect(w-125,40,100,19),$"Raf {stock}/8",uiMicro);
            DrawToneMeter(new Rect(w-232,64,100,8),(float)TotalBag/(Capacity+level*2),premiumBlueTex);
            DrawToneMeter(new Rect(w-125,64,100,8),stock/8f,StockTone(stock,8)<2?premiumAmberTex:premiumAccentTex);
            PremiumRule(new Rect(w-129,41,1,33));
            }else{
                GUI.Box(new Rect(w-243,14,229,76),"",panel);
                int carried=TotalBag,capacity=Capacity+level*2;
                GUI.Label(new Rect(w-232,17,210,22),$"Çanta {carried}/{capacity} • x{ManualBatchSize(level)}",small);
                DrawToneMeter(new Rect(w-232,42,207,5),(float)carried/capacity,carried>=capacity?premiumAmberTex:premiumBlueTex);
                int types=0;string contents="";
                for(int id=0;id<ProductCount;id++){int amount=BagCount(id);if(amount<=0)continue;types++;if(types<=2)contents+=(types==1?"":" • ")+ProductName(id)+" "+amount;}
                if(types>2)contents+=" +"+(types-2)+" tür";
                GUI.Label(new Rect(w-232,51,210,32),types==0?"Çanta boş":contents,uiMuted);
            }
            DrawPerformanceHUD(w,h);
            if(saveWarning)GUI.Label(new Rect(14,h-210,210,26),"Kayıt hatası • tekrar deneniyor",small);
            else if(backupWarning)GUI.Label(new Rect(14,h-210,210,26),"Yedek dosyası hatası",small);
        }
        // The existing market uses ordered X regions; keep those save/route coordinates intact.
        int MarketDepartmentCount=>factoryOpen?5+megaLevel:businessWing?4:production?3:expanded?2:1;
        int CurrentMarketDepartment(){
            float x=player==null?0f:player.position.x;
            int id=x<7f?0:x<14f?1:x<21f?2:x<42f?3:x<63f?4:5+Mathf.FloorToInt((x-63f)/21f);
            return Mathf.Clamp(id,0,MarketDepartmentCount-1);
        }
        string MarketDepartmentName(int id){
            switch(id){case 0:return "Ana market";case 1:return "Çiftlik";case 2:return "Üretim";case 3:return "Gıda";case 4:return "Fabrika";default:return MegaNames[id-5];}
        }
        static Rect MarketDepartmentRect(float w,float h)=>new Rect(w-243,h-79,229,63);
        void DrawMarketDepartments(float w,float h){
            Rect r=MarketDepartmentRect(w,h);int id=CurrentMarketDepartment();
            GUI.Box(r,"",panel);
            GUI.Label(new Rect(r.x+38,r.y+4,r.width-76,30),MarketDepartmentName(id),uiCentered);
            GUI.Label(new Rect(r.x+38,r.y+32,r.width-76,24),$"{id+1} / {MarketDepartmentCount}",uiCentered);
            GUI.enabled=id>0;
            if(GUI.Button(new Rect(r.x+5,r.y+8,34,47),"<",secondaryButton))GoToMarketDepartment(id-1);
            GUI.enabled=id+1<MarketDepartmentCount;
            if(GUI.Button(new Rect(r.xMax-39,r.y+8,34,47),">",secondaryButton))GoToMarketDepartment(id+1);
            GUI.enabled=true;
        }
        void GoToMarketDepartment(int id){
            if(player==null||cityMode||depotView||buildMode||insideBranch>=0||id<0||id>=MarketDepartmentCount)return;
            if(id>=5){GoToMegaZone(id-5);return;}
            float start=id==0?-6.55f:id==1?7f:id==2?14f:id==3?21f:42f;
            float end=id==0?6.55f:id==1?14f:id==2?21f:id==3?42f:63f;
            float center=id==0?0f:start+2f;
            for(int i=0;i<9;i++){
                float x=center+(i==0?0f:((i+1)/2)*.5f*(i%2==1?1f:-1f));
                if(x<start+.4f||x>Mathf.Min(end,MarketMaxX)-.4f)continue;
                Vector3 dest=new Vector3(x,0,id==0?-.6f:-.2f);
                if(!RoutePointClear(dest)||Blocked(dest))continue;
                player.position=dest;focusCamera=true;businessPanel=false;showManagement=false;ResetCityPointer();
                cameraRegion=-1;UpdateFocusCamera(1f);ApplyUltraVisibility();
                message=MarketDepartmentName(id);return;
            }
            message="Bölüm girişi kapalı.";
        }
        void DrawMeter(Rect r,float fraction){
            DrawToneMeter(r,fraction,premiumAccentTex);
        }
        void DrawToneMeter(Rect r,float fraction,Texture2D fill){
            GUI.DrawTexture(r,premiumTrackTex);
            float width=r.width*Mathf.Clamp01(fraction);
            if(width>0)GUI.DrawTexture(new Rect(r.x,r.y,width,r.height),fill);
        }
        void DrawCustomerHUD(){
            GUI.Box(new Rect(14,96,205,32),"",panel);
            GUI.Label(new Rect(25,97,125,30),$"Müşteri {buyers.Count}/{MaxCustomers}",small);
            GUI.Label(new Rect(151,97,62,20),"Kasa "+checkoutQueue.Count,uiMicro);
            float longest=0f;foreach(var buyer in checkoutQueue)longest=Mathf.Max(longest,buyer.checkoutWait);
            GUI.Label(new Rect(151,115,62,13),checkoutQueue.Count==0?"Hazır":$"{longest:0} sn",longest>=15f?uiStockWarning:uiMicro);
        }
        void DrawPremiumStick(Vector2 o){
            GUI.DrawTexture(new Rect(o.x-50,o.y-50,100,100),stickTex);
            GUI.DrawTexture(new Rect(o.x-32,o.y-32,64,64),premiumTrackTex);
            Color prev=GUI.color;GUI.color=new Color(prev.r,prev.g,prev.b,prev.a*(dragging?1f:.75f));
            GUI.DrawTexture(new Rect(o.x+stick.x*30-20,o.y-stick.y*30-20,40,40),knobTex);GUI.color=prev;
        }
        float nearbyHintAt;
        string cachedNearbyHint="";
        string NearbyMarketHint(){
            if(player==null||cityMode||depotView||insideBranch>=0||buildMode)return "";
            if(Time.unscaledTime<nearbyHintAt)return cachedNearbyHint;
            nearbyHintAt=Time.unscaledTime+.15f;
            cachedNearbyHint=ComputeNearbyMarketHint();return cachedNearbyHint;
        }
        string ComputeNearbyMarketHint(){
            if(player==null||cityMode||depotView||insideBranch>=0||buildMode)return "";
            Vector3 p=player.position;float best=1.85f*1.85f;int found=-1;bool source=false;
            for(int id=0;id<ProductCount;id++){
                if(!IsUnlocked(id))continue;
                float d=(p-FixturePosition(id,false)).sqrMagnitude;if(d<best){best=d;found=id;source=false;}
                d=(p-FixturePosition(id,true)).sqrMagnitude;if(d<best){best=d;found=id;source=true;}
            }
            if(found<0)return "";
            if(source)return ProductName(found)+" • Kaynak "+ReadyCount(found)+"/6"+(TotalBag>=Capacity+level*2?" • Çanta dolu":"");
            int shelf=StockCount(found);
            return ProductName(found)+" • Raf "+shelf+"/8"+(shelf>=8?" • Dolu":BagCount(found)>0?" • Çantada "+BagCount(found):" • Ürün getir");
        }
        void DrawStatusToast(float w,float h){
            if(toastText!=message){toastText=message;toastStart=Time.unscaledTime;}
            // Animate opacity only; the fixed rectangle never shifts touch targets.
            float age=Time.unscaledTime-toastStart;
            string displayMessage=message;
            bool contextual=!showManagement&&age>5f;
            if(contextual){displayMessage=NearbyMarketHint();if(string.IsNullOrEmpty(displayMessage))return;}
            if(string.IsNullOrEmpty(displayMessage))return;
            float alpha=contextual?.92f:Mathf.Lerp(.70f,1f,Mathf.Clamp01(age*8f))*Mathf.Lerp(1f,.62f,Mathf.Clamp01((age-5f)/2f));
            Color previous=GUI.color;GUI.color=new Color(previous.r,previous.g,previous.b,previous.a*alpha);
            float x=w*.23f,width=Mathf.Min(w*.43f,w-285-x-12),y=h-67;
            GUI.Box(new Rect(x,y,width,51),"",panel);
            GUI.DrawTexture(new Rect(x+9,y+10,3,31),contextual?premiumBlueTex:premiumAccentTex);
            GUI.Label(new Rect(x+19,y+3,width-27,45),displayMessage,tip);GUI.color=previous;
        }
        void PremiumHome(float w,float h){
            const float width=880,height=470;float x=(w-width)*.5f,y=(h-height)*.5f;
            GUI.Box(new Rect(x,y,width,height),"",panel);
            GUI.DrawTexture(new Rect(x+14,y+14,406,height-28),premiumDarkTex);
            GUI.DrawTexture(new Rect(x+34,y+33,44,4),premiumAccentTex);
            GUI.Label(new Rect(x+34,y+44,360,62),"MiniMarket",uiHero);
            GUI.Label(new Rect(x+34,y+110,360,30),BrandThemes[brandTheme]+" • "+RankNames[RankIndex],heading);
            GUI.Label(new Rect(x+34,y+143,360,24),$"Kayıtlı Oyun {ActiveSaveSlot} • Gün {economyDay}",uiMuted);
            PremiumRule(new Rect(x+34,y+180,362,1));
            GUI.Label(new Rect(x+34,y+191,362,22),"MEVCUT KASA",uiMicro);
            GUI.Label(new Rect(x+34,y+216,362,47),$"{money:N0} ₺",BalanceStyle(money));
            GUI.Label(new Rect(x+34,y+275,172,26),$"{1+branchCount} market",heading);
            GUI.Label(new Rect(x+220,y+275,176,26),$"{sales:N0} alışveriş",heading);
            GUI.Label(new Rect(x+34,y+310,362,24),$"{UnlockedCareerProducts()}/{ProductCount} ürün • {CareerClaimedCount()}/{CareerGoals.Length} kariyer ödülü",small);
            DrawMeter(new Rect(x+34,y+343,362,7),UnlockedCareerProducts()/(float)ProductCount);
            int rank=RankIndex;
            float progress=rank>=RankSales.Length-1?1f:(float)(sales-RankSales[rank])/(RankSales[rank+1]-RankSales[rank]);
            GUI.Label(new Rect(x+34,y+372,362,26),rank>=RankSales.Length-1?"En yüksek rütbe":$"Sıradaki rütbe: {RankNames[rank+1]}",small);
            DrawMeter(new Rect(x+34,y+405,362,7),progress);
            float right=x+442,bw=width-466;
            GUI.Label(new Rect(right,y+31,bw,35),"KARİYERİN",heading);
            GUI.Label(new Rect(right,y+65,bw,27),SeasonNames[LifeSeason]+" • "+WeatherNames[LifeWeather],uiMuted);
            bool existing=sales>0||money>0||expanded||restockerHired||TotalBag>0||stock>0;
            if(GUI.Button(new Rect(right,y+106,bw,76),existing?"DEVAM ET":"OYNA",btn)){mobilePage=0;ClearPointer();return;}
            if(GUI.Button(new Rect(right,y+194,bw,49),"Kayıtlı oyunlar",secondaryButton)){OpenSaveSlots(1);return;}
            if(GUI.Button(new Rect(right,y+255,bw,49),"Karakter stüdyosu",secondaryButton)){OpenLookStudio(1);return;}
            if(GUI.Button(new Rect(right,y+316,bw,49),"Ayarlar",secondaryButton)){menuReturn=1;mobilePage=3;return;}
            GUI.Label(new Rect(right,y+380,bw,26),saveWarning?"Kayıt uyarısı":backupWarning?"Yedekleme uyarısı":"Otomatik kayıt etkin",saveWarning||backupWarning?uiStockWarning:uiStockGood);
            GUI.Label(new Rect(right,y+412,bw,26),"MiniMarket  •  v12.2.4",uiMicro);
        }
        void DrawStockHeader(float x,float y){
            GUI.Label(new Rect(x,y,135,28),"ÜRÜN",uiMicro);
            GUI.Label(new Rect(x+140,y,58,28),"KAYNAK",uiMicro);
            GUI.Label(new Rect(x+200,y,50,28),"RAF",uiMicro);
            GUI.Label(new Rect(x+253,y,58,28),"DEPO",uiMicro);
            GUI.Label(new Rect(x+315,y,58,28),"ÇANTA",uiMicro);
        }
        void DrawStockRow(float x,float y,float width,int id,bool unlocked){
            if(id%2==0)GUI.DrawTexture(new Rect(x-3,y,width+6,28),premiumDarkTex);
            GUI.Label(new Rect(x,y,135,27),ProductName(id),small);
            if(!unlocked){GUI.Label(new Rect(x+140,y,235,27),"Kilitli",uiMuted);return;}
            int source=ReadyCount(id),shelf=StockCount(id);
            GUI.Label(new Rect(x+140,y,58,27),$"{source}/6",StockStyle(source,6));
            GUI.Label(new Rect(x+200,y,50,27),$"{shelf}/8",StockStyle(shelf,8));
            GUI.Label(new Rect(x+253,y,58,27),$"{reserve[id]}/{ReserveCapacity}",small);
            DrawToneMeter(new Rect(x+200,y+24,42,2),shelf/8f,StockTone(shelf,8)<2?premiumAmberTex:premiumAccentTex);
            GUI.Label(new Rect(x+315,y,58,27),$"{BagCount(id)}",small);
        }
        void DestroyPremiumUI(){
            foreach(var t in new[]{premiumAccentTex,premiumSoftTex,premiumDarkTex,premiumDangerTex,premiumShadeTex,premiumTrackTex,premiumAmberTex,premiumBlueTex,premiumLineTex})if(t!=null)Destroy(t);
        }
    }
}
