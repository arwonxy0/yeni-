using UnityEngine;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        static readonly string[] EconomyStates={"Normal pazar","Tedarik krizi","Alışveriş dalgası","Durgunluk","Ucuz tedarik"};
        int inflationIndex=100,economyState,marketPriceProduct,marketProPage;
        int rivalSales,rivalDayStart,rivalLastSales,marketLastSales,marketSaleStart;
        float rivalClock;
        int rivalDiscountSales;
        static readonly string[] RivalNames={"BUDGET MARKET","FRESH PLUS"};
        static readonly string[] RivalProfiles={"Düşük fiyat odaklı","Kalite ve hizmet odaklı"};
        // Campaigns are decided by the day and saved previous-day counts; reload cannot reroll them.
        static bool RivalCampaign(int day,int rival,int ownYesterday,int rivalYesterday){
            int cycle=Mathf.Max(1,day)%4;
            if((cycle+rival*2)%4==0)return true;
            long total=(long)ownYesterday+rivalYesterday;
            // A strong day attracts an extra campaign, alternating the two shops on odd days.
            return cycle%2==1&&total>=10&&(long)ownYesterday*5>=total*3&&rival==(cycle==1?0:1);
        }
        bool RivalPromotion(int rival)=>RivalCampaign(economyDay,rival,marketLastSales,rivalLastSales);
        bool RivalResponse(int rival)=>RivalPromotion(rival)&&(Mathf.Max(1,economyDay)%4+rival*2)%4!=0;
        float RivalShelfCoverage(){
            int stocked=0,unlocked=0;
            for(int id=0;id<ProductCount;id++)if(IsUnlocked(id)){
                unlocked++;if(StockCount(id)>0)stocked++;
            }
            return unlocked==0?1f:(float)stocked/unlocked;
        }
        static float RivalServicePressure(float coverage,float hygiene,float satisfaction){
            return Mathf.Clamp(1f+(1f-Mathf.Clamp01(coverage))*.12f+(1f-Mathf.Clamp01(hygiene))*.08f+(3.5f-Mathf.Clamp(satisfaction,1f,5f))*.035f,.94f,1.30f);
        }
        static float RivalBudgetWeight(float budgetRatio,float premiumRatio,float hygiene,float satisfaction){
            return Mathf.Clamp(.5f+(budgetRatio-premiumRatio)*.7f+(satisfaction-3f)*.04f+(Mathf.Clamp01(hygiene)-.65f)*.08f,.25f,.75f);
        }
        string RivalAdvice(float coverage,float priceRatio){
            if(coverage<.65f)return "Önce boş reyonları doldur.";
            if(Hygiene<.75f||satisfactionScore<3f)return "Temizlik ve müşteri hizmetini iyileştir.";
            if(priceRatio>1.10f)return "Rakip fiyatlarını ve kampanyaları karşılaştır.";
            return "Stok, fiyat ve hizmet dengesini koru.";
        }
        int RivalShopPrice(int rival,int id){
            float factor=rival==0 ? .97f : 1.12f;
            if(RivalPromotion(rival))factor*=.90f;
            if(economyState==3)factor*=.94f;
            return Mathf.Max(1,Mathf.RoundToInt(prices[id]*inflationIndex/100f*factor));
        }
        int RivalShopSales(int rival)=>rival==0?rivalDiscountSales:rivalSales-rivalDiscountSales;
        float RivalShopRatio(int rival){
            float total=0;int count=0;
            for(int id=0;id<ProductCount;id++)if(IsUnlocked(id)){total+=(float)ProductPrice(id)/RivalShopPrice(rival,id);count++;}
            return count==0?1f:total/count;
        }
        readonly int[] priceAdjustments=new int[ProductCount],productDiscounts=new int[ProductCount];
        int PriceAdjustment(int id)=>priceAdjustments[id]==0?100:priceAdjustments[id];
        // A balanced twenty-day calendar avoids repeating the same five-day sequence.
        // Each five-day block contains each state once. Saved current-day state is retained.
        static readonly int[] MarketCalendar={0,1,2,3,4, 2,0,4,1,3, 1,4,0,3,2, 4,2,3,0,1};
        static int MarketStateForDay(int day)=>MarketCalendar[(Mathf.Max(1,day)-1)%MarketCalendar.Length];
        static int MarketIndexAfter(int index,int state){
            int change=state==1?5:state==2?2:state==3?-3:state==4?-4:1;
            // Keep normal periods from endlessly pushing the economy toward the ceiling.
            if(state==0&&index>110)change=-1;
            return Mathf.Clamp(Mathf.Clamp(index,80,145)+change,80,145);
        }
        static int WholesaleAt(int index,int state)=>Mathf.Clamp(index+(state==1?12:state==4?-12:0),70,160);
        int WholesaleIndex=>WholesaleAt(inflationIndex,economyState);
        int NextMarketState=>MarketStateForDay(economyDay==int.MaxValue?int.MaxValue:economyDay+1);
        int NextMarketIndex=>MarketIndexAfter(inflationIndex,NextMarketState);
        static int ReplacementDifference(int sale,int cost)=>sale-cost;
        void MarketForecastGUI(float x,float y,float width){
            float left=x+24,area=width-48;
            int next=NextMarketState,nextIndex=NextMarketIndex,nextWholesale=WholesaleAt(nextIndex,next);
            GUI.Label(new Rect(left,y+184,area,28),"PİYASA TAHMİNİ",heading);
            GUI.Label(new Rect(left,y+213,area,26),$"Bugün: {EconomyStates[economyState]} • Endeks {inflationIndex} • Tedarik {WholesaleIndex}",small);
            GUI.Label(new Rect(left,y+240,area,26),$"Yarın: {EconomyStates[next]} • Endeks {nextIndex} • Tedarik {nextWholesale}",small);
            if(GUI.Button(new Rect(left,y+271,area,36),ProductName(marketPriceProduct)+" >",secondaryButton)){
                for(int j=1;j<=ProductCount;j++){int id=(marketPriceProduct+j)%ProductCount;if(IsUnlocked(id)){marketPriceProduct=id;break;}}
            }
            int product=marketPriceProduct,sale=ProductPrice(product);
            int today=SupplyUnitCost(product,0),tomorrow=SupplyCostAtIndex(prices[product],SupplierFactors[0],nextWholesale);
            int diff=ReplacementDifference(sale,today);
            GUI.Label(new Rect(left,y+312,area,26),$"Raf fiyatı {sale} ₺ • Ekonomik tedarik bugün {today} ₺ / yarın {tomorrow} ₺",small);
            GUI.Label(new Rect(left,y+340,area,26),$"Birim fiyat farkı {diff:+0;-0;0} ₺ • %10 kuponla {ReplacementDifference(ApplyBuyerDiscount(sale,10),today):+0;-0;0} ₺",diff<=0?uiStockWarning:uiStockGood);
            string advice=tomorrow>today?"Yarın tedarik pahalılaşabilir; depo ve nakit sınırını kontrol et.":tomorrow<today?"Yarın ekonomik tedarik ucuzlayabilir; acil olmayan siparişleri değerlendir.":"Ekonomik tedarik fiyatı değişmeyebilir.";
            GUI.Label(new Rect(left,y+369,area,39),advice,uiMuted);
            GUI.Label(new Rect(left,y+411,area,42),"Birim farkı net kâr değildir; personel, üretim ve diğer giderler hariç. Tahmin mevcut oyun günü takvimine dayanır.",uiMuted);
        }
        int MarketQuote(int id,int normal){
            return Mathf.Max(1,Mathf.RoundToInt(normal*(inflationIndex/100f)*(PriceAdjustment(id)/100f)*(1f-productDiscounts[id]/100f)));
        }
        int RivalPrice(int id)=>Mathf.RoundToInt((RivalShopPrice(0,id)+RivalShopPrice(1,id))*.5f);
        static int MaximumLockedQuote(int basePrice)=>Mathf.Max(Mathf.CeilToInt(basePrice*2.20f),Mathf.RoundToInt(Mathf.RoundToInt(basePrice*1.20f)*1.45f*1.25f));
        int PriceQuoteMaximum(int id)=>MaximumLockedQuote(prices[id]);
        void LoadEconomyPro(){
            inflationIndex=Mathf.Clamp(PlayerPrefs.GetInt("MM.inflationIndex",100),80,145);
            economyState=Mathf.Clamp(PlayerPrefs.GetInt("MM.economyState",0),0,4);
            rivalSales=Mathf.Max(0,PlayerPrefs.GetInt("MM.rivalSales",0));
            rivalDiscountSales=Mathf.Clamp(PlayerPrefs.GetInt("MM.rivalDiscountSales",rivalSales/2),0,rivalSales);
            rivalDayStart=Mathf.Clamp(PlayerPrefs.GetInt("MM.rivalDayStart",rivalSales),0,rivalSales);
            marketSaleStart=Mathf.Clamp(PlayerPrefs.GetInt("MM.marketSaleStart",sales),0,sales);
            rivalLastSales=Mathf.Max(0,PlayerPrefs.GetInt("MM.rivalLastSales",0));marketLastSales=Mathf.Max(0,PlayerPrefs.GetInt("MM.marketLastSales",0));
            rivalClock=Mathf.Clamp(PlayerPrefs.GetFloat("MM.rivalClock",0),0,12f);
            for(int id=0;id<ProductCount;id++){
                priceAdjustments[id]=Mathf.Clamp(PlayerPrefs.GetInt("MM.priceAdjustment"+id,100),80,125);
                int discount=PlayerPrefs.GetInt("MM.productDiscount"+id,0);productDiscounts[id]=discount==10||discount==20?discount:0;
            }
        }
        void SaveEconomyPro(){
            PlayerPrefs.SetInt("MM.inflationIndex",inflationIndex);PlayerPrefs.SetInt("MM.economyState",economyState);
            PlayerPrefs.SetInt("MM.rivalDiscountSales",rivalDiscountSales);PlayerPrefs.SetInt("MM.rivalSales",rivalSales);PlayerPrefs.SetInt("MM.rivalDayStart",rivalDayStart);
            PlayerPrefs.SetInt("MM.marketSaleStart",marketSaleStart);PlayerPrefs.SetInt("MM.rivalLastSales",rivalLastSales);PlayerPrefs.SetInt("MM.marketLastSales",marketLastSales);
            PlayerPrefs.SetFloat("MM.rivalClock",rivalClock);
            for(int id=0;id<ProductCount;id++){PlayerPrefs.SetInt("MM.priceAdjustment"+id,PriceAdjustment(id));PlayerPrefs.SetInt("MM.productDiscount"+id,productDiscounts[id]);}
        }
        float CompetitivePriceRatio(){
            float total=0;int count=0;
            for(int id=0;id<ProductCount;id++)if(IsUnlocked(id)){
                total+=(float)ProductPrice(id)/RivalPrice(id);count++;
            }
            return count==0?1f:total/count;
        }
        float MarketDemandInterval(){
            float ratio=CompetitivePriceRatio();
            float mood=economyState==2 ? .82f : economyState==3?1.22f:1f;
            float pressure=RivalServicePressure(RivalShelfCoverage(),Hygiene,satisfactionScore);
            return Mathf.Clamp(Mathf.Lerp(3f,1.8f,(satisfactionScore-1f)/4f)*Mathf.Clamp(ratio,.80f,1.35f)*mood*MarketingDemandFactor()*LifeDemandFactor()*EmpireDemandFactor*pressure,1.1f,4.5f);
        }
        void TickEconomyPro(float dt){
            rivalClock+=dt;
            if(rivalClock<12f)return;rivalClock-=12f;
            // Competing shops share simulated demand; competitor transactions never credit player cash.
            float budget=RivalShopRatio(0),premium=RivalShopRatio(1);
            float ratio=(budget+premium)*.5f;
            float pressure=RivalServicePressure(RivalShelfCoverage(),Hygiene,satisfactionScore);
            int volume=Mathf.Clamp(Mathf.RoundToInt(2f+(ratio-1f)*3f+(3.5f-satisfactionScore)*.6f+(economyState==2?1f:0f)+(RivalPromotion(0)||RivalPromotion(1) ? .5f : 0f)+(pressure-1f)*3f),1,5);
            float budgetWeight=RivalBudgetWeight(budget,premium,Hygiene,satisfactionScore);
            for(int i=0;i<volume&&rivalSales<int.MaxValue;i++){
                // Deterministic distribution remains stable after save/load.
                int bucket=(rivalSales%10*7)%10;
                if(bucket<Mathf.RoundToInt(budgetWeight*10f))rivalDiscountSales++;
                rivalSales++;
            }
            QueueCheckpoint();
        }
        void AdvanceEconomyPro(){
            rivalLastSales=rivalSales-rivalDayStart;marketLastSales=sales-marketSaleStart;
            rivalDayStart=rivalSales;marketSaleStart=sales;
            // Deterministic next-day scenario; no offline clock or reload advantage.
            economyState=MarketStateForDay(economyDay);
            inflationIndex=MarketIndexAfter(inflationIndex,economyState);
        }
        float MarketShare(int own,int rival)=>(long)own+rival<=0?0f:(float)(100.0*own/((long)own+rival));
        void EconomyProGUI(float x,float y,float width){
            float left=x+24,area=width-48;
            for(int j=0;j<3;j++)if(PremiumNav(new Rect(left+j*area/3,y+143,area/3-4,32),j==0?"FİYAT YÖNETİMİ":j==1?"PAZAR / RAKİP":"PİYASA TAHMİNİ",marketProPage==j))marketProPage=j;
            if(marketProPage==2){MarketForecastGUI(x,y,width);return;}
            if(marketProPage==1){
                int own=sales-marketSaleStart,rival=rivalSales-rivalDayStart;
                GUI.Label(new Rect(left,y+185,area,30),EconomyStates[economyState]+" • Endeks "+inflationIndex,heading);
                GUI.Label(new Rect(left,y+224,area,28),$"Bugün: Market {own} • Rakip {rival} alışveriş",small);
                float share=MarketShare(own,rival);DrawMeter(new Rect(left,y+259,area,12),share/100f);
                GUI.Label(new Rect(left,y+276,area,28),$"Tahmini yerel pazar payı %{share:0.0}",small);
                GUI.Label(new Rect(left,y+310,area,28),$"Önceki gün: %{MarketShare(marketLastSales,rivalLastSales):0.0} • Tedarik endeksi {WholesaleIndex}",small);
                float ratio=CompetitivePriceRatio(),coverage=RivalShelfCoverage();
                GUI.Label(new Rect(left,y+340,area,25),$"Fiyat / rakip %{ratio*100f:0} • Dolu reyon %{coverage*100f:0} • Hijyen %{Hygiene*100f:0}",small);
                GUI.Label(new Rect(left,y+367,area,25),$"{RivalNames[0]} {RivalShopSales(0)}{(RivalPromotion(0)?" (%10)":"")} • {RivalNames[1]} {RivalShopSales(1)}{(RivalPromotion(1)?" (%10)":"")}",small);
                GUI.Label(new Rect(left,y+395,area,25),RivalAdvice(coverage,ratio),uiMuted);
                GUI.Label(new Rect(left,y+423,area,31),"Tahmini pazar payı; simüle edilen rakipler ve ana market. Şubeler hariç.",uiMuted);return;
            }
            int id=marketPriceProduct;
            if(GUI.Button(new Rect(left,y+185,area-112,42),ProductName(id)+" >",secondaryButton)){
                for(int j=1;j<=ProductCount;j++){int next=(id+j)%ProductCount;if(IsUnlocked(next)){marketPriceProduct=next;break;}}
            }
            if(GUI.Button(new Rect(left+area-104,y+185,104,42),"ÖNCEKİ",secondaryButton)){
                for(int j=1;j<=ProductCount;j++){int next=(id-j+ProductCount)%ProductCount;if(IsUnlocked(next)){marketPriceProduct=next;break;}}
            }
            GUI.Label(new Rect(left,y+235,area,30),$"Satış {ProductPrice(id)} ₺ • Rakip {RivalPrice(id)} ₺ • Stok {StockCount(id)}",heading);
            GUI.Label(new Rect(left,y+272,area,26),$"Fiyat çarpanı %{PriceAdjustment(id)} • Kampanya %{productDiscounts[id]}",small);
            if(GUI.Button(new Rect(left,y+305,area/3-4,42),"- %5",secondaryButton)){priceAdjustments[id]=Mathf.Max(80,PriceAdjustment(id)-5);Save();}
            if(GUI.Button(new Rect(left+area/3,y+305,area/3-4,42),"+ %5",secondaryButton)){priceAdjustments[id]=Mathf.Min(125,PriceAdjustment(id)+5);Save();}
            if(GUI.Button(new Rect(left+area*2/3,y+305,area/3-4,42),"SIFIRLA",secondaryButton)){priceAdjustments[id]=100;productDiscounts[id]=0;Save();}
            for(int k=0;k<3;k++)if(PremiumNav(new Rect(left+k*area/3,y+358,area/3-4,36),k==0?"İNDİRİM YOK":"%"+(k*10)+" İNDİRİM",productDiscounts[id]==k*10)){productDiscounts[id]=k*10;Save();}
            GUI.Label(new Rect(left,y+407,area,42),"Kampanya siz kapatana kadar sürer. Sepetteki kilitli fiyatlar değişmez.",uiMuted);
        }
    }
}
