using UnityEngine;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        const int FactoryCost=600;
        bool factoryOpen,factoryAuto=true;
        int factoryLevel,warehouseLevel,stockPage;
        readonly int[] factoryInput=new int[ProductCount];
        readonly float[] factoryClock=new float[ProductCount];
        float factoryFeedClock;
        int factoryFeedCursor;
        readonly int[] factoryLineLevel=new int[ProductCount], factoryProduced=new int[ProductCount];
        readonly bool[] factoryLineAuto=new bool[ProductCount], factoryDispatch=new bool[ProductCount];
        bool factoryProPage;
        int factorySelected=10;
        float FactoryCycle(int id)=>(4.5f+(id-10)*.45f)/((1f+factoryLevel*.35f+factoryLineLevel[id]*.20f)*EmpireFactoryFactor);
        int FactoryIngredientValue(int id){int total=0;foreach(int ingredient in FactoryRecipes[id-10])total+=ProductPrice(ingredient);return total;}
        int FactoryLineCost(int id)=>120*(factoryLineLevel[id]+1);
        bool FactoryStaff=>restockerHired||specialistHired;
        static int FactoryDispatchAmount(int level,int ready,int shelf)=>Mathf.Max(0,Mathf.Min(1+Mathf.Clamp(level,0,3)/2,Mathf.Min(ready,ExtraCapacity-shelf)));
        bool TryFactoryDispatch(int id){
            if(!factoryDispatch[id]||!FactoryStaff)return false;
            int amount=FactoryDispatchAmount(factoryLineLevel[id],extraReady[id],StockCount(id));
            if(amount<=0)return false;
            extraReady[id]-=amount;ChangeStock(id,amount);Refresh();QueueCheckpoint();return true;
        }
        // Demand-based replenishment: count queued batches as future output.
        static int FactoryFeedTarget(int shelf,int ready,int queued,int waiting,int capacity){
            int target=8+Mathf.Clamp(waiting,0,6);
            return Mathf.Max(0,Mathf.Min(capacity-queued,target-shelf-ready-queued));
        }
        static int FactoryNeedPriority(int shelf,int ready,int queued,int waiting){
            return Mathf.Clamp(waiting,0,8)*5+(shelf==0?10:0)+Mathf.Max(0,8-shelf-ready-queued);
        }
        int FactoryNeed(int id)=>FactoryNeedPriority(StockCount(id),extraReady[id],factoryInput[id],supplyWaiting[id]);
        int FactoryFeedRoom(int id)=>FactoryFeedTarget(StockCount(id),extraReady[id],factoryInput[id],supplyWaiting[id],FactoryInputCapacity);
        int FeedFactoryBatch(int id){
            int count=0;
            while(count<FactoryInputCapacity&&FeedFactory(id,true))count++;
            if(count>0)QueueCheckpoint();
            return count;
        }
        string FactoryLineStatus(int id){
            if(extraReady[id]>=6)return "ÇIKIŞ DOLU";
            if(factoryInput[id]>0)return "ÜRETİM";
            if(FactoryFeedRoom(id)<=0)return "HEDEF DOLU";
            if(!FactoryStaff||!factoryAuto||!factoryLineAuto[id])return "MANUEL";
            foreach(int ingredient in FactoryRecipes[id-10]){
                int required=0;foreach(int other in FactoryRecipes[id-10])if(other==ingredient)required++;
                if(SupplyCount(ingredient)<required+2)return "HAMMADDE YOK";
            }
            return "TEDARİK BEKLİYOR";
        }
        // Recipes use stable product IDs. Each array entry is one consumed unit.
        static readonly int[][] FactoryRecipes={new[]{2},new[]{2,2},new[]{0,0},new[]{7},new[]{3,4}};
        int FactoryInputCapacity=>2+factoryLevel*2;
        int ReserveCapacity=>ReserveLimit+warehouseLevel*6+logisticsLevel*8;
        void LoadFactory(){
            factoryOpen=businessWing&&PlayerPrefs.GetInt("MM.factoryOpen",0)==1;
            factoryLevel=factoryOpen?Mathf.Clamp(PlayerPrefs.GetInt("MM.factoryLevel",0),0,3):0;
            warehouseLevel=warehouseOpen?Mathf.Clamp(PlayerPrefs.GetInt("MM.warehouseLevel",0),0,3):0;
            factoryAuto=PlayerPrefs.GetInt("MM.factoryAuto",1)==1;
            for(int id=10;id<LegacyProductCount;id++){
                factoryInput[id]=factoryOpen?Mathf.Clamp(PlayerPrefs.GetInt("MM.factoryInput"+id,0),0,FactoryInputCapacity):0;
                factoryLineLevel[id]=factoryOpen?Mathf.Clamp(PlayerPrefs.GetInt("MM.factoryLineLevel"+id,0),0,3):0;
                factoryProduced[id]=factoryOpen?Mathf.Max(0,PlayerPrefs.GetInt("MM.factoryProduced"+id,0)):0;
                factoryLineAuto[id]=!factoryOpen||PlayerPrefs.GetInt("MM.factoryLineAuto"+id,1)==1;
                factoryDispatch[id]=factoryOpen&&PlayerPrefs.GetInt("MM.factoryDispatch"+id,0)==1;
                factoryClock[id]=factoryOpen?Mathf.Clamp(PlayerPrefs.GetFloat("MM.factoryProgress"+id,0),0,FactoryCycle(id)):0;
                if(float.IsNaN(factoryClock[id])||factoryInput[id]==0)factoryClock[id]=0;
            }
        }
        void SaveFactory(){
            PlayerPrefs.SetInt("MM.factoryOpen",factoryOpen?1:0);
            PlayerPrefs.SetInt("MM.factoryLevel",factoryLevel);PlayerPrefs.SetInt("MM.warehouseLevel",warehouseLevel);
            PlayerPrefs.SetInt("MM.factoryAuto",factoryAuto?1:0);
            for(int id=10;id<LegacyProductCount;id++){
                PlayerPrefs.SetInt("MM.factoryInput"+id,factoryInput[id]);
                PlayerPrefs.SetInt("MM.factoryLineLevel"+id,factoryLineLevel[id]);
                PlayerPrefs.SetInt("MM.factoryProduced"+id,factoryProduced[id]);
                PlayerPrefs.SetInt("MM.factoryLineAuto"+id,factoryLineAuto[id]?1:0);
                PlayerPrefs.SetInt("MM.factoryDispatch"+id,factoryDispatch[id]?1:0);
                PlayerPrefs.SetFloat("MM.factoryProgress"+id,factoryClock[id]);
            }
        }
        Color FactoryColor(int id){
            switch(id){case 10:return new Color(.40f,.69f,.89f);case 11:return new Color(.96f,.78f,.23f);case 12:return coral;case 13:return new Color(.93f,.59f,.22f);default:return new Color(.66f,.43f,.24f);}
        }
        Transform FactoryProduct(int id,Vector3 pos,float size,Transform parent){
            Color c=FactoryColor(id);
            if(id==10||id==12){
                var jar=Shape(ProductName(id),PrimitiveType.Cylinder,pos,new Vector3(size*.80f,size*.48f,size*.80f),c,parent);
                Shape("Kapak",PrimitiveType.Cylinder,new Vector3(0,1.04f,0),new Vector3(1,.12f,1),ivory,jar);
                Box("Etiket",new Vector3(0,0,-.51f),new Vector3(.58f,.78f,.03f),id==10?ivory:brass,jar);return jar;
            }
            if(id==11){
                var pack=Shape("Tereyağı paketi",PrimitiveType.Cube,pos,new Vector3(size,size*.52f,size*.65f),c,parent);
                Box("Etiket",new Vector3(0,.52f,0),new Vector3(.78f,.05f,.72f),ivory,pack);return pack;
            }
            if(id==13){
                var cup=Shape("Mısır kutusu",PrimitiveType.Cube,pos,new Vector3(size*.72f,size*.92f,size*.72f),c,parent);
                for(int i=-1;i<=1;i++)Shape("Patlamış mısır",PrimitiveType.Sphere,new Vector3(i*.25f,.53f,0),new Vector3(.36f,.25f,.54f),ivory,cup);
                return cup;
            }
            var sandwich=Shape("Sandviç",PrimitiveType.Cube,pos,new Vector3(size,size*.53f,size*.75f),c,parent);
            Box("Peynir",new Vector3(0,.21f,0),new Vector3(1.02f,.14f,1.02f),brass,sandwich);
            Box("Yeşillik",new Vector3(0,0,0),new Vector3(1.02f,.12f,1.02f),green,sandwich);return sandwich;
        }
        readonly Renderer[] factoryPolishScreens=new Renderer[ProductCount];
        readonly int[] factoryPolishStates=new int[ProductCount];
        void UpdateFactoryScreen(int id){
            Renderer r=factoryPolishScreens[id];if(r==null)return;
            int state=extraReady[id]>=6?3:factoryInput[id]>0?2:1;
            if(factoryPolishStates[id]==state)return;
            factoryPolishStates[id]=state;
            r.sharedMaterial=Mat(state==3?brass:state==2?new Color(.30f,.84f,.57f):new Color(.47f,.56f,.62f));
        }
        // Visual-only machinery. Real stock, input and production clocks remain the source of truth.
        sealed class IndustryLine {
            public Transform root,fill,rotor,piston;
            public Transform[] belt;
            public Renderer lamp;
            public int lastState=-1;
            public float lastProgress=-1f;
        }
        readonly IndustryLine[] industryLines=new IndustryLine[ProductCount];
        float industryVisualClock;
        static int IndustryState(int input,int ready)=>ready>=6?2:input>0?1:0;
        static float IndustryProgress(float elapsed,float duration)=>Mathf.Clamp01(elapsed/Mathf.Max(.001f,duration));
        static float IndustryBeltX(float progress,int index)=>-.60f+Mathf.Repeat(progress*1.2f+index*.20f,1.20f);
        void BuildIndustryLine(int id,Vector3 position,Color accent){
            if(industryLines[id]!=null)return;
            var root=new GameObject("Üretim animasyon paneli").transform;
            if(primaryCapture!=null)root.SetParent(primaryCapture,false);
            root.localPosition=position;
            // Small enclosed conveyor display on the front of the existing machine.
            Box("Konveyör yuvası",new Vector3(0,.29f,-1.035f),new Vector3(1.48f,.19f,.15f),ink,root);
            Box("Konveyör rayı",new Vector3(0,.39f,-1.115f),new Vector3(1.44f,.035f,.055f),metal,root);
            Box("Konveyör alt rayı",new Vector3(0,.19f,-1.115f),new Vector3(1.44f,.035f,.055f),metal,root);
            var line=new IndustryLine{root=root,belt=new Transform[6]};
            for(int j=0;j<line.belt.Length;j++)
                line.belt[j]=Shape("Konveyör paleti",PrimitiveType.Cube,new Vector3(IndustryBeltX(0,j),.29f,-1.117f),new Vector3(.085f,.13f,.025f),Color.Lerp(accent,ivory,.40f),root);
            Box("Üretim ilerleme zemini",new Vector3(0,.49f,-1.025f),new Vector3(1.24f,.055f,.035f),ink,root);
            line.fill=Shape("Üretim ilerlemesi",PrimitiveType.Cube,new Vector3(-.60f,.49f,-1.051f),new Vector3(.001f,.035f,.017f),green,root);
            line.lamp=Shape("Hat durum ışığı",PrimitiveType.Cube,new Vector3(.86f,.69f,-1.025f),new Vector3(.14f,.14f,.035f),metal,root).GetComponent<Renderer>();
            foreach(var renderer in root.GetComponentsInChildren<Renderer>(true))renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            // Mechanical status display stays on the movable machine root.
            Box("Mekanik gösterge yuvası",new Vector3(.66f,.88f,-1.035f),new Vector3(.49f,.31f,.10f),ink,root);
            line.rotor=CharacterJoint(root,"Üretim rotor",new Vector3(.66f,.88f,-1.105f));
            var wheel=Shape("Rotor göbeği",PrimitiveType.Cylinder,Vector3.zero,new Vector3(.21f,.025f,.21f),metal,line.rotor);wheel.localRotation=Quaternion.Euler(90,0,0);
            Box("Rotor kolu",new Vector3(0,.075f,-.03f),new Vector3(.035f,.12f,.025f),ivory,line.rotor);
            line.piston=Shape("Piston göstergesi",PrimitiveType.Cube,new Vector3(-.72f,.82f,-1.075f),new Vector3(.085f,.18f,.035f),accent,root);
            industryLines[id]=line;
            UpdateIndustryLine(id);
        }
        void UpdateIndustryLine(int id){
            IndustryLine line=industryLines[id];if(line==null)return;
            int input=id==3?cheeseInput:id==4?wheatInput:factoryInput[id];
            float elapsed=id==3?cheeseClock:id==4?extraGrow[4]:factoryClock[id];
            float duration=id==3?3f:id==4?4f:FactoryCycle(id);
            int state=IndustryState(input,extraReady[id]);
            float progress=state==2?1f:state==1?IndustryProgress(elapsed,duration):0f;
            if(state!=line.lastState){
                line.lastState=state;
                line.lamp.sharedMaterial=Mat(state==2?brass:state==1?green:metal);
                foreach(var part in line.belt)part.gameObject.SetActive(state==1);
            }
            if(Mathf.Abs(line.lastProgress-progress)>.0001f){
                line.lastProgress=progress;
                line.fill.localScale=new Vector3(Mathf.Max(.001f,progress*1.20f),.035f,.017f);
                line.fill.localPosition=new Vector3(-.60f+progress*.60f,.49f,-1.051f);
                if(line.rotor!=null)line.rotor.localRotation=Quaternion.Euler(0,0,state==1?progress*1080f:0f);
                if(line.piston!=null)line.piston.localPosition=new Vector3(-.72f,.82f+(state==1?Mathf.Sin(progress*Mathf.PI*6f)*.065f:0f),-1.075f);
                if(state==1)for(int j=0;j<line.belt.Length;j++)
                    line.belt[j].localPosition=new Vector3(IndustryBeltX(progress,j),.29f,-1.117f);
            }
        }
        void TickIndustryVisual(float dt){
            industryVisualClock+=dt;
            if(industryVisualClock<.08f)return;
            industryVisualClock=0f;
            if(!cityMode&&!depotView&&insideBranch<0){
                for(int id=3;id<LegacyProductCount;id++){
                    IndustryLine line=industryLines[id];if(line==null)continue;
                    bool visible=graphicsChoice>0;
                    if(visible&&cam!=null){Vector3 v=cam.WorldToViewportPoint(line.root.position+Vector3.up);visible=v.z>0&&v.x>=-.18f&&v.x<=1.18f&&v.y>=-.18f&&v.y<=1.18f;}
                    if(line.root.gameObject.activeSelf!=visible)line.root.gameObject.SetActive(visible);
                    if(visible)UpdateIndustryLine(id);
                }
            }
            UpdateIndustryYard();
        }
        void BuildFactory(){
            if(factoryWall!=null)factoryWall.gameObject.SetActive(false);
            Color wall=ModernWall,accent=new Color(.46f,.40f,.70f);
            Box("Fabrika platformu",new Vector3(52.5f,-.40f,0),new Vector3(21,.5f,13.85f),wall);
            Box("Fabrika zemini",new Vector3(52.5f,-.16f,0),new Vector3(21,.30f,13.4f),ModernFloor);
            BuildTileGrid("Fabrika karo",42.5f,-3*1.85f,21,7,1f,1.85f,.975f,1.82f,ModernTileA,ModernTileB);
            Box("Fabrika arka duvar",new Vector3(52.5f,.65f,6.65f),new Vector3(21,1.3f,.30f),wall);
            megaBoundary=Root("Mega market sınırı",Vector3.zero);
            Box("Fabrika yan duvar",new Vector3(63,.29f,0),new Vector3(.24f,.58f,13.4f),wall,megaBoundary);
            for(int id=10;id<LegacyProductCount;id++){
                Vector3 p=SourcePos(id),q=ExtraShelf(id);Color c=FactoryColor(id);
                CaptureFixture(id,true);
                RoundBox("Fabrika makinesi",p+Vector3.up*.48f,new Vector3(2.2f,.96f,1.8f),ink);
                RoundBox("Makine kapak",p+Vector3.up*.98f,new Vector3(2.15f,.12f,1.76f),c);
                RoundBox("Makine paneli",p+new Vector3(0,.60f,-.91f),new Vector3(1.67f,.42f,.08f),c);
                factoryPolishScreens[id]=Shape("Makine ekran",PrimitiveType.Cube,p+new Vector3(-.43f,.65f,-.96f),new Vector3(.48f,.20f,.035f),ivory).GetComponent<Renderer>();
                UpdateFactoryScreen(id);PolishSupplyFront(p,c,1.8f,.34f);BuildIndustryLine(id,p,c);
                Shape("Makine hazne",PrimitiveType.Cylinder,p+new Vector3(.67f,1.22f,.30f),new Vector3(.48f,.19f,.48f),metal);
                for(int i=0;i<6;i++)extraSource[id].Add(Product(id,p+new Vector3((i%3-1)*.52f,1.19f,-.62f+(i/3)*.33f),.30f));
                CaptureFixture(id,false);
                RoundBox("Fabrika rafı",q+Vector3.up*.38f,new Vector3(1.7f,.76f,1.15f),ModernOak);
                RoundBox("Fabrika raf tablası",q+Vector3.up*.80f,new Vector3(1.86f,.15f,1.35f),ModernCounter);
                ShelfDetails(q,c,1.35f);
                for(int i=0;i<ExtraCapacity;i++)extraDisplay[id].Add(Product(id,q+new Vector3((i%4-1.5f)*.38f,1.04f,(i/4-.5f)*.48f),.32f));
                EndFixtureCapture();
                for(int i=0;i<11;i++)extraCarried[id].Add(Product(id,new Vector3(0,.40f+(i/2)*.24f,-.40f-(i%2)*.25f),.26f,player));
            }
            PremiumZone(42f,63f,accent);FitCamera();Refresh();
        }
        // Check the whole recipe before subtracting any ingredient, including duplicates.
        bool FeedFactory(int id,bool fromBag){
            if(!factoryOpen||id<10||id>=LegacyProductCount||factoryInput[id]>=FactoryInputCapacity)return false;
            int[] recipe=FactoryRecipes[id-10];
            for(int i=0;i<recipe.Length;i++){
                int required=0;foreach(int ingredient in recipe)if(ingredient==recipe[i])required++;
                if(fromBag?BagCount(recipe[i])<required:SupplyCount(recipe[i])<required+2)return false;
            }
            foreach(int ingredient in recipe){if(fromBag)ChangeBag(ingredient,-1);else TakeSupply(ingredient);}
            factoryInput[id]++;Refresh();QueueCheckpoint();return true;
        }
        void TickFactory(float dt,Vector3 pos){
            if(!factoryOpen)return;
            factoryFeedClock+=dt;bool pulse=factoryFeedClock>=ProductionFeedInterval;
            bool feed=factoryAuto&&FactoryStaff&&pulse;
            if(pulse){
                factoryFeedClock=Mathf.Max(0,factoryFeedClock-ProductionFeedInterval);
                // Dispatch first, then prioritize unmet demand; rotating order breaks ties.
                CountSupplyWaiting();
                for(int id=10;id<LegacyProductCount;id++)TryFactoryDispatch(id);
                if(feed){
                    int visited=0,lines=LegacyProductCount-10;
                    for(int n=0;n<lines;n++){
                        int best=-1,score=-1;
                        for(int j=0;j<lines;j++){
                            int index=(factoryFeedCursor+j)%lines,id=10+index;
                            if((visited&(1<<index))!=0||!factoryLineAuto[id]||extraReady[id]>=6||FactoryFeedRoom(id)<=0)continue;
                            int need=FactoryNeed(id);
                            if(need>score){best=id;score=need;}
                        }
                        if(best<0)break;
                        visited|=1<<(best-10);
                        FeedFactory(best,false);
                    }
                }
                factoryFeedCursor=(factoryFeedCursor+1)%(LegacyProductCount-10);
            }
            for(int id=10;id<LegacyProductCount;id++){
                if(factoryInput[id]>0&&extraReady[id]<6){
                    factoryClock[id]+=dt;
                    if(factoryClock[id]>=FactoryCycle(id)){
                        factoryClock[id]=Mathf.Max(0,factoryClock[id]-FactoryCycle(id));factoryInput[id]--;extraReady[id]++;if(factoryInput[id]==0)factoryClock[id]=0;if(factoryProduced[id]<int.MaxValue)factoryProduced[id]++;Refresh();QueueCheckpoint();
                    }
                }
                UpdateFactoryScreen(id);
                if(actionTimer>0)continue;
                if(Vector3.Distance(pos,SourcePos(id))<1.9f){
                    if(extraReady[id]>0&&TotalBag<Capacity+level*2){
                        ManualCollect(id);
                    }else if(FeedFactory(id,true)){actionTimer=.25f;message="Hammadde makineye aktarıldı!";}
                }else if(Vector3.Distance(pos,ExtraShelf(id))<1.8f&&extraBag[id]>0&&extraStock[id]<ExtraCapacity){
                    ManualFill(id);
                }
            }
        }
        void FactoryLabels(float scale){
            if(!factoryOpen)return;
            for(int id=10;id<LegacyProductCount;id++){
                LabelAt(SourcePos(id)+Vector3.up*1.65f,$"{ProductName(id)} {extraReady[id]}/6",scale);
                LabelAt(ExtraShelf(id)+Vector3.up*1.55f,$"{ProductName(id)} {extraStock[id]}/8",scale);
            }
        }
        static readonly string[] RecipeText={"1 süt","2 süt","2 domates","1 mısır","1 peynir + 1 ekmek"};
        void FactoryGUI(float x,float y,float width){
            GUI.Label(new Rect(x+20,y+99,width-40,30),factoryOpen?(factoryProPage?"FABRİKA • ÜRETİM PRO":"FABRİKA • TARİFLER"):"Fabrika büyüme sekmesinden açılır.",small);
            if(factoryOpen){
                if(GUI.Button(new Rect(x+width-165,y+99,145,28),factoryProPage?"TARİFLER":"ÜRETİM PRO",secondaryButton))factoryProPage=!factoryProPage;
                if(factoryProPage){FactoryProGUI(x,y,width);return;}
                for(int id=10;id<LegacyProductCount;id++){
                    float yy=y+130+(id-10)*36;
                    GUI.Label(new Rect(x+20,yy,190,30),ProductName(id)+" / "+RecipeText[id-10],small);
                    GUI.Label(new Rect(x+225,yy,200,30),$"Girdi {factoryInput[id]}/{FactoryInputCapacity}  Hazır {extraReady[id]}/6",small);
                    GUI.enabled=factoryInput[id]<FactoryInputCapacity;
                    if(GUI.Button(new Rect(x+width-162,yy,140,30),"PARTİ BESLE",btn)){int count=FeedFactoryBatch(id);if(count>0){message=count+" tariflik hammadde aktarıldı!";Save();}else message="Çantada tarif için yeterli hammadde yok.";}
                    GUI.enabled=true;
                }
                if(GUI.Button(new Rect(x+20,y+320,235,34),factoryAuto?"OTOMATİK TEDARİK: AÇIK":"OTOMATİK TEDARİK: KAPALI",btn)){factoryAuto=!factoryAuto;Save();}
                int cost=200*(factoryLevel+1);GUI.enabled=factoryLevel<3&&money>=cost;
                if(GUI.Button(new Rect(x+width-300,y+320,280,34),factoryLevel==3?"FABRİKA MAX":$"FABRİKA SV {factoryLevel+1} • {cost} ₺",btn)){Spend(cost);factoryLevel++;Save();}
                GUI.enabled=true;
            }
            if(warehouseOpen){
                int cost=120*(warehouseLevel+1);GUI.enabled=warehouseLevel<3&&money>=cost;
                if(GUI.Button(new Rect(x+20,y+375,310,36),warehouseLevel==3?$"DEPO MAX • {ReserveCapacity}":$"DEPO {ReserveCapacity} → {ReserveCapacity+6} • {cost} ₺",btn)){Spend(cost);warehouseLevel++;Save();}
                GUI.enabled=true;
            }else GUI.Label(new Rect(x+20,y+375,width-40,35),"Depo yükseltmesi için rezerv depoyu aç.",small);
            GUI.Label(new Rect(x+20,y+425,width-40,28),factoryOpen?"Otomatik tedarik personel ister; kaynakta 2 ürün bırakır.":"Yeni bölge açıldığında tarifler etkinleşir.",small);
        }
        void FactoryProGUI(float x,float y,float width){
            for(int id=10;id<LegacyProductCount;id++){
                float yy=y+132+(id-10)*35;
                if(GUI.Button(new Rect(x+20,yy,155,30),(factorySelected==id?"» ":"")+ProductName(id),factorySelected==id?btn:secondaryButton))factorySelected=id;
                string state=FactoryLineStatus(id);
                GUI.Label(new Rect(x+184,yy,width-204,22),$"SV {factoryLineLevel[id]+1} • {state} • Hazır {extraReady[id]}/6 • Toplam {factoryProduced[id]}",small);
                DrawToneMeter(new Rect(x+184,yy+24,width-204,4),extraReady[id]>=6?1f:factoryInput[id]>0?Mathf.Clamp01(factoryClock[id]/FactoryCycle(id)):0f,extraReady[id]>=6?premiumAmberTex:premiumAccentTex);
            }
            int selected=factorySelected, cost=FactoryLineCost(selected);
            int ingredient=FactoryIngredientValue(selected), quote=ProductPrice(selected);
            GUI.Label(new Rect(x+20,y+309,width-40,25),$"{ProductName(selected)} • {FactoryCycle(selected):0.0} sn/adet • Girdi {factoryInput[selected]}/{FactoryInputCapacity}",small);
            GUI.Label(new Rect(x+20,y+334,width-40,25),$"Girdi piyasa değeri {ingredient} ₺ • Satış {quote} ₺ • Tahmini fark {quote-ingredient} ₺",small);
            float bw=(width-50)*.5f;
            GUI.enabled=factoryLineLevel[selected]<3&&money>=cost;
            if(GUI.Button(new Rect(x+20,y+363,bw,32),factoryLineLevel[selected]==3?"MAKİNE MAX":$"MAKİNE +1 • {cost} ₺",btn)){Spend(cost);factoryLineLevel[selected]++;Save();}
            GUI.enabled=true;
            if(GUI.Button(new Rect(x+30+bw,y+363,bw,32),factoryLineAuto[selected]?"HAT TEDARİK: AÇIK":"HAT TEDARİK: KAPALI",secondaryButton)){factoryLineAuto[selected]=!factoryLineAuto[selected];Save();}
            if(GUI.Button(new Rect(x+20,y+402,bw,32),factoryDispatch[selected]?"OTO RAF: AÇIK":"OTO RAF: KAPALI",secondaryButton)){factoryDispatch[selected]=!factoryDispatch[selected];Save();}
            GUI.Label(new Rect(x+30+bw,y+399,bw,40),FactoryStaff?(factoryAuto?"Personel hazır • ana tedarik açık":"Personel hazır • ana tedarik kapalı"):"Otomasyon için personel gerekli.",small);
            GUI.Label(new Rect(x+20,y+437,width-40,24),$"Talep {supplyWaiting[selected]} • Ek girdi hedefi {FactoryFeedRoom(selected)} • Fark net kâr değildir.",uiMuted);
        }
    }
}
