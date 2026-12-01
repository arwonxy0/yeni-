using System.Globalization;
using UnityEngine;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        static readonly string[] SupplierNames={"Ekonomik","Standart","Ekspres"};
        static readonly float[] SupplierFactors={.42f,.56f,.72f};
        static readonly float[] SupplierSeconds={32f,18f,9f};
        static readonly int[] OrderAmounts={4,8,12};
        const int DeliverySlots=3,DepotWorkerCost=350,AutoCashFloor=100;
        sealed class Delivery {
            public int product,supplier,original,remaining,unit;
            public float eta,unload,departure;
            public Transform truck;
        }
        readonly Delivery[] deliveries={new Delivery(),new Delivery(),new Delivery()};
        readonly bool[] autoSupply=new bool[ProductCount];
        int logisticsLevel,logProduct,logSupplier,logAmount,logPage,autoCursor;
        int logisticsPurchased,logisticsRefunded,logisticsDelivered,logisticsOrders;
        int economyLogisticsStart;
        bool depotWorkerHired,smartSupply;
        int depotPriorityCursor;
        readonly int[] supplyWaiting=new int[ProductCount];
        void CountSupplyWaiting(){
            System.Array.Clear(supplyWaiting,0,supplyWaiting.Length);
            foreach(var b in shelfQueue){
                if(b.hasItem)continue;
                if(b.profile==4){
                    int id=b.requestProduct;
                    if(id>=0&&id<ProductCount)supplyWaiting[id]+=b.desiredCount;
                }else for(int j=0;j<b.personalCount;j++){
                    int id=b.personalList[j];
                    if(id>=0&&id<ProductCount)supplyWaiting[id]++;
                }
            }
        }
        static int SupplyForecast(int sold,float elapsed,int waiting){
            // Bounded 32-second forecast; avoid an exaggerated rate right after opening.
            float seconds=Mathf.Max(60f,elapsed);
            if(float.IsNaN(seconds)||float.IsInfinity(seconds))seconds=60f;
            int recent=Mathf.CeilToInt(Mathf.Clamp(sold,0,60)*32f/seconds);
            return Mathf.Clamp(Mathf.Clamp(waiting,0,8)+recent,0,8);
        }
        static int SupplyShortage(int shelf,int ready,int depot,int incoming,int forecast){
            return Mathf.Clamp(8+Mathf.Clamp(forecast,0,8)-shelf-ready-depot-incoming,0,4);
        }
        static int SupplySupplier(bool smart,int available,int waiting,int incoming,int quantity,int cash,int accountingRoom,int standardUnit,int expressUnit){
            if(!smart||quantity<=0||incoming>0||waiting<2||available>=waiting)return 0;
            long spendable=System.Math.Min((long)cash-AutoCashFloor,accountingRoom);
            if(expressUnit>0&&(long)quantity*expressUnit<=spendable)return 2;
            if(standardUnit>0&&(long)quantity*standardUnit<=spendable)return 1;
            return 0;
        }
        int ForecastFor(int id)=>SupplyForecast(dailyProductSales[id],economyElapsed,supplyWaiting[id]);
        int ShortageFor(int id)=>SupplyShortage(StockCount(id),ReadyCount(id),reserve[id],Incoming(id),ForecastFor(id));
        int RecommendedSupplier(int id,int quantity){
            return SupplySupplier(true,StockCount(id)+ReadyCount(id)+reserve[id],supplyWaiting[id],Incoming(id),quantity,money,int.MaxValue-logisticsPurchased,SupplyUnitCost(id,1),SupplyUnitCost(id,2));
        }
        static int DepotPriority(int shelf,int ready,int waiting)=>Mathf.Clamp(waiting,0,8)*4+(shelf==0?12:0)+Mathf.Max(0,8-shelf-ready);
        int ChooseDepotDelivery(){
            int best=-1,score=int.MinValue;
            for(int j=0;j<DeliverySlots;j++){
                int slot=(depotPriorityCursor+j)%DeliverySlots;var d=deliveries[slot];
                if(d.remaining<=0||d.eta>0||reserve[d.product]>=ReserveCapacity)continue;
                int value=DepotPriority(StockCount(d.product),ReadyCount(d.product),supplyWaiting[d.product]);
                if(value>score){best=slot;score=value;}
            }
            return best;
        }
        int depotWorkerLevel;
        float autoClock,depotWalk;
        Transform deliveryYard,depotWorker,depotCrate;
        bool depotView;
        int depotWorkerSlot=-1;
        bool depotReturning;
        static int SupplyCostAtIndex(int basePrice,float factor,int index)=>Mathf.Max(1,Mathf.CeilToInt(basePrice*factor*index/100f));
        int SupplyUnitCost(int id,int supplier)=>SupplyCostAtIndex(prices[id],SupplierFactors[supplier],WholesaleIndex);
        int NetSupplyCosts=>logisticsPurchased-logisticsRefunded;
        int DepotWorkerPayroll()=>depotWorkerHired?16+depotWorkerLevel*3:0;
        int DepotUsed(){int count=0;for(int id=0;id<ProductCount;id++)if(IsUnlocked(id))count+=reserve[id];return count;}
        int DepotTotal(){int count=0;for(int id=0;id<ProductCount;id++)if(IsUnlocked(id))count++;return count*ReserveCapacity;}
        int Incoming(int id){int sum=0;foreach(var d in deliveries)if(d.remaining>0&&d.product==id)sum+=d.remaining;return sum;}
        int ActiveDeliveries(){int sum=0;foreach(var d in deliveries)if(d.remaining>0)sum++;return sum;}
        int FreeDeliverySlot(){for(int i=0;i<DeliverySlots;i++)if(deliveries[i].remaining==0&&deliveries[i].departure<=0)return i;return -1;}
        int OrderSpace(int id)=>Mathf.Max(0,ReserveCapacity-reserve[id]-Incoming(id));
        void LoadLogistics(){
            depotLayout=Mathf.Clamp(PlayerPrefs.GetInt("MM.depotLayout",0),0,2);
            logisticsLevel=warehouseOpen?Mathf.Clamp(PlayerPrefs.GetInt("MM.logisticsLevel",0),0,3):0;
            smartSupply=PlayerPrefs.GetInt("MM.smartSupply",0)==1;
            logisticsPurchased=Mathf.Max(0,PlayerPrefs.GetInt("MM.logisticsPurchased",0));
            logisticsRefunded=Mathf.Clamp(PlayerPrefs.GetInt("MM.logisticsRefunded",0),0,logisticsPurchased);
            logisticsDelivered=Mathf.Max(0,PlayerPrefs.GetInt("MM.logisticsDelivered",0));
            logisticsOrders=Mathf.Max(0,PlayerPrefs.GetInt("MM.logisticsOrders",0));
            var d=deliveries[0];
            // Slot zero remains compatible with every older single-order save.
            d.product=PlayerPrefs.GetInt("MM.orderProduct",0);d.supplier=PlayerPrefs.GetInt("MM.orderSupplier",0);
            d.original=PlayerPrefs.GetInt("MM.orderOriginal",0);d.remaining=PlayerPrefs.GetInt("MM.orderRemaining",0);
            d.unit=PlayerPrefs.GetInt("MM.orderUnitCost",0);d.eta=PlayerPrefs.GetFloat("MM.orderTime",0);
            string raw=PlayerPrefs.GetString("MM.extraDeliveries","");
            if(!string.IsNullOrEmpty(raw)){
                string[] rows=raw.Split(';');
                for(int i=1;i<DeliverySlots&&i<=rows.Length;i++){
                    string[] f=rows[i-1].Split(',');
                    if(f.Length!=6||!int.TryParse(f[0],out int product)||!int.TryParse(f[1],out int supplier)||!int.TryParse(f[2],out int original)||!int.TryParse(f[3],out int remaining)||!int.TryParse(f[4],out int unit)||!float.TryParse(f[5],NumberStyles.Float,CultureInfo.InvariantCulture,out float eta)){
                        PlayerPrefs.SetString("MM.deliveryRecovery",raw);continue;
                    }
                    var extra=deliveries[i];extra.product=product;extra.supplier=supplier;extra.original=original;extra.remaining=remaining;extra.unit=unit;extra.eta=eta;
                }
            }
            depotWorkerHired=warehouseOpen&&PlayerPrefs.GetInt("MM.depotWorkerHired",0)==1;
            depotWorkerLevel=depotWorkerHired?Mathf.Clamp(PlayerPrefs.GetInt("MM.depotWorkerLevel",0),0,3):0;
            autoCursor=Mathf.Clamp(PlayerPrefs.GetInt("MM.autoSupplyCursor",0),0,ProductCount-1);
            string flags=PlayerPrefs.GetString("MM.autoSupplyFlags","");
            for(int i=0;i<ProductCount&&i<flags.Length;i++)autoSupply[i]=flags[i]=='1';
        }
        string DeliveryRecord(Delivery d)=>d.product+","+d.supplier+","+d.original+","+d.remaining+","+d.unit+","+d.eta.ToString("R",CultureInfo.InvariantCulture);
        void ValidateLogistics(){
            long available=NetSupplyCosts;
            foreach(var d in deliveries){
                if(d.remaining==0){d.eta=0;continue;}
                bool valid=warehouseOpen&&d.product>=0&&d.product<ProductCount&&IsUnlocked(d.product)&&d.supplier>=0&&d.supplier<3&&d.original>=1&&d.original<=12&&d.remaining>0&&d.remaining<=d.original&&d.unit>0&&d.unit<=1000&&!float.IsNaN(d.eta)&&!float.IsInfinity(d.eta)&&(long)d.remaining*d.unit<=available;
                if(!valid){
                    PlayerPrefs.SetString("MM.deliveryRecovery",PlayerPrefs.GetString("MM.deliveryRecovery","")+";"+DeliveryRecord(d));
                    Debug.LogWarning("Invalid supply order preserved; suspended.");
                    d.remaining=0;d.eta=0;continue;
                }
                available-=(long)d.remaining*d.unit;
                d.eta=Mathf.Clamp(d.eta,0,SupplierSeconds[d.supplier]);
            }
        }
        void SaveLogistics(){
            PlayerPrefs.SetInt("MM.depotLayout",depotLayout);
            PlayerPrefs.SetInt("MM.logisticsLevel",logisticsLevel);PlayerPrefs.SetInt("MM.smartSupply",smartSupply?1:0);
            var d=deliveries[0];
            PlayerPrefs.SetInt("MM.orderProduct",d.product);PlayerPrefs.SetInt("MM.orderSupplier",d.supplier);
            PlayerPrefs.SetInt("MM.orderOriginal",d.original);PlayerPrefs.SetInt("MM.orderRemaining",d.remaining);
            PlayerPrefs.SetInt("MM.orderUnitCost",d.unit);PlayerPrefs.SetFloat("MM.orderTime",d.eta);
            PlayerPrefs.SetString("MM.extraDeliveries",DeliveryRecord(deliveries[1])+";"+DeliveryRecord(deliveries[2]));
            PlayerPrefs.SetInt("MM.logisticsPurchased",logisticsPurchased);PlayerPrefs.SetInt("MM.logisticsRefunded",logisticsRefunded);
            PlayerPrefs.SetInt("MM.logisticsDelivered",logisticsDelivered);PlayerPrefs.SetInt("MM.logisticsOrders",logisticsOrders);
            PlayerPrefs.SetInt("MM.depotWorkerHired",depotWorkerHired?1:0);PlayerPrefs.SetInt("MM.depotWorkerLevel",depotWorkerLevel);
            PlayerPrefs.SetInt("MM.autoSupplyCursor",autoCursor);
            char[] flags=new char[ProductCount];for(int i=0;i<ProductCount;i++)flags[i]=autoSupply[i]?'1':'0';
            PlayerPrefs.SetString("MM.autoSupplyFlags",new string(flags));
        }
        bool PlaceDelivery(int product,int supplier,int quantity,bool automatic){
            if(!warehouseOpen||!IsUnlocked(product)||supplier<0||supplier>=3||quantity<1||quantity>12)return false;
            int slot=FreeDeliverySlot(),unit=SupplyUnitCost(product,supplier),cost=quantity*unit;
            if(slot<0||OrderSpace(product)<quantity||money<cost||logisticsPurchased>int.MaxValue-cost||(automatic&&money-cost<AutoCashFloor))return false;
            var d=deliveries[slot];
            money-=cost;logisticsPurchased+=cost;logisticsOrders=EmpireInt((long)logisticsOrders+1);
            d.product=product;d.supplier=supplier;d.original=quantity;d.remaining=quantity;d.unit=unit;d.eta=SupplierSeconds[supplier]*EmpireDeliveryFactor;d.unload=0;d.departure=0;
            if(d.truck!=null)d.truck.gameObject.SetActive(false);
            message=(automatic?"Otomatik sipariş: ":"Tedarik siparişi: ")+ProductName(product);SmartSound(false);Save();return true;
        }
        void CancelDelivery(int slot){
            var d=deliveries[slot];if(d.remaining<=0)return;
            int refund=Mathf.Min(d.remaining*d.unit,NetSupplyCosts);
            if(money>int.MaxValue-refund)return;
            money+=refund;logisticsRefunded+=refund;d.remaining=0;d.eta=0;d.unload=0;
            if(d.truck!=null&&d.truck.gameObject.activeSelf)d.departure=2.5f;
            if(depotWorkerSlot==slot){depotWorkerSlot=-1;depotReturning=false;}
            message="Kalan sipariş iptal edildi: +"+refund+" ₺";Save();
        }
        int depotLayout;
        readonly Transform[] depotBayRoots=new Transform[DeliverySlots];
        static float DepotBayX(int slot,int layout)=>4f+(slot-1)*(7f-Mathf.Clamp(layout,0,2)*.5f);
        float BayX(int slot)=>DepotBayX(slot,depotLayout);
        bool CanChangeDepotLayout(){
            if(!warehouseOpen||LanRunning||depotWorkerSlot>=0)return false;
            foreach(var d in deliveries)if(d.remaining>0||d.departure>0)return false;
            return true;
        }
        void ChangeDepotLayout(int layout){
            if(!CanChangeDepotLayout())return;
            depotLayout=Mathf.Clamp(layout,0,2);
            for(int i=0;i<DeliverySlots;i++){
                if(depotBayRoots[i]!=null)depotBayRoots[i].localPosition=Vector3.right*(BayX(i)-DepotBayX(i,0));
                if(deliveries[i].truck!=null)deliveries[i].truck.position=BayPoint(i,-19f);
            }
            if(depotWorker!=null)depotWorker.position=BayPoint(1,-17.25f);
            message="Lojistik rampaları yeniden düzenlendi.";Save();
        }
        Vector3 BayPoint(int slot,float z)=>new Vector3(BayX(slot),-.38f,z);
        readonly Renderer[] industryBayLights=new Renderer[DeliverySlots];
        readonly int[] industryBayStates={-1,-1,-1};
        static int IndustryBayState(int remaining,float eta,float departure)=>remaining>0?(eta>0f?1:2):departure>0f?3:0;
        void UpdateIndustryYard(){
            if(!depotView||deliveryYard==null)return;
            for(int slot=0;slot<DeliverySlots;slot++){
                var d=deliveries[slot];int state=IndustryBayState(d.remaining,d.eta,d.departure);
                if(industryBayStates[slot]==state||industryBayLights[slot]==null)continue;
                industryBayStates[slot]=state;
                industryBayLights[slot].sharedMaterial=Mat(state==0?metal:state==1?brass:state==2?green:teal);
            }
        }
        void EnsureDeliveryYard(){
            if(deliveryYard!=null)return;
            deliveryYard=Root("Lojistik yükleme sahası",Vector3.zero);
            Box("Depo beton alan",new Vector3(4,-.48f,-16.65f),new Vector3(21,.18f,5.7f),landscapeWalk,deliveryYard);
            Box("Depo arka panel",new Vector3(4,.80f,-19.35f),new Vector3(20,2.4f,.30f),metal,deliveryYard);
            for(int i=0;i<DeliverySlots;i++){
                float x=DepotBayX(i,0);
                Transform bay=Root("Düzenlenebilir yükleme rampası "+(i+1),Vector3.zero);
                bay.SetParent(deliveryYard,false);
                depotBayRoots[i]=bay;
                Box("Yükleme rampası",new Vector3(x,-.20f,-18.05f),new Vector3(3.4f,.36f,1.8f),ink,bay);
                Box("Yükleme kapısı",new Vector3(x,.65f,-19.16f),new Vector3(3.0f,1.9f,.09f),dark,bay);
                for(int j=0;j<5;j++)Box("Kapı çizgisi",new Vector3(x,.02f+j*.36f,-19.10f),new Vector3(2.9f,.035f,.04f),metal,bay);
                for(int side=-1;side<=1;side+=2)Box("Saha çizgisi",new Vector3(x+side*2.15f,-.37f,-16.10f),new Vector3(.10f,.025f,5.0f),brass,bay);
                for(int j=0;j<2;j++)RoundBox("Depo paleti",new Vector3(x+2.55f,.03f,-18.1f+j*.78f),new Vector3(.77f,.65f,.68f),timber,bay);
                Box("Rampa güvenlik profili",new Vector3(x,-.045f,-17.16f),new Vector3(3.2f,.055f,.07f),brass,bay);
                Box("Rampa durum paneli",new Vector3(x+1.3f,1.72f,-19.09f),new Vector3(.32f,.27f,.08f),ink,bay);
                industryBayLights[i]=Shape("Rampa durum ışığı",PrimitiveType.Cube,new Vector3(x+1.3f,1.72f,-19.036f),new Vector3(.19f,.15f,.03f),metal,bay).GetComponent<Renderer>();
                bay.localPosition=Vector3.right*(BayX(i)-x);
            }
        }
        void EnsureDeliveryTruck(int slot){
            var d=deliveries[slot];if(d.truck!=null)return;
            Transform root=Root("Tedarik kamyonu "+(slot+1),BayPoint(slot,-19f));d.truck=root;
            root.rotation=Quaternion.Euler(0,-90,0);
            Color blue=slot==0?new Color(.27f,.53f,.78f):slot==1?new Color(.25f,.66f,.43f):new Color(.83f,.55f,.25f);
            RoundBox("Kamyon kasa",new Vector3(-.72f,.87f,0),new Vector3(2.8f,1.35f,1.65f),ivory,root);
            RoundBox("Kamyon kabin",new Vector3(1.37f,.73f,0),new Vector3(1.35f,1.1f,1.54f),blue,root);
            Box("Ön cam",new Vector3(2.06f,.94f,0),new Vector3(.045f,.43f,1.25f),ink,root);
            for(int side=-1;side<=1;side+=2){
                Box("Yan cam",new Vector3(1.40f,.97f,side*.78f),new Vector3(.74f,.38f,.04f),ink,root);
                Box("Firma şeridi",new Vector3(-.7f,.87f,side*.835f),new Vector3(2.3f,.23f,.035f),blue,root);
                for(int wheel=0;wheel<2;wheel++){
                    var t=Shape("Tekerlek",PrimitiveType.Cylinder,new Vector3(wheel==0?-1.35f:1.35f,.19f,side*.76f),new Vector3(.62f,.16f,.62f),dark,root);
                    t.localRotation=Quaternion.Euler(90,0,0);
                    var hub=Shape("Jant",PrimitiveType.Cylinder,new Vector3(wheel==0?-1.35f:1.35f,.19f,side*.94f),new Vector3(.28f,.045f,.28f),metal,root);
                    hub.localRotation=Quaternion.Euler(90,0,0);
                }
                Box("Far",new Vector3(2.06f,.48f,side*.52f),new Vector3(.05f,.19f,.26f),brass,root);
            }

            root.gameObject.SetActive(false);
        }
        void CompleteDeliveryUnit(int slot){
            var d=deliveries[slot];if(d.remaining<=0||!warehouseOpen||reserve[d.product]>=ReserveCapacity)return;
            reserve[d.product]++;d.remaining--;logisticsDelivered=EmpireInt((long)logisticsDelivered+1);Refresh();
            if(d.remaining==0){d.departure=2.5f;message="Teslimat tamamlandı: "+ProductName(d.product);ActionAudio(deliveryTone);}
            Save();
        }
        void TickDepotWorker(float dt){
            if(!depotWorkerHired)return;
            if(depotWorker==null){
                depotWorker=Person("Depo görevlisi",BayPoint(1,-17.25f),new Color(.72f,.42f,.18f));
                depotCrate=Shape("Teslimat kutusu",PrimitiveType.Cube,new Vector3(0,.82f,.47f),new Vector3(.42f,.36f,.35f),timber,depotWorker);
                Box("Kutu bandı",new Vector3(0,.51f,0),new Vector3(.22f,.035f,.99f),ivory,depotCrate);
                depotCrate.gameObject.SetActive(false);
            }
            Vector3 before=depotWorker.position;
            if(depotWorkerSlot<0){
                CountSupplyWaiting();
                depotWorkerSlot=ChooseDepotDelivery();depotReturning=false;
                if(depotWorkerSlot>=0)depotPriorityCursor=(depotWorkerSlot+1)%DeliverySlots;
            }
            if(depotWorkerSlot>=0){
                int slot=depotWorkerSlot;var d=deliveries[slot];
                if(d.remaining<=0||d.eta>0||reserve[d.product]>=ReserveCapacity){depotWorkerSlot=-1;depotReturning=false;}
                else{
                    // Dedicated yard path; no interaction with market aisles. No stock transfer until the return leg finishes.
                    Vector3 target=BayPoint(slot,depotReturning?-17.35f:-14.75f);
                    Vector3 via=new Vector3(target.x,target.y,-17.35f);
                    if(Mathf.Abs(depotWorker.position.x-target.x)>.03f&&Mathf.Abs(depotWorker.position.z+17.35f)>.03f)target=new Vector3(depotWorker.position.x,target.y,-17.35f);
                    else if(Mathf.Abs(depotWorker.position.x-target.x)>.03f)target=via;
                    Vector3 delta=target-depotWorker.position;
                    if(delta.sqrMagnitude>.0001f)depotWorker.rotation=Quaternion.LookRotation(delta);
                    depotWorker.position=Vector3.MoveTowards(depotWorker.position,target,(3.4f+depotWorkerLevel*.65f)*dt);
                    if((depotWorker.position-BayPoint(slot,depotReturning?-17.35f:-14.75f)).sqrMagnitude<.0025f){
                        if(depotReturning){CompleteDeliveryUnit(slot);depotWorkerSlot=-1;depotReturning=false;}
                        else depotReturning=true;
                    }
                }
            }
            SetVisible(depotCrate,depotReturning&&depotWorkerSlot>=0);
            Animate(depotWorker,(depotWorker.position-before).sqrMagnitude>.000001f,ref depotWalk,dt);
        }
        void TickLogistics(float dt){
            if(!warehouseOpen)return;
            EnsureDeliveryYard();
            for(int i=0;i<DeliverySlots;i++){
                var d=deliveries[i];
                if(d.remaining>0){
                    d.eta=Mathf.Max(0,d.eta-dt);
                    if(d.eta<=3f){EnsureDeliveryTruck(i);d.truck.gameObject.SetActive(true);d.truck.position=BayPoint(i,Mathf.Lerp(-8.5f,-12f,1f-d.eta/3f));}
                    if(d.eta>0)continue;
                    d.unload+=dt;
                    if(d.unload>=1.8f){d.unload=Mathf.Max(0,d.unload-1.8f);CompleteDeliveryUnit(i);}
                }else if(d.departure>0&&d.truck!=null){
                    d.departure=Mathf.Max(0,d.departure-dt);
                    d.truck.position=BayPoint(i,Mathf.Lerp(-12f,-8.5f,1f-d.departure/2.5f));
                    if(d.departure==0)d.truck.gameObject.SetActive(false);
                }
            }
            TickDepotWorker(dt);
            autoClock+=dt;if(autoClock<8f)return;autoClock=0;
            if(FreeDeliverySlot()<0)return;
            CountSupplyWaiting();
            int best=-1,bestScore=int.MinValue,bestQuantity=0;
            for(int j=0;j<ProductCount;j++){
                int id=(autoCursor+j)%ProductCount;
                if(!autoSupply[id]||!IsUnlocked(id))continue;
                int shortage=ShortageFor(id);
                int quantity=Mathf.Min(shortage,AutoOrderQuantity(money,SupplyUnitCost(id,0),OrderSpace(id),int.MaxValue-logisticsPurchased));
                if(quantity<=0)continue;
                int score=shortage*5+DepotPriority(StockCount(id),ReadyCount(id),supplyWaiting[id])+ForecastFor(id)*2;
                if(score>bestScore){best=id;bestScore=score;bestQuantity=quantity;}
            }
            if(best>=0){
                int supplier=smartSupply?RecommendedSupplier(best,bestQuantity):0;
                int previous=autoCursor;autoCursor=(best+1)%ProductCount;
                if(!PlaceDelivery(best,supplier,bestQuantity,true))autoCursor=previous;
            }
        }
        static int AutoOrderQuantity(int cash,int unit,int space,int accountingRoom){
            if(unit<=0||cash<AutoCashFloor)return 0;
            return Mathf.Max(0,Mathf.Min(4,Mathf.Min(space,Mathf.Min((cash-AutoCashFloor)/unit,accountingRoom/unit))));
        }
        void EnterDepotView(){
            if(!warehouseOpen||cityMode||buildMode)return;
            EnsureDeliveryYard();businessPanel=false;showManagement=false;depotView=true;ResetCityPointer();UpdateDepotCamera();
        }
        void ExitDepotView(){
            depotView=false;ResetCityPointer();cameraRegion=-1;FitCamera();if(focusCamera)UpdateFocusCamera(1f);
        }
        void UpdateDepotCamera(){
            if(cam==null)return;
            Vector3 center=new Vector3(4,0,-15f);
            cam.transform.position=center+new Vector3(5,16,-14);cam.transform.LookAt(center);
            cam.orthographicSize=Mathf.Max(8.7f,15f/Mathf.Max(.1f,cam.aspect));
        }
        void DepotViewGUI(float w,float h,float scale){
            GUI.Box(new Rect(14,14,w-28,72),"",panel);
            GUI.Label(new Rect(26,20,w-245,30),"LOJİSTİK SAHASI",heading);
            GUI.Label(new Rect(26,50,w-245,25),$"Aktif kamyon {ActiveDeliveries()}/3 • Teslim {logisticsDelivered}",small);
            if(GUI.Button(new Rect(w-210,27,184,45),"MARKETE DÖN",secondaryButton)){ExitDepotView();return;}
            for(int i=0;i<DeliverySlots;i++){var d=deliveries[i];LabelAt(BayPoint(i,-16.3f)+Vector3.up*1.1f,"YUVA "+(i+1)+(d.remaining>0?" • "+ProductName(d.product)+" "+(d.original-d.remaining)+"/"+d.original+(d.eta>0?" • "+Mathf.CeilToInt(d.eta)+" sn":""):d.departure>0?" • Ayrılıyor":" • Boş"),scale);}
            GUI.Box(new Rect(14,h-92,460,76),"",panel);
            GUI.Label(new Rect(26,h-87,436,24),CanChangeDepotLayout()?"RAMPA DÜZENİ":"Rampa düzeni • teslimatlar bitince değiştirilebilir",small);
            GUI.enabled=CanChangeDepotLayout();
            for(int i=0;i<3;i++)if(PremiumNav(new Rect(26+i*145,h-58,140,32),i==0?"GENİŞ":i==1?"NORMAL":"KOMPAKT",depotLayout==i))ChangeDepotLayout(i);
            GUI.enabled=true;
            DrawPerformanceHUD(w,h);DrawStatusToast(w,h);
        }
        bool OrderRecommendedSupply(int product){
            CountSupplyWaiting();
            int qty=Mathf.Min(ShortageFor(product),OrderSpace(product));
            if(qty<=0){message="Bu ürün için ek sipariş gerekmiyor.";return false;}
            int supplier=RecommendedSupplier(product,qty),unit=SupplyUnitCost(product,supplier);
            qty=Mathf.Min(qty,AutoOrderQuantity(money,unit,OrderSpace(product),int.MaxValue-logisticsPurchased));
            if(qty<=0||!PlaceDelivery(product,supplier,qty,true)){message="Sipariş için kasa veya teslimat yuvası yetersiz.";return false;}
            return true;
        }
        void LogisticsGUI(float x,float y,float width){
            float left=x+20,area=width-40;
            GUI.Label(new Rect(left,y+99,area,28),$"REZERV DEPO • {DepotUsed()}/{DepotTotal()} • Kamyon {ActiveDeliveries()}/3",heading);
            if(!warehouseOpen){GUI.Label(new Rect(left,y+155,area,70),"Önce Büyüme sekmesinden rezerv depoyu aç.",tip);return;}
            string[] tabs={"SİPARİŞ","KAMYONLAR","DEPO / OTO"};
            for(int i=0;i<3;i++)if(PremiumNav(new Rect(left+i*area/3,y+137,area/3-4,32),tabs[i],logPage==i))logPage=i;
            if(logPage==1){
                for(int i=0;i<DeliverySlots;i++){
                    var d=deliveries[i];float yy=y+180+i*77;
                    GUI.DrawTexture(new Rect(left,yy,area,72),premiumDarkTex);
                    string status=d.remaining==0?(d.departure>0?"Ayrılıyor":"Boş"):(d.eta>0?Mathf.CeilToInt(d.eta)+" sn yolda":reserve[d.product]>=ReserveCapacity?"Depo dolu":"Boşaltılıyor");
                    GUI.Label(new Rect(left+9,yy+4,area-160,27),$"Kamyon {i+1} • "+(d.remaining>0?ProductName(d.product)+" • "+(d.original-d.remaining)+"/"+d.original:"—"),heading);
                    GUI.Label(new Rect(left+9,yy+31,area-160,27),status+(d.remaining>0?" • Kalan "+d.remaining+" • İade "+d.remaining*d.unit+" ₺":""),small);
                    if(d.remaining>0)DrawToneMeter(new Rect(left+9,yy+61,area-160,5),(d.original-d.remaining)/(float)Mathf.Max(1,d.original),d.eta>0?premiumBlueTex:premiumAccentTex);
                    GUI.enabled=d.remaining>0;
                    if(GUI.Button(new Rect(left+area-137,yy+17,127,40),"İPTAL",dangerButton))CancelDelivery(i);
                    GUI.enabled=true;
                }
                GUI.Label(new Rect(left,y+417,area-185,30),$"Net {NetSupplyCosts} ₺ • {logisticsDelivered} teslim",uiMuted);
                if(GUI.Button(new Rect(left+area-180,y+416,180,33),"SAHAYI GÖR",secondaryButton)){EnterDepotView();}return;
            }
            if(GUI.Button(new Rect(left,y+181,area,36),ProductName(logProduct)+" >",secondaryButton)){
                for(int j=1;j<=ProductCount;j++){int id=(logProduct+j)%ProductCount;if(IsUnlocked(id)){logProduct=id;break;}}
            }
            if(logPage==2){
                CountSupplyWaiting();
                GUI.Label(new Rect(left,y+224,area,26),$"Depo {reserve[logProduct]} • Yolda {Incoming(logProduct)} • Tahmini ihtiyaç {ForecastFor(logProduct)} • Sipariş önerisi {ShortageFor(logProduct)}",small);
                if(GUI.Button(new Rect(left,y+255,area,40),autoSupply[logProduct]?"OTOMATİK SİPARİŞ: AÇIK":"OTOMATİK SİPARİŞ: KAPALI",secondaryButton)){autoSupply[logProduct]=!autoSupply[logProduct];Save();}
                int cost=depotWorkerHired?150*(depotWorkerLevel+1):DepotWorkerCost;
                GUI.enabled=money>=cost&&(!depotWorkerHired||depotWorkerLevel<3);
                if(GUI.Button(new Rect(left,y+304,area,40),depotWorkerHired?(depotWorkerLevel==3?"DEPO GÖREVLİSİ MAX":"DEPO EĞİTİMİ "+cost+" ₺"):"DEPO GÖREVLİSİ "+cost+" ₺",btn)){Spend(cost);if(depotWorkerHired)depotWorkerLevel++;else depotWorkerHired=true;Save();}
                int upgrade=240*(logisticsLevel+1);GUI.enabled=logisticsLevel<3&&money>=upgrade;
                if(GUI.Button(new Rect(left,y+353,area,39),logisticsLevel==3?"LOJİSTİK DEPO MAX":"DEPO +8 / ürün • "+upgrade+" ₺",secondaryButton)){Spend(upgrade);logisticsLevel++;Save();}
                GUI.enabled=true;
                if(GUI.Button(new Rect(left,y+398,area,28),smartSupply?"TEDARİKÇİ: AKILLI (ACİLDE DAHA PAHALI)":"TEDARİKÇİ: SADECE EKONOMİK",secondaryButton)){smartSupply=!smartSupply;Save();}
                GUI.Label(new Rect(left,y+429,area,26),"Oto: en çok 4 adet • Kasa tabanı 100 ₺ • Maaş "+DepotWorkerPayroll()+" ₺/gün",uiMuted);return;
            }
            for(int k=0;k<3;k++){
                if(PremiumNav(new Rect(left+k*area/3,y+228,area/3-4,38),SupplierNames[k]+" "+(SupplierSeconds[k]*EmpireDeliveryFactor).ToString("0")+" sn",logSupplier==k))logSupplier=k;
                if(PremiumNav(new Rect(left+k*area/3,y+274,area/3-4,34),OrderAmounts[k]+" adet",logAmount==k))logAmount=k;
            }
            int qty=OrderAmounts[logAmount],total=qty*SupplyUnitCost(logProduct,logSupplier);
            GUI.Label(new Rect(left,y+319,area,28),$"Birim {SupplyUnitCost(logProduct,logSupplier)} ₺ • Yolda {Incoming(logProduct)} • Boş {OrderSpace(logProduct)}",small);
            GUI.enabled=FreeDeliverySlot()>=0&&money>=total&&OrderSpace(logProduct)>=qty;
            if(GUI.Button(new Rect(left,y+353,area*.58f-3,44),$"SİPARİŞ • {total} ₺",btn))PlaceDelivery(logProduct,logSupplier,qty,false);
            GUI.enabled=FreeDeliverySlot()>=0;
            if(GUI.Button(new Rect(left+area*.58f+3,y+353,area*.42f-3,44),"AKILLI SİPARİŞ",secondaryButton))OrderRecommendedSupply(logProduct);
            GUI.enabled=true;
            CountSupplyWaiting();
            GUI.Label(new Rect(left,y+406,area,44),$"Öneri: {SupplierNames[RecommendedSupplier(logProduct,qty)]} • Tahmini ihtiyaç {ForecastFor(logProduct)}. Fiyat sabitlenir; oyun kapalıyken teslimat ilerlemez.",uiMuted);
        }
    }
}
