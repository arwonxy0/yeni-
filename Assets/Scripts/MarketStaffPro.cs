using System.Collections.Generic;
using UnityEngine;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        const int CleanerCost=220,GuardCost=300;
        bool cleanerHired,guardHired;
        int cleanerLevel,guardLevel,staffShift,dirtyMask,cleanedTotal,guardRounds;
        readonly float[] staffEnergy={100f,100f,100f,100f,100f,100f};
        readonly float[] staffBreak=new float[6];
        readonly Transform[] dirtModels=new Transform[17];
        Transform cleaner,guard;
        float cleanerWalk,guardWalk,dirtTimer,cleanTimer,manualCleanTimer;
        int cleanerTarget=-1,manualCleanTarget=-1,guardStop;
        static readonly string[] ShiftNames={"Dengeli","Sık mola","Uzun vardiya"};
        static readonly Vector3[] GuardStops={new Vector3(-3.7f,0,-.2f),new Vector3(3.5f,0,-.2f),new Vector3(0,0,-4.5f)};
        Vector3 DirtPoint(int id){
            if(id<4)return new Vector3(-5.4f+id*3.6f,0,-.2f);
            if(id==4)return new Vector3(10.5f,0,-.2f);
            if(id==5)return new Vector3(17.5f,0,-.2f);
            if(id==6)return new Vector3(31.5f,0,-.2f);
            if(id==7)return new Vector3(52.5f,0,-.2f);
            return new Vector3(MegaStart(id-8)+10.5f,0,-.2f);
        }
        int DirtSlots=>factoryOpen?8+megaLevel:businessWing?7:production?6:expanded?5:4;
        int DirtCount(){int n=0;for(int i=0;i<DirtSlots;i++)if((dirtyMask&(1<<i))!=0)n++;return n;}
        float Hygiene=>1f-(float)DirtCount()/DirtSlots;
        void LoadStaffPro(){
            cleanerHired=PlayerPrefs.GetInt("MM.cleanerHired",0)==1;guardHired=PlayerPrefs.GetInt("MM.guardHired",0)==1;
            cleanerLevel=cleanerHired?Mathf.Clamp(PlayerPrefs.GetInt("MM.cleanerLevel",0),0,3):0;
            guardLevel=guardHired?Mathf.Clamp(PlayerPrefs.GetInt("MM.guardLevel",0),0,3):0;
            staffShift=Mathf.Clamp(PlayerPrefs.GetInt("MM.staffShift",0),0,2);
            dirtyMask=PlayerPrefs.GetInt("MM.dirtyMask",0)&((1<<DirtSlots)-1);
            cleanedTotal=Mathf.Max(0,PlayerPrefs.GetInt("MM.cleanedTotal",0));guardRounds=Mathf.Max(0,PlayerPrefs.GetInt("MM.guardRounds",0));
            string[] saved=PlayerPrefs.GetString("MM.staffEnergy","").Split(',');
            for(int i=0;i<staffEnergy.Length&&i<saved.Length;i++)if(int.TryParse(saved[i],out int value))staffEnergy[i]=Mathf.Clamp(value,0,100);
            LoadEmployeeProfiles();
        }
        void SaveStaffPro(){
            PlayerPrefs.SetInt("MM.cleanerHired",cleanerHired?1:0);PlayerPrefs.SetInt("MM.guardHired",guardHired?1:0);
            PlayerPrefs.SetInt("MM.cleanerLevel",cleanerLevel);PlayerPrefs.SetInt("MM.guardLevel",guardLevel);
            PlayerPrefs.SetInt("MM.staffShift",staffShift);PlayerPrefs.SetInt("MM.dirtyMask",dirtyMask);
            PlayerPrefs.SetInt("MM.cleanedTotal",cleanedTotal);PlayerPrefs.SetInt("MM.guardRounds",guardRounds);
            string[] values=new string[staffEnergy.Length];
            for(int i=0;i<values.Length;i++)values[i]=Mathf.RoundToInt(staffEnergy[i]).ToString();
            PlayerPrefs.SetString("MM.staffEnergy",string.Join(",",values));SaveEmployeeProfiles();
        }
        int ProPayroll()=>(cleanerHired?10+cleanerLevel*3:0)+(guardHired?14+guardLevel*3:0);
        float StaffSpeed(int slot)=>Mathf.Lerp(.65f,1f,Mathf.Clamp01(staffEnergy[slot]/55f))*EmpireStaffFactor*(1f+.06f*employeeTraining[slot])*EmployeeSpeedTrait(slot);
        bool StaffResting(int slot)=>staffBreak[slot]>0;
        static float StaffBreakThreshold(int shift)=>shift==1?40f:shift==2?12f:24f;
        static bool StaffBreakEligible(float energy,int shift,bool safeBoundary)=>energy<=StaffBreakThreshold(shift)&&(safeBoundary||energy<=8f);
        static float StaffTravelPenalty(float distance,float energy)=>Mathf.Min(12f,Mathf.Max(0f,distance)*.08f)*Mathf.Clamp01((55f-energy)/55f);
        // Keep one restocker on break at a time; the lowest-energy eligible worker gets priority.
        bool RestockerBreakPriority(int slot){
            for(int i=0;i<3;i++){
                if(i==slot||!EmployeeHired(i))continue;
                if(StaffResting(i))return false;
                int bag=i==0?workerBag:i==1?secondBag:thirdBag;
                if(StaffBreakEligible(staffEnergy[i],EmployeeShift(i),bag==0)&&(staffEnergy[i]<staffEnergy[slot]-.01f||(Mathf.Abs(staffEnergy[i]-staffEnergy[slot])<=.01f&&i<slot)))return false;
            }
            return true;
        }
        string EmployeeLiveStatus(int slot){
            if(!EmployeeHired(slot))return "İşe alınmadı";
            if(StaffResting(slot))return "Mola • "+Mathf.CeilToInt(staffBreak[slot])+" sn";
            if(slot<3){
                int phase=slot==0?workerPhase:slot==1?secondPhase:thirdPhase;
                return phase==0?"Görev bekliyor":phase>=14?"Ürün iade ediyor":phase==9?"Ürün topluyor":phase==6?"Raf dolduruyor":phase<3||phase==8?"Kaynağa gidiyor":"Rafa gidiyor";
            }
            if(slot==3)return checkoutQueue.Count>0?"Kasa hizmeti":"Müşteri bekliyor";
            if(slot==4)return cleanerTarget>=0?"Temizlik yapıyor":"Temiz alan";
            return "Devriye";
        }
        void TickEnergy(int slot,bool hired,bool active,float dt,bool allowBreak=true){
            if(!hired){staffEnergy[slot]=100f;staffBreak[slot]=0;return;}
            if(staffBreak[slot]>0){
                staffBreak[slot]=Mathf.Max(0,staffBreak[slot]-dt);
                staffEnergy[slot]=Mathf.Min(100f,staffEnergy[slot]+StaffRoomRecovery()*dt);return;
            }
            staffEnergy[slot]=Mathf.Clamp(staffEnergy[slot]+(active?-.85f*EmployeeFatigueTrait(slot)*(1f-.04f*employeeTraining[slot]):5f)*dt,0,100);
            int shift=EmployeeShift(slot);
            if(StaffBreakEligible(staffEnergy[slot],shift,allowBreak)){
                if(slot<3&&!RestockerBreakPriority(slot))return;
                staffBreak[slot]=shift==1?4f:shift==2?7f:5.5f;
            }
        }
        void CreateServiceStaff(){
            if(cleanerHired&&cleaner==null)cleaner=Person("Temizlik görevlisi",SafeMarketSpawn(new Vector3(-2.2f,0,-.2f)),new Color(.14f,.66f,.49f));
            if(guardHired&&guard==null)guard=Person("Güvenlik görevlisi",SafeMarketSpawn(new Vector3(0,0,-4.5f)),new Color(.17f,.24f,.36f));
        }
        void SyncDirt(){
            for(int id=0;id<dirtModels.Length;id++){
                bool visible=id<DirtSlots&&(dirtyMask&(1<<id))!=0;
                if(visible&&dirtModels[id]==null){
                    var root=Root("Zemin kirliliği "+id,DirtPoint(id));dirtModels[id]=root;
                    for(int j=0;j<3;j++)Shape("Kir",PrimitiveType.Sphere,new Vector3((j-1)*.14f,.028f,(j%2)*.13f),new Vector3(.26f,.035f,.19f),new Color(.43f,.31f,.20f),root);
                }
                if(dirtModels[id]!=null)SetVisible(dirtModels[id],visible);
            }
        }
        void CleanDirt(int id,bool manual){
            if(id<0||id>=DirtSlots||(dirtyMask&(1<<id))==0)return;
            dirtyMask&=~(1<<id);cleanedTotal=EmpireInt((long)cleanedTotal+1);SyncDirt();
            if(manual){message="Zemin temizlendi!";ActionAudio(stockTone);}
            QueueCheckpoint();
        }
        int NearestDirt(Vector3 p,float limit){
            int best=-1;float distance=limit*limit;
            for(int i=0;i<DirtSlots;i++){
                if((dirtyMask&(1<<i))==0||!RoutePointClear(DirtPoint(i)))continue;
                float d=(p-DirtPoint(i)).sqrMagnitude;
                if(d<distance){distance=d;best=i;}
            }
            return best;
        }
        float SecurityPatience=>guardHired&&!StaffResting(5)?4f+guardLevel*2f:0f;
        // Visual state only; no changes to work timers, stock or staff energy.
        static float StaffVisualStep(float distance,float load)=>Mathf.Clamp(distance,0f,.45f)*Mathf.Lerp(3.75f,4.35f,Mathf.Clamp01(load));
        static float StaffVisualStride(float load,float energy)=>Mathf.Lerp(23f,32f,Mathf.Clamp01(energy/55f))*(1f-.18f*Mathf.Clamp01(load));
        static float StaffCleanWave(float clock)=>Mathf.Sin(clock*7f);
        void AnimateMarketStaff(Transform root,Vector3 before,int slot,int bag,int capacity,float speed,bool working,ref float clock,float dt){
            if(root==null)return;
            float distance=Vector3.Distance(root.position,before);
            bool resting=StaffResting(slot);
            if(premiumRigs.TryGetValue(root,out PremiumRig rig)){
                rig.marketStaff=true;rig.staffSlot=slot;rig.staffRest=resting;rig.staffWorking=working&&!resting;
                rig.staffLoad=Mathf.Clamp01(bag/(float)Mathf.Max(1,capacity));
                rig.staffVisualEnergy=Mathf.Clamp(staffEnergy[slot],0f,100f);
                rig.staffMotion=resting?0f:BuyerVisualMotion(distance,dt,speed);
                rig.staffStep=resting?0f:StaffVisualStep(distance,rig.staffLoad);
            }
            Animate(root,distance>.001f&&!resting,ref clock,dt);
        }
        void TickStaffPro(float dt,Vector3 p){
            TickEnergy(0,restockerHired,workerPhase!=0,dt,workerBag==0||staffEnergy[0]<=8f);
            TickEnergy(1,secondHired,secondPhase!=0,dt,secondBag==0||staffEnergy[1]<=8f);
            TickEnergy(2,thirdHired,thirdPhase!=0,dt,thirdBag==0||staffEnergy[2]<=8f);
            TickEnergy(3,cashierHired,checkoutQueue.Count>0,dt,checkoutQueue.Count==0&&tillTimer<=0);
            TickEnergy(4,cleanerHired,cleanerTarget>=0,dt);
            TickEnergy(5,guardHired,true,dt);
            dirtTimer+=dt;
            if(dirtTimer>=14f){dirtTimer=0;
                if(buyers.Count>0){int start=Random.Range(0,DirtSlots);
                    for(int j=0;j<DirtSlots;j++){int id=(start+j)%DirtSlots;if((dirtyMask&(1<<id))!=0||!RoutePointClear(DirtPoint(id)))continue;
                        dirtyMask|=1<<id;SyncDirt();QueueCheckpoint();break;}
                }
            }
            int near=cityMode?-1:NearestDirt(p,.95f);
            if(near!=manualCleanTarget){manualCleanTarget=near;manualCleanTimer=0;}
            if(near>=0){manualCleanTimer+=dt;if(manualCleanTimer>=1.1f){CleanDirt(near,true);manualCleanTimer=0;}}
            if(cleaner!=null){
                Vector3 before=cleaner.position;
                if(!StaffResting(4)){
                    if(cleanerTarget<0||cleanerTarget>=DirtSlots||(dirtyMask&(1<<cleanerTarget))==0||!RoutePointClear(DirtPoint(cleanerTarget))){cleanerTarget=NearestDirt(cleaner.position,500f);cleanTimer=0;}
                    if(cleanerTarget>=0){
                        if(Walk(cleaner,DirtPoint(cleanerTarget),dt,(2.9f+cleanerLevel*.35f)*StaffSpeed(4))){
                            cleanTimer+=dt;
                            if(cleanTimer>=1.6f-cleanerLevel*.25f){CleanDirt(cleanerTarget,false);cleanerTarget=-1;cleanTimer=0;PlayCharacterAction(cleaner,2);}
                        }
                    } // Stay near the last cleaned location instead of crossing the entire market while idle.
                }
                AnimateMarketStaff(cleaner,before,4,0,1,(2.9f+cleanerLevel*.35f)*StaffSpeed(4),cleanerTarget>=0&&cleanTimer>0f,ref cleanerWalk,dt);
            }
            if(guard!=null){
                Vector3 before=guard.position;
                if(!StaffResting(5)){
                    if(!RoutePointClear(GuardStops[guardStop])){
                        guardStop=(guardStop+1)%GuardStops.Length;routeRecovery.Remove(guard);
                    }else if(Walk(guard,GuardStops[guardStop],dt,(2.4f+guardLevel*.25f)*StaffSpeed(5))){
                        guardStop=(guardStop+1)%GuardStops.Length;
                        if(guardStop==0){guardRounds=EmpireInt((long)guardRounds+1);QueueCheckpoint();}
                    }
                }
                AnimateMarketStaff(guard,before,5,0,1,(2.4f+guardLevel*.25f)*StaffSpeed(5),true,ref guardWalk,dt);
            }
        }
        void StaffEnergyRow(float x,float y,float width,string name,int slot,bool hired){
            GUI.Label(new Rect(x,y,180,25),name,small);
            DrawMeter(new Rect(x+182,y+9,width-315,9),hired?staffEnergy[slot]/100f:0);
            GUI.Label(new Rect(x+width-125,y,125,25),!hired?"İşe alınmadı":StaffResting(slot)?"Mola "+Mathf.CeilToInt(staffBreak[slot])+" sn":Mathf.RoundToInt(staffEnergy[slot])+"%",hired&&staffEnergy[slot]<=24f?uiStockWarning:small);
        }
        void StaffProGUI(float x,float y,float width){
            float left=x+20,area=width-40;
            GUI.Label(new Rect(left,y+143,area,28),$"Hijyen %{Mathf.RoundToInt(Hygiene*100)} • Temizlenen {cleanedTotal} • Devriye {guardRounds}",heading);
            DrawMeter(new Rect(left,y+175,area,10),Hygiene);
            for(int i=0;i<6;i++)StaffEnergyRow(left,y+191+i*24,area,new[]{"Raf görevlisi 1","Raf görevlisi 2","Raf görevlisi 3","Kasiyer","Temizlik","Güvenlik"}[i],i,new[]{restockerHired,secondHired,thirdHired,cashierHired,cleanerHired,guardHired}[i]);
            int cost=cleanerHired?100*(cleanerLevel+1):CleanerCost;
            GUI.enabled=money>=cost&&(!cleanerHired||cleanerLevel<3);
            if(GUI.Button(new Rect(left,y+341,area*.5f-4,38),cleanerHired?(cleanerLevel==3?"TEMİZLİK MAX":"TEMİZLİK EĞİTİMİ "+cost+" ₺"):"TEMİZLİK İŞE AL "+cost+" ₺",btn)){
                Spend(cost);if(cleanerHired)cleanerLevel++;else{cleanerHired=true;staffEnergy[4]=100;CreateServiceStaff();}Save();
            }
            cost=guardHired?125*(guardLevel+1):GuardCost;
            GUI.enabled=money>=cost&&(!guardHired||guardLevel<3);
            if(GUI.Button(new Rect(left+area*.5f+4,y+341,area*.5f-4,38),guardHired?(guardLevel==3?"GÜVENLİK MAX":"GÜVENLİK EĞİTİMİ "+cost+" ₺"):"GÜVENLİK İŞE AL "+cost+" ₺",btn)){
                Spend(cost);if(guardHired)guardLevel++;else{guardHired=true;staffEnergy[5]=100;CreateServiceStaff();}Save();
            }
            GUI.enabled=true;
            if(GUI.Button(new Rect(left,y+388,area,37),"VARDİYA / "+ShiftNames[staffShift]+" >",secondaryButton)){staffShift=(staffShift+1)%3;Save();}
            GUI.Label(new Rect(left,y+430,area,26),"Kir üzerinde 1,1 sn bekle: elle temizle. Molalar mevcut yerde yapılır.",uiMuted);
        }
        void ServiceLabels(float scale){
            if(cleaner!=null)LabelAt(cleaner.position+Vector3.up*1.82f,StaffResting(4)?"TEMİZLİK • Mola":"TEMİZLİK",scale);
            if(guard!=null)LabelAt(guard.position+Vector3.up*1.82f,StaffResting(5)?"GÜVENLİK • Mola":"GÜVENLİK",scale);
        }

        // Existing workers retain their roles and stock. Individual shifts override the global policy only when selected.
        const int EmployeeSlots=6;
        static readonly string[] EmployeeRoles={"Raf görevlisi 1","Raf görevlisi 2","Raf görevlisi 3","Kasiyer","Temizlik","Güvenlik"};
        static readonly string[] EmployeeNames={"Deniz","Ece","Mert","Selin","Arda","Elif"};
        static readonly string[] EmployeeTraits={"Çevik","Dayanıklı","Dengeli","Çevik","Dayanıklı","Dengeli"};
        readonly int[] employeeTraining=new int[EmployeeSlots],employeeShiftOverride=new int[EmployeeSlots];
        int employeeSelected;
        bool EmployeeHired(int slot){
            switch(slot){case 0:return restockerHired;case 1:return secondHired;case 2:return thirdHired;case 3:return cashierHired;case 4:return cleanerHired;case 5:return guardHired;default:return false;}
        }
        int EmployeeShift(int slot)=>employeeShiftOverride[slot]==0?staffShift:employeeShiftOverride[slot]-1;
        float EmployeeSpeedTrait(int slot)=>slot==0||slot==3?1.05f:1f;
        float EmployeeFatigueTrait(int slot)=>slot==1||slot==4 ? .90f:1f;
        void LoadEmployeeProfiles(){
            for(int i=0;i<EmployeeSlots;i++){
                employeeTraining[i]=EmployeeHired(i)?Mathf.Clamp(PlayerPrefs.GetInt("MM.employeeTraining"+i,0),0,3):0;
                employeeShiftOverride[i]=Mathf.Clamp(PlayerPrefs.GetInt("MM.employeeShift"+i,0),0,3);
            }
        }
        void SaveEmployeeProfiles(){
            for(int i=0;i<EmployeeSlots;i++){
                PlayerPrefs.SetInt("MM.employeeTraining"+i,employeeTraining[i]);PlayerPrefs.SetInt("MM.employeeShift"+i,employeeShiftOverride[i]);
            }
        }
        int EmployeeHireCost(int slot){
            switch(slot){case 0:return RestockerCost;case 1:return SecondCost;case 2:return ThirdCost;case 3:return CashierCost;case 4:return CleanerCost;default:return GuardCost;}
        }
        bool EmployeePrerequisite(int slot)=>slot==1?expanded&&restockerHired:slot==2?businessWing&&secondHired:true;
        bool CanEmployeeSpend(int cost)=>money>=cost&&investments<=int.MaxValue-cost;
        void HireEmployee(int slot){
            if(slot<0||slot>=EmployeeSlots||EmployeeHired(slot)||!EmployeePrerequisite(slot))return;
            int cost=EmployeeHireCost(slot);if(!CanEmployeeSpend(cost))return;
            Spend(cost);staffEnergy[slot]=100;staffBreak[slot]=0;
            switch(slot){
                case 0:restockerHired=true;CreateRestocker();break;
                case 1:secondHired=true;CreateSecond();break;
                case 2:thirdHired=true;CreateThird();break;
                case 3:cashierHired=true;CreateCashier();break;
                case 4:cleanerHired=true;CreateServiceStaff();break;
                case 5:guardHired=true;CreateServiceStaff();break;
            }
            message=EmployeeNames[slot]+" ekibe katıldı!";SmartSound(false);Save();
        }
        int EmployeeTrainingCost(int slot)=>120*(employeeTraining[slot]+1);
        void TrainEmployee(int slot){
            if(slot<0||slot>=EmployeeSlots||!EmployeeHired(slot)||employeeTraining[slot]>=3)return;
            int cost=EmployeeTrainingCost(slot);if(!CanEmployeeSpend(cost))return;
            Spend(cost);employeeTraining[slot]++;message=EmployeeNames[slot]+" eğitim tamamladı.";SmartSound(false);Save();
        }
        void HumanResourcesGUI(float x,float y,float width){
            float left=x+20,area=width-40,listWidth=area*.40f,detail=left+listWidth+12,dw=area-listWidth-12;
            int hiredCount=0,restCount=0;float energySum=0;
            for(int i=0;i<EmployeeSlots;i++)if(EmployeeHired(i)){hiredCount++;energySum+=staffEnergy[i];if(StaffResting(i))restCount++;}
            int average=hiredCount==0?0:Mathf.RoundToInt(energySum/hiredCount);
            GUI.Label(new Rect(left,y+139,area,24),$"İK • {hiredCount}/{EmployeeSlots} personel • {restCount} mola • Maaş {DailyPayroll()} ₺",heading);
            GUI.Label(new Rect(left,y+161,area,18),hiredCount==0?"Henüz personel yok":$"Ortalama ekip enerjisi %{average}",uiMicro);
            for(int i=0;i<EmployeeSlots;i++){
                string name=EmployeeRoles[i]+(EmployeeHired(i)?(StaffResting(i)?" • Mola":" %"+Mathf.RoundToInt(staffEnergy[i])):"");
                if(PremiumNav(new Rect(left,y+179+i*40,listWidth,35),name,employeeSelected==i))employeeSelected=i;
            }
            int slot=employeeSelected;bool hired=EmployeeHired(slot);
            GUI.Label(new Rect(detail,y+179,dw,31),EmployeeNames[slot]+" • "+EmployeeTraits[slot],heading);
            GUI.Label(new Rect(detail,y+214,dw,28),slot==0||slot==3?"Yetenek: %5 daha hızlı":slot==1||slot==4?"Yetenek: %10 daha az yorgunluk":"Yetenek: dengeli",small);
            if(!hired){
                GUI.Label(new Rect(detail,y+252,dw,47),EmployeePrerequisite(slot)?"Aday işe alınabilir.":"Önce ilgili market bölgesini ve önceki görevlileri aç.",uiMuted);
                int hire=EmployeeHireCost(slot);GUI.enabled=EmployeePrerequisite(slot)&&CanEmployeeSpend(hire);
                if(GUI.Button(new Rect(detail,y+315,dw,44),"İŞE AL • "+hire+" ₺",btn))HireEmployee(slot);
                GUI.enabled=true;return;
            }
            GUI.Label(new Rect(detail,y+248,dw,24),$"Enerji %{Mathf.RoundToInt(staffEnergy[slot])} • "+EmployeeLiveStatus(slot),uiMuted);
            DrawMeter(new Rect(detail,y+275,dw,9),staffEnergy[slot]/100f);
            string shift=employeeShiftOverride[slot]==0?"Genel / "+ShiftNames[staffShift]:ShiftNames[EmployeeShift(slot)];
            if(GUI.Button(new Rect(detail,y+297,dw,38),"VARDİYA: "+shift+" >",secondaryButton)){employeeShiftOverride[slot]=(employeeShiftOverride[slot]+1)%4;Save();}
            int train=EmployeeTrainingCost(slot);
            GUI.Label(new Rect(detail,y+344,dw,26),$"Eğitim {employeeTraining[slot]}/3 • Hız +%{employeeTraining[slot]*6} • Yorgunluk -%{employeeTraining[slot]*4}",uiMuted);
            GUI.enabled=employeeTraining[slot]<3&&CanEmployeeSpend(train);
            if(GUI.Button(new Rect(detail,y+376,dw,38),employeeTraining[slot]==3?"EĞİTİM MAX":"EĞİTİM • "+train+" ₺",btn))TrainEmployee(slot);
            GUI.enabled=true;
            GUI.Label(new Rect(left,y+429,area,30),"Eğitim kalıcıdır. Bireysel vardiya mevcut işi kesmez; sonraki molayı belirler.",uiMuted);
        }
    }
}
