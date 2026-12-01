using UnityEngine;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        int workerProduct, workerNext;
        void LoadWorkerProduct(){workerProduct=Mathf.Clamp(PlayerPrefs.GetInt("MM.workerProduct",0),0,ProductCount-1);if(!IsUnlocked(workerProduct))workerProduct=0;workerNext=Mathf.Clamp(PlayerPrefs.GetInt("MM.workerNext",0),0,ProductCount-1);}
        void SaveWorkerProduct(){PlayerPrefs.SetInt("MM.workerProduct",workerProduct);PlayerPrefs.SetInt("MM.workerNext",workerNext);}
        void BuildWorkerGoods(){foreach(var g in workerGoods)if(g!=null){g.gameObject.SetActive(false);Destroy(g.gameObject);}workerGoods.Clear();for(int i=0;i<WorkerCapacity;i++)workerGoods.Add(Product(workerProduct,new Vector3(0,.50f+i*.24f,-.48f),.26f,stockWorker));}
        Vector3 WorkerSource(int id)=>id==0?FarmWork:SourcePos(id)+Vector3.left*1.6f;
        Vector3 WorkerShelf(int id)=>ProductStop(id);
        Vector3 Corridor(Vector3 p)=>new Vector3(p.x,0,-.2f);
        int ChooseWorkerProduct(){return ChooseTask(stockWorker,workerNext,secondHired&&secondPhase!=0?secondProduct:-1);}
        void TickMultiWorker(float dt){
            if(stockWorker==null)return;
            if(StaffResting(0)){AnimateMarketStaff(stockWorker,stockWorker.position,0,workerBag,WorkerCapacity,1f,false,ref workerWalk,dt);return;}
            workerTimer-=dt;Vector3 before=stockWorker.position;
            Vector3 source=WorkerSource(workerProduct), shelf=WorkerShelf(workerProduct);
            float speed=(3.1f+workerLevel*.40f)*StaffSpeed(0);
            // Cancel only empty pickup trips when another actor has already filled the shelf.
            if(workerBag==0&&(workerPhase==1||workerPhase==2||workerPhase==8)&&!StaffTaskStillNeeded(workerProduct)){
                workerPhase=0;routeRecovery.Remove(stockWorker);
            }
            switch(workerPhase){
                case 0:
                    int id=ChooseWorkerProduct();if(id<0)break;
                    if(workerProduct!=id){workerProduct=id;BuildWorkerGoods();Refresh();}
                    workerNext=(id+1)%ProductCount;taskAge[id]=0;workerPhase=ShortStaffRoute(stockWorker,WorkerSource(id))?8:1;break;
                case 1: workerPhase=8;break;
                case 2: workerPhase=8;break;
                case 8: if(Walk(stockWorker,source,dt,speed))workerPhase=9;break;
                case 9:
                    if(workerBag>=WorkerCapacity||StockCount(workerProduct)+workerBag>=ShelfCapacity||SupplyCount(workerProduct)==0){workerPhase=workerBag>0?3:0;break;}
                    if(workerTimer<=0){if(!TakeSupply(workerProduct))break;workerBag++;workerTimer=.28f-workerLevel*.04f;Refresh();}break;
                case 3: workerPhase=5;break;
                case 4: workerPhase=5;break;
                case 5: if(Walk(stockWorker,shelf,dt,speed))workerPhase=6;break;
                case 6:
                    if(workerBag==0){workerPhase=0;break;}
                    if(StockCount(workerProduct)>=ShelfCapacity){if(StoreReserve(workerProduct)){workerBag--;Refresh();break;}if(ReadyCount(workerProduct)<6)workerPhase=14;break;}
                    if(workerTimer<=0&&StockCount(workerProduct)<ShelfCapacity){workerBag--;ChangeStock(workerProduct,1);workerTimer=.28f-workerLevel*.04f;Refresh();}break;
                case 14: workerPhase=16;break;
                case 15: workerPhase=16;break;
                case 16: if(Walk(stockWorker,source,dt,speed))workerPhase=17;break;
                case 17:
                    if(workerBag==0){workerPhase=0;break;}
                    if(ReadyCount(workerProduct)<6){ChangeReady(workerProduct,1);workerBag--;Refresh();}
                    else if(StoreReserve(workerProduct)){workerBag--;Refresh();}
                    else if(StockCount(workerProduct)<ShelfCapacity)workerPhase=3;
                    break;
            }
            AnimateMarketStaff(stockWorker,before,0,workerBag,WorkerCapacity,speed,workerPhase==9||workerPhase==6||workerPhase==17,ref workerWalk,dt);
        }
        void BuildProduction(){
            if(productionWall!=null)productionWall.gameObject.SetActive(false);
            Color wall=ModernWall, mint=ModernTrim;
            Box("Atölye platformu",new Vector3(17.5f,-.40f,0),new Vector3(7,.5f,13.85f),wall);
            Box("Atölye zemini",new Vector3(17.5f,-.16f,0),new Vector3(7,.30f,13.4f),ModernFloor);
            BuildTileGrid("Atölye karo",14.5f,-6*1.02f,7,13,1f,1.02f,.975f,.995f,ModernTileA,ModernTileB);
            Box("Atölye arka duvar",new Vector3(17.5f,.65f,6.65f),new Vector3(7,1.3f,.30f),wall);Box("Atölye şerit",new Vector3(17.5f,1.3f,6.65f),new Vector3(7,.16f,.38f),mint);
            businessWall=Root("Yeni bölge sınırı",Vector3.zero);Box("Atölye yan duvar",new Vector3(21,.29f,0),new Vector3(.24f,.58f,13.4f),wall,businessWall);Box("Atölye yan şerit",new Vector3(21,.61f,0),new Vector3(.31f,.10f,13.4f),mint,businessWall);
            for(int id=3;id<=4;id++){
                Vector3 p=SourcePos(id), q=ExtraShelf(id);Color accent=id==3?new Color(.96f,.71f,.21f):new Color(.76f,.44f,.24f);
                CaptureFixture(id,true);
                RoundBox("Makine gövdesi",p+Vector3.up*.50f,new Vector3(2.2f,1,1.8f),dark);
                RoundBox("Makine kapak",p+Vector3.up*1.04f,new Vector3(2.18f,.15f,1.76f),accent);
                Box("Makine panel",p+new Vector3(0,.62f,-.92f),new Vector3(1.7f,.45f,.08f),accent);
                Box("Makine ekranı",p+new Vector3(-.43f,.70f,-.98f),new Vector3(.55f,.26f,.06f),dark);
                Box("Durum ışığı",p+new Vector3(.46f,.70f,-.98f),new Vector3(.18f,.18f,.07f),green);
                Shape("Hazne",PrimitiveType.Cylinder,p+new Vector3(.62f,1.32f,.22f),new Vector3(.52f,.27f,.52f),accent);
                Box("Çıkış tepsisi",p+new Vector3(0,.34f,-.64f),new Vector3(2.05f,.10f,.88f),cream);
                BuildIndustryLine(id,p,accent);
                for(int i=0;i<6;i++)extraSource[id].Add(Product(id,p+new Vector3((i%3-1)*.52f,1.28f,-.66f+(i/3)*.33f),.30f));
                CaptureFixture(id,false);
                RoundBox("Ürün rafı",q+Vector3.up*.38f,new Vector3(1.7f,.76f,1.15f),ModernOak);
                RoundBox("Ürün raf tablası",q+Vector3.up*.80f,new Vector3(1.86f,.15f,1.35f),ModernCounter);
                Box("Raf tabelası",q+new Vector3(0,.45f,-.60f),new Vector3(1.55f,.29f,.08f),accent);
                for(int i=0;i<ExtraCapacity;i++)extraDisplay[id].Add(Product(id,q+new Vector3((i%4-1.5f)*.38f,1.04f,(i/4-.5f)*.48f),.32f));
                EndFixtureCapture();
                for(int i=0;i<11;i++)extraCarried[id].Add(Product(id,new Vector3(0,.40f+(i/2)*.24f,-.40f-(i%2)*.25f),.26f,player));
            }
            BuildWheat();ProductionVisuals();PremiumZone(14f,21f,brass);FitCamera();Refresh();
        }
        void TickProduction(float dt,Vector3 p){
            if(!production)return;
            if(cheeseInput>0&&extraReady[3]<6){cheeseClock+=dt;if(cheeseClock>=3f){cheeseClock=0;cheeseInput--;extraReady[3]++;Refresh();}}
            if(wheatInput>0&&extraReady[4]<6){extraGrow[4]+=dt;if(extraGrow[4]>=4f){extraGrow[4]=0;wheatInput--;extraReady[4]++;Refresh();}}
            if(actionTimer>0)return;
            if(Vector3.Distance(p,SourcePos(3))<1.9f&&extraBag[2]>0&&cheeseInput<6){extraBag[2]--;cheeseInput++;actionTimer=.25f;message="Süt makineye verildi!";Refresh();return;}
            for(int id=3;id<=4;id++){
                if(Vector3.Distance(p,SourcePos(id))<1.9f&&extraReady[id]>0&&TotalBag<Capacity+level*2){ManualCollect(id);}
                else if(Vector3.Distance(p,ExtraShelf(id))<1.8f&&extraBag[id]>0&&extraStock[id]<ExtraCapacity){ManualFill(id);}
                if(actionTimer>0)break;
            }
        }
        void ProductionGUI(float w,float h,float scale){
            if(!expanded)return;
            if(!production){if(!showManagement||businessPanel)return;GUI.enabled=money>=ProductionCost;if(GUI.Button(new Rect(w-243,196,229,44),$"ATÖLYE  {ProductionCost} ₺",btn)){Spend(ProductionCost);production=true;BuildProduction();message="Peynir ve ekmek atölyesi açıldı!";Save();}GUI.enabled=true;return;}
            if(showManagement&&!businessPanel){GUI.Box(new Rect(14,200,205,60),"",panel);GUI.Label(new Rect(25,202,190,25),$"PEYNİR {extraBag[3]} | RAF {extraStock[3]}/8",small);GUI.Label(new Rect(25,229,190,25),$"EKMEK {extraBag[4]} | RAF {extraStock[4]}/8",small);}
            LabelAt(SourcePos(3)+Vector3.up*1.85f,$"Peynir {extraReady[3]}/6",scale);LabelAt(SourcePos(4)+Vector3.up*1.85f,$"Ekmek {extraReady[4]}/6",scale);
            for(int id=3;id<=4;id++)LabelAt(ExtraShelf(id)+Vector3.up*1.55f,$"{ProductName(id)} {extraStock[id]}/8",scale);
            if(!showManagement||businessPanel)return;
            GUI.Box(new Rect(w-243,196,229,33),"",panel);GUI.Label(new Rect(w-232,196,212,33),$"PEYNİR GİRDİSİ {cheeseInput}/6",small);
        }
    }
}
