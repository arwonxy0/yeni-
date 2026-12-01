using System.Collections.Generic;
using UnityEngine;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        const int ThirdCost=380, SpecialistCost=320;
        bool thirdHired,specialistHired;
        int thirdLevel,specialistLevel,firstAssignment,secondAssignment,thirdAssignment,staffPage;
        int thirdProduct,thirdBag,thirdPhase,thirdNext,thirdDelivered;
        float thirdTimer,thirdWalk;
        Transform thirdWorker;
        readonly List<Transform> thirdGoods=new List<Transform>();
        static readonly string[] AssignmentNames={"Tüm ürünler","Temel ve çiftlik","Atölye / fabrika","Mega reyonlar"};
        int ThirdCapacity=>3+thirdLevel;
        float ProductionFeedInterval=>specialistHired?Mathf.Max(.8f,1.5f-specialistLevel*.2f):2f;
        bool AssignmentAllowed(int assignment,int id){
            return assignment==0||(assignment==1&&id<=2)||(assignment==2&&id>=3&&id<15)||(assignment==3&&id>=15);
        }
        int StaffAssignment(Transform worker)=>worker==stockWorker?firstAssignment:worker==secondWorker?secondAssignment:thirdAssignment;
        bool OtherStaffReserved(Transform worker,int id){
            return (worker!=stockWorker&&restockerHired&&workerPhase!=0&&workerProduct==id)
                ||(worker!=secondWorker&&secondHired&&secondPhase!=0&&secondProduct==id)
                ||(worker!=thirdWorker&&thirdHired&&thirdPhase!=0&&thirdProduct==id);
        }
        int NextAssignment(int assignment){
            for(int j=1;j<=4;j++){
                int next=(assignment+j)%4;
                if(next==0||next==1||(next==2&&production)||(next==3&&megaLevel>0))return next;
            }
            return 0;
        }
        void LoadStaff(){
            thirdHired=businessWing&&secondHired&&PlayerPrefs.GetInt("MM.thirdHired",0)==1;
            specialistHired=production&&PlayerPrefs.GetInt("MM.specialistHired",0)==1;
            thirdLevel=thirdHired?Mathf.Clamp(PlayerPrefs.GetInt("MM.thirdLevel",0),0,3):0;
            specialistLevel=specialistHired?Mathf.Clamp(PlayerPrefs.GetInt("MM.specialistLevel",0),0,3):0;
            firstAssignment=Mathf.Clamp(PlayerPrefs.GetInt("MM.firstAssignment",0),0,3);
            secondAssignment=Mathf.Clamp(PlayerPrefs.GetInt("MM.secondAssignment",0),0,3);
            thirdAssignment=Mathf.Clamp(PlayerPrefs.GetInt("MM.thirdAssignment",0),0,3);
            if(!production){if(firstAssignment>=2)firstAssignment=0;if(secondAssignment>=2)secondAssignment=0;if(thirdAssignment>=2)thirdAssignment=0;}
            if(megaLevel==0){if(firstAssignment==3)firstAssignment=0;if(secondAssignment==3)secondAssignment=0;if(thirdAssignment==3)thirdAssignment=0;}
            thirdProduct=Mathf.Clamp(PlayerPrefs.GetInt("MM.thirdProduct",0),0,ProductCount-1);
            thirdBag=thirdHired&&IsUnlocked(thirdProduct)?Mathf.Clamp(PlayerPrefs.GetInt("MM.thirdBag",0),0,ThirdCapacity):0;
            if(!IsUnlocked(thirdProduct))thirdProduct=0;
            thirdNext=Mathf.Clamp(PlayerPrefs.GetInt("MM.thirdNext",0),0,ProductCount-1);
            thirdDelivered=Mathf.Max(0,PlayerPrefs.GetInt("MM.thirdDelivered",0));
        }
        void SaveStaff(){
            PlayerPrefs.SetInt("MM.thirdHired",thirdHired?1:0);PlayerPrefs.SetInt("MM.specialistHired",specialistHired?1:0);
            PlayerPrefs.SetInt("MM.thirdLevel",thirdLevel);PlayerPrefs.SetInt("MM.specialistLevel",specialistLevel);
            PlayerPrefs.SetInt("MM.firstAssignment",firstAssignment);PlayerPrefs.SetInt("MM.secondAssignment",secondAssignment);PlayerPrefs.SetInt("MM.thirdAssignment",thirdAssignment);
            PlayerPrefs.SetInt("MM.thirdProduct",thirdProduct);PlayerPrefs.SetInt("MM.thirdBag",thirdBag);PlayerPrefs.SetInt("MM.thirdNext",thirdNext);PlayerPrefs.SetInt("MM.thirdDelivered",thirdDelivered);
        }
        void CreateThird(){
            if(thirdWorker!=null)return;
            thirdWorker=Person("Raf görevlisi 3",SafeMarketSpawn(new Vector3(7.0f,0,-.2f)),new Color(.23f,.58f,.72f));
            thirdPhase=thirdBag>0?3:0;BuildThirdGoods();RefreshThirdGoods();
        }
        void BuildThirdGoods(){
            foreach(var item in thirdGoods)if(item!=null){item.gameObject.SetActive(false);Destroy(item.gameObject);}
            thirdGoods.Clear();if(thirdWorker==null)return;
            for(int i=0;i<6;i++)thirdGoods.Add(Product(thirdProduct,new Vector3(0,.50f+i*.24f,-.48f),.26f,thirdWorker));
        }
        void RefreshThirdGoods(){for(int i=0;i<thirdGoods.Count;i++)SetVisible(thirdGoods[i],i<thirdBag);}
        void TickThird(float dt){
            if(thirdWorker==null)return;
            if(StaffResting(2)){AnimateMarketStaff(thirdWorker,thirdWorker.position,2,thirdBag,ThirdCapacity,1f,false,ref thirdWalk,dt);return;}
            Vector3 before=thirdWorker.position;
            int oldBag=thirdBag;thirdTimer-=dt;
            float speed=(3.1f+thirdLevel*.40f)*StaffSpeed(2),delay=.28f-thirdLevel*.04f;
            Vector3 source=WorkerSource(thirdProduct),shelf=WorkerShelf(thirdProduct);
            // Cancel only empty pickup trips when another actor has already filled the shelf.
            if(thirdBag==0&&(thirdPhase==1||thirdPhase==2||thirdPhase==8)&&!StaffTaskStillNeeded(thirdProduct)){
                thirdPhase=0;routeRecovery.Remove(thirdWorker);
            }
            switch(thirdPhase){
                case 0:
                    int id=ChooseTask(thirdWorker,thirdNext,-1);if(id<0)break;
                    if(id!=thirdProduct){thirdProduct=id;BuildThirdGoods();RefreshThirdGoods();}
                    thirdNext=(id+1)%ProductCount;taskAge[id]=0;thirdPhase=ShortStaffRoute(thirdWorker,WorkerSource(id))?8:1;break;
                case 1: thirdPhase=8;break;
                case 2: thirdPhase=8;break;
                case 8:if(Walk(thirdWorker,source,dt,speed))thirdPhase=9;break;
                case 9:
                    if(thirdBag>=ThirdCapacity||StockCount(thirdProduct)+thirdBag>=ShelfCapacity||SupplyCount(thirdProduct)==0){thirdPhase=thirdBag>0?3:0;break;}
                    if(thirdTimer<=0&&TakeSupply(thirdProduct)){thirdBag++;thirdTimer=delay;Refresh();}break;
                case 3: thirdPhase=5;break;
                case 4: thirdPhase=5;break;
                case 5:if(Walk(thirdWorker,shelf,dt,speed))thirdPhase=6;break;
                case 6:
                    if(thirdBag==0){thirdPhase=0;break;}
                    if(StockCount(thirdProduct)>=ShelfCapacity){
                        if(StoreReserve(thirdProduct)){thirdBag--;Refresh();break;}
                        if(ReadyCount(thirdProduct)<6)thirdPhase=14;break;
                    }
                    if(thirdTimer<=0){thirdBag--;ChangeStock(thirdProduct,1);thirdDelivered=EmpireInt((long)thirdDelivered+1);thirdTimer=delay;Refresh();}break;
                case 14: thirdPhase=16;break;
                case 15: thirdPhase=16;break;
                case 16:if(Walk(thirdWorker,source,dt,speed))thirdPhase=17;break;
                case 17:
                    if(thirdBag==0){thirdPhase=0;break;}
                    if(ReadyCount(thirdProduct)<6){ChangeReady(thirdProduct,1);thirdBag--;Refresh();}
                    else if(StoreReserve(thirdProduct)){thirdBag--;Refresh();}
                    else if(StockCount(thirdProduct)<ShelfCapacity)thirdPhase=3;
                    break;
            }
            AnimateMarketStaff(thirdWorker,before,2,thirdBag,ThirdCapacity,speed,thirdPhase==9||thirdPhase==6||thirdPhase==17,ref thirdWalk,dt);
            if(oldBag!=thirdBag)PlayCharacterAction(thirdWorker,thirdBag>oldBag?1:2);
        }
        int ExtraStaffPayroll()=>(thirdHired?16+thirdLevel*3:0)+(specialistHired?18+specialistLevel*3:0)+ProPayroll()+DepotWorkerPayroll();
        string StaffStatus(int phase,int product,int bag,int cap)=>phase==0?"Görev bekliyor":ProductName(product)+" • "+bag+"/"+cap;
        void StaffRow(float x,float y,float width,string title,string status,int assignment,int slot){
            GUI.DrawTexture(new Rect(x,y,width,88),premiumDarkTex);
            GUI.Label(new Rect(x+10,y+5,width-235,30),title,heading);
            GUI.Label(new Rect(x+10,y+37,width-235,24),status,small);
            GUI.Label(new Rect(x+10,y+60,width-235,19),EmployeeLiveStatus(slot)+" • Enerji %"+Mathf.RoundToInt(staffEnergy[slot]),uiMicro);
            DrawToneMeter(new Rect(x+10,y+81,width-240,4),staffEnergy[slot]/100f,staffEnergy[slot]<25f?premiumAmberTex:premiumAccentTex);
            if(GUI.Button(new Rect(x+width-220,y+19,210,47),AssignmentNames[assignment]+" >",secondaryButton)){
                int next=NextAssignment(assignment);
                if(slot==0)firstAssignment=next;else if(slot==1)secondAssignment=next;else thirdAssignment=next;
                Save();
            }
        }
        void StaffGUI(float x,float y,float width){
            float left=x+20,area=width-40;
            string[] staffTabs={"RAF EKİBİ","UZMAN / KASA","PERSONEL PRO","İNSAN KAYNAKLARI"};
            for(int i=0;i<staffTabs.Length;i++)if(PremiumNav(new Rect(left+i*area/4,y+99,area/4-4,34),staffTabs[i],staffPage==i))staffPage=i;
            if(staffPage==3){HumanResourcesGUI(x,y,width);return;}
            if(staffPage==2){StaffProGUI(x,y,width);return;}
            if(staffPage==0){
                if(restockerHired)StaffRow(left,y+145,area,"Raf görevlisi 1",StaffStatus(workerPhase,workerProduct,workerBag,WorkerCapacity),firstAssignment,0);
                else {GUI.enabled=money>=RestockerCost;if(GUI.Button(new Rect(left,y+150,area,65),$"RAF GÖREVLİSİ • {RestockerCost} ₺",btn)){Spend(RestockerCost);restockerHired=true;CreateRestocker();Save();}GUI.enabled=true;}
                if(secondHired)StaffRow(left,y+237,area,"Raf görevlisi 2",StaffStatus(secondPhase,secondProduct,secondBag,WorkerCapacity),secondAssignment,1);
                else {GUI.enabled=expanded&&restockerHired&&money>=SecondCost;if(GUI.Button(new Rect(left,y+242,area,65),$"İKİNCİ GÖREVLİ • {SecondCost} ₺",btn)){Spend(SecondCost);secondHired=true;CreateSecond();Save();}GUI.enabled=true;}
                if(thirdHired)StaffRow(left,y+329,area,"Raf görevlisi 3",StaffStatus(thirdPhase,thirdProduct,thirdBag,ThirdCapacity),thirdAssignment,2);
                else {GUI.enabled=businessWing&&secondHired&&money>=ThirdCost;if(GUI.Button(new Rect(left,y+334,area,65),$"ÜÇÜNCÜ GÖREVLİ • {ThirdCost} ₺",btn)){Spend(ThirdCost);thirdHired=true;CreateThird();Save();}GUI.enabled=true;}
                int empty=0,low=0;for(int id=0;id<ProductCount;id++)if(IsUnlocked(id)){int amount=StockCount(id);if(amount==0)empty++;if(amount<=2)low++;}
                int working=0,resting=0,idle=0;
                for(int slot=0;slot<3;slot++)if(EmployeeHired(slot)){
                    int phase=slot==0?workerPhase:slot==1?secondPhase:thirdPhase;
                    if(StaffResting(slot))resting++;else if(phase==0)idle++;else working++;
                }
                GUI.Label(new Rect(left,y+421,area,20),$"Ekip: {working} görevde • {resting} molada • {idle} boşta",small);
                GUI.Label(new Rect(left,y+441,area,23),$"Boş raf {empty} • Az stok {low} • Atamalar teslimat sonunda uygulanır.",uiMuted);
            }else{
                GUI.Label(new Rect(left,y+144,area,28),$"Günlük toplam maaş: {DailyPayroll()} ₺",heading);
                int cost=85*(workerLevel+1);GUI.enabled=restockerHired&&workerLevel<3&&money>=cost;
                if(GUI.Button(new Rect(left,y+184,area,42),workerLevel==3?"İLK İKİ GÖREVLİ • MAX":$"İLK İKİ GÖREVLİ SV {workerLevel+1} → {workerLevel+2} • {cost} ₺",btn)){Spend(cost);workerLevel++;BuildWorkerGoods();Refresh();Save();}
                cost=100*(cashierLevel+1);GUI.enabled=cashierHired&&cashierLevel<3&&money>=cost;
                if(GUI.Button(new Rect(left,y+233,area,42),cashierLevel==3?"KASİYER • MAX":$"KASİYER GELİŞTİR • {cost} ₺",btn)){Spend(cost);cashierLevel++;Save();}
                cost=110*(thirdLevel+1);GUI.enabled=thirdHired&&thirdLevel<3&&money>=cost;
                if(GUI.Button(new Rect(left,y+282,area,42),thirdLevel==3?"ÜÇÜNCÜ GÖREVLİ • MAX":$"ÜÇÜNCÜ GÖREVLİ GELİŞTİR • {cost} ₺",btn)){Spend(cost);thirdLevel++;Refresh();Save();}
                cost=specialistHired?125*(specialistLevel+1):SpecialistCost;
                GUI.enabled=production&&money>=cost&&(!specialistHired||specialistLevel<3);
                if(GUI.Button(new Rect(left,y+331,area,42),specialistHired?(specialistLevel==3?"ÜRETİM SORUMLUSU • MAX":$"ÜRETİM SORUMLUSU GELİŞTİR • {cost} ₺"):$"ÜRETİM SORUMLUSU İŞE AL • {cost} ₺",btn)){
                    Spend(cost);if(specialistHired)specialistLevel++;else specialistHired=true;Save();
                }
                GUI.enabled=true;
                GUI.Label(new Rect(left,y+384,area,28),$"Otomatik hammadde besleme: {ProductionFeedInterval:0.0} sn",small);
                GUI.Label(new Rect(left,y+415,area,35),$"Üçüncü görevli teslimatı: {thirdDelivered} ürün",small);
            }
        }
    }
}
