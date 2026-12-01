using System.Collections.Generic;
using UnityEngine;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        const int ExpansionCost=120, ExtraCapacity=8;
        bool expanded, production;
        const int ProductCount=60, LegacyProductCount=15, ProductionCost=220;
        int cheeseInput; float cheeseClock;
        Transform productionWall;
        static readonly int[] prices={12,18,24,36,30,22,20,26,40,44,52,58,46,48,92,32,34,42,38,30,48,44,40,36,78,38,85,72,48,62,110,95,82,88,125,105,120,92,115,140,68,76,95,58,84,38,48,55,72,64,125,180,95,240,160,52,68,80,145,115};
        readonly string[] names={"Domates","Yumurta","Süt","Peynir","Ekmek","Elma","Havuç","Mısır","Meyve suyu","Reçel","Yoğurt","Tereyağı","Domates sosu","Patlamış mısır","Sandviç","Muz","Portakal","Çilek","Üzüm","Armut","Pirinç","Makarna","Un","Şeker","Kahve","Sabun","Deterjan","Şampuan","Kağıt havlu","Bulaşık sıvısı","Dana eti","Kuzu eti","Tavuk","Kıyma","Sucuk","Somon","Levrek","Ton balığı","Karides","Deniz ürünleri","Dondurulmuş pizza","Dondurulmuş patates","Dondurma","Bezelye","Mantı","Simit","Poğaça","Kruvasan","Pasta","Kurabiye","USB kablo","Kulaklık","Pil","Powerbank","Şarj adaptörü","Mutfak süngeri","Çöp poşeti","Mutfak folyosu","Saklama kabı","Temizlik fırçası"};
        Transform rightWall;
        readonly int[] extraReady=new int[ProductCount], extraStock=new int[ProductCount], extraBag=new int[ProductCount];
        readonly float[] extraGrow=new float[ProductCount];
        readonly List<Transform>[] extraSource=MakeProductLists();
        readonly List<Transform>[] extraDisplay=MakeProductLists();
        readonly List<Transform>[] extraCarried=MakeProductLists();
        const int SaleCoinLimit=12;
        readonly List<SaleCoin> saleCoins=new List<SaleCoin>(SaleCoinLimit);
        readonly Stack<SaleCoin> saleCoinPool=new Stack<SaleCoin>(SaleCoinLimit);
        sealed class SaleCoin {public Transform body;public Vector3 start;public float age;public int paid;public string label;}
        void RecycleSaleCoin(int index){
            var coin=saleCoins[index];saleCoins.RemoveAt(index);
            if(coin.body!=null){coin.body.gameObject.SetActive(false);saleCoinPool.Push(coin);}
        }
        void DestroySaleEffects(){
            foreach(var coin in saleCoins)if(coin.body!=null)Destroy(coin.body.gameObject);
            foreach(var coin in saleCoinPool)if(coin.body!=null)Destroy(coin.body.gameObject);
            saleCoins.Clear();saleCoinPool.Clear();
        }
        int nextProduct;
        int TotalBag {get{int total=bag;for(int i=1;i<ProductCount;i++)total+=extraBag[i];return total;}}
        string ProductName(int id)=>names[id];
        int ProductPrice(int id)=>MarketPrice(id);
        bool IsUnlocked(int id)=>id>=0&&id<ProductCount&&(id==0||(id<=2?expanded:id<=4?production:id<10?businessWing:id<15?factoryOpen:MegaUnlocked(id)));
        int ReadyCount(int id)=>id==0?ready:extraReady[id];
        int StockCount(int id)=>id==0?stock:extraStock[id];
        void ChangeReady(int id,int delta){if(id==0)ready+=delta;else extraReady[id]+=delta;}
        void ChangeStock(int id,int delta){if(id==0)stock+=delta;else extraStock[id]+=delta;}
        static Vector3 DefaultSourcePos(int id)=>id>=LegacyProductCount?MegaSource(id):new Vector3(id<=2?9.2f:id<=4?16.4f:id<10?23.2f+((id-5)/2)*7f:44.2f+((id-10)/2)*7f,0,id%2==1?3.9f:-3.9f);
        static Vector3 DefaultExtraShelf(int id)=>id>=LegacyProductCount?MegaShelf(id):new Vector3(id<=2?12.1f:id<=4?19.4f:id<10?26.1f+((id-5)/2)*7f:47.1f+((id-10)/2)*7f,0,id%2==1?2.5f:-2.5f);
        Vector3 SourcePos(int id)=>DefaultSourcePos(id)+sourceOffsets[id];
        Vector3 ExtraShelf(int id)=>DefaultExtraShelf(id)+shelfOffsets[id];
        Vector3 ProductStop(int id)=>FixturePosition(id,false)+new Vector3(-1.6f,0,0);
        void LoadExpansion(){
            expanded=PlayerPrefs.GetInt("MM.expanded",0)==1;
            production=expanded&&PlayerPrefs.GetInt("MM.production",0)==1;
            cheeseInput=production?Mathf.Clamp(PlayerPrefs.GetInt("MM.cheeseInput",0),0,6):0;
            nextProduct=Mathf.Clamp(PlayerPrefs.GetInt("MM.nextProduct",0),0,ProductCount-1);
            for(int id=1;id<ProductCount;id++){
                int initial=id<=2?6:0;
                extraReady[id]=IsUnlocked(id)?Mathf.Clamp(PlayerPrefs.GetInt("MM.ready"+id,initial),0,6):initial;
                extraStock[id]=IsUnlocked(id)?Mathf.Clamp(PlayerPrefs.GetInt("MM.stock"+id,0),0,ExtraCapacity):0;
                extraBag[id]=IsUnlocked(id)?Mathf.Clamp(PlayerPrefs.GetInt("MM.bag"+id,0),0,Mathf.Max(0,Capacity+level*2-TotalBag)):0;
            }
        }
        void SaveExpansion(){PlayerPrefs.SetInt("MM.expanded",expanded?1:0);PlayerPrefs.SetInt("MM.production",production?1:0);PlayerPrefs.SetInt("MM.cheeseInput",cheeseInput);PlayerPrefs.SetInt("MM.nextProduct",nextProduct);for(int id=1;id<ProductCount;id++){PlayerPrefs.SetInt("MM.ready"+id,extraReady[id]);PlayerPrefs.SetInt("MM.stock"+id,extraStock[id]);PlayerPrefs.SetInt("MM.bag"+id,extraBag[id]);}}
        Transform Product(int id,Vector3 p,float size,Transform parent=null){
            return DetailProductLabel(id,BaseProductModel(id,p,size,parent));
        }
        Transform BaseProductModel(int id,Vector3 p,float size,Transform parent){
            if(id>=30)return SupermarketProduct(id,p,size,parent);
            if(id>=LegacyProductCount)return MegaProduct(id,p,size,parent);
            if(id>=10)return FactoryProduct(id,p,size,parent);
            if(id>=5)return BusinessProduct(id,p,size,parent);
            if(id==0)return Tomato(p,size,parent);
            if(id==1)return Shape("Yumurta",PrimitiveType.Sphere,p,new Vector3(size*.75f,size,size*.75f),new Color(.98f,.90f,.72f),parent);
            if(id==3){var cheese=Shape("Peynir",PrimitiveType.Cube,p,new Vector3(size,size*.60f,size*.85f),new Color(1f,.77f,.18f),parent);Box("Peynir kabuğu",new Vector3(0,-.48f,0),new Vector3(1,.12f,1),new Color(.83f,.49f,.12f),cheese);return cheese;}
            if(id==4){var bread=Shape("Ekmek",PrimitiveType.Sphere,p,new Vector3(size*1.25f,size*.75f,size*.85f),new Color(.76f,.41f,.15f),parent);for(int i=-1;i<=1;i++)Box("Çizik",new Vector3(i*.22f,.43f,0),new Vector3(.10f,.05f,.52f),new Color(.97f,.73f,.39f),bread);return bread;}
            var milk=Shape("Süt kutusu",PrimitiveType.Cube,p,new Vector3(size*.72f,size*1.1f,size*.65f),Color.white,parent);
            Box("Mavi etiket",new Vector3(0,-.05f,-.51f),new Vector3(.86f,.76f,.04f),new Color(.23f,.58f,.91f),milk);
            Box("Kapak",new Vector3(0,.55f,0),new Vector3(.52f,.16f,.60f),teal,milk);return milk;
        }
        bool AvailableProduct(){for(int id=0;id<ProductCount;id++)if(IsUnlocked(id)&&StockCount(id)>0)return true;return false;}
        int TakeProduct(){for(int i=0;i<ProductCount;i++){int id=(nextProduct+i)%ProductCount;if(IsUnlocked(id)&&StockCount(id)>0){ChangeStock(id,-1);nextProduct=(id+1)%ProductCount;return id;}}return 0;}
        void BuildExpansion(){
            if(rightWall!=null)rightWall.gameObject.SetActive(false);
            Color wall=ModernWall, mint=ModernTrim, amber=new Color(.97f,.72f,.28f);
            Box("Ek platform",new Vector3(10.5f,-.40f,0),new Vector3(7,.5f,13.85f),wall);
            Box("Ek zemin",new Vector3(10.5f,-.16f,0),new Vector3(7,.30f,13.4f),ModernFloor);
            BuildTileGrid("Ek karo",7.5f,-6*1.02f,7,13,1f,1.02f,.975f,.995f,ModernTileA,ModernTileB);
            Box("Ek arka duvar",new Vector3(10.5f,.65f,6.65f),new Vector3(7,1.3f,.30f),wall);Box("Ek üst şerit",new Vector3(10.5f,1.3f,6.65f),new Vector3(7,.16f,.38f),mint);
            productionWall=Root("Üretim sınırı",Vector3.zero);Box("Ek yan duvar",new Vector3(14,.29f,0),new Vector3(.24f,.58f,13.4f),wall,productionWall);Box("Ek yan şerit",new Vector3(14,.61f,0),new Vector3(.31f,.10f,13.4f),mint,productionWall);
            for(int id=1;id<=2;id++){
                Vector3 p=SourcePos(id), q=ExtraShelf(id);Color accent=id==1?amber:new Color(.35f,.63f,.89f);
                CaptureFixture(id,true);
                RoundBox("Üretim tabanı",p+Vector3.up*.14f,new Vector3(2.2f,.28f,2.1f),wood);
                Box("Üretim üstü",p+Vector3.up*.29f,new Vector3(2.1f,.12f,2.0f),accent);
                Animal(id,p+new Vector3(-.2f,.36f,.25f));
                for(int i=0;i<6;i++)extraSource[id].Add(Product(id,p+new Vector3((i%3-1)*.52f,.52f,-.78f+(i/3)*.33f),.30f));
                CaptureFixture(id,false);
                RoundBox("Ürün rafı",q+Vector3.up*.38f,new Vector3(1.7f,.76f,1.15f),ModernOak);
                RoundBox("Ürün raf tablası",q+Vector3.up*.80f,new Vector3(1.86f,.15f,1.35f),ModernCounter);
                Box("Ürün raf tabelası",q+new Vector3(0,.45f,-.60f),new Vector3(1.55f,.29f,.08f),accent);
                for(int i=0;i<ExtraCapacity;i++)extraDisplay[id].Add(Product(id,q+new Vector3((i%4-1.5f)*.38f,1.04f,(i/4-.5f)*.48f),.32f));
                EndFixtureCapture();
                for(int i=0;i<11;i++)extraCarried[id].Add(Product(id,new Vector3(0,.40f+(i/2)*.24f,-.40f-(i%2)*.25f),.26f,player));
            }
            ExpansionVisuals();PremiumZone(7f,14f,new Color(.28f,.57f,.87f));FitCamera();Refresh();
        }
        void Animal(int id,Vector3 p){
            NextAnimal(id,p);
            if(id==1){Shape("Tavuk gövdesi",PrimitiveType.Sphere,p+Vector3.up*.42f,new Vector3(.84f,.75f,.91f),Color.white);Shape("Tavuk kafa",PrimitiveType.Sphere,p+new Vector3(0,.85f,.36f),Vector3.one*.46f,Color.white);Shape("İbik",PrimitiveType.Sphere,p+new Vector3(0,1.09f,.36f),new Vector3(.13f,.25f,.31f),coral);Shape("Gaga",PrimitiveType.Sphere,p+new Vector3(0,.83f,.60f),new Vector3(.24f,.16f,.28f),new Color(1,.65f,.14f));}
            else {Shape("İnek gövdesi",PrimitiveType.Sphere,p+Vector3.up*.53f,new Vector3(1.30f,.84f,.82f),Color.white);Shape("İnek kafa",PrimitiveType.Sphere,p+new Vector3(.65f,.72f,0),new Vector3(.56f,.58f,.55f),Color.white);Shape("Burun",PrimitiveType.Sphere,p+new Vector3(.92f,.59f,0),new Vector3(.32f,.30f,.50f),new Color(.94f,.66f,.66f));Shape("Benek",PrimitiveType.Sphere,p+new Vector3(-.24f,.74f,-.29f),new Vector3(.57f,.44f,.35f),dark);for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)Box("Ayak",p+new Vector3(x*.40f,.20f,z*.24f),new Vector3(.19f,.42f,.20f),dark);}
        }
        readonly int[] lastSourceState=new int[ProductCount],lastShelfState=new int[ProductCount],lastCarryState=new int[ProductCount];
        void RefreshExpansion(){
            int offset=bag;
            for(int id=1;id<ProductCount;id++){
                // Include list length: newly unlocked reyon visuals need their first refresh even with zero stock.
                int sourceKey=extraSource[id].Count*16+extraReady[id]+1;
                if(lastSourceState[id]!=sourceKey){
                    lastSourceState[id]=sourceKey;
                    for(int i=0;i<extraSource[id].Count;i++)SetVisible(extraSource[id][i],i<extraReady[id]);
                }
                int shelfKey=extraDisplay[id].Count*16+extraStock[id]+1;
                if(lastShelfState[id]!=shelfKey){
                    lastShelfState[id]=shelfKey;
                    for(int i=0;i<extraDisplay[id].Count;i++)SetVisible(extraDisplay[id][i],i<extraStock[id]);
                }
                int carryKey=extraCarried[id].Count*1024+offset*16+extraBag[id]+1;
                if(lastCarryState[id]!=carryKey){
                    lastCarryState[id]=carryKey;
                    for(int i=0;i<extraCarried[id].Count;i++)SetVisible(extraCarried[id][i],i>=offset&&i<offset+extraBag[id]);
                }
                offset+=extraBag[id];
            }
        }
        // Spatial buckets index actual fixture positions, including moved and rotated fixtures.
        // The narrow-phase InBox test is unchanged; bucket boundaries are conservative.
        struct FixtureCollisionBox {public Vector3 center;public Vector2 half;}
        readonly Dictionary<int,List<FixtureCollisionBox>> fixtureCollisionBuckets=new Dictionary<int,List<FixtureCollisionBox>>();
        bool fixtureCollisionDirty=true;
        float fixtureCollisionMaxX=-1f;
        int fixtureChecks;
        static int FixtureBucket(float x)=>Mathf.FloorToInt(x/4f);
        void AddFixtureCollision(Vector3 center,Vector2 half){
            var box=new FixtureCollisionBox{center=center,half=half};
            int first=FixtureBucket(center.x-half.x-.001f),last=FixtureBucket(center.x+half.x+.001f);
            for(int bucket=first;bucket<=last;bucket++){
                if(!fixtureCollisionBuckets.TryGetValue(bucket,out var boxes)){boxes=new List<FixtureCollisionBox>(8);fixtureCollisionBuckets.Add(bucket,boxes);}
                boxes.Add(box);
            }
        }
        void RebuildFixtureCollision(){
            foreach(var pair in fixtureCollisionBuckets)pair.Value.Clear();
            for(int id=1;id<ProductCount;id++){
                if(!IsUnlocked(id))continue;
                AddFixtureCollision(SourcePos(id),FixtureHalfAt(id,true));
                AddFixtureCollision(ExtraShelf(id),FixtureHalfAt(id,false));
            }
            fixtureCollisionMaxX=MarketMaxX;fixtureCollisionDirty=false;
        }
        bool ExpansionBlocked(Vector3 p){
            if(!expanded||p.x< -6.55f||p.x>MarketMaxX+1.5f)return false;
            if(fixtureCollisionDirty||fixtureCollisionMaxX!=MarketMaxX)RebuildFixtureCollision();
            if(fixtureCollisionBuckets.TryGetValue(FixtureBucket(p.x),out var boxes)){
                if(showPerformance)fixtureChecks+=boxes.Count;
                for(int i=0;i<boxes.Count;i++){
                    var box=boxes[i];if(InBox(p,box.center,box.half.x,box.half.y))return true;
                }
            }
            return false;
        }
        void TickExpansion(float dt,Vector3 p){
            for(int i=saleCoins.Count-1;i>=0;i--){var c=saleCoins[i];c.age+=dt;if(c.age>=.85f){RecycleSaleCoin(i);continue;}c.body.position=c.start+Vector3.up*(.4f+Mathf.Sin(c.age/.85f*Mathf.PI)*1.3f);c.body.Rotate(0,dt*260,0);}
            if(!expanded)return;
            for(int id=1;id<=2;id++){
                extraGrow[id]+=dt;if(extraGrow[id]>=2.8f+id*.4f){extraGrow[id]=0;if(extraReady[id]<6){extraReady[id]++;Refresh();}}
                if(actionTimer>0)continue;
                if(Vector3.Distance(p,SourcePos(id))<1.9f&&extraReady[id]>0&&TotalBag<Capacity+level*2){ManualCollect(id);}
                else if(Vector3.Distance(p,ExtraShelf(id))<1.8f&&extraBag[id]>0&&extraStock[id]<ExtraCapacity){ManualFill(id);}
            }
            TickProduction(dt,p);
        }
        void SaleEffect(Vector3 p,int paid){
            if(saleCoins.Count>=SaleCoinLimit)RecycleSaleCoin(0);
            SaleCoin coin=saleCoinPool.Count>0?saleCoinPool.Pop():new SaleCoin{
                body=Shape("Satış parası",PrimitiveType.Cylinder,p+Vector3.up*.5f,new Vector3(.31f,.06f,.31f),new Color(1,.78f,.15f))
            };
            coin.start=p;coin.age=0f;coin.paid=paid;coin.label=$"+{paid} ₺";
            coin.body.position=p+Vector3.up*.5f;coin.body.rotation=Quaternion.identity;
            coin.body.gameObject.SetActive(true);saleCoins.Add(coin);
        }
        void ExpansionGUI(float w,float h,float scale){
            if(!expanded&&showManagement&&!businessPanel){GUI.enabled=money>=ExpansionCost; if(GUI.Button(new Rect(w-243,196,229,44),$"GENİŞLET  {ExpansionCost} ₺",btn)){Spend(ExpansionCost);expanded=true;BuildExpansion();message="Yeni üretim alanı açıldı!";Save();}GUI.enabled=true;}
            else if(expanded) {if(showManagement&&!businessPanel){GUI.Box(new Rect(14,134,205,60),"",panel);GUI.Label(new Rect(25,137,190,25),$"YUMURTA {extraBag[1]} | RAF {extraStock[1]}/8",small);GUI.Label(new Rect(25,164,190,25),$"SÜT {extraBag[2]} | RAF {extraStock[2]}/8",small);}for(int id=1;id<=2;id++){LabelAt(SourcePos(id)+Vector3.up*1.5f,$"{ProductName(id)} {extraReady[id]}/6",scale);LabelAt(ExtraShelf(id)+Vector3.up*1.55f,$"{ProductName(id)} {extraStock[id]}/8",scale);}}
            ProductionGUI(w,h,scale);
        }
    }
}
