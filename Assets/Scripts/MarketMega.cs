using UnityEngine;
namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        const int CatalogPages=(ProductCount+7)/8;
        int megaLevel,megaPage;
        static int MegaZoneCount=>MegaNames.Length;
        Transform megaBoundary;
        static readonly string[] MegaNames={"Taze Manav","Kuru Gıda","Temizlik ve Bakım","Kasap","Balık ve Deniz","Dondurulmuş Gıda","Fırın ve Pastane","Elektronik","Ev İhtiyaçları"};
        static readonly int[] MegaCosts={850,1100,1450,1900,2300,2750,3200,3850,4500};
        static readonly Color[] MegaColors={
            new Color(.96f,.80f,.18f),new Color(.98f,.48f,.12f),new Color(.91f,.20f,.30f),new Color(.52f,.28f,.72f),new Color(.60f,.76f,.23f),
            new Color(.91f,.88f,.76f),new Color(.94f,.65f,.19f),new Color(.67f,.81f,.92f),new Color(.85f,.55f,.77f),new Color(.46f,.28f,.18f),
            new Color(.30f,.75f,.66f),new Color(.28f,.48f,.88f),new Color(.78f,.36f,.68f),new Color(.94f,.94f,.91f),new Color(.35f,.78f,.38f)
        };
        bool MegaUnlocked(int id)=>factoryOpen&&id>=LegacyProductCount&&id<LegacyProductCount+megaLevel*5;
        void LoadMega(){megaLevel=factoryOpen?Mathf.Clamp(PlayerPrefs.GetInt("MM.megaLevel",0),0,MegaZoneCount):0;}
        void SaveMega(){PlayerPrefs.SetInt("MM.megaLevel",megaLevel);}
        static float MegaStart(int zone)=>63f+zone*21f;
        static Vector3 MegaSource(int id){
            int local=id-LegacyProductCount,zone=local/5,slot=local%5;
            return new Vector3(MegaStart(zone)+2.2f+(slot/2)*7f,0,id%2==1?3.9f:-3.9f);
        }
        static Vector3 MegaShelf(int id){
            Vector3 source=MegaSource(id);return new Vector3(source.x+2.9f,0,source.z>0?2.5f:-2.5f);
        }
        Transform MegaProduct(int id,Vector3 pos,float size,Transform parent){
            Color c=MegaColors[id-LegacyProductCount];
            if(id<20){
                Vector3 scale=id==15?new Vector3(size*1.35f,size*.55f,size*.55f):id==17?new Vector3(size*.76f,size,size*.76f):Vector3.one*size;
                var fruit=Shape(ProductName(id),PrimitiveType.Sphere,pos,scale,c,parent);
                if(id==18){
                    for(int j=0;j<3;j++)Shape("Üzüm tanesi",PrimitiveType.Sphere,new Vector3((j-1)*.32f,-.2f,.15f),Vector3.one*.64f,c,fruit);
                }else if(id==15){
                    Shape("Muz ucu",PrimitiveType.Sphere,new Vector3(.42f,.22f,0),new Vector3(.3f,.62f,.60f),c,fruit);
                }
                Shape("Yaprak",PrimitiveType.Sphere,new Vector3(.1f,.50f,0),new Vector3(.42f,.11f,.24f),green,fruit);
                return fruit;
            }
            if(id==26||id==27||id==29){
                var bottle=Shape(ProductName(id),PrimitiveType.Cube,pos,new Vector3(size*.76f,size*1.18f,size*.63f),c,parent);
                Box("Kapak",new Vector3(0,.57f,0),new Vector3(.50f,.15f,.60f),ivory,bottle);
                Box("Etiket",new Vector3(0,0,-.52f),new Vector3(.75f,.55f,.03f),Color.Lerp(c,ivory,.75f),bottle);return bottle;
            }
            if(id==28){
                var roll=Shape(ProductName(id),PrimitiveType.Cylinder,pos,new Vector3(size*.80f,size*.53f,size*.80f),c,parent);
                Shape("Karton göbek",PrimitiveType.Cylinder,new Vector3(0,1.02f,0),new Vector3(.28f,.025f,.28f),wood,roll);return roll;
            }
            var pack=Shape(ProductName(id),PrimitiveType.Cube,pos,new Vector3(size*.82f,size*(id==25 ? .54f : 1.04f),size*.69f),c,parent);
            Box("Etiket",new Vector3(0,0,-.51f),new Vector3(.72f,.55f,.03f),ivory,pack);
            Box("Marka şeridi",new Vector3(0,.35f,-.53f),new Vector3(.72f,.08f,.025f),Color.Lerp(c,dark,.35f),pack);
            return pack;
        }
        void BuildMegaZone(int zone){
            if(megaBoundary!=null)megaBoundary.gameObject.SetActive(false);
            float start=MegaStart(zone),end=start+21f,mid=start+10.5f;
            Color accent=zone==0?new Color(.36f,.68f,.27f):zone==1?new Color(.78f,.54f,.25f):zone==2?new Color(.29f,.60f,.79f):SupermarketColors[(zone-3)*5];
            Color wall=ModernWall;
            Box("Mega platform",new Vector3(mid,-.40f,0),new Vector3(21,.5f,13.85f),wall);
            Box("Mega zemin",new Vector3(mid,-.16f,0),new Vector3(21,.30f,13.4f),ModernFloor);
            BuildTileGrid("Mega karo "+zone,start+.5f,-3*1.85f,21,7,1f,1.85f,.975f,1.82f,ModernTileA,ModernTileB);
            Box("Mega arka duvar",new Vector3(mid,.65f,6.65f),new Vector3(21,1.3f,.30f),wall);
            megaBoundary=Root("Mega sınırı "+zone,Vector3.zero);
            Box("Mega yan duvar",new Vector3(end,.29f,0),new Vector3(.24f,.58f,13.4f),wall,megaBoundary);
            for(int id=LegacyProductCount+zone*5;id<LegacyProductCount+(zone+1)*5;id++){
                Vector3 p=SourcePos(id),q=ExtraShelf(id);Color c=id<30?MegaColors[id-LegacyProductCount]:SupermarketColors[id-30];
                CaptureFixture(id,true);
                RoundBox("Tedarik istasyonu",p+Vector3.up*.39f,new Vector3(2.15f,.78f,1.85f),dark);
                RoundBox("Tedarik tablası",p+Vector3.up*.82f,new Vector3(2.15f,.13f,1.85f),c);
                Box("Tedarik paneli",p+new Vector3(0,.39f,-.94f),new Vector3(1.7f,.32f,.08f),accent);
                PolishSupplyFront(p,c,1.85f,.20f);
                if(id>=30)SupermarketSourceFixture(p);
                for(int i=0;i<6;i++)extraSource[id].Add(Product(id,p+new Vector3((i%3-1)*.52f,1.03f,-.50f+(i/3)*.52f),.30f));
                CaptureFixture(id,false);
                RoundBox("Reyon rafı",q+Vector3.up*.38f,new Vector3(1.7f,.76f,1.15f),ModernOak);
                RoundBox("Reyon tablası",q+Vector3.up*.80f,new Vector3(1.86f,.15f,1.35f),ModernCounter);
                ShelfDetails(q,c,1.35f);
                if(id>=30)SupermarketFixture(id,p,q,c);
                for(int i=0;i<ExtraCapacity;i++)extraDisplay[id].Add(Product(id,q+new Vector3((i%4-1.5f)*.38f,1.04f,(i/4-.5f)*.48f),.32f));
                EndFixtureCapture();
                for(int i=0;i<11;i++)extraCarried[id].Add(Product(id,new Vector3(0,.40f+(i/2)*.24f,-.40f-(i%2)*.25f),.26f,player));
            }
            PremiumZone(start,end,accent);FitCamera();Refresh();
        }
        void TickMega(float dt,Vector3 pos){
            if(megaLevel==0)return;
            for(int id=LegacyProductCount;id<LegacyProductCount+megaLevel*5;id++){
                if(extraReady[id]<6){
                    extraGrow[id]+=dt;
                    if(extraGrow[id]>=4f+(id%5)*.45f){extraGrow[id]=0;extraReady[id]++;Refresh();}
                }
                if(actionTimer>0)continue;
                if(Vector3.Distance(pos,SourcePos(id))<1.9f&&extraReady[id]>0&&TotalBag<Capacity+level*2){
                    ManualCollect(id);
                }else if(Vector3.Distance(pos,ExtraShelf(id))<1.8f&&extraBag[id]>0&&extraStock[id]<ExtraCapacity){
                    ManualFill(id);
                }
            }
        }
        void MegaLabels(float scale){
            for(int id=LegacyProductCount;id<LegacyProductCount+megaLevel*5;id++){
                LabelAt(SourcePos(id)+Vector3.up*1.55f,$"{ProductName(id)} {extraReady[id]}/6",scale);
                LabelAt(ExtraShelf(id)+Vector3.up*1.55f,$"{ProductName(id)} {extraStock[id]}/8",scale);
            }
        }
        // Product groups remain stable even when their physical fixtures are relocated.
        int megaSelected=-1;
        static bool MegaZoneContains(int zone,int id)=>zone>=0&&zone<MegaZoneCount&&id>=LegacyProductCount+zone*5&&id<LegacyProductCount+(zone+1)*5;
        static int MegaZoneFillPercent(int shelf)=>Mathf.Clamp(shelf,0,5*ExtraCapacity)*100/(5*ExtraCapacity);
        bool CanOpenMegaZone(int zone)=>!LanRunning&&factoryOpen&&zone>=0&&zone<MegaZoneCount&&zone==megaLevel&&money>=MegaCosts[zone]&&investments<=int.MaxValue-MegaCosts[zone];
        int MegaZoneShelfCount(int zone){
            int count=0;for(int id=LegacyProductCount+zone*5;id<LegacyProductCount+(zone+1)*5;id++)count+=StockCount(id);
            return count;
        }
        void MegaZoneDetail(float x,float y,float width,int zone){
            float left=x+24,area=width-48;
            bool opened=zone<megaLevel;
            GUI.Label(new Rect(left,y+99,area-120,32),MegaNames[zone],heading);
            if(GUI.Button(new Rect(left+area-112,y+99,112,32),"TÜM REYONLAR",secondaryButton)){megaSelected=-1;return;}
            GUI.Label(new Rect(left,y+139,area,25),opened?$"Raf doluluğu %{MegaZoneFillPercent(MegaZoneShelfCount(zone))} • 5 ürün":"Açılacak ürünler • "+MegaCosts[zone].ToString("N0")+" ₺",small);
            for(int j=0;j<5;j++){
                int id=LegacyProductCount+zone*5+j;float yy=y+177+j*38;
                GUI.DrawTexture(new Rect(left,yy,area,34),premiumDarkTex);
                GUI.Label(new Rect(left+10,yy,area*.36f,34),ProductName(id),small);
                if(opened){
                    GUI.Label(new Rect(left+area*.40f,yy,area*.28f,34),$"Raf {StockCount(id)}/{ExtraCapacity} • Depo {(warehouseOpen?reserve[id]:0)}",uiMicro);
                    GUI.Label(new Rect(left+area*.72f,yy,area*.26f,34),$"Bugün {dailyProductSales[id]} adet",uiMicro);
                }else GUI.Label(new Rect(left+area*.45f,yy,area*.53f,34),$"Temel fiyat {prices[id]} ₺",uiMuted);
            }
            if(opened){
                int qty=RapidRestock(false,zone);
                float bw=(area-10)*.5f;
                if(GUI.Button(new Rect(left,y+385,bw,40),"REYONA GİT",btn)){GoToMegaZone(zone);return;}
                GUI.enabled=qty>0;
                if(GUI.Button(new Rect(left+bw+10,y+385,bw,40),qty>0?$"TAKVİYE {qty} • {qty*RapidRestockFee} ₺":"TAKVİYE YOK",secondaryButton))RapidRestock(true,zone);
                GUI.enabled=true;
                GUI.Label(new Rect(left,y+430,area,24),"Takviye için depo ve raf görevlisi gerekir. Ürün grubu konumdan bağımsızdır.",uiMuted);
            }else{
                GUI.enabled=CanOpenMegaZone(zone);
                if(GUI.Button(new Rect(left,y+385,area,40),$"REYONU AÇ • {MegaCosts[zone]:N0} ₺",btn)&&CanOpenMegaZone(zone)){
                    Spend(MegaCosts[zone]);megaLevel++;BuildMegaZone(zone);focusCamera=true;
                    message=MegaNames[zone]+" açıldı!";SmartSound(false);Save();
                }
                GUI.enabled=true;
                GUI.Label(new Rect(left,y+430,area,24),!factoryOpen?"Önce fabrikayı aç.":zone!=megaLevel?"Reyonlar sırayla açılır.":"Yeni reyon 5 ürün ekler.",uiMuted);
            }
        }
        void MegaGUI(float x,float y,float width){
            if(megaSelected>=0&&megaSelected<MegaZoneCount){MegaZoneDetail(x,y,width,megaSelected);return;}
            float left=x+24,area=width-48,cell=(area-16)/3f;
            GUI.Label(new Rect(left,y+99,area,30),$"SÜPERMARKET • {megaLevel}/{MegaZoneCount} reyon",heading);
            GUI.Label(new Rect(left,y+132,area,24),$"Açık ürün {UnlockedCareerProducts()}/{ProductCount} • 9 büyük reyon",small);
            for(int zone=0;zone<MegaZoneCount;zone++){
                float xx=left+(zone%3)*(cell+8),yy=y+162+(zone/3)*75;
                bool opened=zone<megaLevel;
                if(GUI.Button(new Rect(xx,yy,cell,68),"",secondaryButton)){megaSelected=zone;return;}
                GUI.Label(new Rect(xx+8,yy+4,cell-16,30),MegaNames[zone],uiCardTitle);
                if(opened){
                    int stock=MegaZoneShelfCount(zone);
                    GUI.Label(new Rect(xx+8,yy+34,cell-16,20),$"Raf {stock}/{5*ExtraCapacity}",uiMicro);
                    DrawToneMeter(new Rect(xx+8,yy+57,cell-16,5),MegaZoneFillPercent(stock)/100f,stock<10?premiumAmberTex:premiumAccentTex);
                }else GUI.Label(new Rect(xx+8,yy+37,cell-16,24),zone==megaLevel&&factoryOpen?$"{MegaCosts[zone]:N0} ₺ • Sıradaki":"Kilitli",uiMuted);
            }
            if(GUI.Button(new Rect(left,y+398,170,40),"ANA MARKET",secondaryButton))GoToMegaZone(-1);
            GUI.Label(new Rect(left+182,y+398,area-182,42),"Reyon seç: ürünler, satış ve stok takviyesi.",uiMuted);

        }
    }
}
