using System.Collections.Generic;
using UnityEngine;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        const int DailyTarget=12, DailyReward=80;
        static readonly Vector3 BaseWheatField=new Vector3(19.45f,0,5.25f);
        Vector3 WheatField=>BaseWheatField+wheatOffset;
        readonly List<Transform> wheatPlants=new List<Transform>();
        int workerLevel,cashierLevel,wheatReady,wheatInput,dailyStart;
        int cameraRegion=-1;
        float cameraAspect,wheatClock,feedClock,dayClock;
        string dailyDate;
        bool dailyClaimed,muted;
        AudioSource smartAudio;
        AudioClip saleTone,upgradeTone;
        int WorkerCapacity=>3+workerLevel;
        int DailyProgress=>Mathf.Clamp(sales-dailyStart,0,DailyTarget);
        static string Today()=>System.DateTime.Now.ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);
        void LoadSmart(){
            workerLevel=restockerHired?Mathf.Clamp(PlayerPrefs.GetInt("MM.workerLevel",0),0,3):0;
            cashierLevel=cashierHired?Mathf.Clamp(PlayerPrefs.GetInt("MM.cashierLevel",0),0,3):0;
            wheatReady=Mathf.Clamp(PlayerPrefs.GetInt("MM.wheatReady",6),0,6);
            wheatInput=Mathf.Clamp(PlayerPrefs.GetInt("MM.wheatInput",0),0,6);
            dailyDate=PlayerPrefs.GetString("MM.dailyDate","");
            dailyStart=Mathf.Clamp(PlayerPrefs.GetInt("MM.dailyStart",sales),0,sales);
            dailyClaimed=PlayerPrefs.GetInt("MM.dailyClaimed",0)==1;
            muted=PlayerPrefs.GetInt("MM.muted",0)==1;
            CheckDay();
        }
        void CheckDay(){string today=Today();if(string.IsNullOrEmpty(dailyDate)||string.CompareOrdinal(today,dailyDate)>0){dailyDate=today;dailyStart=sales;dailyClaimed=false;}}
        void SaveSmart(){
            PlayerPrefs.SetInt("MM.workerLevel",workerLevel);PlayerPrefs.SetInt("MM.cashierLevel",cashierLevel);
            PlayerPrefs.SetInt("MM.wheatReady",wheatReady);PlayerPrefs.SetInt("MM.wheatInput",wheatInput);
            PlayerPrefs.SetString("MM.dailyDate",dailyDate??Today());PlayerPrefs.SetInt("MM.dailyStart",dailyStart);
            PlayerPrefs.SetInt("MM.dailyClaimed",dailyClaimed?1:0);PlayerPrefs.SetInt("MM.muted",muted?1:0);
        }
        void BuildWheat(){
            wheatRoot=Root("Taşınabilir buğday tarlası",Vector3.zero);primaryCapture=wheatRoot;
            Color gold=new Color(.94f,.67f,.18f);
            Box("Buğday tarlası",WheatField+Vector3.up*.14f,new Vector3(1.70f,.28f,1.10f),wood);
            Box("Toprak",WheatField+Vector3.up*.29f,new Vector3(1.52f,.10f,.94f),new Color(.43f,.28f,.14f));
            for(int i=0;i<6;i++){
                Vector3 pos=WheatField+new Vector3((i%3-1)*.43f,.34f,(i/3-.5f)*.38f);
                Transform plant=Root("Buğday",pos);plant.SetParent(wheatRoot,true);
                for(int j=-1;j<=1;j++){
                    Box("Sap",new Vector3(j*.095f,.22f,0),new Vector3(.045f,.44f,.045f),green,plant);
                    Shape("Başak",PrimitiveType.Sphere,new Vector3(j*.095f,.49f,0),new Vector3(.12f,.25f,.12f),gold,plant);
                }
                wheatPlants.Add(plant);
            }
            EndFixtureCapture();RefreshWheat();
        }
        void RefreshWheat(){for(int i=0;i<wheatPlants.Count;i++){bool show=i<wheatReady;if(wheatPlants[i].gameObject.activeSelf!=show)wheatPlants[i].gameObject.SetActive(show);}}
        void TickSmart(float dt,Vector3 position){
            dayClock+=dt;if(dayClock>=5f){dayClock=0;CheckDay();}
            if(!production)return;
            wheatClock+=dt;if(wheatClock>=2.5f){wheatClock=0;if(wheatReady<6){wheatReady++;RefreshWheat();}}
            // Field is connected to oven by an abstract feed channel; no bag space used.
            if(actionTimer<=0&&Vector3.Distance(position,WheatField)<1.65f&&wheatReady>0&&wheatInput<6){
                wheatReady--;wheatInput++;actionTimer=.25f;message="Buğday fırına aktarıldı!";RefreshWheat();
            }
            feedClock+=dt;
            if((restockerHired||specialistHired)&&feedClock>=ProductionFeedInterval){
                feedClock=0;
                // Keep milk available for the milk shelf. Both transfers conserve inventory.
                if(cheeseInput<2&&extraReady[2]>2){extraReady[2]--;cheeseInput++;Refresh();}
                if(wheatInput<3&&wheatReady>0){wheatReady--;wheatInput++;RefreshWheat();}
            }
        }
        bool DoorClear(){
            if(player!=null&&(player.position-Door).sqrMagnitude<.81f)return false;
            foreach(var b in buyers)if(b.body!=null&&(b.body.position-Door).sqrMagnitude<.81f)return false;
            return true;
        }
        // Soft local separation only; preserve existing route endpoints and progress.
        Vector3 SmartStep(Transform body,Vector3 dest,float step){
            Vector3 from=body.position,dir=dest-from;
            if(dir.sqrMagnitude<.015f)return RoutePointClear(dest)?dest:from;
            Vector3 forward=dir.normalized,side=Vector3.Cross(Vector3.up,forward);
            Vector3 straight=Vector3.MoveTowards(from,dest,step);
            if(dir.sqrMagnitude<.36f&&RoutePointClear(straight))return straight;
            float push=0;
            foreach(var b in buyers)AddAvoidance(body,b.body,from,forward,side,ref push);
            AddAvoidance(body,stockWorker,from,forward,side,ref push);
            AddAvoidance(body,secondWorker,from,forward,side,ref push);
            AddAvoidance(body,thirdWorker,from,forward,side,ref push);
            AddAvoidance(body,cashier,from,forward,side,ref push);
            AddAvoidance(body,cleaner,from,forward,side,ref push);AddAvoidance(body,guard,from,forward,side,ref push);
            AddAvoidance(body,player,from,forward,side,ref push);
            if(Mathf.Abs(push)>.01f){
                Vector3 candidate=Vector3.MoveTowards(from,from+(forward+side*Mathf.Clamp(push,-.65f,.65f)).normalized,step);
                if(RoutePointClear(candidate)&&(dest-candidate).sqrMagnitude<dir.sqrMagnitude)return candidate;
            }
            if(RoutePointClear(straight))return straight;
            // Do not fall back to a straight step through solid shelves.
            float sign=push<0?-1f:1f;
            for(int i=0;i<2;i++){
                Vector3 candidate=Vector3.MoveTowards(from,from+(forward+side*sign*1.35f).normalized,step);
                if(RoutePointClear(candidate))return candidate;
                sign=-sign;
            }
            return from;
        }
        static void AddAvoidance(Transform self,Transform other,Vector3 from,Vector3 forward,Vector3 side,ref float push){
            if(other==null||other==self||!other.gameObject.activeInHierarchy)return;
            Vector3 delta=other.position-from;delta.y=0;float distance=delta.magnitude;
            if(distance>=.88f||Vector3.Dot(delta,forward)<0)return;
            float lateral=Vector3.Dot(delta,side);
            push+=(lateral>.03f?-1f:1f)*Mathf.Clamp01((.88f-distance)/.55f);
        }
        void SetupSmartAudio(){
            if(cam!=null&&cam.GetComponent<AudioListener>()==null)cam.gameObject.AddComponent<AudioListener>();
            smartAudio=gameObject.AddComponent<AudioSource>();smartAudio.playOnAwake=false;smartAudio.spatialBlend=0;smartAudio.volume=.30f;
            saleTone=MakeTone("Kasa onayı",740,1100,.19f);
            upgradeTone=MakeTone("Geliştirme",440,880,.20f);
        }
        static AudioClip MakeTone(string name,float a,float b,float duration){
            const int rate=22050;int count=Mathf.RoundToInt(rate*duration);float[] data=new float[count];float phase=0;
            for(int i=0;i<count;i++){
                float t=(float)i/count;phase+=2f*Mathf.PI*Mathf.Lerp(a,b,t)/rate;
                float envelope=Mathf.Min(1,t*30)*Mathf.Pow(1-t,2);
                data[i]=(Mathf.Sin(phase)*.40f+Mathf.Sin(phase*2f)*.075f+Mathf.Sin(phase*3f)*.025f)*envelope;
            }
            AudioClip clip=AudioClip.Create(name,count,1,rate,false);clip.SetData(data,0);return clip;
        }
        void SmartSound(bool sale){
            if(muted||audioBackground||smartAudio==null)return;
            AudioClip clip=sale?saleTone:upgradeTone;if(clip==null)return;
            audioDuck=Mathf.Max(audioDuck,sale?.18f:.12f);
            smartAudio.PlayOneShot(clip,sale?.88f:.76f);
        }
        void DestroySmartAudio(){if(saleTone!=null)Destroy(saleTone);if(upgradeTone!=null)Destroy(upgradeTone);}
        void SmartGUI(float w,float h,float scale){
            if(showManagement&&!businessPanel){
            GUI.Box(new Rect(14,266,205,105),"",panel);
            GUI.Label(new Rect(25,268,185,26),"GÜNLÜK HEDEF",small);
            GUI.Label(new Rect(25,294,185,25),$"SATIŞ {DailyProgress}/{DailyTarget}",small);
            GUI.enabled=!dailyClaimed&&DailyProgress>=DailyTarget;
            if(GUI.Button(new Rect(24,324,185,38),dailyClaimed?"ÖDÜL ALINDI":$"ÖDÜL AL {DailyReward} ₺",btn)){
                ClaimDailySales();
            }
            GUI.enabled=true;
            }
            if(showManagement&&!businessPanel&&restockerHired){
                int cost=85*(workerLevel+1);GUI.enabled=workerLevel<3&&money>=cost;
                if(GUI.Button(new Rect(w-243,246,229,38),workerLevel>=3?"RAF GÖREV. MAX":$"RAF SV {workerLevel+1}  +{cost} ₺",btn)){
                    Spend(cost);workerLevel++;BuildWorkerGoods();Refresh();message="Raf görevlisi geliştirildi!";SmartSound(false);Save();
                }GUI.enabled=true;
            }
            if(showManagement&&!businessPanel&&cashierHired){
                int cost=100*(cashierLevel+1);GUI.enabled=cashierLevel<3&&money>=cost;
                if(GUI.Button(new Rect(w-243,290,229,38),cashierLevel>=3?"KASİYER MAX":$"KASA SV {cashierLevel+1}  +{cost} ₺",btn)){
                    Spend(cost);cashierLevel++;message="Kasiyer geliştirildi!";SmartSound(false);Save();
                }GUI.enabled=true;
            }
            if(showManagement&&!businessPanel&&GUI.Button(new Rect(w-243,334,229,38),muted?"SES: KAPALI":"SES: AÇIK",btn)){muted=!muted;ApplyMobileOptions();SaveMobileOptions();Save();}
            if(production){LabelAt(WheatField+Vector3.up*1.1f,$"BUĞDAY {wheatReady}/6",scale);}
        }
    }
}
