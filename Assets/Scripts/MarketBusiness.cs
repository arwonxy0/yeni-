using System.Collections.Generic;
using UnityEngine;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        const int WingCost=420, WarehouseCost=180, SecondCost=240, ReserveLimit=12;
        bool businessWing,warehouseOpen,secondHired,businessPanel;
        int businessTab,gross,investments,bonuses,ratingPoints,ratingVotes,lostCustomers;
        int secondProduct,secondBag,secondPhase,secondNext=1;
        float secondTimer,secondWalk,reserveClock;
        Transform secondWorker,businessWall,factoryWall;
        readonly List<Transform> secondGoods=new List<Transform>();
        readonly List<Rect> usedLabels=new List<Rect>();
        readonly int[] reserve=new int[ProductCount];
        float MarketMaxX=>megaLevel>0?62.55f+21f*megaLevel:factoryOpen?62.55f:businessWing?41.55f:production?20.55f:expanded?13.55f:6.55f;
        static List<Transform>[] MakeProductLists(){
            var lists=new List<Transform>[ProductCount];
            for(int i=1;i<lists.Length;i++)lists[i]=new List<Transform>();
            return lists;
        }
        static void SetVisible(Transform t,bool visible){if(t!=null&&t.gameObject.activeSelf!=visible)t.gameObject.SetActive(visible);}
        void LoadBusiness(){
            bool oldExpanded=PlayerPrefs.GetInt("MM.expanded",0)==1;
            businessWing=oldExpanded&&PlayerPrefs.GetInt("MM.production",0)==1&&PlayerPrefs.GetInt("MM.businessWing",0)==1;
            warehouseOpen=oldExpanded&&PlayerPrefs.GetInt("MM.warehouseOpen",0)==1;
            LoadFactory();
            LoadMega();
            LoadLogistics();
            unitsSold=Mathf.Max(0,PlayerPrefs.GetInt("MM.unitsSold",0));
            basketOrders=Mathf.Max(0,PlayerPrefs.GetInt("MM.basketOrders",0));
            secondHired=oldExpanded&&restockerHired&&PlayerPrefs.GetInt("MM.secondHired",0)==1;
            secondProduct=Mathf.Clamp(PlayerPrefs.GetInt("MM.secondProduct",0),0,ProductCount-1);
            secondBag=secondHired?Mathf.Clamp(PlayerPrefs.GetInt("MM.secondBag",0),0,WorkerCapacity):0;
            gross=Mathf.Max(0,PlayerPrefs.GetInt("MM.gross",0));investments=Mathf.Max(0,PlayerPrefs.GetInt("MM.investments",0));
            bonuses=Mathf.Max(0,PlayerPrefs.GetInt("MM.bonuses",0));ratingVotes=Mathf.Max(0,PlayerPrefs.GetInt("MM.ratingVotes",0));
            ratingPoints=Mathf.Max(0,PlayerPrefs.GetInt("MM.ratingPoints",0));lostCustomers=Mathf.Max(0,PlayerPrefs.GetInt("MM.lostCustomers",0));
            LoadCustomerStats();
            for(int i=0;i<ProductCount;i++)reserve[i]=warehouseOpen?Mathf.Clamp(PlayerPrefs.GetInt("MM.reserve"+i,0),0,ReserveCapacity):0;
        }
        void SaveBusiness(){
            PlayerPrefs.SetInt("MM.businessWing",businessWing?1:0);PlayerPrefs.SetInt("MM.warehouseOpen",warehouseOpen?1:0);
            PlayerPrefs.SetInt("MM.secondHired",secondHired?1:0);PlayerPrefs.SetInt("MM.secondProduct",secondProduct);PlayerPrefs.SetInt("MM.secondBag",secondBag);
            PlayerPrefs.SetInt("MM.gross",gross);PlayerPrefs.SetInt("MM.investments",investments);PlayerPrefs.SetInt("MM.bonuses",bonuses);
            PlayerPrefs.SetInt("MM.ratingPoints",ratingPoints);PlayerPrefs.SetInt("MM.ratingVotes",ratingVotes);PlayerPrefs.SetInt("MM.lostCustomers",lostCustomers);
            for(int i=0;i<ProductCount;i++)PlayerPrefs.SetInt("MM.reserve"+i,reserve[i]);
            SaveFactory();
            SaveMega();
            SaveLogistics();SaveCustomerStats();SaveEmpire();SaveTradeContracts();
            PlayerPrefs.SetInt("MM.unitsSold",unitsSold);PlayerPrefs.SetInt("MM.basketOrders",basketOrders);
        }
        void Spend(int cost){money-=cost;investments=EmpireInt((long)investments+cost);}
        void RecordRating(int stars){stars=Mathf.Clamp(stars,1,5);if(ratingVotes<int.MaxValue/5){ratingPoints=EmpireInt((long)ratingPoints+stars);ratingVotes++;}satisfactionScore=Mathf.Lerp(satisfactionScore,stars,.12f);}
        int SupplyCount(int id)=>ReadyCount(id)+(warehouseOpen?reserve[id]:0);
        bool TakeSupply(int id){
            if(ReadyCount(id)>0){ChangeReady(id,-1);return true;}
            if(warehouseOpen&&reserve[id]>0){reserve[id]--;return true;}
            return false;
        }
        bool StoreReserve(int id){if(!warehouseOpen||OrderSpace(id)<=0)return false;reserve[id]++;return true;}
        int BagCount(int id)=>id==0?bag:extraBag[id];
        void ChangeBag(int id,int delta){if(id==0)bag+=delta;else extraBag[id]+=delta;}
        Color BusinessColor(int id){
            switch(id){case 5:return new Color(.81f,.23f,.22f);case 6:return new Color(1f,.45f,.13f);case 7:return brass;case 8:return new Color(1f,.65f,.16f);default:return new Color(.68f,.20f,.38f);}
        }
        Transform BusinessProduct(int id,Vector3 pos,float size,Transform parent){
            Color c=BusinessColor(id);
            if(id==5){
                var fruit=Shape("Elma",PrimitiveType.Sphere,pos,new Vector3(size,size*.90f,size),c,parent);
                Box("Sap",new Vector3(0,.52f,0),new Vector3(.09f,.22f,.09f),wood,fruit);
                Shape("Yaprak",PrimitiveType.Sphere,new Vector3(.15f,.56f,0),new Vector3(.29f,.07f,.13f),green,fruit);return fruit;
            }
            if(id==6||id==7){
                var root=Shape(ProductName(id),PrimitiveType.Sphere,pos,new Vector3(size*.58f,size*1.35f,size*.58f),c,parent);
                Shape("Yeşil yaprak",PrimitiveType.Sphere,new Vector3(.13f,.46f,0),new Vector3(.30f,.35f,.20f),green,root);
                if(id==7)for(int j=-1;j<=1;j++)Box("Mısır çizgisi",new Vector3(j*.20f,0,-.46f),new Vector3(.08f,.65f,.04f),ivory,root);
                return root;
            }
            var jar=Shape(ProductName(id),PrimitiveType.Cylinder,pos,new Vector3(size*.82f,size*.54f,size*.82f),c,parent);
            Shape("Kapak",PrimitiveType.Cylinder,new Vector3(0,1.02f,0),new Vector3(.98f,.15f,.98f),id==8?green:ivory,jar);
            Box("Etiket",new Vector3(0,0,-.51f),new Vector3(.62f,.70f,.035f),ivory,jar);return jar;
        }
        void BuildBusinessWing(){
            if(businessWall!=null)businessWall.gameObject.SetActive(false);
            Color wall=ModernWall, mint=ModernTrim;
            Box("Yeni market platformu",new Vector3(31.5f,-.40f,0),new Vector3(21,.5f,13.85f),wall);
            Box("Yeni market zemini",new Vector3(31.5f,-.16f,0),new Vector3(21,.30f,13.4f),ModernFloor);
            BuildTileGrid("Geniş karo",21.5f,-3*1.85f,21,7,1f,1.85f,.975f,1.82f,ModernTileA,ModernTileB);
            Box("Yeni arka duvar",new Vector3(31.5f,.65f,6.65f),new Vector3(21,1.3f,.30f),wall);
            Box("Yeni üst şerit",new Vector3(31.5f,1.3f,6.65f),new Vector3(21,.16f,.38f),mint);
            factoryWall=Root("Fabrika sınırı",Vector3.zero);Box("Yeni yan duvar",new Vector3(42,.29f,0),new Vector3(.24f,.58f,13.4f),wall,factoryWall);
            for(int id=5;id<10;id++){
                Vector3 p=SourcePos(id),q=ExtraShelf(id);Color accent=BusinessColor(id);
                CaptureFixture(id,true);
                RoundBox("Üretim tezgahı",p+Vector3.up*.29f,new Vector3(2.2f,.58f,1.8f),wood);
                RoundBox("Üretim tablası",p+Vector3.up*.62f,new Vector3(2.15f,.14f,1.75f),accent);
                PolishSupplyFront(p,accent,1.8f,.39f);
                for(int i=0;i<6;i++)extraSource[id].Add(Product(id,p+new Vector3((i%3-1)*.52f,.87f,(i/3-.5f)*.48f),.30f));
                CaptureFixture(id,false);
                RoundBox("Yeni raf",q+Vector3.up*.38f,new Vector3(1.7f,.76f,1.15f),ModernOak);
                RoundBox("Yeni raf tablası",q+Vector3.up*.80f,new Vector3(1.86f,.15f,1.35f),ModernCounter);
                Box("Yeni raf tabelası",q+new Vector3(0,.45f,-.60f),new Vector3(1.55f,.29f,.08f),accent);
                ShelfDetails(q,accent,1.35f);
                for(int i=0;i<ExtraCapacity;i++)extraDisplay[id].Add(Product(id,q+new Vector3((i%4-1.5f)*.38f,1.04f,(i/4-.5f)*.48f),.32f));
                EndFixtureCapture();
                for(int i=0;i<11;i++)extraCarried[id].Add(Product(id,new Vector3(0,.40f+(i/2)*.24f,-.40f-(i%2)*.25f),.26f,player));
            }
            PremiumZone(21f,42f,new Color(.47f,.66f,.30f));FitCamera();Refresh();
        }
        void TickBusiness(float dt,Vector3 pos){
            if(businessWing)for(int id=5;id<10;id++){
                extraGrow[id]+=dt;
                if(extraGrow[id]>=3.0f+(id-5)*.45f){extraGrow[id]=0;if(extraReady[id]<6){extraReady[id]++;Refresh();}}
                if(actionTimer>0)continue;
                if(Vector3.Distance(pos,SourcePos(id))<1.9f&&extraReady[id]>0&&TotalBag<Capacity+level*2){ManualCollect(id);}
                else if(Vector3.Distance(pos,ExtraShelf(id))<1.8f&&extraBag[id]>0&&extraStock[id]<ExtraCapacity){ManualFill(id);}
            }
            TickFactory(dt,pos);
            TickMega(dt,pos);
            TickLogistics(dt);
            if(!warehouseOpen||!restockerHired)return;
            reserveClock+=dt;if(reserveClock<4f)return;reserveClock=0;
            for(int id=0;id<ProductCount;id++)if(IsUnlocked(id)&&ReadyCount(id)>=5&&StockCount(id)>=6&&StoreReserve(id)){ChangeReady(id,-1);Refresh();}
        }
        void CreateSecond(){
            if(!IsUnlocked(secondProduct)){secondProduct=0;secondBag=0;}
            secondWorker=Person("Raf görevlisi 2",SafeMarketSpawn(new Vector3(1f,0,4f)),new Color(.16f,.42f,.76f));
            BuildSecondGoods();secondPhase=secondBag>0?3:0;Refresh();
        }
        void BuildSecondGoods(){
            foreach(var t in secondGoods)if(t!=null){t.gameObject.SetActive(false);Destroy(t.gameObject);}
            secondGoods.Clear();if(secondWorker==null)return;
            for(int i=0;i<6;i++)secondGoods.Add(Product(secondProduct,new Vector3(0,.50f+i*.24f,-.48f),.26f,secondWorker));
        }
        void RefreshSecondGoods(){for(int i=0;i<secondGoods.Count;i++)SetVisible(secondGoods[i],i<secondBag);}
        int ChooseSecondProduct(){return ChooseTask(secondWorker,secondNext,workerPhase!=0?workerProduct:-1);}
        void TickSecondWorker(float dt){
            if(secondWorker==null)return;
            if(StaffResting(1)){AnimateMarketStaff(secondWorker,secondWorker.position,1,secondBag,WorkerCapacity,1f,false,ref secondWalk,dt);return;}
            secondTimer-=dt;Vector3 before=secondWorker.position;
            Vector3 source=WorkerSource(secondProduct),shelf=WorkerShelf(secondProduct);
            float speed=(3.1f+workerLevel*.40f)*StaffSpeed(1),delay=.28f-workerLevel*.04f;
            // Cancel only empty pickup trips when another actor has already filled the shelf.
            if(secondBag==0&&(secondPhase==1||secondPhase==2||secondPhase==8)&&!StaffTaskStillNeeded(secondProduct)){
                secondPhase=0;routeRecovery.Remove(secondWorker);
            }
            switch(secondPhase){
                case 0:
                    int id=ChooseSecondProduct();if(id<0)break;
                    if(secondProduct!=id){secondProduct=id;BuildSecondGoods();Refresh();}
                    secondNext=(id+1)%ProductCount;taskAge[id]=0;secondPhase=ShortStaffRoute(secondWorker,WorkerSource(id))?8:1;break;
                case 1: secondPhase=8;break;
                case 2: secondPhase=8;break;
                case 8:if(Walk(secondWorker,source,dt,speed))secondPhase=9;break;
                case 9:
                    if(secondBag>=WorkerCapacity||StockCount(secondProduct)+secondBag>=ShelfCapacity||SupplyCount(secondProduct)==0){secondPhase=secondBag>0?3:0;break;}
                    if(secondTimer<=0&&TakeSupply(secondProduct)){secondBag++;secondTimer=delay;Refresh();}break;
                case 3: secondPhase=5;break;
                case 4: secondPhase=5;break;
                case 5:if(Walk(secondWorker,shelf,dt,speed))secondPhase=6;break;
                case 6:
                    if(secondBag==0){secondPhase=0;break;}
                    if(StockCount(secondProduct)>=ShelfCapacity){if(StoreReserve(secondProduct)){secondBag--;Refresh();break;}if(ReadyCount(secondProduct)<6)secondPhase=14;break;}
                    if(secondTimer<=0&&StockCount(secondProduct)<ShelfCapacity){secondBag--;ChangeStock(secondProduct,1);secondTimer=delay;Refresh();}break;
                case 14: secondPhase=16;break;
                case 15: secondPhase=16;break;
                case 16:if(Walk(secondWorker,source,dt,speed))secondPhase=17;break;
                case 17:
                    if(secondBag==0){secondPhase=0;break;}
                    if(ReadyCount(secondProduct)<6){ChangeReady(secondProduct,1);secondBag--;Refresh();}
                    else if(StoreReserve(secondProduct)){secondBag--;Refresh();}
                    else if(StockCount(secondProduct)<ShelfCapacity)secondPhase=3;
                    break;
            }
            AnimateMarketStaff(secondWorker,before,1,secondBag,WorkerCapacity,speed,secondPhase==9||secondPhase==6||secondPhase==17,ref secondWalk,dt);
        }
        void BusinessLabels(float scale){
            FactoryLabels(scale);
            MegaLabels(scale);
            if(!businessWing)return;
            for(int id=5;id<10;id++){LabelAt(SourcePos(id)+Vector3.up*1.45f,$"{ProductName(id)} {extraReady[id]}/6",scale);LabelAt(ExtraShelf(id)+Vector3.up*1.55f,$"{ProductName(id)} {extraStock[id]}/8",scale);}
        }
        // UI-only filters; all progress continues to use the original product IDs.
        string stockSearch="";
        int stockFilter;
        bool stockBulk;
        readonly int[] stockFilteredIds=new int[ProductCount];
        static bool StockFilterMatches(int filter,bool unlocked,int shelf){
            return filter==0||unlocked&&(filter==1||filter==2&&shelf==0||filter==3&&shelf<=2);
        }
        static int StockTransferQuantity(int requested,int available,int room)=>Mathf.Max(0,Mathf.Min(requested,Mathf.Min(available,room)));
        void TransferStock(int id,bool toDepot){
            if(!warehouseOpen||!IsUnlocked(id))return;
            int request=stockBulk?int.MaxValue:1;
            int quantity=toDepot?StockTransferQuantity(request,BagCount(id),OrderSpace(id)):StockTransferQuantity(request,reserve[id],Capacity+level*2-TotalBag);
            if(quantity<=0)return;
            ChangeBag(id,toDepot?-quantity:quantity);reserve[id]+=toDepot?quantity:-quantity;
            message=ProductName(id)+" • "+quantity+(toDepot?" depoya aktarıldı":" çantaya alındı");
            Refresh();Save();
        }
        string[] normalizedStockNames;
        int FilterStock(){
            if(normalizedStockNames==null){normalizedStockNames=new string[ProductCount];for(int id=0;id<ProductCount;id++)normalizedStockNames[id]=ShelfSignText(ProductName(id));}
            int count=0;string search=ShelfSignText(stockSearch.Trim());
            for(int id=0;id<ProductCount;id++){
                if(!StockFilterMatches(stockFilter,IsUnlocked(id),StockCount(id)))continue;
                if(search.Length>0&&!normalizedStockNames[id].Contains(search))continue;
                stockFilteredIds[count++]=id;
            }
            return count;
        }
        // Optional paid staff service, no manufactured inventory and no automatic spending.
        const int RapidRestockFee=2;
        static int RapidRestockQuantity(int shelf,int reserveStock,int budget,int floor){
            if(shelf>2)return 0;
            return Mathf.Max(0,Mathf.Min(4-shelf,Mathf.Min(Mathf.Max(0,reserveStock-floor),Mathf.Max(0,budget)/RapidRestockFee)));
        }
        int RapidRestock(bool apply,int zone=-1){
            if(LanRunning||!warehouseOpen||!restockerHired||zone< -1||zone>=MegaZoneCount||zone>=0&&zone>=megaLevel)return 0;
            int budget=Mathf.Max(0,Mathf.Min(money-MinimumWorkingCash,int.MaxValue-investments)),count=0;
            // Empty shelves take priority, then shelves with one or two units.
            for(int priority=0;priority<=2;priority++)for(int id=0;id<ProductCount;id++){
                if(!IsUnlocked(id)||StockCount(id)!=priority||zone>=0&&!MegaZoneContains(zone,id))continue;
                int q=RapidRestockQuantity(priority,reserve[id],budget,EmpireReserveFloor(empireSupplyPolicy));
                if(q<=0)continue;
                budget-=q*RapidRestockFee;count+=q;
                if(apply){reserve[id]-=q;ChangeStock(id,q);}
            }
            if(apply&&count>0){Spend(count*RapidRestockFee);Refresh();message="Hızlı raf takviyesi • "+count+" ürün • -"+count*RapidRestockFee+" ₺";SmartSound(false);Save();}
            return count;
        }
        void StockManagementGUI(float x,float y,float width){
            float left=x+20,area=width-40;
            string search=GUI.TextField(new Rect(left,y+99,area*.40f,30),stockSearch,40);
            if(search!=stockSearch){stockSearch=search;stockPage=0;}
            if(GUI.Button(new Rect(left+area*.40f+5,y+99,72,30),"TEMİZLE",secondaryButton)){stockSearch="";stockPage=0;}
            if(GUI.Button(new Rect(left+area*.40f+83,y+99,area*.60f-83,30),stockBulk?"AKTARIM: TOPLU":"AKTARIM: TEKLİ",secondaryButton))stockBulk=!stockBulk;
            string[] filters={"TÜMÜ","AÇIK","BOŞ RAF","AZ STOK"};
            for(int i=0;i<4;i++)if(PremiumNav(new Rect(left+i*area/4,y+135,area/4-4,30),filters[i],stockFilter==i)){stockFilter=i;stockPage=0;}
            int count=FilterStock(),pages=Mathf.Max(1,(count+5)/6);stockPage=Mathf.Clamp(stockPage,0,pages-1);
            GUI.DrawTexture(new Rect(left-3,y+171,area+6,28),premiumSoftTex);DrawStockHeader(left,y+170);
            for(int index=stockPage*6;index<Mathf.Min(count,stockPage*6+6);index++){
                int id=stockFilteredIds[index];bool unlocked=IsUnlocked(id);float yy=y+200+(index-stockPage*6)*27;
                DrawStockRow(left,yy,area,id,unlocked);
                GUI.enabled=unlocked&&warehouseOpen&&BagCount(id)>0&&OrderSpace(id)>0;
                if(GUI.Button(new Rect(x+width-204,yy,90,25),stockBulk?"DEPOLA +":"DEPOLA",btn))TransferStock(id,true);
                GUI.enabled=unlocked&&warehouseOpen&&reserve[id]>0&&TotalBag<Capacity+level*2;
                if(GUI.Button(new Rect(x+width-106,yy,90,25),stockBulk?"AL +":"AL",btn))TransferStock(id,false);
                GUI.enabled=true;
            }
            if(count==0)GUI.Label(new Rect(left,y+225,area,36),"Aramaya uygun ürün yok.",small);
            GUI.enabled=stockPage>0;
            if(GUI.Button(new Rect(left,y+372,90,34),"< ÖNCEKİ",secondaryButton))stockPage--;
            GUI.enabled=stockPage+1<pages;
            if(GUI.Button(new Rect(left+220,y+372,110,34),"SONRAKİ >",secondaryButton))stockPage++;
            GUI.enabled=true;
            GUI.Label(new Rect(left+98,y+372,115,34),$"{stockPage+1}/{pages} • {count}",uiCentered);
            int empty=0,low=0,open=0;for(int id=0;id<ProductCount;id++)if(IsUnlocked(id)){open++;int shelf=StockCount(id);if(shelf==0)empty++;if(shelf<=2)low++;}
            GUI.Label(new Rect(left+343,y+372,area-343,34),$"Boş {empty} • Az {low}",empty>0?uiStockWarning:uiStockGood);
            int quick=RapidRestock(false);
            GUI.Label(new Rect(left,y+415,area-240,30),warehouseOpen?$"Depo {DepotUsed()}/{DepotTotal()} • Çanta {TotalBag}/{Capacity+level*2}": "Rezerv depoyu aç.",small);
            GUI.enabled=quick>0;
            if(GUI.Button(new Rect(left+area-230,y+413,230,38),quick>0?$"RAF TAKVİYE {quick} • {quick*RapidRestockFee} ₺":restockerHired?"TAKVİYE YOK":"RAF GÖREVLİSİ GEREKLİ",secondaryButton))RapidRestock(true);
            GUI.enabled=true;
        }
        bool businessHome=true;
        static readonly string[] BusinessCardTitles={"Market büyümesi","Stok yönetimi","Finans","Üretim","Görevler","Mega reyonlar","İnşa","Personel","Lojistik","Müşteriler","Dekorasyon","Şubeler","Pazarlama","Mevsimler","İç mekân","Şirket merkezi"};
        static readonly string[] BusinessCardHints={"Yeni alanlar ve depo","Ürün ara, stok aktar","Gelir, gider ve banka","Makineler ve üretim","Kariyer, görev, sipariş","Yeni ürün kategorileri","Yerleşim ve raf taşıma","Ekip ve eğitim","Sipariş ve teslimat","Memnuniyet ve satış","Renkler ve mobilya","Market zinciri","Reklam ve kampanya","Hava ve etkinlikler","Hizmet alanları","Yatırım ve planlama"};
        void BusinessDashboard(float w,float h){
            float width=Mathf.Min(960f,w-24f),height=548f,x=(w-width)*.5f,y=(h-height)*.5f;
            GUI.Box(new Rect(x,y,width,height),"",panel);
            GUI.Label(new Rect(x+24,y+12,width-190,38),"İŞLETME MERKEZİ",uiTitle);
            if(GUI.Button(new Rect(x+width-128,y+15,104,34),"KAPAT",secondaryButton)){businessPanel=false;return;}
            GUI.Label(new Rect(x+24,y+54,width-48,24),$"Kayıtlı Oyun {ActiveSaveSlot}  •  Gün {economyDay}  •  {MarketTimeText()}",small);
            float area=width-48,gap=10f,col=(area-gap*3f)/4f;
            int open=0,empty=0;for(int id=0;id<ProductCount;id++)if(IsUnlocked(id)){open++;if(StockCount(id)==0)empty++;}
            int hired=0;for(int slot=0;slot<EmployeeSlots;slot++)if(EmployeeHired(slot))hired++;
            string[] labels={"KASA","BOŞ RAF","PERSONEL","TESLİMAT"};
            string[] values={money.ToString("N0")+" ₺",empty+"/"+open,hired+"/"+EmployeeSlots,ActiveDeliveries()+"/3"};
            int[] targets={2,1,7,8};
            for(int i=0;i<4;i++){
                float xx=x+24+i*(col+gap);
                Rect tile=new Rect(xx,y+88,col,66);
                if(GUI.Button(tile,"",secondaryButton)){businessTab=targets[i];businessHome=false;return;}
                GUI.Label(new Rect(xx+12,y+92,col-24,20),labels[i],uiMicro);
                GUI.Label(new Rect(xx+12,y+113,col-24,35),values[i],i==0?BalanceStyle(money):uiMetricCompact);
            }
            for(int g=0;g<4;g++){
                float xx=x+24+g*(col+gap);
                GUI.Label(new Rect(xx+4,y+168,col-8,25),BusinessGroupTitles[g].ToUpperInvariant(),uiMicro);
                for(int j=0;j<4;j++){
                    int tab=BusinessGroupTabs[g][j];float yy=y+199+j*77;
                    Rect tile=new Rect(xx,yy,col,69);
                    if(GUI.Button(tile,"",secondaryButton)){businessTab=tab;businessHome=false;return;}
                    GUI.DrawTexture(new Rect(xx+5,yy+12,3,45),premiumAccentTex);
                    GUI.Label(new Rect(xx+14,yy+5,col-26,32),BusinessCardTitles[tab],uiCardTitle);
                    GUI.Label(new Rect(xx+14,yy+37,col-26,27),BusinessCardHints[tab],uiCardHint);
                }
            }
            int readyOrders=CanDeliverLocalBundle()?1:0;for(int slot=0;slot<2;slot++)if(CanDeliverLocalOrder(slot))readyOrders++;
            GUI.Label(new Rect(x+24,y+515,width-260,24),$"Kariyer {CareerClaimedCount()}/{CareerGoals.Length} ödül • Özel sipariş {localOrderCompleted} teslimat",uiMicro);
            if(GUI.Button(new Rect(x+width-225,y+513,201,28),$"SİPARİŞLER • {readyOrders} hazır",secondaryButton)){businessTab=4;rewardTab=5;businessHome=false;return;}
        }
        void BusinessGUI(float w,float h){
            if(!businessPanel)return;
            DrawPremiumBackdrop(w,h);
            if(businessHome){BusinessDashboard(w,h);return;}
            const float height=470f;
            float width=Mathf.Min(820f,w-40f),x=(w-width)*.5f,y=(h-height)*.5f;
            GUI.Box(new Rect(x,y,width,height),"",panel);
            if(GUI.Button(new Rect(x+16,y+8,92,34),"< MENÜ",secondaryButton)){businessHome=true;return;}
            GUI.Label(new Rect(x+120,y+8,width-220,34),BusinessCardTitles[Mathf.Clamp(businessTab,0,15)],heading);
            if(GUI.Button(new Rect(x+width-85,y+8,68,34),"KAPAT",secondaryButton)){businessPanel=false;return;}
            int group=BusinessGroupIndex();
            GUI.DrawTexture(new Rect(x+16,y+45,width-32,44),premiumDarkTex);
            GUI.Label(new Rect(x+28,y+49,width-56,36),BusinessGroupTitles[group]+" • "+BusinessCardHints[businessTab],small);
            GUI.enabled=true;
            float left=x+20,right=x+width-220;
            if(businessTab==0){
                GUI.Label(new Rect(left,y+106,width-40,32),$"Ürün çeşitliliği: {(factoryOpen?15+megaLevel*5:businessWing?10:production?5:expanded?3:1)} / {ProductCount}",heading);
                GUI.Label(new Rect(left,y+148,width-255,28),"Yeni üretim bölgesi (5 yeni ürün)",small);
                GUI.enabled=production&&!businessWing&&money>=WingCost;
                if(GUI.Button(new Rect(right,y+146,200,36),businessWing?"AÇILDI":$"{WingCost} ₺ • AÇ",btn)){Spend(WingCost);businessWing=true;BuildBusinessWing();message="Yeni market bölgesi açıldı!";SmartSound(false);Save();}
                GUI.enabled=true;
                GUI.Label(new Rect(left,y+204,width-255,28),$"Rezerv depo (ürün başına {ReserveCapacity})",small);
                GUI.enabled=expanded&&!warehouseOpen&&money>=WarehouseCost;
                if(GUI.Button(new Rect(right,y+202,200,36),warehouseOpen?"AÇILDI":$"{WarehouseCost} ₺ • AÇ",btn)){Spend(WarehouseCost);warehouseOpen=true;message="Rezerv depo açıldı!";SmartSound(false);Save();}
                GUI.enabled=true;
                GUI.Label(new Rect(left,y+260,width-255,28),"İkinci raf görevlisi",small);
                GUI.enabled=expanded&&restockerHired&&!secondHired&&money>=SecondCost;
                if(GUI.Button(new Rect(right,y+258,200,36),secondHired?"İŞE ALINDI":$"{SecondCost} ₺ • İŞE AL",btn)){Spend(SecondCost);secondHired=true;CreateSecond();message="İkinci raf görevlisi işe alındı!";SmartSound(false);Save();}
                GUI.enabled=true;
                GUI.Label(new Rect(left,y+315,width-255,28),"Fabrika (5 işlenmiş ürün)",small);
                GUI.enabled=businessWing&&!factoryOpen&&money>=FactoryCost;
                if(GUI.Button(new Rect(right,y+313,200,36),factoryOpen?"AÇILDI":$"{FactoryCost} ₺ • AÇ",btn)){Spend(FactoryCost);factoryOpen=true;BuildFactory();message="Fabrika açıldı!";SmartSound(false);Save();}
                GUI.enabled=true;
                int unlockedCount=0;for(int id=0;id<ProductCount;id++)if(IsUnlocked(id))unlockedCount++;
                GUI.Label(new Rect(left,y+366,width-40,26),$"Market gelişimi • {unlockedCount}/{ProductCount} ürün",small);
                DrawMeter(new Rect(left,y+394,width-40,9),unlockedCount/(float)ProductCount);
                GUI.Label(new Rect(left,y+410,width-40,30),!expanded?"Sıradaki hedef: çiftliği genişlet.":!production?"Sıradaki hedef: üretim bölümünü aç.":!businessWing?"Sıradaki hedef: yeni ürün bölgesini aç.":!factoryOpen?"Sıradaki hedef: fabrikayı aç.":unlockedCount<ProductCount?"Sıradaki hedef: Mega Market reyonları.":"Tüm ürün kategorileri açık.",small);
            }else if(businessTab==1){
                StockManagementGUI(x,y,width);
            }else if(businessTab==3){FactoryGUI(x,y,width);}
            else if(businessTab==4){RewardsGUI(x,y,width);}
            else if(businessTab==5){MegaGUI(x,y,width);}
            else if(businessTab==7){StaffGUI(x,y,width);}
            else if(businessTab==8){LogisticsGUI(x,y,width);}
            else if(businessTab==9){CustomerStatsGUI(x,y,width);}
            else if(businessTab==10){DecorationGUI(x,y,width);}
            else if(businessTab==11){FranchiseGUI(x,y,width);}
            else if(businessTab==12){MarketingGUI(x,y,width);}
            else if(businessTab==13){LifeGUI(x,y,width);}
            else if(businessTab==14){InteriorGUI(x,y,width);}
            else if(businessTab==15){EmpireGUI(x,y,width);}
            else if(businessTab==6){GUI.Label(new Rect(left,y+115,width-40,35),"İNŞA VE YERLEŞİM",heading);GUI.Label(new Rect(left,y+170,width-40,80),"Ek raflar ve tedarik makineleri ortak ürün stoğunu kullanır. Ana reyon nesnelerine dokunarak taşıyabilirsin. Koridorlar korunur.",uiMuted);if(GUI.Button(new Rect(left,y+275,width-40,58),"İNŞA MODUNU AÇ",btn))EnterBuild();}
            else{
                EconomyGUI(x,y,width);
            }
        }

        static readonly string[] EmpireNames={"Personel akademisi","Üretim teknolojisi","Lojistik ağı","Marka araştırması"};
        static readonly string[] EmpireEffects={"Personel hızına +%8 / seviye","Fabrika hızına +%10 / seviye","Yeni teslimat süresine -%8 / seviye","Müşteri geliş aralığına -%5 / seviye"};
        static readonly int[] EmpireCosts={400,550,450,500};
        readonly int[] empireLevels=new int[4],empireDays=new int[7],empireRevenue=new int[7],empireExpense=new int[7],empireNet=new int[7];
        int empirePage,empireSupplyPolicy;
        static readonly string[] EmpireSupplyNames={"Dengeli","Ana market öncelikli","Şube büyümesi"};
        static int EmpireReserveFloor(int policy)=>policy==1?4:policy==2?1:2;
        static int BranchOverhead(int id,int level,bool manager,bool clerk)=>
            6+id*4+level*2+(manager?12+id*6:0)+(clerk?11+id*4:0);
        static int BranchBillUnits(int bill,int price)=>Mathf.CeilToInt(Mathf.Max(0,bill)/(float)Mathf.Max(1,price));
        void EmpirePlanningGUI(float x,float y,float width){
            float left=x+24,area=width-48;
            int closing=ForecastClosingCash(money,DailyPayroll()+DailyUtilities(),bankDebt,BankInstallment);
            GUI.Label(new Rect(left,y+140,area,29),"ŞUBE PLANLAMA & NAKİT",heading);
            GUI.Label(new Rect(left,y+171,area,27),$"Mevcut kasa {money:N0} ₺ • Bugünkü kalan nakit tahmini {closing:N0} ₺",small);
            if(GUI.Button(new Rect(left,y+202,area,34),$"OTOMATİK SEVK: {EmpireSupplyNames[empireSupplyPolicy]} • Rezerv {EmpireReserveFloor(empireSupplyPolicy)} >",secondaryButton)){
                if(!LanRunning){empireSupplyPolicy=(empireSupplyPolicy+1)%EmpireSupplyNames.Length;Save();}
            }
            for(int id=0;id<BranchCount;id++){
                float yy=y+244+id*56;
                GUI.DrawTexture(new Rect(left,yy,area,52),premiumDarkTex);
                if(id>=branchCount){
                    GUI.Label(new Rect(left+8,yy+3,area-16,24),BranchNames[id]+" • Kilitli",small);
                    GUI.Label(new Rect(left+8,yy+25,area-16,23),$"Açılış {BranchCosts[id]} ₺ • "+(BranchPrerequisite(id)?"Ön koşul hazır":"Ön koşul eksik"),uiMuted);
                    continue;
                }
                int capacity=BranchCapacity(id),quantity=branchStock[id],product=branchProduct[id];
                int overhead=BranchOverhead(id,branchLevel[id],branchManager[id],branchCashier[id]);
                GUI.Label(new Rect(left+8,yy+2,area*.65f,23),BranchNames[id]+" • "+ProductName(product),small);
                GUI.Label(new Rect(left+area*.66f,yy+2,area*.32f-5,23),$"Stok {quantity}/{capacity}",StockStyle(quantity,capacity));
                GUI.Label(new Rect(left+8,yy+25,area-16,24),$"Talep %{BranchDemand(id)*100f:0} • Bugün {branchTodayRevenue[id]} ₺ • Tahmini katkı {BranchContribution(branchTodayRevenue[id],branchTodayReplacement[id],overhead):+0;-0;0} ₺",uiMicro);
            }
            GUI.Label(new Rect(left,y+417,area,36),"Katkı = günün satış geliri - ekonomik tedarik maliyeti tahmini - günlük şube gideri. Net kâr değildir.",uiMuted);
        }
        bool cityEmpireOpen;
        float EmpireStaffFactor=>1f+.08f*empireLevels[0];
        float EmpireFactoryFactor=>1f+.10f*empireLevels[1];
        float EmpireDeliveryFactor=>1f-.08f*empireLevels[2];
        float EmpireDemandFactor=>1f-.05f*empireLevels[3];
        void LoadEmpire(){
            empireSupplyPolicy=Mathf.Clamp(PlayerPrefs.GetInt("MM.empireSupplyPolicy",0),0,2);
            for(int i=0;i<4;i++)empireLevels[i]=Mathf.Clamp(PlayerPrefs.GetInt("MM.empireLevel"+i,0),0,3);
            for(int i=0;i<7;i++){
                empireDays[i]=Mathf.Max(0,PlayerPrefs.GetInt("MM.empireDay"+i,0));
                empireRevenue[i]=PlayerPrefs.GetInt("MM.empireRevenue"+i,0);
                empireExpense[i]=PlayerPrefs.GetInt("MM.empireExpense"+i,0);
                empireNet[i]=PlayerPrefs.GetInt("MM.empireNet"+i,0);
            }
        }
        void SaveEmpire(){
            PlayerPrefs.SetInt("MM.empireSupplyPolicy",empireSupplyPolicy);
            for(int i=0;i<4;i++)PlayerPrefs.SetInt("MM.empireLevel"+i,empireLevels[i]);
            for(int i=0;i<7;i++){
                PlayerPrefs.SetInt("MM.empireDay"+i,empireDays[i]);PlayerPrefs.SetInt("MM.empireRevenue"+i,empireRevenue[i]);
                PlayerPrefs.SetInt("MM.empireExpense"+i,empireExpense[i]);PlayerPrefs.SetInt("MM.empireNet"+i,empireNet[i]);
            }
        }
        static int EmpireInt(long v)=>(int)System.Math.Max(int.MinValue,System.Math.Min(int.MaxValue,v));
        void RecordEmpireDay(){
            if(lastDay<=0||empireDays[0]==lastDay)return;
            for(int i=6;i>0;i--){empireDays[i]=empireDays[i-1];empireRevenue[i]=empireRevenue[i-1];empireExpense[i]=empireExpense[i-1];empireNet[i]=empireNet[i-1];}
            empireDays[0]=lastDay;empireRevenue[0]=EmpireInt((long)lastRevenue+lastBonus);
            empireExpense[0]=EmpireInt((long)lastInvestment+lastPaid);empireNet[0]=EmpireInt((long)lastClosing-lastOpening);
        }
        bool EmpirePrerequisite(int i)=>i==0?restockerHired:i==1?factoryOpen:i==2?warehouseOpen:expanded;
        int EmpireCost(int i)=>EmpireCosts[i]*(empireLevels[i]+1);
        bool BuyEmpireInvestment(int i){
            if(i<0||i>=4||!EmpirePrerequisite(i)||empireLevels[i]>=3)return false;
            int cost=EmpireCost(i);if(money<cost||investments>int.MaxValue-cost)return false;
            Spend(cost);empireLevels[i]++;message=EmpireNames[i]+" geliştirildi!";SmartSound(false);Save();return true;
        }
        void EmpireGUI(float x,float y,float width){
            float left=x+24,area=width-48;
            string[] pages={"GENEL BAKIŞ","YATIRIM","7 GÜN","SÖZLEŞME","PLANLAMA"};
            for(int i=0;i<pages.Length;i++)if(PremiumNav(new Rect(left+i*area/pages.Length,y+99,area/pages.Length-4,33),pages[i],empirePage==i))empirePage=i;
            if(empirePage==4){EmpirePlanningGUI(x,y,width);return;}
            if(empirePage==3){TradeContractGUI(x,y,width);return;}
            if(empirePage==0){
                int catalog=0,shelf=0,depot=0,produced=0;
                for(int id=0;id<ProductCount;id++)if(IsUnlocked(id)){catalog++;shelf+=StockCount(id);depot+=reserve[id];if(id>=10&&id<LegacyProductCount)produced=EmpireInt((long)produced+factoryProduced[id]);}
                GUI.Label(new Rect(left,y+143,area,33),BrandThemes[brandTheme]+" • ŞİRKET MERKEZİ",heading);
                GUI.Label(new Rect(left,y+182,area*.5f,30),$"NAKİT  {money:N0} ₺",heading);
                GUI.Label(new Rect(left+area*.5f,y+182,area*.5f,30),$"MARKETLER  {1+branchCount}/4",heading);
                GUI.Label(new Rect(left,y+222,area,27),$"Ürün {catalog}/{ProductCount} • Raf {shelf} • Depo {depot}",small);
                GUI.Label(new Rect(left,y+255,area,27),$"Ana satış {sales:N0} • Şube ürün {branchUnits:N0} • Üretim {produced:N0}",small);
                GUI.Label(new Rect(left,y+288,area,27),$"Bugünkü gelir {EmpireInt((long)gross-economyGrossStart+branchRevenue-economyBranchStart):N0} ₺ • Tahmini gider {DailyPayroll()+DailyUtilities()} ₺",small);
                GUI.Label(new Rect(left,y+321,area,27),$"Müşteri puanı {satisfactionScore:0.0}/5 • Keşif {CityVisitedCount()}/11 • Araç teslimi {vehicleDelivered}",small);
                int total=0;foreach(int rank in empireLevels)total+=rank;
                GUI.Label(new Rect(left,y+357,area,25),$"KURUMSAL GELİŞİM  {total}/12",uiMicro);DrawMeter(new Rect(left,y+385,area,12),total/12f);
                GUI.Label(new Rect(left,y+414,area,36),"Yatırımlar gerçek üretim, çalışan, tedarik ve talep sistemlerini geliştirir.",uiMuted);
            }else if(empirePage==1){
                string[] requirements={"Raf görevlisi","Fabrika","Rezerv depo","Market genişletmesi"};
                for(int i=0;i<4;i++){
                    float yy=y+143+i*70;int cost=EmpireCost(i);
                    GUI.Label(new Rect(left,yy,area-192,29),EmpireNames[i]+" • "+empireLevels[i]+"/3",heading);
                    GUI.Label(new Rect(left,yy+29,area-192,28),EmpirePrerequisite(i)?EmpireEffects[i]:"Gerekli: "+requirements[i],small);
                    GUI.enabled=EmpirePrerequisite(i)&&empireLevels[i]<3&&money>=cost;
                    if(GUI.Button(new Rect(left+area-180,yy+10,180,40),empireLevels[i]==3?"MAX":cost+" ₺ • YATIRIM",btn))BuyEmpireInvestment(i);
                    GUI.enabled=true;
                }
                GUI.Label(new Rect(left,y+426,area,29),"Her yatırım seviyesi bir kez ödenir.",uiMuted);
            }else{
                GUI.Label(new Rect(left,y+143,area,26),"GÜN               GELİR + ÖDÜL         NET GİDER          NAKİT FARKI",uiMicro);
                int count=0;for(int i=0;i<7;i++)if(empireDays[i]>0){
                    float yy=y+174+count*32;GUI.Label(new Rect(left,yy,area*.18f,28),empireDays[i].ToString(),small);
                    GUI.Label(new Rect(left+area*.18f,yy,area*.27f,28),empireRevenue[i].ToString("N0")+" ₺",small);
                    GUI.Label(new Rect(left+area*.45f,yy,area*.27f,28),empireExpense[i].ToString("N0")+" ₺",small);
                    GUI.Label(new Rect(left+area*.72f,yy,area*.28f,28),empireNet[i].ToString("+#,0;-#,0;0")+" ₺",small);count++;
                }
                if(count==0)GUI.Label(new Rect(left,y+190,area,55),"Henüz yeni sürümde tamamlanan işletme günü yok.",tip);
                GUI.Label(new Rect(left,y+413,area,42),"Rapor v5.0 sonrası kapanan günlerden oluşur. Nakit farkı açılış/kapanış bakiyesidir.",uiMuted);
            }
        }

        // B2B contracts use real reserve stock. Each offer has a fixed payout and one settlement per day.
        const int TradeContractCount=3;
        static readonly string[] TradeClients={"Şehir kafesi","Yerel restoran","Otel zinciri"};
        static readonly int[] TradeQuantities={6,8,12};
        static readonly int[] TradePremium={115,120,125};
        readonly int[] tradeProduct=new int[TradeContractCount],tradeQuantity=new int[TradeContractCount],tradePayout=new int[TradeContractCount],tradeState=new int[TradeContractCount];
        int tradeDay,tradeCompleted,tradeUnits,tradeRevenue,tradeExpired;
        void GenerateTradeContracts(){
            var available=new System.Collections.Generic.List<int>();
            for(int id=0;id<ProductCount;id++)if(IsUnlocked(id))available.Add(id);
            if(available.Count==0)available.Add(0);
            tradeDay=economyDay;
            int offset=(int)((long)Mathf.Max(1,economyDay)*7%available.Count);
            for(int i=0;i<TradeContractCount;i++){
                int id=available[(offset+i)%available.Count];
                tradeProduct[i]=id;tradeQuantity[i]=TradeQuantities[i];
                tradePayout[i]=Mathf.Max(1,EmpireInt((long)prices[id]*tradeQuantity[i]*TradePremium[i]/100));
                tradeState[i]=0;
            }
        }
        void LoadTradeContracts(){
            tradeCompleted=Mathf.Max(0,PlayerPrefs.GetInt("MM.tradeCompleted",0));
            tradeUnits=Mathf.Max(0,PlayerPrefs.GetInt("MM.tradeUnits",0));
            tradeRevenue=Mathf.Max(0,PlayerPrefs.GetInt("MM.tradeRevenue",0));
            tradeExpired=Mathf.Max(0,PlayerPrefs.GetInt("MM.tradeExpired",0));
            tradeDay=PlayerPrefs.GetInt("MM.tradeDay",0);
            if(tradeDay!=economyDay){GenerateTradeContracts();return;}
            for(int i=0;i<TradeContractCount;i++){
                tradeProduct[i]=Mathf.Clamp(PlayerPrefs.GetInt("MM.tradeProduct"+i,0),0,ProductCount-1);
                tradeQuantity[i]=Mathf.Clamp(PlayerPrefs.GetInt("MM.tradeQuantity"+i,TradeQuantities[i]),1,12);
                tradeState[i]=Mathf.Clamp(PlayerPrefs.GetInt("MM.tradeState"+i,0),0,2);
                // Recompute fixed quote from base catalog price; never trust a malformed saved payout.
                tradePayout[i]=Mathf.Max(1,EmpireInt((long)prices[tradeProduct[i]]*tradeQuantity[i]*TradePremium[i]/100));
            }
        }
        void SaveTradeContracts(){
            PlayerPrefs.SetInt("MM.tradeDay",tradeDay);PlayerPrefs.SetInt("MM.tradeCompleted",tradeCompleted);
            PlayerPrefs.SetInt("MM.tradeUnits",tradeUnits);PlayerPrefs.SetInt("MM.tradeRevenue",tradeRevenue);PlayerPrefs.SetInt("MM.tradeExpired",tradeExpired);
            for(int i=0;i<TradeContractCount;i++){
                PlayerPrefs.SetInt("MM.tradeProduct"+i,tradeProduct[i]);PlayerPrefs.SetInt("MM.tradeQuantity"+i,tradeQuantity[i]);PlayerPrefs.SetInt("MM.tradeState"+i,tradeState[i]);
            }
        }
        void AdvanceTradeContracts(){
            for(int i=0;i<TradeContractCount;i++)if(tradeState[i]==1)tradeExpired=EmpireInt((long)tradeExpired+1);
            GenerateTradeContracts();
        }
        bool TradeCanAccept(int i)=>!LanRunning&&i>=0&&i<TradeContractCount&&tradeDay==economyDay&&warehouseOpen&&tradeState[i]==0&&IsUnlocked(tradeProduct[i]);
        void AcceptTradeContract(int i){
            if(!TradeCanAccept(i))return;
            tradeState[i]=1;message=TradeClients[i]+" sözleşmesi kabul edildi.";Save();
        }
        bool TradeCanDeliver(int i){
            if(LanRunning||i<0||i>=TradeContractCount||tradeDay!=economyDay||!warehouseOpen||tradeState[i]!=1||!IsUnlocked(tradeProduct[i]))return false;
            return reserve[tradeProduct[i]]>=tradeQuantity[i]&&money<=int.MaxValue-tradePayout[i]&&gross<=int.MaxValue-tradePayout[i];
        }
        void DeliverTradeContract(int i){
            if(!TradeCanDeliver(i))return;
            int id=tradeProduct[i],quantity=tradeQuantity[i],paid=tradePayout[i];
            reserve[id]-=quantity;tradeState[i]=2;money+=paid;gross+=paid;
            tradeCompleted=EmpireInt((long)tradeCompleted+1);tradeUnits=EmpireInt((long)tradeUnits+quantity);tradeRevenue=EmpireInt((long)tradeRevenue+paid);
            Refresh();SmartSound(true);message=TradeClients[i]+" teslimatı: +"+paid+" ₺";Save();
        }
        void TradeContractGUI(float x,float y,float width){
            float left=x+24,area=width-48;
            GUI.Label(new Rect(left,y+140,area,29),$"TOPLU SATIŞ • GÜN {economyDay} • Bitiş 22:00",heading);
            GUI.Label(new Rect(left,y+172,area,27),$"Tamamlanan {tradeCompleted} • Ürün {tradeUnits} • Gelir {tradeRevenue:N0} ₺ • Kaçan {tradeExpired}",small);
            if(!warehouseOpen)GUI.Label(new Rect(left,y+201,area,27),"Sözleşmeleri kullanmak için rezerv depoyu aç.",uiMuted);
            else GUI.Label(new Rect(left,y+201,area,27),"Sabit teklif • Stok teslimata kadar depoda kalır.",uiMuted);
            for(int i=0;i<TradeContractCount;i++){
                float yy=y+235+i*62;int id=tradeProduct[i];
                GUI.Label(new Rect(left,yy,area-180,26),TradeClients[i]+" • "+tradePayout[i]+" ₺",heading);
                GUI.Label(new Rect(left,yy+26,area-180,26),$"{ProductName(id)} {tradeQuantity[i]} adet • Depo {reserve[id]}",small);
                GUI.enabled=tradeState[i]==0?TradeCanAccept(i):TradeCanDeliver(i);
                if(GUI.Button(new Rect(left+area-170,yy+5,170,43),tradeState[i]==2?"TAMAMLANDI":tradeState[i]==1?"TESLİM ET":"KABUL ET",btn)){
                    if(tradeState[i]==0)AcceptTradeContract(i);else DeliverTradeContract(i);
                }
                GUI.enabled=true;
            }
            GUI.Label(new Rect(left,y+424,area,30),"Yeni teklifler her oyun günü gelir. Tamamlanmayan kabul edilmiş işler sona erer.",uiMuted);
        }

        static readonly string[] BusinessGroups={"OPERASYON","YÖNETİM","TASARIM","ŞİRKET"};
        static readonly string[][] BusinessGroupNames={
            new[]{"STOK","ÜRETİM","SEVK","EKİP"},
            new[]{"FİNANS","MÜŞTERİ","REKLAM","GÖREVLER"},
            new[]{"İNŞA","DEKOR","İÇ MEKÂN","HAYAT"},
            new[]{"BÜYÜME","MEGA","ŞUBE","ŞİRKET"}
        };
        static readonly int[][] BusinessGroupTabs={new[]{1,3,8,7},new[]{2,9,12,4},new[]{6,10,14,13},new[]{0,5,11,15}};
        static readonly string[] BusinessGroupTitles={"Operasyon","Yönetim","Tasarım","Şirket"};
        static readonly string[][] BusinessItemTitles={
            new[]{"Stok","Üretim","Sevkiyat","Personel"},
            new[]{"Finans","Müşteriler","Reklam","Görevler"},
            new[]{"İnşa","Dekorasyon","İç mekân","Mevsimler"},
            new[]{"Büyüme","Mega reyon","Şubeler","Şirket merkezi"}
        };
        readonly int[] lastBusinessTab={1,2,6,0};
        int BusinessGroupIndex(){
            for(int g=0;g<BusinessGroupTabs.Length;g++)for(int j=0;j<4;j++)if(BusinessGroupTabs[g][j]==businessTab)return g;
            businessTab=0;return 3;
        }
        void DrawBusinessNavigation(float x,float y,float width){
            int group=BusinessGroupIndex();lastBusinessTab[group]=businessTab;
            GUI.Label(new Rect(x+14,y+10,width-28,32),"Menü",heading);
            PremiumRule(new Rect(x+12,y+49,width-24,1));
            float yy=y+62;int nextTab=businessTab;
            // Keep the current menu geometry stable throughout the click event.
            for(int g=0;g<4;g++){
                bool open=g==group;
                if(PremiumNav(new Rect(x+10,yy,width-20,36),BusinessGroupTitles[g],open))nextTab=lastBusinessTab[g];
                yy+=42;
                if(!open)continue;
                for(int j=0;j<4;j++){
                    int tab=BusinessGroupTabs[g][j];
                    if(PremiumNav(new Rect(x+20,yy,width-30,30),BusinessItemTitles[g][j],businessTab==tab))nextTab=tab;
                    yy+=34;
                }
            }
            businessTab=nextTab;lastBusinessTab[BusinessGroupIndex()]=businessTab;
            GUI.Label(new Rect(x+14,y+429,width-28,27),"MiniMarket",uiMicro);
        }
    }
}
