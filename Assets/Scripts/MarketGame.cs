using System.Collections.Generic;
using UnityEngine;

namespace MarketMVP
{
    public sealed partial class MarketGame : MonoBehaviour
    {
        const int Capacity = 5, ShelfCapacity = 8, Price = 12;
        static readonly Vector3 BaseFarm = new Vector3(-4.65f,0,2.4f), BaseShelf = new Vector3(4.5f,0,1.8f), BaseTill = new Vector3(-4.6f,0,-2.8f);
        Vector3 Till=>BaseTill+tillOffset;
        Vector3 Farm=>BaseFarm+sourceOffsets[0];
        Vector3 Shelf=>BaseShelf+shelfOffsets[0];
        static readonly Vector3 BaseDoor = new Vector3(0,0,-6.2f);
        Vector3 Door=>BaseDoor+Vector3.right*entranceX;
        static readonly Vector3 Junction = new Vector3(0,0,-.2f), ShelfStop = new Vector3(3.5f,0,-.2f), ExitTurn = new Vector3(0,0,-4.5f);
        readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();
        readonly List<Transform> crops = new List<Transform>(), display = new List<Transform>(), carried = new List<Transform>();
        Transform player, stockWorker, cashier;
        sealed class Customer {
            public Transform body;
            public int phase;
            public bool hasItem;
            public int product;
            public readonly int[] basket=new int[MaxBasket];
            public readonly int[] basketPrices=new int[MaxBasket];
            public readonly Transform[] itemVisuals=new Transform[MaxBasket];
            public int basketCount,visitIndex,desiredCount;
            public float walk,wait,patience,speed,checkoutWait,nextQueueYield,pickupPause;
            public float checkoutApproachStall,checkoutApproachDistance=float.PositiveInfinity;
            public int checkoutSlot=-1;
            public float queueStall,queueDistance=float.PositiveInfinity;
            public int queueSlot=-1;
            public int profile,requestProduct,budget,preference;
            public bool loyal,cart,listLimited,adVisitor,cardMember;
            public int couponPercent,basketSaving;
            public Transform cartRoot,familyRoot;
            public readonly int[] personalList=new int[MaxBasket];
            public int personalCount;
            public bool personalSatisfied;
        }
        const int MaxCustomers=5, RestockerCost=90, CashierCost=150;
        readonly List<Customer> buyers=new List<Customer>(), shelfQueue=new List<Customer>(), checkoutQueue=new List<Customer>();
        readonly List<Transform> workerGoods=new List<Transform>();
        bool restockerHired, cashierHired;
        int workerBag, workerPhase;
        float workerWalk, workerTimer, tillTimer;
        static readonly Vector3 ShelfWork=new Vector3(4.5f,0,3.0f);
        Vector3 FarmWork=>sourceOffsets[0].sqrMagnitude<.0001f&&sourceTurns[0]==0?BaseFarm+new Vector3(0,0,-1.48f):Farm+Vector3.left*1.6f;
        static readonly Vector3 WorkerCrossRight=new Vector3(4.5f,0,4.0f);
        Camera cam;
        int money, sales, level, bag, stock, ready = 6;
        float growTimer, actionTimer, spawnTimer = 1, saveTimer;
        Vector2 origin, stick;
        int touchId = -1;
        bool dragging;
        string message = "Domatesleri topla, rafa yerleştir, kasada satış yap.";
        GUIStyle heading, small, panel, btn, marker, tip, value, gain;
        Texture2D panelTex, buttonTex, markerTex, stickTex, knobTex;
        float playerWalk;
        readonly Color teal = new Color(.10f,.67f,.60f), coral = new Color(.96f,.32f,.25f), cream = new Color(.96f,.91f,.79f), dark = new Color(.13f,.20f,.25f), green = new Color(.25f,.66f,.32f), wood = new Color(.66f,.38f,.20f);

        // Modern Market: neutral architecture, oak fixtures and restrained department accents.
        static readonly Color ModernWall=new Color(.88f,.87f,.80f);
        static readonly Color ModernTrim=new Color(.13f,.29f,.24f);
        static readonly Color ModernFloor=new Color(.65f,.64f,.59f);
        static readonly Color ModernTileA=new Color(.88f,.86f,.79f);
        static readonly Color ModernTileB=new Color(.83f,.81f,.75f);
        static readonly Color ModernOak=new Color(.71f,.55f,.39f);
        static readonly Color ModernCounter=new Color(.94f,.92f,.86f);
        bool initializationComplete;
        void Awake()
        {
            if(!RecoverSaveSlotSwitch()){skipMobileSave=true;enabled=false;Debug.LogError("Kayıt geçişi kurtarılamadı. Kayıt dosyaları korunuyor.");return;}
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            money = Mathf.Max(0,PlayerPrefs.GetInt("MM.money",0));
            sales = Mathf.Max(0,PlayerPrefs.GetInt("MM.sales",0));
            level = Mathf.Clamp(PlayerPrefs.GetInt("MM.level",0),0,3);
            stock = Mathf.Clamp(PlayerPrefs.GetInt("MM.stock",0),0,ShelfCapacity);
            bag = Mathf.Clamp(PlayerPrefs.GetInt("MM.bag",0),0,Capacity+level*2);
            restockerHired=PlayerPrefs.GetInt("MM.restocker",0)==1;
            cashierHired=PlayerPrefs.GetInt("MM.cashier",0)==1;
            LoadSmart();
            workerBag=restockerHired?Mathf.Clamp(PlayerPrefs.GetInt("MM.workerBag",0),0,WorkerCapacity):0;
            ready=Mathf.Clamp(PlayerPrefs.GetInt("MM.ready0",6),0,6);
            int pending=Mathf.Clamp(PlayerPrefs.GetInt("MM.pending",0),0,MaxCustomers);
            LoadEmpire();LoadBusiness();
            LoadExpansion();
            LoadRewards();
            LoadFranchise();LoadCity();
            LoadEconomy();LoadCareerContent();LoadBranchMetrics();LoadServiceReport();
            LoadStaff();LoadStaffPro();LoadInterior();
            ValidateLogistics();
            LoadDecoration();LoadPlayerLook();
            BuildWorld();
            if(expanded)BuildExpansion();
            if(production)BuildProduction();
            if(businessWing)BuildBusinessWing();
            if(factoryOpen)BuildFactory();
            for(int zone=0;zone<megaLevel;zone++)BuildMegaZone(zone);
            LoadPrimaryLayout();
            LoadConstruction();
            player.position=SafeMarketSpawn(player.position);
            focusCamera=true;followDistance=0;
            LoadWorkerProduct();
            if(restockerHired)CreateRestocker();
            if(cashierHired)CreateCashier();
            if(secondHired)CreateSecond();
            if(thirdHired)CreateThird();
            CreateServiceStaff();SyncDirt();
            for(int i=0;i<pending;i++){
                RestoreBasket(i);
            }
            SetupSmartAudio();SetupPolishAudio();
            SetupMobile();UpdateFocusCamera(1f);
            Refresh();FlushVisualRefresh();initializationComplete=true;
            if(enterSlotAfterReload){enterSlotAfterReload=false;mobilePage=0;ClearPointer();}
        }
        Material Mat(Color color)
        {
            if(materials.TryGetValue(color,out Material m)) return m;
            if(cachedMarketShader==null){cachedMarketShader=Shader.Find("Standard");if(cachedMarketShader==null)cachedMarketShader=Shader.Find("Universal Render Pipeline/Lit");if(cachedMarketShader==null)cachedMarketShader=Shader.Find("Diffuse");}
            m = new Material(cachedMarketShader); m.color = color;
            if(m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness",.24f);
            if(m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness",.24f);
            materials.Add(color,m); return m;
        }
        Transform Shape(string name, PrimitiveType type, Vector3 pos, Vector3 scale, Color c, Transform parent = null)
        {
            if(parent==null)parent=primaryCapture;
            GameObject g = new GameObject(name);
            g.AddComponent<MeshFilter>().sharedMesh=SharedPrimitive(type);
            g.AddComponent<MeshRenderer>();
            if(parent != null) g.transform.SetParent(parent,false);
            g.transform.localPosition = pos; g.transform.localScale = scale;
            var renderer=g.GetComponent<Renderer>();renderer.sharedMaterial=FixtureFinish(name,c);RegisterArchitecture(name,renderer);RegisterSeasonSurface(name,renderer);
            if(type==PrimitiveType.Cube&&scale.y<=.08f)renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return g.transform;
        }
        Transform Root(string n, Vector3 p)
        { var g = new GameObject(n); g.transform.position = p; return g.transform; }
        void Box(string n, Vector3 p, Vector3 s, Color c, Transform parent = null) { Shape(n,PrimitiveType.Cube,p,s,c,parent); }
        Transform Tomato(Vector3 p, float size, Transform parent = null)
        {
            var t=Shape("Domates",PrimitiveType.Sphere,p,new Vector3(size,size*.87f,size),new Color(.86f,.20f,.13f),parent);
            var leaf=Shape("Yaprak",PrimitiveType.Sphere,new Vector3(0,.49f,0),new Vector3(.56f,.085f,.20f),green,t);
            leaf.localRotation=Quaternion.Euler(0,30,0);
            leaf=Shape("Yaprak",PrimitiveType.Sphere,new Vector3(0,.49f,0),new Vector3(.56f,.085f,.20f),green,t);
            leaf.localRotation=Quaternion.Euler(0,120,0);
            return t;
        }
        Transform Person(string n, Vector3 p, Color shirt)
        {
            var r=Root(n,p); Color skin=n=="Müşteri"?CustomerSkin():new Color(.91f,.69f,.49f), pants=new Color(.19f,.29f,.39f);
            Shape("Gövde",PrimitiveType.Capsule,new Vector3(0,.75f,0),new Vector3(.67f,.42f,.51f),shirt,r);
            Shape("Kafa",PrimitiveType.Sphere,new Vector3(0,1.34f,0),new Vector3(.73f,.70f,.66f),skin,r);
            Shape("Saç",PrimitiveType.Sphere,new Vector3(0,1.51f,-.055f),new Vector3(.74f,.38f,.68f),n=="Müşteri"?CustomerHair():dark,r);
            for(int i=-1;i<=1;i+=2){
                string side=i<0?"L":"R";
                var leg=new GameObject("Leg"+side).transform;leg.SetParent(r,false);leg.localPosition=new Vector3(i*.17f,.42f,0);
                Shape("Pantolon",PrimitiveType.Capsule,new Vector3(0,-.12f,0),new Vector3(.23f,.23f,.25f),pants,leg);
                Shape("Ayakkabı",PrimitiveType.Sphere,new Vector3(0,-.34f,.06f),new Vector3(.26f,.17f,.39f),dark,leg);
                var arm=new GameObject("Arm"+side).transform;arm.SetParent(r,false);arm.localPosition=new Vector3(i*.39f,.91f,0);
                Shape("Kol",PrimitiveType.Capsule,new Vector3(0,-.13f,0),new Vector3(.21f,.22f,.21f),shirt,arm);
                Shape("El",PrimitiveType.Sphere,new Vector3(0,-.34f,0),Vector3.one*.19f,skin,arm);
                Shape("Göz",PrimitiveType.Sphere,new Vector3(i*.13f,1.36f,.315f),new Vector3(.074f,.095f,.045f),dark,r);
            }
            if(n=="Oyuncu"){
                RoundBox("Önlük",new Vector3(0,.72f,.245f),new Vector3(.43f,.48f,.075f),cream,r);
                RoundBox("Cep",new Vector3(0,.58f,.292f),new Vector3(.24f,.16f,.035f),teal,r);
            }
            PersonVisuals(n,r,shirt,skin);
            PremiumPerson(n,r,shirt,skin);
            NextPerson(n,r,shirt,skin);
            BuildCharacterDetails(n,r,shirt,skin);RevolutionPerson(n,r,shirt);ArticulateCharacter(r,shirt,skin,pants);CaptureCharacterClothing(r);
            if(n=="Oyuncu")BuildPlayerLook(r);
            return r;
        }
        void Animate(Transform r, bool moving, ref float clock, float dt)
        {
            if(r==null)return;
            AnimatePremium(r,moving,ref clock,dt);
        }
        void PlantPot(Vector3 p)
        {
            Box("Saksı",p+Vector3.up*.21f,new Vector3(.60f,.42f,.60f),wood);
            for(int j=0;j<5;j++){
                float a=j*1.2566f;
                var leaf=Shape("Süs bitkisi",PrimitiveType.Sphere,p+new Vector3(Mathf.Cos(a)*.19f,.69f,Mathf.Sin(a)*.19f),new Vector3(.30f,.65f,.26f),j%2==0?green:teal);
                leaf.rotation=Quaternion.Euler(18,j*72,24);
            }
        }
        void BuildWorld()
        {
            Color floor=ModernFloor, tileA=ModernTileA, tileB=ModernTileB;
            Color wall=ModernWall, mint=ModernTrim, amber=new Color(.81f,.65f,.38f);
            RenderSettings.ambientLight=new Color(.46f,.48f,.50f);RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
            cam=new GameObject("Market Camera").AddComponent<Camera>();cam.tag="MainCamera";cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.54f,.73f,.66f);
            cam.orthographic=true;cam.transform.position=new Vector3(8,15,-18);cam.transform.LookAt(new Vector3(0,0,-.15f));FitCamera();
            var l=new GameObject("Sun").AddComponent<Light>();l.type=LightType.Directional;l.intensity=.93f;l.transform.rotation=Quaternion.Euler(48,-35,0);l.shadows=LightShadows.Soft;LightingVisuals(l);marketSun=l;
            Box("Market platformu",new Vector3(0,-.40f,0),new Vector3(14.55f,.5f,13.85f),wall);
            Box("Zemin",new Vector3(0,-.16f,0),new Vector3(14,.30f,13.4f),floor);
            BuildTileGrid("Karo",-6*1.06f,-6*1.02f,13,13,1.06f,1.02f,1.035f,.995f,tileA,tileB);
            Box("Arka duvar",new Vector3(0,.65f,6.65f),new Vector3(14,1.3f,.30f),wall);
            Box("Duvar şeridi",new Vector3(0,1.3f,6.65f),new Vector3(14,.16f,.38f),mint);
            entranceRoot=Root("Taşınabilir market girişi",Vector3.zero);
            for(int i=-1;i<=1;i+=2){
                if(i<0){Box("Yan duvar",new Vector3(i*7,.29f,0),new Vector3(.24f,.58f,13.4f),wall);Box("Yan üst şerit",new Vector3(i*7,.61f,0),new Vector3(.31f,.10f,13.4f),mint);}
                else {rightWall=Root("Sağ duvar",Vector3.zero);Box("Yan duvar",new Vector3(7,.29f,0),new Vector3(.24f,.58f,13.4f),wall,rightWall);Box("Yan üst şerit",new Vector3(7,.61f,0),new Vector3(.31f,.10f,13.4f),mint,rightWall);}
                Box("Giriş direği",new Vector3(i*1.55f,.72f,-6.2f),new Vector3(.30f,1.44f,.30f),teal,entranceRoot);
                PlantPot(new Vector3(i*6.2f,0,5.6f));
                PlantPot(new Vector3(i*6.2f,0,-5.7f));
            }
            Box("Giriş matı",new Vector3(0,.035f,-5.7f),new Vector3(2.65f,.045f,1.1f),teal,entranceRoot);
            for(int i=-3;i<=3;i++)Box("Mat çizgi",new Vector3(i*.34f,.06f,-5.7f),new Vector3(.035f,.015f,.92f),mint,entranceRoot);
            CaptureFixture(0,true);
            RoundBox("Tarla tabanı",Farm+Vector3.up*.15f,new Vector3(2.42f,.30f,2.06f),wood);
            Box("Toprak",Farm+Vector3.up*.31f,new Vector3(2.15f,.13f,1.80f),new Color(.39f,.23f,.13f));
            for(int i=-1;i<=1;i+=2){Box("Tarla çerçeve",Farm+new Vector3(i*1.15f,.34f,0),new Vector3(.14f,.22f,2.04f),amber);Box("Tarla çerçeve",Farm+new Vector3(0,.34f,i*.96f),new Vector3(2.35f,.22f,.14f),amber);}
            for(int i=0;i<6;i++){
                var p=Farm+new Vector3((i%3-1)*.65f,.61f,(i/3-.5f)*.75f);
                Shape("Fide",PrimitiveType.Sphere,p-Vector3.up*.17f,new Vector3(.53f,.25f,.53f),green);
                crops.Add(Tomato(p,.42f));
            }
            EndFixtureCapture();
            CaptureFixture(0,false);
            RoundBox("Raf altı",Shelf+Vector3.up*.38f,new Vector3(1.65f,.76f,.9f),ModernOak);
            Box("Raf tabela",Shelf+new Vector3(0,.49f,-.48f),new Vector3(1.38f,.26f,.06f),teal);
            RoundBox("Raf tabla",Shelf+Vector3.up*.80f,new Vector3(1.85f,.15f,1.15f),ModernCounter);
            RoundBox("Raf arka",Shelf+new Vector3(0,1.05f,.53f),new Vector3(1.85f,.55f,.13f),teal);
            for(int i=-1;i<=1;i+=2)Box("Raf yan",Shelf+new Vector3(i*.86f,1.03f,0),new Vector3(.12f,.42f,1.10f),mint);
            for(int i=0;i<ShelfCapacity;i++)display.Add(Tomato(Shelf+new Vector3((i%4-1.5f)*.39f,1.03f,(i/4-.5f)*.45f),.34f));
            EndFixtureCapture();
            tillRoot=Root("Taşınabilir kasa grubu",Vector3.zero);primaryCapture=tillRoot;
            RoundBox("Kasa",Till+Vector3.up*.48f,new Vector3(1.55f,.96f,1.45f),ModernTrim);
            Box("Kasa ön panel",Till+new Vector3(0,.52f,-.74f),new Vector3(1.34f,.57f,.06f),new Color(.73f,.80f,.76f));
            RoundBox("Tezgah",Till+Vector3.up*1.02f,new Vector3(1.65f,.15f,1.55f),ModernCounter);
            RoundBox("POS",Till+new Vector3(.25f,1.22f,.17f),new Vector3(.55f,.27f,.42f),dark);
            Box("POS ekran",Till+new Vector3(.25f,1.38f,.17f),new Vector3(.37f,.04f,.25f),green);
            RoundBox("Barkod okuyucu",Till+new Vector3(-.34f,1.12f,-.17f),new Vector3(.40f,.08f,.36f),dark);
            for(int i=0;i<MaxCustomers;i++){
                primaryCapture=tillRoot;
                Box("Kasa kuyruk işareti",CheckoutPosition(i)+Vector3.up*.030f,new Vector3(.48f,.012f,.075f),amber);
                EndFixtureCapture();
                Box("Raf kuyruk işareti",ShelfPosition(i)+Vector3.up*.030f,new Vector3(.48f,.012f,.075f),mint);
            }
            BaseVisuals(); NextCheckout(); PremiumZone(-7f,7f,teal);BuildInteriorFacilities();
            player=Person("Oyuncu",new Vector3(0,0,-.6f),teal);
            for(int i=0;i<11;i++)carried.Add(Tomato(new Vector3(0,.40f+(i/2)*.24f,-.40f-(i%2)*.25f),.26f,player));
        }
        void FitCamera(){if(cam==null||(focusCamera&&player!=null))return;int region=megaLevel>0?4+megaLevel:factoryOpen?4:businessWing?3:production?2:expanded?1:0;if(region==cameraRegion && Mathf.Abs(cam.aspect-cameraAspect)<.0001f)return;cameraRegion=region;cameraAspect=cam.aspect;float center=megaLevel>0?28f+10.5f*megaLevel:factoryOpen?28f:businessWing?17.5f:production?7f:expanded?3.5f:0f;cam.transform.position=new Vector3(8+center,15,-18);cam.transform.LookAt(new Vector3(center,0,-.15f));cam.orthographicSize=Mathf.Max(megaLevel>0?24f+7f*megaLevel:factoryOpen?24f:businessWing?17.0f:production?11.2f:expanded?9.5f:7.7f,(megaLevel>0?42f+12f*megaLevel:factoryOpen?42f:businessWing?30f:production?18f:expanded?14f:9.3f)/Mathf.Max(.1f,cam.aspect))*1.12f;}
        bool visualRefreshPending;
        int refreshRequests,refreshFlushes,routeSearches;
        void Refresh(){visualRefreshPending=true;refreshRequests++;}
        void LateUpdate(){if(visualRefreshPending)FlushVisualRefresh();}
        void FlushVisualRefresh()
        {
            visualRefreshPending=false;refreshFlushes++;
            for(int i=0;i<crops.Count;i++) SetVisible(crops[i],i<ready);
            for(int i=0;i<display.Count;i++) SetVisible(display[i],i<stock);
            for(int i=0;i<carried.Count;i++) SetVisible(carried[i],i<bag);
            RefreshExpansion();
            for(int i=0;i<workerGoods.Count;i++)SetVisible(workerGoods[i],i<workerBag);
            RefreshSecondGoods();RefreshThirdGoods();
        }
        bool CanStartDrag(Vector2 p){
            if(depotView)return false;
            Rect safe=MobileSafe();float scale=MobileScale(),w=safe.width/scale,h=safe.height/scale;
            Vector2 gui=new Vector2((p.x-safe.x)/scale,(safe.yMax-p.y)/scale);
            // The read-only HUD is not a movement surface.
            if(new Rect(14,14,205,76).Contains(gui)||new Rect(w-243,14,229,76).Contains(gui))return false;
            if(!cityMode&&insideBranch<0&&new Rect(14,96,205,32).Contains(gui))return false;
            if(insideBranch>=0)return mobilePage==0&&!branchLocalPanel&&safe.Contains(p)&&!new Rect(w*.5f-220,14,440,48).Contains(gui)&&!new Rect(w-243,96,229,91).Contains(gui)&&!new Rect(w-285,h-79,271,63).Contains(gui);
            if(cityMode)return mobilePage==0&&!cityBranchPanel&&safe.Contains(p)&&!(!vehicleDriving&&cityWaypoint>=0&&new Rect(w*.5f-210,72,420,60).Contains(gui))&&!new Rect(14,96,205,vehicleDriving?42:92).Contains(gui)&&!new Rect(w*.5f-220,14,440,48).Contains(gui)&&!new Rect(w-243,96,229,(vehicleDriving?402:VehicleNear?135:42)).Contains(gui)&&!new Rect(w-285,h-79,271,63).Contains(gui);
            return mobilePage==0&&!buildMode&&!businessPanel&&safe.Contains(p)&&!(!showManagement&&new Rect(14,134,205,42).Contains(gui))&&!(tutorialEnabled&&tutorialStep<3&&!showManagement&&new Rect(w*.5f-Mathf.Min(400,w-460)*.5f,68,Mathf.Min(400,w-460),72).Contains(gui))&&!new Rect(w*.5f-240,14,480,46).Contains(gui) && !(showManagement&&new Rect(w-243,96,229,280).Contains(gui)) && !(showManagement&&new Rect(14,134,205,237).Contains(gui)) && !(showManagement&&level<3&&new Rect(w-285,h-79,271,63).Contains(gui)) && !(!showManagement&&MarketDepartmentCount>1&&MarketDepartmentRect(w,h).Contains(gui));
        }
        static float StickResponse(float magnitude){
            const float dead=.10f;
            float t=Mathf.Clamp01((magnitude-dead)/(1f-dead));
            return Mathf.Lerp(t,t*t,.22f);
        }
        Vector2 PointerStick(Vector2 p){
            float radius=Mathf.Max(12f,68f*MobileScale()/joystickSensitivity);
            Vector2 raw=(p-origin)/radius;
            return raw.sqrMagnitude<.000001f?Vector2.zero:raw.normalized*StickResponse(raw.magnitude);
        }
        Vector2 ReadInput()
        {
            Vector2 key = Vector2.zero;
#if ENABLE_LEGACY_INPUT_MANAGER
            key = new Vector2((Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0),(Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)?1:0)-(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)?1:0));
            if(Input.touchCount>0) {
                bool found=false;
                for(int i=0;i<Input.touchCount;i++) {
                    Touch t=Input.GetTouch(i);
                    if(t.phase==TouchPhase.Began && touchId<0 && CanStartDrag(t.position)) {touchId=t.fingerId;origin=t.position;dragging=true;}
                    if(t.fingerId!=touchId) continue;
                    found=true;
                    if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled) {touchId=-1;dragging=false;stick=Vector2.zero;}
                    else stick=PointerStick(t.position);
                }
                if(!found){touchId=-1;dragging=false;stick=Vector2.zero;}
            } else {
                if(touchId>=0) {touchId=-1;dragging=false;stick=Vector2.zero;}
                if(Input.GetMouseButtonDown(0) && CanStartDrag(Input.mousePosition)) {origin=Input.mousePosition;dragging=true;}
                if(!Input.GetMouseButton(0)) {dragging=false;stick=Vector2.zero;}
                else if(dragging) stick=PointerStick(Input.mousePosition);
            }
#endif
            return key.sqrMagnitude>0?Vector2.ClampMagnitude(key,1):stick;
        }
        bool Blocked(Vector3 p)
        {
            return EntranceBlocked(p)||ConstructionBlocked(p)||ExpansionBlocked(p)||FacilityBlocked(p)||InBox(p,Farm,FixtureHalfAt(0,true).x,FixtureHalfAt(0,true).y)||InBox(p,Shelf,FixtureHalfAt(0,false).x,FixtureHalfAt(0,false).y)||InBox(p,Till,TillHalf(tillTurn).x,TillHalf(tillTurn).y)
                ||(Mathf.Abs(Mathf.Abs(p.x)-6.2f)<.58f&&(Mathf.Abs(p.z-5.6f)<.58f||Mathf.Abs(p.z+5.7f)<.58f));
        }
        static bool InBox(Vector3 p,Vector3 c,float x,float z) {return Mathf.Abs(p.x-c.x)<x && Mathf.Abs(p.z-c.z)<z;}
        // Carry upgrades now improve manual handling, without bypassing inventory limits.
        static int ManualBatchSize(int upgrade)=>1+Mathf.Clamp(upgrade,0,3);
        static int ManualTransferAmount(int upgrade,int available,int room)=>Mathf.Max(0,Mathf.Min(ManualBatchSize(upgrade),Mathf.Min(available,room)));
        static float ManualTransferDelay(int quantity)=>.25f+Mathf.Max(0,quantity-1)*.12f;
        bool ManualCollect(int id){
            if(actionTimer>0||!IsUnlocked(id))return false;
            int quantity=ManualTransferAmount(level,ReadyCount(id),Capacity+level*2-TotalBag);
            if(quantity<=0)return false;
            ChangeReady(id,-quantity);ChangeBag(id,quantity);actionTimer=ManualTransferDelay(quantity);
            message=ProductName(id)+" • +"+quantity+" çantaya";Refresh();QueueCheckpoint();return true;
        }
        bool ManualFill(int id){
            if(actionTimer>0||!IsUnlocked(id))return false;
            int quantity=ManualTransferAmount(level,BagCount(id),ShelfCapacity-StockCount(id));
            if(quantity<=0)return false;
            ChangeBag(id,-quantity);ChangeStock(id,quantity);actionTimer=ManualTransferDelay(quantity);
            message=ProductName(id)+" • +"+quantity+" rafa";Refresh();QueueCheckpoint();return true;
        }
        void Update()
        {
            TickAudioRevolution(Mathf.Min(Time.unscaledDeltaTime,.1f));
            TickLookPreview(Mathf.Min(Time.unscaledDeltaTime,.1f));
            SamplePerformance();TickUltraGraphics();TickLifeVisual(Time.unscaledDeltaTime);
            if(mobileReady&&pendingCheckpoint&&Time.unscaledTime>=checkpointAt)Save();
            if(!TickMobile())return;
            if(buildMode){if(pendingCheckpoint&&Time.unscaledTime>=checkpointAt)Save();return;}
            if(businessPanel||cityBranchPanel||branchLocalPanel){ResetCityPointer();if(pendingCheckpoint&&Time.unscaledTime>=checkpointAt)Save();return;}
            float dt=Mathf.Min(Time.deltaTime,.10f); if(!cityMode&&!depotView)FitCamera();
            Vector2 input=businessPanel||depotView?Vector2.zero:ReadInput(); Vector3 right=cam.transform.right;right.y=0;right.Normalize();Vector3 forward=Vector3.Cross(right,Vector3.up);Vector3 move=right*input.x+forward*input.y; Vector3 p=player.position; Vector3 delta=move*(3.25f+.45f*level)*dt;
            if(cityMode&&insideBranch<0&&vehicleDriving){MoveVehicle(move,dt);p=player.position;visualMove=0;UpdateCityCamera(dt);TickCityDiscovery();}
            else{
            Vector3 next=p+new Vector3(delta.x,0,0); if(insideBranch<0)next.x=Mathf.Clamp(next.x,cityMode?CityMinX:-6.55f,cityMode?CityMaxX:MarketMaxX); if(!(insideBranch>=0?BranchBlocked(next):cityMode?CityBlocked(next):Blocked(next)))p=next;
            next=p+new Vector3(0,0,delta.z);if(insideBranch<0)next.z=Mathf.Clamp(next.z,cityMode?CityMinZ:-6.15f,cityMode?CityMaxZ:6.15f);if(!(insideBranch>=0?BranchBlocked(next):cityMode?CityBlocked(next):Blocked(next)))p=next;
            visualMove=Mathf.Clamp01((p-player.position).magnitude/Mathf.Max(.001f,(3.25f+.45f*level)*dt));Animate(player,(p-player.position).sqrMagnitude>0.000001f,ref playerWalk,dt);player.position=p;if(insideBranch>=0)UpdateBranchCamera();else if(cityMode){UpdateCityCamera(dt);TickCityDiscovery();}else if(depotView)UpdateDepotCamera();else UpdateFocusCamera(dt);if(move.sqrMagnitude>.015f) player.rotation=Quaternion.Slerp(player.rotation,Quaternion.LookRotation(move),dt*14);
            }
            TickLivingCity(dt);
            int bagBefore=TotalBag;
            growTimer+=dt; if(growTimer>=2.0f) {growTimer=0;if(ready<6){ready++;Refresh();}}
            actionTimer-=dt;
            if(actionTimer<=0){
                if(Vector3.Distance(p,Farm)<1.9f && ready>0 && TotalBag<Capacity+level*2){ManualCollect(0);}
                else if(Vector3.Distance(p,Shelf)<1.8f && bag>0 && stock<ShelfCapacity){ManualFill(0);}
            }
            TickExpansion(dt,p);TickConstruction(p);
            TickSmart(dt,p); TickRewards(dt); TickBusiness(dt,p); TickStaffPro(dt,p); TickWorkers(dt); TickInterior(dt); TickCustomers(dt); TickCheckoutVisual(dt); TickFranchise(dt); TickEconomy(dt); TickIndustryVisual(dt);
            int bagAfter=TotalBag;if(bagAfter!=bagBefore){PlayCharacterAction(player,bagAfter>bagBefore?1:2);ActionAudio(bagAfter>bagBefore?harvestTone:stockTone);}
            if(cashier!=null)AnimateMarketStaff(cashier,cashier.position,3,0,1,1f,checkoutQueue.Count>0,ref cashierVisualClock,dt);
            saveTimer+=dt;if(saveTimer>=10||(pendingCheckpoint&&Time.unscaledTime>=checkpointAt)){Save();}
        }
        static Vector3 ShelfPosition(int i){return ShelfStop+new Vector3(-i*.90f,0,0);}
        Vector3 CheckoutPosition(int i)=>Till+TillRotation(tillTurn)*new Vector3(1.5f+i*.90f,0,0);
        static readonly Color[] CustomerShirts={new Color(.96f,.65f,.21f),new Color(.53f,.43f,.80f),new Color(.30f,.65f,.90f),new Color(.90f,.44f,.56f)};
        Customer NewCustomer(Vector3 pos)
        {
            var b=RentCustomer(pos,CustomerShirts);ConfigureBuyer(b);buyers.Add(b);return b;
        }
        void AddBuyerItem(Customer b,int slot){if(slot<0||slot>=b.basketCount||b.itemVisuals[slot]!=null)return;b.itemVisuals[slot]=Product(b.basket[slot],BuyerItemPosition(b,slot),.22f,b.body);}
        void TickCustomers(float dt)
        {
            tillTimer=Mathf.Max(0,tillTimer-dt);spawnTimer-=dt;
            if(spawnTimer<=0 && buyers.Count<MaxCustomers && DoorClear()){var b=NewCustomer(Door);SetupMarketingBuyer(b);shelfQueue.Add(b);spawnTimer=MarketDemandInterval();}
            // Oldest customer moves first, so queues advance in order.
            for(int i=0;i<buyers.Count;i++){
                var b=buyers[i];Vector3 before=b.body.position;
                switch(b.phase){
                    case 0: if(Walk(b.body,Junction,dt,b.speed))b.phase=1;break;
                    case 1: {
                        int q=shelfQueue.IndexOf(b);
                        if(q<0){if(!b.hasItem){b.phase=20;routeRecovery.Remove(b.body);}break;}
                        Vector3 target=ShelfPosition(q);float distance=(b.body.position-target).sqrMagnitude;
                        if(q!=b.queueSlot){b.queueSlot=q;b.queueDistance=distance;b.queueStall=0f;}
                        if(distance<b.queueDistance-.04f){b.queueDistance=distance;b.queueStall=0f;}
                        else b.queueStall+=dt;
                        // Waiting starts at the queue or after prolonged failure to approach it.
                        if(distance<1f||b.queueStall>=3f)b.wait+=dt;
                        if(b.wait>=b.patience+SecurityPatience){shelfQueue.Remove(b);b.phase=20;routeRecovery.Remove(b.body);lostCustomers=EmpireInt((long)lostCustomers+1);BuyerLostStats(b);message="Bir müşteri beklemekten vazgeçti.";QueueCheckpoint();break;}
                        if(q==0&&(b.body.position-ShelfPosition(q)).sqrMagnitude<1.0f&&YieldSpecialQueue(b,q))break;
                        if(Walk(b.body,target,dt,b.speed) && q==0 && CanFillBuyer(b)){
                            ReserveBuyerBasket(b);shelfQueue.Remove(b);
                            BeginBasketRoute(b);
                            Refresh();QueueCheckpoint();
                        }break;
                    }
                    case 10: b.phase=11;break;
                    case 11: if(Walk(b.body,ProductStop(b.product),dt,b.speed)){CollectBasketStop(b);b.phase=12;}break;
                    case 12: b.pickupPause=Mathf.Max(0f,b.pickupPause-dt);if(b.pickupPause<=0f)AdvanceBasketRoute(b);break;
                    case 13: if(!checkoutQueue.Contains(b))checkoutQueue.Add(b);b.phase=5;break;
                    case 3: case 4: b.phase=5;break;
                    case 5: {
                        int q=checkoutQueue.IndexOf(b);
                        if(q<0&&b.hasItem){checkoutQueue.Add(b);q=checkoutQueue.Count-1;}
                        if(q>=0){
                            float distance=(b.body.position-CheckoutPosition(q)).sqrMagnitude;
                            if(q!=b.checkoutSlot){b.checkoutSlot=q;b.checkoutApproachDistance=distance;b.checkoutApproachStall=0f;}
                            if(distance<b.checkoutApproachDistance-.04f){b.checkoutApproachDistance=distance;b.checkoutApproachStall=0f;}
                            else b.checkoutApproachStall+=dt;
                            if(CountCheckoutWait(distance,b.checkoutApproachStall))b.checkoutWait+=dt;
                        }
                        if(q>=0 && Walk(b.body,CheckoutPosition(q),dt,b.speed) && q==0 && tillTimer<=0 && b.hasItem && CanServeCheckout(b)){
                            bool self=UseSelfCheckout(b),staffed=CashierAvailable;
                            b.personalSatisfied=PersonalListComplete(b);int count=b.basketCount,paid=CompleteBasket(b);money=EmpireInt((long)money+paid);gross=EmpireInt((long)gross+paid);sales=EmpireInt((long)sales+1);BuyerSaleStats(b,count,paid);checkoutQueue.Remove(b);b.phase=7;tillTimer=(self ? .72f:staffed?Mathf.Max(.45f,1.05f-cashierLevel*.20f)/StaffSpeed(3):.55f)+.12f*(count-1);if(self)RegisterSelfCheckout();else if(!staffed)actionTimer=.55f;
                            StartCheckoutVisual(self,tillTimer,count);
                            message=$"{(self?"Oto kasa":BuyerNames[b.profile])} • {count} ürün satıldı! +{paid+BuyerTip(b,paid)} ₺";SaleEffect(b.body.position,paid+BuyerTip(b,paid));PlayCharacterAction(self?b.body:staffed?cashier:player,3);SmartSound(true);Save();
                        }break;
                    }
                    case 20: case 21: case 7: case 8: b.phase=9;break;
                    case 9: if(Walk(b.body,Door,dt,b.speed)){ReturnCustomer(b);buyers.RemoveAt(i--);continue;}break;
                }
                AnimateMarketBuyer(b,before,dt);
            }
        }
        bool Walk(Transform body,Vector3 dest,float dt,float speed)
        {
            if(body==null)return false;
            Vector3 from=body.position,dir=dest-from;
            if(dir.sqrMagnitude<.015f&&RoutePointClear(dest)){body.position=dest;routeRecovery.Remove(body);return true;}
            Vector3 next=StableWalkStep(body,dest,speed*dt,dt),heading=next-from;heading.y=0;
            if(heading.sqrMagnitude>.000001f)body.rotation=Quaternion.Slerp(body.rotation,Quaternion.LookRotation(heading),1f-Mathf.Exp(-dt*12f));
            body.position=next;return false;
        }
        void CreateRestocker(){
            stockWorker=Person("Raf görevlisi",SafeMarketSpawn(FarmWork),new Color(.16f,.42f,.76f));
            BuildWorkerGoods();
            workerPhase=workerBag>0?3:0;Refresh();
        }
        void CreateCashier(){cashier=Person("Kasiyer",TillCashierPoint(Till,tillTurn),new Color(.47f,.29f,.67f));cashier.rotation=Quaternion.LookRotation(TillRotation(tillTurn)*Vector3.right);}
        void TickWorkers(float dt){int first=workerBag,second=secondBag;UpdateTaskAges(dt);TickMultiWorker(dt);TickSecondWorker(dt);TickThird(dt);if(first!=workerBag)PlayCharacterAction(stockWorker,workerBag>first?1:2);if(second!=secondBag)PlayCharacterAction(secondWorker,secondBag>second?1:2);}
        void Save(){
            if(skipMobileSave||!mobileReady||!initializationComplete||LanRunning)return;
            pendingCheckpoint=false;saveTimer=0;
            double saveStarted=Time.realtimeSinceStartupAsDouble;
            try{
            PlayerPrefs.SetInt("MM.ready0",ready);PlayerPrefs.SetInt("MM.money",money);PlayerPrefs.SetInt("MM.sales",sales);PlayerPrefs.SetInt("MM.level",level);PlayerPrefs.SetInt("MM.stock",stock);PlayerPrefs.SetInt("MM.bag",bag);
            PlayerPrefs.SetInt("MM.restocker",restockerHired?1:0);PlayerPrefs.SetInt("MM.cashier",cashierHired?1:0);PlayerPrefs.SetInt("MM.workerBag",workerBag);
            SavePendingBaskets();SaveExpansion();SaveWorkerProduct();SaveSmart();SaveBusiness();SaveStaff();SaveStaffPro();SaveInterior();SaveRewards();SaveEconomy();SaveCareerContent();SaveBranchMetrics();SaveServiceReport();SaveConstruction();SavePrimaryLayout();SaveDecoration();SaveFranchise();SaveCity();SaveMobileProgress();PlayerPrefs.Save();saveWarning=false;TryMarketBackup();
            }catch(System.Exception ex){saveWarning=true;pendingCheckpoint=true;checkpointAt=Time.unscaledTime+3f;Debug.LogError("Mini Market save failed: "+ex.Message);}
            finally{lastSaveMilliseconds=(float)((Time.realtimeSinceStartupAsDouble-saveStarted)*1000.0);}
        }
        void OnApplicationPause(bool paused){if(!mobileReady)return;AudioBackground(paused);if(paused){if(mobilePage==0)OpenPause();else Save();if(musicSource!=null)musicSource.Pause();}else if(musicSource!=null)musicSource.UnPause();}
        void OnApplicationQuit(){Save();}
        void OnDisable(){if(player!=null)Save();}
        Texture2D Rounded(Color c,int radius=9)
        {
            const int size=40;var t=new Texture2D(size,size,TextureFormat.RGBA32,false);t.hideFlags=HideFlags.HideAndDontSave;t.wrapMode=TextureWrapMode.Clamp;t.filterMode=FilterMode.Bilinear;
            Color[] pixels=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                float dx=Mathf.Max(Mathf.Max(radius-x,x-(size-1-radius)),0),dy=Mathf.Max(Mathf.Max(radius-y,y-(size-1-radius)),0);
                Color k=c;k.a*=Mathf.Clamp01(radius+.5f-Mathf.Sqrt(dx*dx+dy*dy));pixels[y*size+x]=k;
            }t.SetPixels(pixels);t.Apply();return t;
        }
        GUIStyle Surface(Texture2D t){return new GUIStyle{normal={background=t},border=new RectOffset(12,12,12,12)};}
        void Styles()
        {
            if(heading!=null)return;
            panelTex=Rounded(new Color(.065f,.105f,.13f,.99f),12);buttonTex=Rounded(new Color(.065f,.43f,.32f,1),12);markerTex=Rounded(new Color(.09f,.18f,.20f,.96f),10);stickTex=Rounded(new Color(.08f,.15f,.20f,.54f),19);knobTex=Rounded(new Color(.88f,.98f,.94f,.94f),19);
            heading=new GUIStyle(GUI.skin.label){fontSize=20,wordWrap=false,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleLeft};heading.normal.textColor=Color.white;
            small=new GUIStyle(heading){fontSize=15,fontStyle=FontStyle.Normal};small.normal.textColor=new Color(.82f,.89f,.92f);
            value=new GUIStyle(heading){fontSize=26};value.normal.textColor=new Color(.98f,.84f,.48f);
            panel=Surface(panelTex);btn=Surface(buttonTex);btn.fontSize=16;btn.fontStyle=FontStyle.Bold;btn.alignment=TextAnchor.MiddleCenter;btn.normal.textColor=Color.white;btn.hover.background=buttonTex;btn.hover.textColor=Color.white;btn.active.background=markerTex;btn.active.textColor=Color.white;
            marker=Surface(markerTex);marker.fontSize=14;marker.fontStyle=FontStyle.Bold;marker.alignment=TextAnchor.MiddleCenter;marker.normal.textColor=Color.white;
            tip=new GUIStyle(small){alignment=TextAnchor.MiddleCenter,wordWrap=true,fontSize=17};
            gain=new GUIStyle(value){alignment=TextAnchor.MiddleCenter,fontSize=23};
            SetupPremiumUI();
        }
        readonly GUIContent worldLabelContent=new GUIContent();
        Rect labelSafe;
        float labelWidth,labelHeight;
        void LabelAt(Vector3 pos,string label,float scale){
            if(Event.current.type!=EventType.Repaint)return;
            // Normal play shows only nearby interactions; other views keep their labels.
            if(!cityMode&&!depotView&&!buildMode&&insideBranch<0&&!showManagement&&player!=null){
                Vector3 delta=pos-player.position;delta.y=0f;
                if(delta.sqrMagnitude>36f||usedLabels.Count>=5)return;
            }
            Vector3 s=cam.WorldToScreenPoint(pos);if(s.z<=0)return;
            float cx=(s.x-labelSafe.x)/scale,y=(labelSafe.yMax-s.y)/scale-14;
            // Reject offscreen anchors before measuring text or checking overlaps.
            if(cx<36||cx>labelWidth-36||y<66||y+28>labelHeight-80)return;
            worldLabelContent.text=label;
            float width=Mathf.Clamp(marker.CalcSize(worldLabelContent).x+20,72,210),x=cx-width*.5f;
            if(x<0||x+width>labelWidth)return;
            if(x<219&&y<(showManagement?371:128))return;
            if(new Rect(labelWidth*.5f-240,14,480,46).Overlaps(new Rect(x,y,width,28)))return;
            if(x+width>labelWidth-243&&y<(showManagement?376:90))return;
            Rect rect=new Rect(x,y,width,28);
            foreach(var used in usedLabels)if(used.Overlaps(rect))return;
            usedLabels.Add(rect);
            // Passive rendering avoids adding GUI control IDs only on repaint.
            marker.Draw(rect,worldLabelContent,false,false,false,false);
        }
        void OnGUI()
        {
            if(cam==null)return;Styles();usedLabels.Clear();float scale=MobileScale();Rect safe=MobileSafe();float w=safe.width/scale,h=safe.height/scale;labelSafe=safe;labelWidth=w;labelHeight=h;Matrix4x4 old=GUI.matrix;GUI.matrix=Matrix4x4.TRS(new Vector3(safe.x,Screen.height-safe.yMax,0),Quaternion.identity,new Vector3(scale,scale,1));
            if(mobilePage!=0){MobileMenu(w,h);GUI.matrix=old;return;}
            if(depotView){DepotViewGUI(w,h,scale);GUI.matrix=old;return;}
            if(insideBranch>=0){BranchInteriorGUI(w,h,scale,safe);GUI.matrix=old;return;}
            if(cityMode){CityGUI(w,h,scale,safe);GUI.matrix=old;return;}
            if(buildMode){ConstructionGUI(w,h,scale,safe);GUI.matrix=old;return;}
            PremiumHUD(w,h);
            if(businessPanel){BusinessGUI(w,h);GUI.matrix=old;return;}
            LabelAt(Farm+Vector3.up*1.12f,$"TARLA {ready}/6",scale);LabelAt(Shelf+Vector3.up*1.55f,$"DOMATES {stock}/8",scale);LabelAt(Till+Vector3.up*1.9f,checkoutQueue.Count>0?$"KASA • {checkoutQueue.Count}":"KASA",scale);
            if(shelfQueue.Count>0&&!AvailableProduct())LabelAt(shelfQueue[0].body.position+Vector3.up*1.85f,"Ürün bekliyor",scale);
            DrawCustomerHUD();
            PremiumGUI(w,h);
            if(mobilePage!=0){MobileMenu(w,h);GUI.matrix=old;return;}
            if(businessPanel){BusinessGUI(w,h);GUI.matrix=old;return;}
            if(!showManagement&&GUI.Button(new Rect(14,134,205,42),"ŞEHRE GİT",secondaryButton)){EnterCity();GUI.matrix=old;return;}
            if(showManagement&&!businessPanel){
            GUI.enabled=!restockerHired&&money>=RestockerCost;
            if(GUI.Button(new Rect(w-243,96,229,44),restockerHired?"RAF GÖREVLİSİ ✓":$"RAF GÖREVLİSİ  {RestockerCost} ₺",btn)){Spend(RestockerCost);restockerHired=true;CreateRestocker();message="Raf görevlisi işe alındı!";Save();}
            GUI.enabled=!cashierHired&&money>=CashierCost;
            if(GUI.Button(new Rect(w-243,146,229,44),cashierHired?"KASİYER ✓":$"KASİYER  {CashierCost} ₺",btn)){Spend(CashierCost);cashierHired=true;CreateCashier();message="Kasiyer işe alındı!";Save();}
            GUI.enabled=true;
            }
            ExpansionGUI(w,h,scale);
            SmartGUI(w,h,scale);
            BusinessLabels(scale);ConstructionLabels(scale);
            CustomerWorldLabels(scale);ServiceLabels(scale);InteriorLabels(scale);
            Vector2 o=dragging?new Vector2((origin.x-safe.x)/scale,(safe.yMax-origin.y)/scale):new Vector2(78,h-79);
            DrawPremiumStick(o);
            DrawStatusToast(w,h);
            if(!showManagement&&MarketDepartmentCount>1)DrawMarketDepartments(w,h);
            if(showManagement&&level<3){
                int cost=60*(level+1);GUI.enabled=!businessPanel&&money>=cost;
                if(GUI.Button(new Rect(w-285,h-79,271,63),$"HIZ + KAPASİTE  •  {cost} ₺",btn)){Spend(cost);level++;message="Geliştirme tamamlandı!";Save();}
                GUI.enabled=true;
            }
            foreach(var coin in saleCoins){
                Vector3 point=cam.WorldToScreenPoint(coin.start+Vector3.up*(1.7f+coin.age*1.6f));
                if(point.z<=0)continue;
                Color previous=GUI.color;GUI.color=new Color(previous.r,previous.g,previous.b,previous.a*Mathf.Clamp01((.85f-coin.age)/.25f));
                GUI.Label(new Rect((point.x-safe.x)/scale-65,(safe.yMax-point.y)/scale-16,130,32),coin.label,gain);GUI.color=previous;
            }
            TutorialGUI(w,h);
            GUI.matrix=old;
        }
        void OnDestroy(){DestroyBuildGrid();DestroyStudioPreview();DestroyLookStudio();DestroyLifeVisuals();DestroySaleEffects();DestroyUltraGraphics();DestroyPerformance();DestroyPremiumUI();DestroyWorldMeshes();if(roundedFurnitureMesh!=null)Destroy(roundedFurnitureMesh);DestroyAudioRevolution();DestroyMobileAudio();DestroyPolishAudio();DestroySmartAudio();foreach(var m in materials.Values)Destroy(m);foreach(var t in new[]{panelTex,buttonTex,markerTex,stickTex,knobTex})if(t!=null)Destroy(t);}
    }
}
