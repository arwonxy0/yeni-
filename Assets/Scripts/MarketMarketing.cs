using UnityEngine;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        static readonly string[] AdNames={"Şehir panoları","Sosyal medya","Büyük tanıtım"};
        static readonly int[] AdCosts={120,220,380},AdSeconds={120,180,240},AdAwareness={8,15,25};
        static readonly float[] AdBoost={.10f,.20f,.30f};
        int adKind=-1,brandAwareness,adSpend,adStarts,adVisits,adSales,adRevenue,marketingPage;
        int couponSales,couponSavings,cardSales,cardPoints;
        bool loyaltyCards,couponEnabled,specialDays;
        float adRemaining;
        readonly Transform[] adBoards=new Transform[2];
        bool AdActive=>adKind>=0&&adKind<AdNames.Length&&adRemaining>0;
        bool SpecialDay=>specialDays&&economyDay%5==0;
        float MarketingDemandFactor()=>Mathf.Clamp(1f-brandAwareness*.0015f-(AdActive?AdBoost[adKind]:0f)-(SpecialDay ? .08f : 0f),.55f,1f);
        void LoadMarketing(){
            adKind=Mathf.Clamp(PlayerPrefs.GetInt("MM.adKind",-1),-1,2);
            adRemaining=Mathf.Clamp(PlayerPrefs.GetFloat("MM.adRemaining",0),0,adKind>=0?AdSeconds[adKind]:0);
            if(float.IsNaN(adRemaining)||adRemaining<=0){adKind=-1;adRemaining=0;}
            brandAwareness=Mathf.Clamp(PlayerPrefs.GetInt("MM.brandAwareness",0),0,100);
            adSpend=Mathf.Max(0,PlayerPrefs.GetInt("MM.adSpend",0));adStarts=Mathf.Max(0,PlayerPrefs.GetInt("MM.adStarts",0));
            adVisits=Mathf.Max(0,PlayerPrefs.GetInt("MM.adVisits",0));adSales=Mathf.Clamp(PlayerPrefs.GetInt("MM.adSales",0),0,adVisits);
            adRevenue=Mathf.Max(0,PlayerPrefs.GetInt("MM.adRevenue",0));
            loyaltyCards=PlayerPrefs.GetInt("MM.loyaltyCards",0)==1;couponEnabled=PlayerPrefs.GetInt("MM.couponEnabled",0)==1;specialDays=PlayerPrefs.GetInt("MM.specialDays",0)==1;
            couponSales=Mathf.Max(0,PlayerPrefs.GetInt("MM.couponSales",0));couponSavings=Mathf.Max(0,PlayerPrefs.GetInt("MM.couponSavings",0));
            cardSales=Mathf.Max(0,PlayerPrefs.GetInt("MM.cardSales",0));cardPoints=Mathf.Max(0,PlayerPrefs.GetInt("MM.cardPoints",0));
        }
        void SaveMarketing(){
            PlayerPrefs.SetInt("MM.adKind",adKind);PlayerPrefs.SetFloat("MM.adRemaining",adRemaining);
            PlayerPrefs.SetInt("MM.brandAwareness",brandAwareness);PlayerPrefs.SetInt("MM.adSpend",adSpend);PlayerPrefs.SetInt("MM.adStarts",adStarts);
            PlayerPrefs.SetInt("MM.adVisits",adVisits);PlayerPrefs.SetInt("MM.adSales",adSales);PlayerPrefs.SetInt("MM.adRevenue",adRevenue);
            PlayerPrefs.SetInt("MM.loyaltyCards",loyaltyCards?1:0);PlayerPrefs.SetInt("MM.couponEnabled",couponEnabled?1:0);PlayerPrefs.SetInt("MM.specialDays",specialDays?1:0);
            PlayerPrefs.SetInt("MM.couponSales",couponSales);PlayerPrefs.SetInt("MM.couponSavings",couponSavings);
            PlayerPrefs.SetInt("MM.cardSales",cardSales);PlayerPrefs.SetInt("MM.cardPoints",cardPoints);
        }
        void StartAd(int kind){
            if(AdActive||kind<0||kind>=AdNames.Length||money<AdCosts[kind])return;
            Spend(AdCosts[kind]);adSpend+=AdCosts[kind];adStarts++;
            adKind=kind;adRemaining=AdSeconds[kind];brandAwareness=Mathf.Min(100,brandAwareness+AdAwareness[kind]);
            RefreshAdBoards();message="Reklam başladı: "+AdNames[kind];SmartSound(false);Save();
        }
        void TickMarketing(float dt){
            if(!AdActive)return;
            adRemaining=Mathf.Max(0,adRemaining-dt);
            if(adRemaining<=0){adKind=-1;RefreshAdBoards();QueueCheckpoint();}
        }
        void CloseMarketingDay(){
            brandAwareness=Mathf.Max(0,brandAwareness-2);RefreshAdBoards();
        }
        void SetupMarketingBuyer(Customer b){
            b.adVisitor=AdActive;
            if(b.adVisitor)adVisits++;
            b.cardMember=loyaltyCards&&(b.loyal||Random.value<.25f);
            b.couponPercent=couponEnabled&&Random.value<.35f?10:b.cardMember?5:0;
            if(SpecialDay)b.couponPercent=Mathf.Max(10,b.couponPercent);
            b.basketSaving=0;
        }
        static int ApplyBuyerDiscount(int quote,int percent)=>Mathf.Max(1,Mathf.RoundToInt(quote*(100-Mathf.Clamp(percent,0,10))/100f));
        int BuyerQuote(Customer b,int id)=>ApplyBuyerDiscount(ProductPrice(id),b.couponPercent);
        void MarketingSale(Customer b,int paid){
            if(b.adVisitor){adSales++;adRevenue+=paid;}
            if(b.basketSaving>0){couponSales++;couponSavings+=b.basketSaving;}
            if(b.cardMember){cardSales++;cardPoints+=Mathf.Max(1,paid/10);loyalPool=Mathf.Min(100,loyalPool+1);}
        }
        void BuildAdBoards(){
            for(int i=0;i<2;i++){
                float x=i==0?-18f:18f;Vector3 p=new Vector3(x,0,-37.4f);
                CityBox("Reklam direği",p+Vector3.up*.92f,new Vector3(.20f,1.84f,.24f),metal);
                CityBox("Reklam çerçevesi",p+Vector3.up*2.15f,new Vector3(3.0f,1.16f,.25f),ink);
                adBoards[i]=Shape("Reklam paneli",PrimitiveType.Cube,p+new Vector3(0,2.15f,.145f),new Vector3(2.77f,.94f,.035f),teal,cityRoot);
                CitySolid(p,.18f,.18f);
            }
            RefreshAdBoards();
        }
        void RefreshAdBoards(){
            for(int i=0;i<adBoards.Length;i++)if(adBoards[i]!=null)
                adBoards[i].GetComponent<Renderer>().sharedMaterial=Mat(AdActive?brass:teal);
        }
        void MarketingCityLabels(float scale){
            for(int i=0;i<adBoards.Length;i++)if(adBoards[i]!=null)
                LabelAt(adBoards[i].position+Vector3.up*.68f,AdActive?"REKLAM • "+BrandThemes[brandTheme]:"REKLAM ALANI",scale);
        }
        void MarketingGUI(float x,float y,float width){
            float left=x+20,area=width-40;
            if(PremiumNav(new Rect(left,y+99,area/3-4,33),"REKLAM",marketingPage==0))marketingPage=0;
            if(PremiumNav(new Rect(left+area/3,y+99,area/3-4,33),"KART / KUPON",marketingPage==1))marketingPage=1;
            if(PremiumNav(new Rect(left+area*2/3,y+99,area/3-4,33),"RAPOR",marketingPage==2))marketingPage=2;
            GUI.Label(new Rect(left,y+141,area,28),$"MARKA BİLİNİRLİĞİ • {brandAwareness}/100",heading);
            DrawMeter(new Rect(left,y+174,area,10),brandAwareness/100f);
            if(marketingPage==0){
                GUI.Label(new Rect(left,y+193,area,30),AdActive?$"{AdNames[adKind]} • {Mathf.CeilToInt(adRemaining)} sn kaldı":"Aktif reklam yok",small);
                for(int i=0;i<3;i++){
                    float yy=y+230+i*56;
                    GUI.Label(new Rect(left,yy,area-172,25),AdNames[i]+" • "+AdSeconds[i]+" sn",small);
                    GUI.Label(new Rect(left,yy+23,area-172,23),$"Marka +{AdAwareness[i]} • Trafik etkisi",uiMuted);
                    GUI.enabled=!AdActive&&money>=AdCosts[i];
                    if(GUI.Button(new Rect(left+area-160,yy+3,160,40),AdCosts[i]+" ₺ • BAŞLAT",btn))StartAd(i);
                    GUI.enabled=true;
                }
                GUI.Label(new Rect(left,y+408,area,40),"Bir seferde bir reklam. Süre yalnızca aktif oyunda ilerler.",uiMuted);
            }else if(marketingPage==1){
                if(GUI.Button(new Rect(left,y+200,area,47),loyaltyCards?"SADAKAT KARTI • AÇIK":"SADAKAT KARTI • KAPALI",secondaryButton)){loyaltyCards=!loyaltyCards;Save();}
                if(GUI.Button(new Rect(left,y+254,area,47),couponEnabled?"%10 KUPON • AÇIK":"%10 KUPON • KAPALI",secondaryButton)){couponEnabled=!couponEnabled;Save();}
                if(GUI.Button(new Rect(left,y+308,area,47),specialDays?"ÖZEL İNDİRİM GÜNLERİ • AÇIK":"ÖZEL İNDİRİM GÜNLERİ • KAPALI",secondaryButton)){specialDays=!specialDays;Save();}
                GUI.Label(new Rect(left,y+365,area,35),SpecialDay?"BUGÜN %10 İNDİRİM GÜNÜ":"Her 5. oyun günü • %10 indirim",small);
                GUI.Label(new Rect(left,y+405,area,43),"Kart %5, kupon %10; en yüksek oran uygulanır. Puanlar toplam istatistiktir.",uiMuted);
            }else{
                GUI.Label(new Rect(left,y+195,area,29),$"Reklam: {adStarts} kampanya • {adSpend:N0} ₺ harcama",small);
                GUI.Label(new Rect(left,y+231,area,29),$"Reklam döneminde gelen {adVisits} • Satın alan {adSales}",small);
                GUI.Label(new Rect(left,y+267,area,29),$"Bu müşterilerin cirosu: {adRevenue:N0} ₺",heading);
                GUI.Label(new Rect(left,y+303,area,29),$"Kartlı satış {cardSales} • Puan {cardPoints}",small);
                GUI.Label(new Rect(left,y+339,area,29),$"İndirimli satış {couponSales} • Tasarruf {couponSavings} ₺",small);
                GUI.Label(new Rect(left,y+384,area,58),"Ciro ek kâr değildir; reklam etkisinin nedensel ölçümü yapılmaz. Harcama finans yatırımlarına dahildir.",uiMuted);
            }
        }
    }
}
