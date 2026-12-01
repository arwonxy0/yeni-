using System.Collections.Generic;
using UnityEngine;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        const float CityMinX=-44f,CityMaxX=44f,CityMinZ=-55f,CityMaxZ=-20f;
        static readonly Vector3 CitySpawn=new Vector3(0,0,-22.5f);
        static readonly Vector3[] CityBranchCenters={new Vector3(-13,0,-45),new Vector3(0,0,-45),new Vector3(13,0,-45)};
        static readonly string[] CityBranchSigns={"MINI MARKET","FRESH MARKET","PREMIUM MARKET"};
        static readonly Color[] CityBranchColors={new Color(.25f,.59f,.42f),new Color(.24f,.45f,.73f),new Color(.65f,.46f,.19f)};
        struct CityObstacle {public Vector3 center;public float x,z;}
        readonly List<CityObstacle> cityObstacles=new List<CityObstacle>();
        readonly Transform[] cityDoors=new Transform[BranchCount];
        readonly Transform[] cityStatusLights=new Transform[BranchCount];
        Transform cityRoot;
        bool cityMode,cityBranchPanel,cityOldFocus;
        int cityVisited,cityNearBranch=-1;
        Vector3 cityReturn;
        float cityCameraSize;
        float cityZoom=1f;
        static float CityZoomStep(float current,int direction)=>Mathf.Clamp(current+direction*.15f,.85f,1.6f);
        void LoadCity(){cityVisited=PlayerPrefs.GetInt("MM.cityVisited",0)&2047;LoadVehicle();}
        void SaveCity(){PlayerPrefs.SetInt("MM.cityVisited",cityVisited);SaveVehicle();}
        void CitySolid(Vector3 center,float halfX,float halfZ){
            cityObstacles.Add(new CityObstacle{center=center,x=halfX+.24f,z=halfZ+.24f});
        }
        bool CityBlocked(Vector3 p){
            if(p.x<CityMinX||p.x>CityMaxX||p.z<CityMinZ||p.z>CityMaxZ)return true;
            foreach(var o in cityObstacles)if(InBox(p,o.center,o.x,o.z))return true;
            return false;
        }
        void CityBox(string n,Vector3 p,Vector3 size,Color c){WorldBox(n,p,size,c,cityRoot);}
        Transform cityDetailRoot,cityFineDetailRoot;
        static readonly float[] CityDetailCurbs={-37.72f,-32.28f};
        void BuildCityRevolution(){
            // All new city infrastructure is cosmetic and shares five static meshes.
            cityDetailRoot=CityAmbientRoot("Şehir premium detayları",Vector3.zero);
            var curb=new UltraBatch();var paving=new UltraBatch();var paint=new UltraBatch();var facade=new UltraBatch();var glass=new UltraBatch();
            foreach(float z in CityDetailCurbs){
                UltraBox(curb,new Vector3(0,.012f,z),new Vector3(87.6f,.035f,.09f));
                for(int x=-43;x<=43;x+=2)UltraBox(paving,new Vector3(x,.007f,z+(z< -35f?-1.35f:1.35f)),new Vector3(.025f,.012f,2.25f));
            }
            // Fine roadside markings stay inside asphalt, clear of the existing crossing stripes.
            for(int x=-42;x<=42;x+=3){
                if(Mathf.Abs(x)<3||Mathf.Abs(x-32)<3||Mathf.Abs(x+32)<3)continue;
                foreach(float z in new[]{-37.43f,-32.57f})UltraBox(paint,new Vector3(x,-.009f,z),new Vector3(1.7f,.009f,.045f));
            }
            for(int id=0;id<CityBranchCenters.Length;id++){
                Vector3 p=CityBranchCenters[id];
                UltraBox(facade,p+new Vector3(0,3.54f,0),new Vector3(8.76f,.075f,5.88f));
                for(int side=-1;side<=1;side+=2){
                    UltraBox(facade,p+new Vector3(side*4.28f,1.58f,3.04f),new Vector3(.16f,2.7f,.09f));
                    UltraBox(glass,p+new Vector3(side*2.7f,1.88f,3.166f),new Vector3(1.72f,.055f,.012f));
                    UltraBox(glass,p+new Vector3(side*2.7f-.65f,1.42f,3.166f),new Vector3(.055f,.85f,.012f));
                }
            }
            // Painted direction arrows and crossing stop bars use the existing combined paint mesh.
            foreach(float crossing in CityCrossings){
                UltraBox(paint,new Vector3(crossing-4.1f,-.008f,-36.30f),new Vector3(.12f,.010f,1.90f));
                UltraBox(paint,new Vector3(crossing+4.1f,-.008f,-33.70f),new Vector3(.12f,.010f,1.90f));
            }
            foreach(int x in new[]{-22,-11,11,22})foreach(int direction in new[]{-1,1}){
                float z=direction>0?-36.25f:-33.75f;
                UltraBox(paint,new Vector3(x,-.008f,z),new Vector3(1.20f,.010f,.11f));
                UltraBox(paint,new Vector3(x+direction*.60f,-.008f,z),new Vector3(.12f,.010f,.58f));
                UltraBox(paint,new Vector3(x+direction*.78f,-.008f,z),new Vector3(.24f,.010f,.28f));
            }
            // District facade detail remains inside the existing buildings' footprints.
            foreach(int side in new[]{-1,1}){
                foreach(int bx in new[]{32,40}){
                    float x=side*bx,height=bx==32?(side<0?3.8f:5.2f):3f;
                    Vector3 p=new Vector3(x,0,bx==32?-24.9f:-25f);
                    UltraBox(facade,p+new Vector3(0,height+.26f,0),new Vector3(7.7f,.08f,5.6f));
                    foreach(int edge in new[]{-1,1}){
                        UltraBox(facade,p+new Vector3(edge*3.65f,height*.5f,-2.74f),new Vector3(.12f,height,.08f));
                        for(int floor=0;floor<Mathf.FloorToInt(height/1.1f);floor++){
                            UltraBox(glass,p+new Vector3(edge*2.15f,.93f+floor*1.1f,-2.79f),new Vector3(1.30f,.045f,.025f));
                        }
                    }
                    for(int floor=1;floor<Mathf.FloorToInt(height/1.1f);floor++)
                        UltraBox(facade,p+new Vector3(0,floor*1.1f,-2.76f),new Vector3(7.38f,.06f,.065f));
                }
                // Painted parking bays and plaza borders are flat, with no new collision volumes.
                for(int j=-5;j<=5;j+=2){
                    UltraBox(paving,new Vector3(side*33+j,.014f,-38.10f),new Vector3(.035f,.010f,.65f));
                    UltraBox(paving,new Vector3(side*33+j,.014f,-40.65f),new Vector3(.035f,.010f,.65f));
                }
            }
            // Existing park path and plazas receive flush paving joints, never obstacles.
            for(int j=-3;j<=3;j++)UltraBox(paving,new Vector3(-13,.023f,-26.5f+j),new Vector3(1.88f,.008f,.026f));
            foreach(int side in new[]{-1,1})for(int j=-6;j<=6;j+=2){
                UltraBox(paving,new Vector3(side*33+j,.009f,-39.4f),new Vector3(.025f,.012f,3.2f));
            }
            UltraRenderer(cityDetailRoot,"Şehir bordürleri",curb,new Color(.72f,.73f,.70f));
            UltraRenderer(cityDetailRoot,"Kaldırım taş derzleri",paving,new Color(.46f,.49f,.49f));
            UltraRenderer(cityDetailRoot,"Yol kenar işaretleri",paint,ivory);
            UltraRenderer(cityDetailRoot,"Şube mimari profilleri",facade,new Color(.23f,.31f,.35f));
            UltraRenderer(cityDetailRoot,"Şube cam yansımaları",glass,new Color(.84f,.93f,.95f));
            BuildCityOverhaulDetails();
            BuildLivingCityStreetDetails();
            BuildCityArchitecturePlus();
            ApplyCityDetailQuality();
        }
        void BuildCityOverhaulDetails(){
            // All additions are static, batched and confined to existing surfaces.
            var stone=new UltraBatch();var trim=new UltraBatch();var windows=new UltraBatch();
            var greenway=new UltraBatch();var gold=new UltraBatch();var road=new UltraBatch();
            foreach(int side in new[]{-1,1}){
                foreach(int bx in new[]{32,40}){
                    float x=side*bx,h=bx==32?(side<0?3.8f:5.2f):3f;
                    Vector3 p=new Vector3(x,0,bx==32?-24.9f:-25f);
                    for(int floor=0;floor<Mathf.FloorToInt(h/1.1f);floor++){
                        for(int col=-1;col<=1;col++){
                            UltraBox(windows,p+new Vector3(col*2.15f,.7f+floor*1.1f,2.715f),new Vector3(1.38f,.68f,.045f));
                            UltraBox(trim,p+new Vector3(col*2.15f,.34f+floor*1.1f,2.75f),new Vector3(1.50f,.075f,.15f));
                        }
                        UltraBox(stone,p+new Vector3(0,1.08f+floor*1.1f,2.72f),new Vector3(7.4f,.065f,.07f));
                    }
                    UltraBox(trim,p+new Vector3(0,h+.25f,0),new Vector3(6.7f,.10f,4.7f));
                    UltraBox(stone,p+new Vector3(1.7f,h+.46f,.5f),new Vector3(.9f,.32f,.7f));
                }
                // Plaza borders, patterned paving and park paths are flush with the ground.
                for(int j=-6;j<=6;j++){
                    UltraBox(stone,new Vector3(side*33+j,.025f,-39.4f),new Vector3(.025f,.012f,3.8f));
                }
                foreach(float z in new[]{-41.38f,-37.42f})
                    UltraBox(trim,new Vector3(side*33,.024f,z),new Vector3(13.6f,.012f,.06f));
                for(int j=0;j<5;j++){
                    UltraBox(greenway,new Vector3(-13+side*2.9f,.019f,-29.9f+j*1.65f),new Vector3(.8f,.012f,.48f));
                    UltraBox(gold,new Vector3(-13+side*2.9f,.028f,-29.9f+j*1.65f),new Vector3(.20f,.014f,.20f));
                }
                // Parking bay paint around the existing parked vehicles.
                for(int k=0;k<2;k++){
                    float x=side*(6.6f+k*11.8f);
                    foreach(int edge in new[]{-1,1})
                        UltraBox(road,new Vector3(x+edge*1.12f,.012f,-51.8f),new Vector3(.055f,.012f,3.75f));
                    UltraBox(road,new Vector3(x,.012f,-53.65f),new Vector3(2.24f,.012f,.055f));
                }
            }
            // Road studs remain in the center line, outside pedestrian crossings.
            for(int x=-42;x<=42;x+=2){
                if(Mathf.Abs(x)<3||Mathf.Abs(x-32)<3||Mathf.Abs(x+32)<3)continue;
                UltraBox(gold,new Vector3(x,-.004f,-35f),new Vector3(.15f,.015f,.13f));
            }
            // Sports court: penalty boxes and a segmented center circle.
            foreach(int side in new[]{-1,1}){
                float x=-32+side*4.1f;
                UltraBox(road,new Vector3(x,.025f,-47),new Vector3(.055f,.012f,3.1f));
                foreach(int edge in new[]{-1,1})
                    UltraBox(road,new Vector3(-32+side*4.85f,.025f,-47+edge*1.55f),new Vector3(1.5f,.012f,.055f));
            }
            for(int i=0;i<24;i++){
                float angle=i*Mathf.PI*2f/24f;
                UltraBox(road,new Vector3(-32+Mathf.Cos(angle)*1.05f,.025f,-47+Mathf.Sin(angle)*1.05f),new Vector3(.18f,.012f,.18f));
            }
            UltraRenderer(cityDetailRoot,"Şehir mimari taşları",stone,new Color(.73f,.74f,.72f));
            UltraRenderer(cityDetailRoot,"Şehir mimari metal",trim,new Color(.24f,.31f,.37f));
            UltraRenderer(cityDetailRoot,"Arka cephe camları",windows,new Color(.42f,.65f,.76f));
            UltraRenderer(cityDetailRoot,"Park bitki desenleri",greenway,new Color(.22f,.43f,.27f));
            UltraRenderer(cityDetailRoot,"Şehir sarı detayları",gold,new Color(.89f,.72f,.28f));
            UltraRenderer(cityDetailRoot,"Otopark ve spor çizgileri",road,ivory);
        }
        void BuildLivingCityStreetDetails(){
            var poles=new UltraBatch();var signs=new UltraBatch();var pale=new UltraBatch();
            var flowers=new UltraBatch();var foliage=new UltraBatch();
            foreach(int side in new[]{-1,1}){
                // Signs are placed inside existing district building footprints, not on walkable paths.
                foreach(int bx in new[]{32,40}){
                    float x=side*bx,z=bx==32?-24.9f:-25f;
                    UltraBox(poles,new Vector3(x-2.8f,1.15f,z-2.75f),new Vector3(.13f,2.1f,.12f));
                    UltraBox(signs,new Vector3(x-2.8f,1.9f,z-2.84f),new Vector3(.65f,.44f,.08f));
                    UltraBox(pale,new Vector3(x-2.8f,1.9f,z-2.89f),new Vector3(.37f,.055f,.025f));
                }
                // Flower-bed decals and sidewalk tactile markings add no physical obstacles.
                for(int k=0;k<6;k++){
                    float x=-13+side*(2.5f+(k%2)*.4f),z=-29f+k*.9f;
                    UltraBox(foliage,new Vector3(x,.030f,z),new Vector3(.29f,.012f,.28f));
                    UltraBox(flowers,new Vector3(x,.039f,z),new Vector3(.13f,.012f,.13f));
                }
            }
            foreach(float crossing in CityCrossings)foreach(float z in new[]{-38.05f,-31.95f})
                for(int col=-4;col<=4;col++)for(int row=0;row<2;row++)
                    UltraBox(pale,new Vector3(crossing+col*.25f,.024f,z+row*.16f),new Vector3(.09f,.012f,.09f));
            UltraRenderer(cityDetailRoot,"Şehir tabela profilleri",poles,new Color(.25f,.29f,.31f));
            UltraRenderer(cityDetailRoot,"Mahalle yön levhaları",signs,new Color(.20f,.44f,.62f));
            UltraRenderer(cityDetailRoot,"Yaya geçidi dokulu zemin",pale,new Color(.86f,.76f,.48f));
            UltraRenderer(cityDetailRoot,"Park çiçek renkleri",flowers,new Color(.86f,.34f,.46f));
            UltraRenderer(cityDetailRoot,"Park bitki örtüsü",foliage,new Color(.25f,.49f,.31f));
        }
        void BuildCityArchitecturePlus(){
            cityFineDetailRoot=new GameObject("Şehir yüksek kalite mimarisi").transform;
            cityFineDetailRoot.SetParent(cityDetailRoot,false);
            var graphite=new UltraBatch();var cream=new UltraBatch();var brick=new UltraBatch();
            var blueGlass=new UltraBatch();var amber=new UltraBatch();var silver=new UltraBatch();
            var timberBatch=new UltraBatch();var grassBatch=new UltraBatch();
            // The six district buildings receive distinct, three-dimensional architectural details.
            Vector3[] centers={new Vector3(-32,0,-24.9f),new Vector3(-40,0,-25),new Vector3(32,0,-24.9f),new Vector3(40,0,-25),new Vector3(32,0,-45),new Vector3(40,0,-45)};
            float[] heights={3.8f,3f,5.2f,3f,3f,3.4f};
            for(int id=0;id<centers.Length;id++){
                Vector3 p=centers[id];float h=heights[id];
                for(int side=-1;side<=1;side+=2){
                    for(int floor=0;floor<Mathf.FloorToInt(h/1.1f);floor++){
                        float y=.7f+floor*1.1f;
                        for(int col=-1;col<=1;col++){
                            float z=col*1.56f;
                            UltraBox(graphite,p+new Vector3(side*3.77f,y,z),new Vector3(.045f,.80f,1.18f));
                            UltraBox(blueGlass,p+new Vector3(side*3.80f,y,z),new Vector3(.025f,.65f,1.00f));
                            UltraBox(silver,p+new Vector3(side*3.82f,y,z),new Vector3(.018f,.66f,.035f));
                            UltraBox(cream,p+new Vector3(side*3.81f,y-.38f,z),new Vector3(.12f,.06f,1.22f));
                            if(id==0&&floor>0){
                                UltraBox(cream,p+new Vector3(side*3.86f,y-.43f,z),new Vector3(.22f,.11f,1.38f));
                                UltraBox(graphite,p+new Vector3(side*3.95f,y-.21f,z),new Vector3(.035f,.34f,1.30f));
                            }
                        }
                        UltraBox(id==0||id==1?brick:silver,p+new Vector3(side*3.77f,y+.39f,0),new Vector3(.055f,.065f,5.34f));
                    }
                    // Roof parapets and mechanical vents are entirely above the existing roof.
                    UltraBox(cream,p+new Vector3(side*3.67f,h+.38f,0),new Vector3(.13f,.24f,5.28f));
                    UltraBox(graphite,p+new Vector3(0,h+.38f,side*2.52f),new Vector3(7.34f,.24f,.13f));
                    UltraBox(silver,p+new Vector3(side*1.28f,h+.49f,-.8f),new Vector3(.80f,.35f,.63f));
                    for(int vent=0;vent<5;vent++)
                        UltraBox(graphite,p+new Vector3(side*1.28f,h+.55f+vent*.035f,-1.13f),new Vector3(.61f,.014f,.02f));
                }
                if(id==1){
                    for(int stripe=0;stripe<8;stripe++)UltraBox(stripe%2==0?brick:cream,p+new Vector3(-2.8f+stripe*.8f,2.1f,-2.83f),new Vector3(.79f,.14f,.22f));
                }
                if(id==4||id==5){
                    UltraBox(graphite,p+new Vector3(0,1.08f,2.72f),new Vector3(2.5f,2.0f,.07f));
                    for(int slat=0;slat<10;slat++)UltraBox(silver,p+new Vector3(0,.18f+slat*.19f,2.77f),new Vector3(2.38f,.055f,.025f));
                    foreach(int edge in new[]{-1,1})UltraBox(amber,p+new Vector3(edge*1.29f,1.08f,2.79f),new Vector3(.06f,2.0f,.03f));
                }
            }
            // Storefront side glazing, door handles, roof equipment; no entrance obstruction.
            foreach(Vector3 p in CityBranchCenters){
                foreach(int side in new[]{-1,1}){
                    UltraBox(silver,p+new Vector3(side*.43f,1.18f,3.172f),new Vector3(.055f,.40f,.045f));
                    for(int col=-1;col<=1;col++){
                        UltraBox(graphite,p+new Vector3(side*4.52f,1.65f,col*1.70f),new Vector3(.06f,1.42f,1.28f));
                        UltraBox(blueGlass,p+new Vector3(side*4.56f,1.65f,col*1.70f),new Vector3(.025f,1.25f,1.10f));
                        UltraBox(silver,p+new Vector3(side*4.58f,1.65f,col*1.70f),new Vector3(.02f,1.25f,.04f));
                    }
                    UltraBox(graphite,p+new Vector3(side*2.2f,3.69f,-.8f),new Vector3(1.05f,.24f,.75f));
                    UltraBox(silver,p+new Vector3(side*2.2f,3.83f,-.8f),new Vector3(.98f,.045f,.68f));
                }
            }
            // Road drainage, utility covers, tactile paving and decorative surface patterns.
            for(int x=-42;x<=42;x+=4){
                if(Mathf.Abs(x)<3||Mathf.Abs(x-32)<3||Mathf.Abs(x+32)<3)continue;
                foreach(float z in new[]{-37.48f,-32.52f}){
                    UltraBox(graphite,new Vector3(x,-.004f,z),new Vector3(.42f,.012f,.28f));
                    for(int slot=-2;slot<=2;slot++)UltraBox(silver,new Vector3(x+slot*.07f,.004f,z),new Vector3(.025f,.008f,.22f));
                }
                UltraBox(graphite,new Vector3(x,.015f,-30.1f),new Vector3(.38f,.014f,.38f));
                UltraBox(silver,new Vector3(x,.024f,-30.1f),new Vector3(.29f,.008f,.045f));
            }
            foreach(int side in new[]{-1,1}){
                for(int j=0;j<7;j++){
                    float x=-13+side*2.85f,z=-29.4f+j*.95f;
                    UltraBox(timberBatch,new Vector3(x,.047f,z),new Vector3(.46f,.025f,.46f));
                    UltraBox(grassBatch,new Vector3(x,.064f,z),new Vector3(.35f,.018f,.35f));
                    UltraBox(amber,new Vector3(x,.080f,z),new Vector3(.13f,.02f,.13f));
                }
                for(int j=-5;j<=5;j++){
                    float x=side*33+j;
                    UltraBox(cream,new Vector3(x,.039f,-39.4f+(j%2==0?.75f:-.75f)),new Vector3(.65f,.012f,.65f));
                }
            }
            UltraRenderer(cityFineDetailRoot,"Mimari antrasit profiller",graphite,new Color(.19f,.24f,.27f));
            UltraRenderer(cityFineDetailRoot,"Taş mimari detaylar",cream,new Color(.83f,.80f,.73f));
            UltraRenderer(cityFineDetailRoot,"Tuğla ve kafe detayları",brick,new Color(.64f,.34f,.23f));
            UltraRenderer(cityFineDetailRoot,"Cephe cam panelleri",blueGlass,new Color(.34f,.57f,.68f));
            UltraRenderer(cityFineDetailRoot,"Sarı kent işaretleri",amber,new Color(.95f,.71f,.24f));
            UltraRenderer(cityFineDetailRoot,"Metal ızgaralar ve çerçeveler",silver,new Color(.60f,.66f,.68f));
            UltraRenderer(cityFineDetailRoot,"Ahşap peyzaj detayları",timberBatch,new Color(.46f,.32f,.21f));
            UltraRenderer(cityFineDetailRoot,"Yeşil peyzaj detayları",grassBatch,new Color(.32f,.57f,.30f));
        }
        void ApplyCityDetailQuality(){
            if(cityDetailRoot!=null&&cityDetailRoot.gameObject.activeSelf!=(graphicsChoice>0))cityDetailRoot.gameObject.SetActive(graphicsChoice>0);
            if(cityFineDetailRoot!=null&&cityFineDetailRoot.gameObject.activeSelf!=(graphicsChoice>=2))cityFineDetailRoot.gameObject.SetActive(graphicsChoice>=2);
        }
        void CityBuilding(Vector3 p,int id){
            Color accent=CityBranchColors[id];
            RoundBox("Şube dış cephe",p+Vector3.up*1.65f,new Vector3(9f,3.3f,6f),new Color(.84f,.83f,.77f),cityRoot);
            RoundBox("Şube çatı",p+Vector3.up*3.35f,new Vector3(9.4f,.35f,6.4f),accent,cityRoot);
            // Facade faces the public walkway on positive Z.
            CityBox("Şube giriş",p+new Vector3(0,1.08f,3.05f),new Vector3(1.7f,2.1f,.12f),ink);
            CityBox("Şube cam kapı",p+new Vector3(0,1.20f,3.13f),new Vector3(1.46f,1.75f,.05f),new Color(.41f,.68f,.78f));
            for(int side=-1;side<=1;side+=2){
                CityBox("Şube vitrin",p+new Vector3(side*2.7f,1.43f,3.08f),new Vector3(2.4f,1.75f,.08f),ink);
                CityBox("Şube vitrin cam",p+new Vector3(side*2.7f,1.43f,3.13f),new Vector3(2.17f,1.52f,.04f),new Color(.54f,.76f,.81f));
                CityBox("Şube vitrin çıta",p+new Vector3(side*2.7f,1.43f,3.17f),new Vector3(.055f,1.52f,.04f),ivory);
                for(int stripe=0;stripe<4;stripe++)CityBox("Şube tente",p+new Vector3(side*(.55f+stripe*1.05f),2.40f,3.30f),new Vector3(1.02f,.14f,.58f),stripe%2==0?accent:ivory);
            }
            // WorldSign faces negative Z; rotate its whole local coordinate frame toward the city walkway.
            Transform signRoot=new GameObject("Şube tabelası").transform;
            signRoot.SetParent(cityRoot,false);signRoot.localPosition=p+new Vector3(0,2.96f,3.18f);signRoot.localRotation=Quaternion.Euler(0,180,0);
            WorldSign(CityBranchSigns[id],Vector3.zero,6.0f,accent,signRoot);
            cityStatusLights[id]=Shape("Şube durum ışığı",PrimitiveType.Sphere,p+new Vector3(1.14f,2.06f,3.16f),new Vector3(.20f,.20f,.10f),coral,cityRoot);
            cityDoors[id]=new GameObject("Şube etkileşim noktası").transform;cityDoors[id].SetParent(cityRoot,false);cityDoors[id].localPosition=p+new Vector3(0,0,4.35f);
            CityBox("Şube giriş karosu",p+new Vector3(0,.016f,4.10f),new Vector3(2.2f,.028f,1.65f),accent);
            CitySolid(p,4.7f,3.2f);
        }
        void CityDepot(){
            Vector3 p=new Vector3(13,0,-26.5f);
            RoundBox("Şehir depo binası",p+Vector3.up*1.55f,new Vector3(8,3.1f,5.5f),new Color(.65f,.69f,.72f),cityRoot);
            CityBox("Depo çatı",p+Vector3.up*3.22f,new Vector3(8.35f,.25f,5.8f),ink);
            CityBox("Depo yükleme kapısı",p+new Vector3(0,1.15f,-2.79f),new Vector3(3.0f,2.25f,.09f),metal);
            for(int j=0;j<7;j++)CityBox("Depo kapı şeridi",p+new Vector3(0,.20f+j*.29f,-2.85f),new Vector3(2.95f,.035f,.04f),ink);
            WorldSign("DEPOT",p+new Vector3(0,2.86f,-2.88f),4.6f,teal,cityRoot);
            CitySolid(p,4.2f,2.95f);
        }
        void CityPark(){
            Vector3 center=new Vector3(-13,0,-26.5f);
            CityBox("Park zemini",center+Vector3.down*.025f,new Vector3(9.5f,.04f,8.0f),new Color(.32f,.58f,.33f));
            CityBox("Park yürüyüş yolu",center+Vector3.up*.005f,new Vector3(2.0f,.024f,7.8f),landscapeWalk);
            for(int side=-1;side<=1;side+=2){
                for(int k=-1;k<=1;k++){
                    Vector3 p=center+new Vector3(side*3.45f,0,k*2.45f);
                    WorldTree(p,cityRoot);CitySolid(p,.40f,.40f);
                }
                Vector3 bench=center+new Vector3(side*2.05f,0,-1.2f);
                WorldBench(bench,cityRoot);CitySolid(bench,.72f,.32f);
            }
            CityBox("Park çiçek bandı",center+new Vector3(0,.08f,3.7f),new Vector3(1.6f,.16f,.45f),brass);
            CitySolid(center+new Vector3(0,0,3.7f),.8f,.25f);
        }
        void CityCar(Vector3 p,Color c){
            RoundBox("Park etmiş araç",p+Vector3.up*.43f,new Vector3(1.55f,.65f,3.0f),c,cityRoot);
            RoundBox("Araç kabin",p+new Vector3(0,.90f,-.2f),new Vector3(1.33f,.54f,1.50f),new Color(.23f,.38f,.46f),cityRoot);
            for(int side=-1;side<=1;side+=2)for(int axle=-1;axle<=1;axle+=2){
                Transform w=Shape("Araç tekerlek",PrimitiveType.Cylinder,p+new Vector3(side*.71f,.24f,axle*.91f),new Vector3(.46f,.14f,.46f),dark,cityRoot);w.localRotation=Quaternion.Euler(0,0,90);
            }
            // Additional parked-car trim remains inside the original obstacle dimensions.
            for(int side=-1;side<=1;side+=2){
                CityBox("Park araç farı",p+new Vector3(side*.48f,.45f,1.48f),new Vector3(.27f,.15f,.035f),ivory);
                CityBox("Park araç stopu",p+new Vector3(side*.48f,.45f,-1.48f),new Vector3(.25f,.14f,.035f),coral);
            }
            CityBox("Park araç plaka",p+new Vector3(0,.34f,-1.50f),new Vector3(.36f,.11f,.025f),ivory);
            CitySolid(p,.85f,1.55f);
        }
        void BuildCity(){
            if(cityRoot!=null)return;
            cityRoot=Root("ŞEHİR BÖLGESİ",Vector3.zero);
            CityBox("Şehir zemin tabanı",new Vector3(0,-.24f,-37.5f),new Vector3(42,.42f,37),landscapeGrass);
            CityBox("Şehir kuzey kaldırım",new Vector3(0,-.075f,-30.7f),new Vector3(41,.15f,3.3f),landscapeWalk);
            CityBox("Şehir asfalt",new Vector3(0,-.11f,-35.0f),new Vector3(41,.17f,5.2f),landscapeRoad);
            CityBox("Şehir güney kaldırım",new Vector3(0,-.075f,-39.2f),new Vector3(41,.15f,3.2f),landscapeWalk);
            CityBox("Şehir merkez yürüyüş yolu",new Vector3(0,-.065f,-25.5f),new Vector3(5,.13f,10f),landscapeWalk);
            for(int i=-18;i<=18;i+=3)CityBox("Şehir yol şeridi",new Vector3(i,-.018f,-35),new Vector3(1.4f,.012f,.065f),ivory);
            for(int j=0;j<7;j++)CityBox("Şehir yaya geçidi",new Vector3(0,-.012f,-37.3f+j*.76f),new Vector3(2.65f,.014f,.38f),ivory);
            for(int id=0;id<BranchCount;id++)CityBuilding(CityBranchCenters[id],id);
            CityPark();CityDepot();BuildRivalMarkets();
            for(int side=-1;side<=1;side+=2){
                for(int k=0;k<2;k++){
                    Vector3 p=new Vector3(side*(6.6f+k*11.8f),0,-51.8f);
                    CityBox("Park cebi",p+Vector3.down*.04f,new Vector3(2.4f,.08f,3.9f),landscapeRoad);
                    CityCar(p,k==0?new Color(.72f,.29f,.28f):new Color(.25f,.48f,.73f));
                }
                for(int x=5;x<=18;x+=6){
                    Vector3 p=new Vector3(side*x,0,-30.8f);WorldLamp(p,cityRoot);CitySolid(p,.23f,.24f);
                }
            }
            BuildAdBoards();BuildLifeCityDecor();BuildCityDistricts();BuildVehicle();BuildLivingCity();BuildCityRevolution();cityRoot.gameObject.SetActive(false);
        }
        void UpdateCityStatus(){
            for(int id=0;id<BranchCount;id++)if(cityStatusLights[id]!=null)
                cityStatusLights[id].GetComponent<Renderer>().sharedMaterial=Mat(id<branchCount?green:coral);
        }
        void ResetCityPointer(){dragging=false;touchId=-1;stick=Vector2.zero;vehicleVelocity=Vector3.zero;vehicleSpeed=0f;}
        void EnterCity(){
            if(cityMode||buildMode||businessPanel||player==null)return;
            BuildCity();cityReturn=player.position;cityOldFocus=focusCamera;cityMode=true;cityBranchPanel=false;cityMapOpen=false;cityEmpireOpen=false;cityGarageOpen=false;cityInspectRival=-1;showManagement=false;
            cityRoot.gameObject.SetActive(true);ApplyCityDetailQuality();UpdateCityStatus();player.position=CitySpawn;cityNearBranch=-1;
            ResetCityPointer();cityCameraSize=Mathf.Max(8.8f,12f/Mathf.Max(.1f,cam.aspect));UpdateCityCamera(1f,true);
            message="Şehre hoş geldin!";ApplyUltraVisibility();
        }
        void ExitCity(){
            if(!cityMode||insideBranch>=0)return;
            if(vehicleDriving)StopVehicle();cityWaypoint=-1;cityMode=false;cityBranchPanel=false;cityMapOpen=false;cityEmpireOpen=false;cityGarageOpen=false;cityInspectRival=-1;cityNearBranch=-1;ResetCityPointer();
            if(cityRoot!=null)cityRoot.gameObject.SetActive(false);
            Vector3 dest=cityReturn;
            dest=SafeMarketSpawn(dest);
            player.position=dest;focusCamera=cityOldFocus;cameraRegion=-1;FitCamera();
            if(focusCamera)UpdateFocusCamera(1f);ApplyUltraVisibility();Save();
        }
        void UpdateCityCamera(float dt,bool snap=false){
            Vector3 offset=new Vector3(7,17,19);
            Vector3 target=player.position+offset+(vehicleDriving?vehicleVelocity*.24f:Vector3.zero);
            float blend=snap?1f:1f-Mathf.Exp(-dt*(vehicleDriving?4.5f:5f));
            cam.transform.position=Vector3.Lerp(cam.transform.position,target,blend);
            cam.transform.rotation=Quaternion.LookRotation(-offset);
            cam.orthographicSize=Mathf.Lerp(cam.orthographicSize,Mathf.Max(8.8f,12f/Mathf.Max(.1f,cam.aspect))*cityZoom+(vehicleDriving?Mathf.Clamp01(vehicleSpeed/Mathf.Max(.01f,VehicleTopSpeed))*.85f:0f),blend);
        }
        // Optional walking waypoint; never teleports or overrides vehicle delivery targets.
        int cityWaypoint=-1;
        static string CityCompass(float dx,float dz){
            if(dx*dx+dz*dz<=9f)return "Hedefe ulaştın";
            if(Mathf.Abs(dx)>Mathf.Abs(dz)*1.5f)return dx>0?"Doğu":"Batı";
            if(Mathf.Abs(dz)>Mathf.Abs(dx)*1.5f)return dz>0?"Kuzey":"Güney";
            return (dz>0?"Kuzey":"Güney")+(dx>0?"doğu":"batı");
        }
        void CityWaypointHUD(float w,float h){
            if(vehicleDriving||cityWaypoint<0||cityWaypoint>=DistrictStops.Length)return;
            Vector3 delta=DistrictStops[cityWaypoint]-player.position;
            GUI.Box(new Rect(w*.5f-210,72,420,60),"",panel);
            GUI.Label(new Rect(w*.5f-198,76,290,24),DistrictNames[cityWaypoint],small);
            GUI.Label(new Rect(w*.5f-198,101,290,24),CityCompass(delta.x,delta.z)+" • "+delta.magnitude.ToString("0")+" m (kuş uçuşu)",uiMicro);
            if(GUI.Button(new Rect(w*.5f+105,83,93,35),"İPTAL",secondaryButton))cityWaypoint=-1;
        }
        static float SignalTimeRemaining(float clock){
            float phase=Mathf.Repeat(clock,18f);
            return phase<11f?11f-phase:18f-phase;
        }
        static float RedApproachSpeed(float ahead)=>Mathf.Clamp((ahead-4.1f)*1.5f,0f,20f);
        void TickCityDiscovery(){
            cityNearBranch=-1;Vector3 p=player.position;
            int found=0;
            for(int id=0;id<BranchCount;id++){
                if((p-cityDoors[id].position).sqrMagnitude<=6.25f){cityNearBranch=id;found|=1<<id;}
            }
            if((p-new Vector3(-13,0,-26.5f)).sqrMagnitude<10f)found|=8;
            if((p-new Vector3(13,0,-30.3f)).sqrMagnitude<9f)found|=16;
            for(int id=0;id<DistrictNames.Length;id++)if((p-DistrictStops[id]).sqrMagnitude<9f)found|=1<<(id+5);
            if(cityWaypoint>=0&&cityWaypoint<DistrictStops.Length&&(p-DistrictStops[cityWaypoint]).sqrMagnitude<9f){message="Hedefe ulaştın: "+DistrictNames[cityWaypoint];cityWaypoint=-1;}
            int next=cityVisited|found;
            if(next!=cityVisited){for(int id=0;id<DistrictNames.Length;id++)if(((next^cityVisited)&(1<<(id+5)))!=0)message="Yeni keşif: "+DistrictNames[id];cityVisited=next;QueueCheckpoint();}
        }
        int CityVisitedCount(){int count=0;for(int i=0;i<11;i++)if((cityVisited&(1<<i))!=0)count++;return count;}
        void CityGUI(float w,float h,float scale,Rect safe){
            if(cityBranchPanel){
                float width=Mathf.Min(710,w-40),height=470,x=(w-width)*.5f,y=(h-height)*.5f;
                DrawPremiumBackdrop(w,h);GUI.Box(new Rect(x,y,width,height),"",panel);
                GUI.Label(new Rect(x+18,y+8,width-100,34),cityGarageOpen?"ŞEHİR • GARAJ":cityEmpireOpen?"ŞEHİR • ŞİRKET MERKEZİ":cityMapOpen?"ŞEHİR • KEŞİF HARİTASI":cityInspectRival>=0?"ŞEHİR • RAKİP ANALİZİ":"ŞEHİR • ŞUBE MERKEZİ",heading);
                if(GUI.Button(new Rect(x+width-85,y+8,68,34),"KAPAT",secondaryButton)){cityBranchPanel=false;cityMapOpen=false;cityEmpireOpen=false;cityGarageOpen=false;cityInspectRival=-1;UpdateCityStatus();ResetCityPointer();return;}
                if(cityGarageOpen)FleetGUI(x,y,width);else if(cityEmpireOpen)EmpireGUI(x,y,width);else if(cityMapOpen)DistrictMapGUI(x,y,width);else if(cityInspectRival>=0)RivalInspectGUI(x,y,width);else FranchiseGUI(x,y,width);return;
            }
            PremiumHUD(w,h);
            GUI.Box(new Rect(w*.5f-220,14,440,48),"",panel);
            GUI.Label(new Rect(w*.5f-208,20,245,36),$"ŞEHİR • {CityVisitedCount()}/11 keşif",heading);
            if(GUI.Button(new Rect(w*.5f+44,20,164,36),"MARKETE DÖN",secondaryButton)){ExitCity();return;}
            if(GUI.Button(new Rect(w-243,96,229,42),"DURAKLAT",secondaryButton)){OpenPause();return;}
            if(GUI.Button(new Rect(14,96,205,42),"ŞEHİR HARİTASI",secondaryButton)){cityMapOpen=true;cityBranchPanel=true;ResetCityPointer();return;}
            if(!vehicleDriving&&GUI.Button(new Rect(14,146,205,42),"GARAJ / FİLO",secondaryButton)){cityGarageOpen=true;cityBranchPanel=true;ResetCityPointer();return;}
            DistrictLabels(scale);
            for(int id=0;id<BranchCount;id++)LabelAt(cityDoors[id].position+Vector3.up*1.2f,BranchNames[id]+(id<branchCount?" • Açık":" • Kilitli"),scale);
            LabelAt(new Vector3(-13,1.7f,-26.5f),"ŞEHİR PARKI",scale);
            LabelAt(new Vector3(13,2.6f,-29.4f),"MERKEZ DEPO",scale);MarketingCityLabels(scale);
            RivalCityLabels(scale);VehicleGUI(w,h,scale);CityWaypointHUD(w,h);
            if(vehicleDriving)GUI.Label(new Rect(14,146,205,36),(citySignalRed?"KIRMIZI":"YEŞİL")+" • "+Mathf.CeilToInt(SignalTimeRemaining(citySignalClock))+" sn",citySignalRed?uiStockWarning:uiStockGood);
            if(GUI.Button(new Rect(14,222,97,32),"− UZAK",secondaryButton))cityZoom=CityZoomStep(cityZoom,1);
            if(GUI.Button(new Rect(122,222,97,32),"+ YAKIN",secondaryButton))cityZoom=CityZoomStep(cityZoom,-1);
            GUI.Label(new Rect(14,190,205,27),LifeFestival?"Şenlik • Canlı şehir":CityRushHour?"Yoğun saat • Canlı şehir":"Canlı şehir",uiMicro);
            int nearbyRival=NearbyRival();
            if(!vehicleDriving&&(player.position-DistrictStops[3]).sqrMagnitude<9f){if(GUI.Button(new Rect(w-285,h-79,271,63),"ŞİRKET MERKEZİ",btn)){cityEmpireOpen=true;cityBranchPanel=true;ResetCityPointer();return;}}
            else if(!vehicleDriving&&nearbyRival>=0){if(GUI.Button(new Rect(w-285,h-79,271,63),"RAKİBİ İNCELE",btn)){cityInspectRival=nearbyRival;cityBranchPanel=true;ResetCityPointer();return;}}
            else if(!vehicleDriving&&cityNearBranch>=0){
                int id=cityNearBranch;
                if(GUI.Button(new Rect(w-285,h-79,271,63),id<branchCount?"ŞUBEYE GİR":"ŞUBEYİ İNCELE",btn)){
                    if(id<branchCount){EnterBranch(id);return;}
                    branchPage=id;cityInspectRival=-1;cityBranchPanel=true;ResetCityPointer();return;
                }
            }else GUI.Label(new Rect(w-285,h-79,271,63),vehicleDriving?VehicleName+" • "+vehicleSpeed.ToString("0.0")+" m/sn":"Şube girişine yaklaş",tip);
            Vector2 o=dragging?new Vector2((origin.x-safe.x)/scale,(safe.yMax-origin.y)/scale):new Vector2(78,h-79);
            DrawPremiumStick(o);DrawStatusToast(w,h);
        }

        const int VehicleCost=450;
        static readonly Vector3 VehicleHome=new Vector3(0,0,-34.5f);
        Transform vehicleRoot,vehicleCargoVisual;
        bool vehicleOwned,vehicleDriving;
        int vehicleLevel,vehicleCargo,vehicleProduct,vehicleTarget,vehicleDelivered;
        Vector3 vehiclePark=VehicleHome,vehicleVelocity;
        readonly List<Transform> deliveryWheels=new List<Transform>(6);
        float vehicleSpeed;
        float VehicleTopSpeed=>(truckActive?5.8f:7f)+vehicleLevel*1.25f;
        int VehicleCapacity=>(truckActive?20:8)+vehicleLevel*4;
        string VehicleName=>truckActive?"Kamyon":"Minibüs";
        bool VehicleNear=>vehicleRoot!=null&&(player.position-vehicleRoot.position).sqrMagnitude<9f;
        void LoadVehicle(){
            vehicleOwned=PlayerPrefs.GetInt("MM.vehicleOwned",0)==1;
            LoadFleet();
            vehicleLevel=vehicleOwned?Mathf.Clamp(PlayerPrefs.GetInt("MM.vehicleLevel",0),0,3):0;
            vehicleProduct=Mathf.Clamp(PlayerPrefs.GetInt("MM.vehicleProduct",0),0,ProductCount-1);
            vehicleCargo=vehicleOwned?Mathf.Clamp(PlayerPrefs.GetInt("MM.vehicleCargo",0),0,VehicleCapacity):0;
            vehicleTarget=Mathf.Clamp(PlayerPrefs.GetInt("MM.vehicleTarget",0),0,BranchCount-1);
            vehicleDelivered=Mathf.Max(0,PlayerPrefs.GetInt("MM.vehicleDelivered",0));
            float px=PlayerPrefs.GetFloat("MM.vehicleX",0),pz=PlayerPrefs.GetFloat("MM.vehicleZ",-34.5f);
            if(!float.IsNaN(px)&&!float.IsNaN(pz))vehiclePark=new Vector3(Mathf.Clamp(px,-42f,42f),0,Mathf.Clamp(pz,-36.8f,-33.2f));
        }
        void SaveVehicle(){
            PlayerPrefs.SetInt("MM.vehicleOwned",vehicleOwned?1:0);PlayerPrefs.SetInt("MM.vehicleLevel",vehicleLevel);
            PlayerPrefs.SetInt("MM.vehicleProduct",vehicleProduct);PlayerPrefs.SetInt("MM.vehicleCargo",vehicleCargo);
            PlayerPrefs.SetInt("MM.vehicleTarget",vehicleTarget);PlayerPrefs.SetInt("MM.vehicleDelivered",vehicleDelivered);
            PlayerPrefs.SetFloat("MM.vehicleX",vehiclePark.x);PlayerPrefs.SetFloat("MM.vehicleZ",vehiclePark.z);SaveFleet();
        }
        void BuildVehicle(){
            CityBox("Minibüs park alanı",VehicleHome+Vector3.up*.005f,new Vector3(2.2f,.015f,4f),landscapeWalk);
            vehicleRoot=new GameObject("Market teslimat minibüsü").transform;vehicleRoot.SetParent(cityRoot,false);
            RoundBox("Minibüs şasi",new Vector3(0,.43f,0),new Vector3(1.65f,.67f,3f),ink,vehicleRoot);
            RoundBox("Minibüs kabin",new Vector3(0,.94f,.87f),new Vector3(1.60f,.76f,1.12f),teal,vehicleRoot);
            Box("Ön cam",new Vector3(0,1.06f,1.44f),new Vector3(1.35f,.48f,.05f),new Color(.38f,.65f,.78f),vehicleRoot);
            RoundBox("Yük bölümü",new Vector3(0,.96f,-.48f),new Vector3(1.66f,1.12f,1.60f),ivory,vehicleRoot);
            Box("Marka şeridi",new Vector3(0,1.05f,-1.30f),new Vector3(1.50f,.20f,.04f),teal,vehicleRoot);
            for(int side=-1;side<=1;side+=2){
                for(int axle=-1;axle<=1;axle+=2){var wheel=Shape("Minibüs teker",PrimitiveType.Cylinder,new Vector3(side*.79f,.25f,axle*1f),new Vector3(.50f,.16f,.50f),dark,vehicleRoot);wheel.localRotation=Quaternion.Euler(0,0,90);deliveryWheels.Add(wheel);}
                Box("Far",new Vector3(side*.55f,.52f,1.52f),new Vector3(.29f,.19f,.045f),brass,vehicleRoot);
            }
            // Model details stay within the existing collision footprint (half-width .92, half-length 1.57).
            for(int side=-1;side<=1;side+=2){
                Box("Minibüs arka stop",new Vector3(side*.62f,.60f,-1.49f),new Vector3(.17f,.25f,.035f),coral,vehicleRoot);
                Box("Minibüs yan cam",new Vector3(side*.802f,1.08f,.86f),new Vector3(.025f,.33f,.69f),new Color(.31f,.52f,.64f),vehicleRoot);
                Box("Minibüs kapı kolu",new Vector3(side*.825f,.84f,.54f),new Vector3(.025f,.045f,.17f),metal,vehicleRoot);
            }
            Box("Minibüs plaka",new Vector3(0,.39f,-1.51f),new Vector3(.40f,.12f,.025f),ivory,vehicleRoot);
            vehicleCargoVisual=Shape("Yük göstergesi",PrimitiveType.Cube,new Vector3(0,1.59f,-.48f),new Vector3(.75f,.08f,.50f),green,vehicleRoot);
            BuildTruckBody();UpdateVehicleVisual();
        }
        void UpdateVehicleVisual(){
            if(vehicleRoot==null)return;vehicleRoot.position=vehiclePark;
            if(truckBody!=null&&truckBody.gameObject.activeSelf!=truckActive)truckBody.gameObject.SetActive(truckActive);
            vehicleRoot.localScale=truckActive?new Vector3(1.13f,1.10f,1.12f):Vector3.one;
            if(vehicleCargoVisual!=null)vehicleCargoVisual.gameObject.SetActive(vehicleCargo>0);
        }
        void StartVehicle(){
            if(!cityMode||insideBranch>=0||!vehicleOwned||!VehicleNear||vehicleDriving)return;
            vehicleDriving=true;player.position=vehiclePark;player.gameObject.SetActive(false);ResetCityPointer();UpdateCityCamera(1f,true);
        }
        void StopVehicle(){
            if(!vehicleDriving)return;vehicleDriving=false;player.gameObject.SetActive(true);
            Vector3 dest=vehiclePark+Vector3.forward*1.6f;if(CityBlocked(dest))dest=vehiclePark+Vector3.back*1.6f;if(CityBlocked(dest))dest=vehiclePark;
            player.position=dest;ResetCityPointer();UpdateCityCamera(1f,true);Save();
        }
        // Traffic models are aligned to the X axis; delivery vehicles can rotate in the road.
        // Four separating axes provide a conservative footprint, without adding rigidbodies.
        static float DeliveryTrafficOverlap(Vector3 position,Quaternion rotation,bool truck,Vector3 traffic){
            Vector3 offset=traffic-position;
            Vector3 right=rotation*Vector3.right,forward=rotation*Vector3.forward;
            float w=.92f*(truck?1.13f:1f),l=1.57f*(truck?1.12f:1f);
            const float carX=1.33f,carZ=.77f;
            float x=w*Mathf.Abs(right.x)+l*Mathf.Abs(forward.x)+carX-Mathf.Abs(offset.x);
            float z=w*Mathf.Abs(right.z)+l*Mathf.Abs(forward.z)+carZ-Mathf.Abs(offset.z);
            float r=w+carX*Mathf.Abs(right.x)+carZ*Mathf.Abs(right.z)-Mathf.Abs(Vector3.Dot(offset,right));
            float f=l+carX*Mathf.Abs(forward.x)+carZ*Mathf.Abs(forward.z)-Mathf.Abs(Vector3.Dot(offset,forward));
            return Mathf.Min(Mathf.Min(x,z),Mathf.Min(r,f));
        }
        static bool TrafficContactAllowed(float before,float after,float oldDistance,float newDistance){
            // A legacy saved overlap can be escaped, but must never become deeper.
            return after<=0f||(before>0f&&(after<before-.0001f||(after<=before+.0001f&&newDistance>oldDistance+.000001f)));
        }
        bool DeliveryTrafficClear(Vector3 from,Vector3 to,Quaternion oldRotation,Quaternion newRotation){
            for(int i=0;i<CityActiveCars;i++){
                var car=ambientCars[i];if(car==null||!car.inTraffic)continue;
                Vector3 p=new Vector3(car.x,0,car.z);
                float before=DeliveryTrafficOverlap(from,oldRotation,truckActive,p);
                float after=DeliveryTrafficOverlap(to,newRotation,truckActive,p);
                if(!TrafficContactAllowed(before,after,(from-p).sqrMagnitude,(to-p).sqrMagnitude))return false;
            }
            return true;
        }
        bool VehicleBlocked(Vector3 from,Vector3 p)=>p.x< -42f||p.x>42f||p.z< -36.8f||p.z> -33.2f||CityBlocked(p)||!DeliveryTrafficClear(from,p,vehicleRoot.rotation,vehicleRoot.rotation);
        void MoveVehicle(Vector3 move,float dt){
            Vector3 p=vehiclePark;
            move=Vector3.ClampMagnitude(move,1f);
            float top=VehicleTopSpeed;
            Vector3 desired=move*top;
            bool braking=move.sqrMagnitude<.0025f||Vector3.Dot(desired,vehicleVelocity)<0f;
            float acceleration=braking?24f:truckActive?9f:13f;
            vehicleVelocity=Vector3.MoveTowards(vehicleVelocity,desired,acceleration*dt);
            Vector3 delta=vehicleVelocity*dt;
            // Small swept steps prevent skipping narrow obstacles at lower frame rates.
            int steps=Mathf.Max(1,Mathf.CeilToInt(delta.magnitude/.18f));
            Vector3 part=delta/steps;
            for(int i=0;i<steps;i++){
                Vector3 next=p+new Vector3(part.x,0,0);
                if(!VehicleBlocked(p,next))p=next;else{vehicleVelocity.x=0;part.x=0;}
                next=p+new Vector3(0,0,part.z);
                if(!VehicleBlocked(p,next))p=next;else{vehicleVelocity.z=0;part.z=0;}
            }
            Vector3 travelled=p-vehiclePark;vehiclePark=p;player.position=p;
            vehicleSpeed=travelled.magnitude/Mathf.Max(.001f,dt);UpdateVehicleVisual();
            if(travelled.sqrMagnitude>.000001f){
                Quaternion desiredRotation=Quaternion.Slerp(vehicleRoot.rotation,Quaternion.LookRotation(travelled),1f-Mathf.Exp(-dt*(truckActive?7f:10f)));
                int turnSteps=Mathf.Max(1,Mathf.CeilToInt(Quaternion.Angle(vehicleRoot.rotation,desiredRotation)/8f));
                Quaternion startRotation=vehicleRoot.rotation;
                for(int i=1;i<=turnSteps;i++){
                    Quaternion nextRotation=Quaternion.Slerp(startRotation,desiredRotation,(float)i/turnSteps);
                    if(!DeliveryTrafficClear(p,p,vehicleRoot.rotation,nextRotation))break;
                    vehicleRoot.rotation=nextRotation;
                }
                float spin=travelled.magnitude/.25f*Mathf.Rad2Deg;
                foreach(var wheel in deliveryWheels)if(wheel!=null&&wheel.gameObject.activeInHierarchy)wheel.Rotate(Vector3.up,spin,Space.Self);
            }
        }
        bool VehicleAtDepot=>vehicleDriving&&Mathf.Abs(vehiclePark.x-13f)<2.6f&&vehiclePark.z> -35f;
        bool VehicleAtBranch(int id)=>vehicleDriving&&id>=0&&id<branchCount&&Mathf.Abs(vehiclePark.x-CityBranchCenters[id].x)<2.6f&&vehiclePark.z< -35f;
        static int TargetCargoQuantity(int reserveStock,int capacity,int cargo,int branchCapacity,int branchStock)=>
            Mathf.Max(0,Mathf.Min(reserveStock,Mathf.Min(capacity-cargo,branchCapacity-branchStock-cargo)));
        int TargetLoadAmount(){
            if(!warehouseOpen||vehicleTarget<0||vehicleTarget>=branchCount)return 0;
            int id=branchProduct[vehicleTarget];
            if(!IsUnlocked(id)||(vehicleCargo>0&&vehicleProduct!=id))return 0;
            return TargetCargoQuantity(reserve[id],VehicleCapacity,vehicleCargo,BranchCapacity(vehicleTarget),branchStock[vehicleTarget]);
        }
        void LoadVehicleCargo(){
            if(!VehicleAtDepot||!warehouseOpen||vehicleTarget>=branchCount)return;
            int id=branchProduct[vehicleTarget];if(!IsUnlocked(id)||(vehicleCargo>0&&vehicleProduct!=id))return;
            int amount=TargetLoadAmount();if(amount<=0)return;
            reserve[id]-=amount;vehicleProduct=id;vehicleCargo+=amount;UpdateVehicleVisual();Refresh();message=VehicleName+" • "+amount+" ürün yüklendi.";Save();
        }
        void ReturnVehicleCargo(){
            if(!VehicleAtDepot||!warehouseOpen||vehicleCargo<=0)return;
            int amount=Mathf.Min(vehicleCargo,OrderSpace(vehicleProduct));if(amount<=0)return;
            vehicleCargo-=amount;reserve[vehicleProduct]+=amount;UpdateVehicleVisual();Refresh();message="Yük depoya iade edildi.";Save();
        }
        void DeliverVehicleCargo(){
            int id=vehicleTarget;if(!VehicleAtBranch(id)||vehicleCargo<=0||branchProduct[id]!=vehicleProduct)return;
            int amount=Mathf.Min(vehicleCargo,BranchCapacity(id)-branchStock[id]);if(amount<=0)return;
            vehicleCargo-=amount;branchStock[id]+=amount;vehicleDelivered=(int)System.Math.Min(int.MaxValue,(long)vehicleDelivered+amount);
            UpdateVehicleVisual();Refresh();message="Şubeye "+amount+" ürün teslim edildi.";Save();
        }
        void VehicleGUI(float w,float h,float scale){
            LabelAt(vehiclePark+Vector3.up*1.95f,vehicleOwned?VehicleName.ToUpperInvariant()+" "+vehicleCargo+"/"+VehicleCapacity:"MİNİBÜS SATIŞ",scale);
            if(!vehicleDriving&&!VehicleNear)return;
            float x=w-243;
            if(!vehicleOwned){
                GUI.enabled=money>=VehicleCost;
                if(GUI.Button(new Rect(x,146,229,40),"MİNİBÜS AL • "+VehicleCost+" ₺",btn)){Spend(VehicleCost);vehicleOwned=true;Save();}
                GUI.enabled=true;return;
            }
            if(GUI.Button(new Rect(x,146,229,40),vehicleDriving?"ARAÇTAN İN":"ARACA BİN",btn)){if(vehicleDriving)StopVehicle();else StartVehicle();return;}
            int cost=200*(vehicleLevel+1);GUI.enabled=vehicleLevel<3&&money>=cost&&!vehicleDriving;
            if(GUI.Button(new Rect(x,193,229,37),vehicleLevel==3?"ARAÇ MAX":"GELİŞTİR • "+cost+" ₺",secondaryButton)){Spend(cost);vehicleLevel++;Save();}
            GUI.enabled=true;if(!vehicleDriving)return;
            GUI.Box(new Rect(x,237,229,151),"",panel);
            GUI.Label(new Rect(x+8,238,213,28),$"YÜK {vehicleCargo}/{VehicleCapacity} • Teslim {vehicleDelivered}",small);
            if(GUI.Button(new Rect(x+6,269,217,33),vehicleTarget<branchCount?BranchNames[vehicleTarget]:"ŞUBE YOK",secondaryButton)&&branchCount>0){vehicleTarget=(vehicleTarget+1)%branchCount;Save();}
            string cargo=vehicleCargo>0?ProductName(vehicleProduct):vehicleTarget<branchCount?ProductName(branchProduct[vehicleTarget]):"Şube aç";
            string need=vehicleTarget<branchCount?$" • Eksik {Mathf.Max(0,BranchCapacity(vehicleTarget)-branchStock[vehicleTarget])}":"";
            GUI.Label(new Rect(x+8,303,213,28),cargo+need,small);
            int load=TargetLoadAmount();
            GUI.enabled=VehicleAtDepot&&load>0;
            if(GUI.Button(new Rect(x+6,340,104,39),"YÜKLE "+load,btn))LoadVehicleCargo();
            GUI.enabled=VehicleAtBranch(vehicleTarget)&&vehicleCargo>0&&branchProduct[vehicleTarget]==vehicleProduct&&branchStock[vehicleTarget]<BranchCapacity(vehicleTarget);
            if(GUI.Button(new Rect(x+116,340,107,39),"TESLİM",btn))DeliverVehicleCargo();
            GUI.enabled=true;
            if(VehicleAtDepot&&vehicleCargo>0&&GUI.Button(new Rect(x,394,229,37),"YÜKÜ DEPOYA İADE ET",secondaryButton))ReturnVehicleCargo();
            if(vehicleTarget<branchCount){
                float targetX=vehicleCargo>0?CityBranchCenters[vehicleTarget].x:13f;
                float targetZ=vehicleCargo>0?-36f:-34f;
                float dx=targetX-vehiclePark.x;
                string direction=Mathf.Abs(dx)>2.6f?(dx>0?"Doğuya ilerle":"Batıya ilerle"):Mathf.Abs(targetZ-vehiclePark.z)>.65f?(targetZ>vehiclePark.z?"Kuzey şeridi":"Güney şeridi"):"Hedefe ulaştın";
                GUI.Box(new Rect(x,438,229,60),"",panel);
                GUI.Label(new Rect(x+8,442,213,24),(vehicleCargo>0?BranchNames[vehicleTarget]:"Merkez depo")+" • "+Mathf.Abs(dx).ToString("0")+" m",small);
                GUI.Label(new Rect(x+8,468,213,25),direction,uiMicro);
            }
        }

        int cityInspectRival=-1;
        static readonly Vector3[] RivalCenters={new Vector3(-5.8f,0,-25.5f),new Vector3(5.8f,0,-25.5f)};
        static readonly Color[] RivalColors={new Color(.83f,.32f,.22f),new Color(.29f,.42f,.74f)};
        Vector3 RivalDoor(int id)=>RivalCenters[id]+new Vector3(0,0,-3.15f);
        void BuildRivalMarkets(){
            for(int id=0;id<2;id++){
                Vector3 p=RivalCenters[id];Color accent=RivalColors[id];
                RoundBox("Rakip market bina",p+Vector3.up*1.35f,new Vector3(4.2f,2.7f,4.7f),ivory,cityRoot);
                CityBox("Rakip çatı",p+Vector3.up*2.83f,new Vector3(4.45f,.26f,4.95f),accent);
                CityBox("Rakip kapı çerçeve",p+new Vector3(0,.91f,-2.39f),new Vector3(1.20f,1.82f,.10f),ink);
                CityBox("Rakip cam kapı",p+new Vector3(0,.94f,-2.46f),new Vector3(1.03f,1.63f,.04f),new Color(.46f,.72f,.81f));
                for(int side=-1;side<=1;side+=2){
                    CityBox("Rakip vitrin",p+new Vector3(side*1.35f,1.23f,-2.40f),new Vector3(1.18f,1.22f,.10f),ink);
                    CityBox("Rakip vitrin cam",p+new Vector3(side*1.35f,1.23f,-2.47f),new Vector3(1.02f,1.06f,.04f),new Color(.54f,.76f,.81f));
                    for(int j=0;j<3;j++)CityBox("Vitrin ürün",p+new Vector3(side*1.35f+(j-1)*.28f,.83f,-2.51f),new Vector3(.20f,.30f,.08f),j==1?green:brass);
                }
                CityBox("Rakip tente",p+new Vector3(0,2.05f,-2.64f),new Vector3(4.30f,.13f,.62f),accent);
                WorldSign(RivalNames[id],p+new Vector3(0,2.48f,-2.48f),3.7f,accent,cityRoot);
                CityBox("Rakip giriş karosu",RivalDoor(id)+Vector3.up*.015f,new Vector3(1.75f,.025f,1.35f),accent);
                CitySolid(p,2.15f,2.4f);
            }
        }
        int NearbyRival(){
            for(int id=0;id<2;id++)if((player.position-RivalDoor(id)).sqrMagnitude<4f)return id;
            return -1;
        }
        void RivalCityLabels(float scale){
            for(int id=0;id<2;id++)LabelAt(RivalCenters[id]+new Vector3(0,3.2f,-2.2f),RivalNames[id]+(RivalPromotion(id)?" • %10 KAMPANYA":""),scale);
        }
        void RivalInspectGUI(float x,float y,float width){
            int id=cityInspectRival;float left=x+24,area=width-48;
            GUI.Label(new Rect(left,y+65,area,38),RivalNames[id],heading);
            GUI.Label(new Rect(left,y+110,area,30),RivalProfiles[id]+(RivalPromotion(id)?RivalResponse(id)?" • %10 rekabet kampanyası":" • %10 kampanya":" • Normal fiyat"),small);
            GUI.Label(new Rect(left,y+150,area,30),$"Toplam alışveriş: {RivalShopSales(id)}",small);
            GUI.Label(new Rect(left,y+185,area,26),$"Sizin fiyatlar / bu rakip: %{RivalShopRatio(id)*100f:0}",small);
            GUI.Label(new Rect(left,y+218,area,26),"ÖRNEK ÜRÜNLER                        SİZ / RAKİP",heading);
            int row=0;
            for(int product=0;product<ProductCount&&row<4;product++)if(IsUnlocked(product)){
                GUI.Label(new Rect(left,y+250+row*32,area*.48f,28),ProductName(product),small);
                GUI.Label(new Rect(left+area*.5f,y+250+row*32,area*.5f,28),$"{ProductPrice(product)} ₺ / {RivalShopPrice(id,product)} ₺",small);row++;
            }
            GUI.Label(new Rect(left,y+390,area,55),"Rakip alışverişleri simüle edilir. Güçlü geçen bir günün ardından ek kampanya başlayabilir. Fiyatları işletme merkezinden yönet.",uiMuted);
        }

        // Connected east/west districts; the original central block and save bits are unchanged.
        bool cityMapOpen;
        static readonly string[] DistrictNames={"Konut mahallesi","Batı meydanı","Spor parkı","Şirket merkezi","Doğu meydanı","Sanayi bölgesi"};
        static readonly Vector3[] DistrictStops={
            new Vector3(-32,0,-29),new Vector3(-33,0,-39.4f),new Vector3(-32,0,-48.5f),
            new Vector3(32,0,-29),new Vector3(33,0,-39.4f),new Vector3(32,0,-48.5f)
        };
        void DistrictBuilding(Vector3 p,float height,Color accent,string sign){
            RoundBox("Mahalle bina",p+Vector3.up*(height*.5f),new Vector3(7.5f,height,5.4f),ivory,cityRoot);
            CityBox("Mahalle çatı",p+Vector3.up*(height+.12f),new Vector3(7.8f,.24f,5.7f),accent);
            for(int floor=0;floor<Mathf.FloorToInt(height/1.1f);floor++)for(int col=-1;col<=1;col++){
                CityBox("Mahalle pencere",p+new Vector3(col*2.15f,.7f+floor*1.1f,-2.73f),new Vector3(1.40f,.69f,.07f),new Color(.48f,.68f,.78f));
                CityBox("Pencere çıta",p+new Vector3(col*2.15f,.7f+floor*1.1f,-2.78f),new Vector3(.045f,.69f,.025f),ink);
            }
            CityBox("Mahalle giriş",p+new Vector3(0,.82f,-2.80f),new Vector3(1.30f,1.64f,.09f),ink);
            WorldSign(sign,p+new Vector3(0,height+.45f,-2.86f),5.4f,accent,cityRoot);
            CitySolid(p,3.8f,2.8f);
        }
        void DistrictPlaza(Vector3 p,Color accent){
            CityBox("Meydan taş zemini",p+Vector3.down*.035f,new Vector3(14,.07f,4.2f),landscapeWalk);
            for(int side=-1;side<=1;side+=2){
                Vector3 tree=p+new Vector3(side*5.2f,0,0);
                WorldTree(tree,cityRoot);CitySolid(tree,.42f,.42f);
                Vector3 bench=p+new Vector3(side*3.2f,0,.4f);
                WorldBench(bench,cityRoot);CitySolid(bench,.8f,.38f);
            }
            CityBox("Meydan renk şeridi",p+new Vector3(0,.012f,1.75f),new Vector3(13,.018f,.16f),accent);
        }
        void BuildCityDistricts(){
            for(int side=-1;side<=1;side+=2){
                float x=side*32.5f;
                CityBox("Yeni mahalle zemin",new Vector3(x,-.24f,-37.5f),new Vector3(23,.42f,37),landscapeGrass);
                CityBox("Bağlantı asfaltı",new Vector3(side*32.25f,-.11f,-35f),new Vector3(23.5f,.17f,5.2f),landscapeRoad);
                CityBox("Yeni kuzey kaldırım",new Vector3(x,-.075f,-30.7f),new Vector3(23,.15f,3.3f),landscapeWalk);
                CityBox("Yeni güney kaldırım",new Vector3(x,-.075f,-39.2f),new Vector3(23,.15f,3.2f),landscapeWalk);
                for(int lane=21;lane<=42;lane+=3)CityBox("Yeni yol şeridi",new Vector3(side*lane,-.018f,-35),new Vector3(1.4f,.012f,.065f),ivory);
                for(int j=0;j<7;j++)CityBox("Mahalle yaya geçidi",new Vector3(side*32,-.012f,-37.3f+j*.76f),new Vector3(2.65f,.014f,.38f),ivory);
                for(int lamp=24;lamp<=40;lamp+=8){
                    Vector3 p=new Vector3(side*lamp,0,-30.8f);WorldLamp(p,cityRoot);CitySolid(p,.23f,.24f);
                }
                Color accent=side<0?new Color(.46f,.61f,.38f):new Color(.40f,.53f,.71f);
                DistrictBuilding(new Vector3(side*32,0,-24.9f),side<0?3.8f:5.2f,accent,side<0?"RESIDENCE":"MEGA TYCOON HQ");
                DistrictBuilding(new Vector3(side*40,0,-25f),3.0f,accent,side<0?"CAFE":"OFFICE");
                DistrictPlaza(new Vector3(side*33,0,-39.4f),accent);
                if(side<0){
                    Vector3 p=new Vector3(-32,0,-47f);
                    CityBox("Spor sahası",p+Vector3.down*.035f,new Vector3(12,.07f,8),new Color(.33f,.57f,.43f));
                    for(int edge=-1;edge<=1;edge+=2){
                        CityBox("Saha çizgisi",p+new Vector3(edge*5.6f,.012f,0),new Vector3(.07f,.018f,7.4f),ivory);
                        CityBox("Saha çizgisi",p+new Vector3(0,.012f,edge*3.7f),new Vector3(11.2f,.018f,.07f),ivory);
                        CityBox("Saha kale",p+new Vector3(edge*5.3f,.6f,0),new Vector3(.10f,1.2f,2.7f),ivory);CitySolid(p+new Vector3(edge*5.3f,0,0),.10f,1.4f);
                    }
                    CityBox("Saha orta çizgi",p+Vector3.up*.015f,new Vector3(.07f,.018f,7.4f),ivory);
                }else{
                    DistrictBuilding(new Vector3(32,0,-45),3.0f,metal,"WORKSHOP");
                    DistrictBuilding(new Vector3(40,0,-45),3.4f,ink,"LOGISTICS");
                    for(int j=0;j<3;j++){Vector3 p=new Vector3(38+j*1.25f,0,-51.5f);CityBox("Sanayi paleti",p+Vector3.up*.35f,new Vector3(.85f,.7f,.85f),timber);CitySolid(p,.45f,.45f);}
                }
            }
        }
        void DistrictLabels(float scale){
            for(int i=0;i<DistrictNames.Length;i++)LabelAt(DistrictStops[i]+Vector3.up*1.6f,DistrictNames[i]+((cityVisited&(1<<(i+5)))!=0?" • ✓":""),scale);
        }
        void MapFill(Rect rect,Color color){Color previous=GUI.color;GUI.color=color;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=previous;}
        static Vector2 CityMapUV(Vector3 p)=>new Vector2(Mathf.Clamp01((p.x-CityMinX)/(CityMaxX-CityMinX)),Mathf.Clamp01((CityMaxZ-p.z)/(CityMaxZ-CityMinZ)));
        Vector2 DistrictMapPoint(Rect map,Vector3 p){
            Vector2 uv=CityMapUV(p);return new Vector2(map.x+uv.x*map.width,map.y+uv.y*map.height);
        }
        void MapWorldRect(Rect map,Vector3 center,float halfX,float halfZ,Color color){
            Vector2 a=DistrictMapPoint(map,center+new Vector3(-halfX,0,halfZ));
            Vector2 b=DistrictMapPoint(map,center+new Vector3(halfX,0,-halfZ));
            MapFill(new Rect(a.x,a.y,b.x-a.x,b.y-a.y),color);
        }
        void DrawCityMapBase(Rect map){
            MapFill(map,new Color(.16f,.29f,.22f));
            MapWorldRect(map,new Vector3(0,0,-35f),44f,2.6f,new Color(.24f,.28f,.33f));
            foreach(float z in new[]{-30.7f,-39.2f})MapWorldRect(map,new Vector3(0,0,z),44f,1.6f,new Color(.47f,.51f,.48f));
            MapWorldRect(map,new Vector3(0,0,-25.5f),2.5f,5f,new Color(.47f,.51f,.48f));
            MapWorldRect(map,new Vector3(-32,0,-47f),6f,4f,new Color(.30f,.49f,.34f));
            foreach(var o in cityObstacles){
                if(o.x<1.6f||o.z<1.6f)continue;
                MapWorldRect(map,o.center,o.x,o.z,new Color(.48f,.54f,.56f));
            }
            foreach(float x in CityCrossings)for(int j=0;j<5;j++)
                MapWorldRect(map,new Vector3(x,0,-36.8f+j*.9f),1.25f,.19f,ivory);
            for(int i=1;i<=2;i++)MapFill(new Rect(map.x+map.width*i/3f-1,map.y,2,map.height),new Color(.57f,.65f,.60f));
        }
        void DistrictMapGUI(float x,float y,float width){
            GUI.Label(new Rect(x+20,y+48,width-40,28),$"Keşif {CityVisitedCount()}/11 • Batı / Merkez / Doğu",small);
            Rect map=new Rect(x+20,y+82,width-40,196);
            DrawCityMapBase(map);
            for(int id=0;id<BranchCount;id++){
                Vector2 v=DistrictMapPoint(map,CityBranchCenters[id]);MapFill(new Rect(v.x-12,v.y-8,24,16),id<branchCount?green:coral);
                if(vehicleOwned&&id==vehicleTarget&&id<branchCount){MapFill(new Rect(v.x-15,v.y-11,30,3),brass);MapFill(new Rect(v.x-15,v.y+8,30,3),brass);}
                if(id<branchCount)GUI.Label(new Rect(v.x-24,v.y+11,48,20),branchStock[id]+"/"+BranchCapacity(id),uiCentered);
            }
            for(int i=0;i<DistrictNames.Length;i++){
                Vector2 v=DistrictMapPoint(map,DistrictStops[i]);bool seen=(cityVisited&(1<<(i+5)))!=0;
                MapFill(new Rect(v.x-11,v.y-11,22,22),seen?green:brass);
                GUI.enabled=!vehicleDriving;
                if(GUI.Button(new Rect(v.x-13,v.y-13,26,26),(i+1).ToString(),secondaryButton)){
                    cityWaypoint=i;cityMapOpen=false;cityBranchPanel=false;ResetCityPointer();GUI.enabled=true;return;
                }
                GUI.enabled=true;
                float left=x+24+(i/3)*(width-48)*.5f;
                if(cityWaypoint==i){MapFill(new Rect(v.x-15,v.y-15,30,3),ivory);MapFill(new Rect(v.x-15,v.y+12,30,3),ivory);}
                GUI.enabled=!vehicleDriving;
                if(PremiumNav(new Rect(left,y+290+(i%3)*36,(width-48)*.5f-8,32),(seen?"✓ ":"○ ")+(i+1)+". "+DistrictNames[i],cityWaypoint==i)){
                    cityWaypoint=i;cityMapOpen=false;cityBranchPanel=false;ResetCityPointer();GUI.enabled=true;return;
                }
                GUI.enabled=true;
            }
            // Show the real simulated traffic and not decorative, inactive vehicles.
            foreach(var car in ambientCars)if(car!=null&&car.inTraffic){
                Vector2 v=DistrictMapPoint(map,new Vector3(car.x,0,car.z));
                MapFill(new Rect(v.x-3,v.y-2,6,4),new Color(.80f,.84f,.86f));
            }
            Vector2 depot=DistrictMapPoint(map,new Vector3(13f,0,-34f));
            MapFill(new Rect(depot.x-6,depot.y-6,12,12),brass);
            Vector2 pos=DistrictMapPoint(map,player.position);MapFill(new Rect(pos.x-5,pos.y-5,10,10),ivory);
            if(vehicleOwned){Vector2 van=DistrictMapPoint(map,vehiclePark);MapFill(new Rect(van.x-5,van.y-5,10,10),teal);}
            GUI.Label(new Rect(x+24,y+400,width-48,24),"Beyaz: sen • Turkuaz: araç • Sarı: depo / hedef şube",uiMuted);
            GUI.Label(new Rect(x+24,y+427,width-48,24),vehicleDriving?"Araçtayken teslimat hedefi kullanılır.":"Yürüme hedefi için haritada numaraya veya bölge adına dokun.",small);
        }

        // Manual vehicle and separate hired delivery fleet share the real reserve inventory.
        const int TruckCost=900,FleetCost=650;
        bool truckOwned,truckActive,fleetHired,fleetEnabled,cityGarageOpen;
        int fleetLevel,fleetTrips,fleetUnits,fleetCursor;
        float fleetClock;
        Transform truckBody;
        int FleetCapacity=>8+fleetLevel*4;
        float FleetInterval=>Mathf.Max(6f,(18f-fleetLevel*3f)*EmpireDeliveryFactor);
        void LoadFleet(){
            truckOwned=vehicleOwned&&PlayerPrefs.GetInt("MM.truckOwned",0)==1;
            truckActive=truckOwned&&PlayerPrefs.GetInt("MM.truckActive",0)==1;
            fleetHired=vehicleOwned&&PlayerPrefs.GetInt("MM.fleetHired",0)==1;
            fleetEnabled=fleetHired&&PlayerPrefs.GetInt("MM.fleetEnabled",0)==1;
            fleetLevel=fleetHired?Mathf.Clamp(PlayerPrefs.GetInt("MM.fleetLevel",0),0,3):0;
            fleetTrips=Mathf.Max(0,PlayerPrefs.GetInt("MM.fleetTrips",0));fleetUnits=Mathf.Max(0,PlayerPrefs.GetInt("MM.fleetUnits",0));
            fleetCursor=Mathf.Clamp(PlayerPrefs.GetInt("MM.fleetCursor",0),0,BranchCount-1);
        }
        void SaveFleet(){
            PlayerPrefs.SetInt("MM.truckOwned",truckOwned?1:0);PlayerPrefs.SetInt("MM.truckActive",truckActive?1:0);
            PlayerPrefs.SetInt("MM.fleetHired",fleetHired?1:0);PlayerPrefs.SetInt("MM.fleetEnabled",fleetEnabled?1:0);
            PlayerPrefs.SetInt("MM.fleetLevel",fleetLevel);PlayerPrefs.SetInt("MM.fleetTrips",fleetTrips);PlayerPrefs.SetInt("MM.fleetUnits",fleetUnits);PlayerPrefs.SetInt("MM.fleetCursor",fleetCursor);
        }
        void BuildTruckBody(){
            truckBody=new GameObject("Kamyon üstyapısı").transform;truckBody.SetParent(vehicleRoot,false);
            RoundBox("Kamyon kasa",new Vector3(0,1.35f,-.48f),new Vector3(1.72f,1.53f,1.66f),ivory,truckBody);
            Box("Kamyon şerit",new Vector3(0,1.33f,-1.34f),new Vector3(1.52f,.22f,.04f),brass,truckBody);
            Box("Kamyon kabin tavanı",new Vector3(0,1.37f,.87f),new Vector3(1.64f,.19f,1.10f),teal,truckBody);
            for(int side=-1;side<=1;side+=2){
                Transform wheel=Shape("Kamyon ek teker",PrimitiveType.Cylinder,new Vector3(side*.79f,.25f,-.42f),new Vector3(.50f,.16f,.50f),dark,truckBody);
                wheel.localRotation=Quaternion.Euler(0,0,90);deliveryWheels.Add(wheel);
            }
        }
        bool FleetSpendAllowed(int cost)=>money>=cost&&investments<=int.MaxValue-cost;
        void SwitchGarageVehicle(){
            if(!truckOwned||vehicleDriving||vehicleCargo!=0)return;
            bool nextTruck=!truckActive;
            if(nextTruck&&vehicleRoot!=null){
                for(int i=0;i<CityActiveCars;i++){
                    var car=ambientCars[i];
                    if(car!=null&&car.inTraffic&&DeliveryTrafficOverlap(vehiclePark,vehicleRoot.rotation,true,new Vector3(car.x,0,car.z))>0f){message="Araç değiştirmek için trafik alanı boş olmalı.";return;}
                }
            }
            truckActive=nextTruck;UpdateVehicleVisual();message=VehicleName+" seçildi.";Save();
        }
        static int FleetNeedScore(int stock,int capacity){
            if(capacity<=0||stock>capacity/2)return -1;
            return Mathf.Clamp((capacity-stock)*100/capacity,0,100);
        }
        int NextFleetBranch(){
            int best=-1,score=-1;
            for(int j=0;j<branchCount;j++){
                int id=(fleetCursor+j)%branchCount,product=branchProduct[id];
                int need=FleetNeedScore(branchStock[id],BranchCapacity(id));
                if(need<=score||!IsUnlocked(product))continue;
                if(BranchTransferQuantity(reserve[product],BranchCapacity(id)-branchStock[id],FleetCapacity,EmpireReserveFloor(empireSupplyPolicy))<=0)continue;
                best=id;score=need;
            }
            return best;
        }
        void TickFleet(float dt){
            if(!fleetHired||!fleetEnabled||!warehouseOpen||branchCount<=0){fleetClock=0;return;}
            fleetClock+=dt;if(fleetClock<FleetInterval)return;fleetClock=0;
            int id=NextFleetBranch();if(id<0)return;
            int moved=TransferBranchStock(id,FleetCapacity,true);if(moved<=0)return;
            fleetCursor=(id+1)%branchCount;fleetTrips=EmpireInt((long)fleetTrips+1);fleetUnits=EmpireInt((long)fleetUnits+moved);
            Refresh();QueueCheckpoint();
        }
        void FleetGUI(float x,float y,float width){
            float left=x+24,area=width-48;
            GUI.Label(new Rect(left,y+60,area,30),"ARAÇ GARAJI & OTOMATİK FİLO",heading);
            GUI.Label(new Rect(left,y+95,area,27),vehicleOwned?$"{VehicleName} • Yük {vehicleCargo}/{VehicleCapacity} • Elle teslim {vehicleDelivered}":"Önce teslimat minibüsünü satın al.",small);
            if(!vehicleOwned){
                GUI.enabled=FleetSpendAllowed(VehicleCost);
                if(GUI.Button(new Rect(left,y+131,area,44),"MİNİBÜS SATIN AL • "+VehicleCost+" ₺",btn)){Spend(VehicleCost);vehicleOwned=true;Save();}
                GUI.enabled=true;
            }else{
                GUI.enabled=truckOwned?(!vehicleDriving&&vehicleCargo==0):FleetSpendAllowed(TruckCost);
                if(GUI.Button(new Rect(left,y+131,area,44),truckOwned?(truckActive?"MİNİBÜSE GEÇ":"KAMYONA GEÇ"):"KAMYON SATIN AL • "+TruckCost+" ₺",btn)){
                    if(truckOwned)SwitchGarageVehicle();else{Spend(TruckCost);truckOwned=true;SmartSound(false);Save();}
                }
                GUI.enabled=true;
            }
            GUI.Label(new Rect(left,y+182,area,27),"Kamyon: +12 yük kapasitesi • Araç değişimi için yükü boşalt.",uiMuted);
            GUI.Label(new Rect(left,y+228,area,30),"OTOMATİK ŞUBE SEVKİYATI",heading);
            GUI.Label(new Rect(left,y+262,area,27),$"Sefer {fleetTrips} • Teslim {fleetUnits} ürün • Kapasite {FleetCapacity}",small);
            GUI.Label(new Rect(left,y+291,area,27),$"Sefer aralığı {FleetInterval:0.0} sn • Şoför maaşı 18 ₺ / gün",small);
            if(!fleetHired){
                GUI.enabled=vehicleOwned&&warehouseOpen&&branchCount>0&&FleetSpendAllowed(FleetCost);
                if(GUI.Button(new Rect(left,y+328,area,42),"FİLO & ŞOFÖR AL • "+FleetCost+" ₺",btn)){Spend(FleetCost);fleetHired=true;fleetEnabled=true;Save();}
                GUI.enabled=true;
            }else{
                if(GUI.Button(new Rect(left,y+328,area*.5f-4,42),fleetEnabled?"SEVKİYAT: AÇIK":"SEVKİYAT: KAPALI",secondaryButton)){fleetEnabled=!fleetEnabled;fleetClock=0;Save();}
                int cost=250*(fleetLevel+1);GUI.enabled=fleetLevel<3&&FleetSpendAllowed(cost);
                if(GUI.Button(new Rect(left+area*.5f+4,y+328,area*.5f-4,42),fleetLevel==3?"FİLO MAX":"GELİŞTİR • "+cost+" ₺",btn)){Spend(cost);fleetLevel++;Save();}
                GUI.enabled=true;
            }
            int next=fleetHired&&fleetEnabled&&warehouseOpen?NextFleetBranch():-1;
            GUI.Label(new Rect(left,y+384,area,25),next>=0?$"Sıradaki: {BranchNames[next]} • {Mathf.CeilToInt(Mathf.Max(0,FleetInterval-fleetClock))} sn":fleetEnabled?"Filo: uygun stok ihtiyacı bekleniyor.":"Filo kapalı veya henüz alınmadı.",small);
            GUI.Label(new Rect(left,y+413,area,39),$"Seferler simüle edilir. Depoda en az {EmpireReserveFloor(empireSupplyPolicy)} ürün korunur; kritik şubeler önceliklidir.",uiMuted);
        }

        // Bounded ambient actors: no physics bodies, no purchases, no changes to economic stock.
        sealed class AmbientCar {public Transform root;public int direction;public float x,z,speed,currentSpeed;public bool inTraffic,braking;public Renderer[] brakeLights=new Renderer[2];}
        Material cityBrakeDim,cityBrakeBright;
        static float CityTrafficGap(float from,float to,int direction)=>Mathf.Repeat((to-from)*direction,84f);
        static float CityFollowSpeed(float gap,float speed)=>Mathf.Clamp((gap-3.6f)*1.25f,0f,speed);
        static float CityWeatherSpeed(float speed,int weather,bool rush)=>speed*(weather>=2?.72f:rush?.86f:1f);
        void SetCityBrakes(AmbientCar car,bool braking){
            if(car.braking==braking)return;car.braking=braking;
            foreach(var lamp in car.brakeLights)if(lamp!=null)lamp.sharedMaterial=braking?cityBrakeBright:cityBrakeDim;
        }
        sealed class AmbientWalker {public Transform root,left,right,armLeft,armRight;public Vector3 a,b;public float travel,phase,speed,pause,stepBlend;public int direction=1;}
        readonly AmbientCar[] ambientCars=new AmbientCar[6];
        readonly AmbientWalker[] ambientWalkers=new AmbientWalker[10];
        readonly Transform[] signalRed=new Transform[3],signalGreen=new Transform[3];
        static readonly float[] CityCrossings={-32f,0f,32f};
        float citySignalClock;
        bool citySignalRed;
        bool CityRushHour=>economyElapsed<60f||economyElapsed>=150f&&economyElapsed<205f;
        int AmbientCarLimit=>graphicsChoice==0?2:graphicsChoice==1?4:6;
        int AmbientWalkerLimit=>graphicsChoice==0?4:graphicsChoice==1?6:10;
        int CityActiveCars=>Mathf.Max(2,AmbientCarLimit-(LifeWeather>=2?2:0)-(CityRushHour?0:1));
        int CityActiveWalkers=>Mathf.Clamp(AmbientWalkerLimit-(LifeWeather>=2?2:0)-(economyElapsed>=220f?2:0)+(LifeFestival?1:0),2,ambientWalkers.Length);
        Transform CityAmbientRoot(string label,Vector3 position){
            Transform t=new GameObject(label).transform;t.SetParent(cityRoot,false);t.localPosition=position;return t;
        }
        void AmbientNoShadows(Transform t){
            foreach(var r in t.GetComponentsInChildren<Renderer>(true)){r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;}
        }
        void BuildLivingCity(){
            cityBrakeDim=Mat(new Color(.48f,.12f,.10f));cityBrakeBright=Mat(new Color(1f,.20f,.12f));
            Color[] carColors={new Color(.25f,.52f,.76f),new Color(.82f,.40f,.25f),new Color(.78f,.79f,.75f),new Color(.30f,.60f,.43f),new Color(.54f,.39f,.68f),new Color(.89f,.68f,.27f)};
            for(int i=0;i<ambientCars.Length;i++){
                int direction=i%2==0?1:-1;float z=direction==1?-36.25f:-33.75f;
                float x=-35f+(i/2)*28f+(direction<0?8f:0f);
                var t=CityAmbientRoot("Şehir trafiği "+i,new Vector3(x,0,z));
                var car=new AmbientCar{root=t,x=x,z=z,direction=direction,speed=4.4f+(i%3)*.65f};
                RoundBox("Trafik şasi",new Vector3(0,.40f,0),new Vector3(1.35f,.57f,2.52f),carColors[i],t);
                RoundBox("Trafik kabin",new Vector3(0,.83f,-.12f),new Vector3(1.16f,.48f,1.30f),new Color(.30f,.46f,.55f),t);
                for(int side=-1;side<=1;side+=2){
                    for(int axle=-1;axle<=1;axle+=2){
                        Transform wheel=Shape("Trafik teker",PrimitiveType.Cylinder,new Vector3(side*.66f,.22f,axle*.78f),new Vector3(.43f,.12f,.43f),dark,t);wheel.localRotation=Quaternion.Euler(0,0,90);
                    }
                    Box("Trafik far",new Vector3(side*.44f,.42f,1.28f),new Vector3(.23f,.16f,.04f),ivory,t);
                    var lamp=Shape("Trafik stop",PrimitiveType.Cube,new Vector3(side*.44f,.42f,-1.28f),new Vector3(.23f,.16f,.04f),coral,t).GetComponent<Renderer>();
                    lamp.sharedMaterial=cityBrakeDim;car.brakeLights[side<0?0:1]=lamp;
                }
                Box("Trafik ön tampon",new Vector3(0,.31f,1.275f),new Vector3(1.15f,.12f,.055f),ink,t);
                Box("Trafik arka plaka",new Vector3(0,.36f,-1.29f),new Vector3(.34f,.10f,.025f),ivory,t);
                for(int side=-1;side<=1;side+=2)
                    Box("Trafik yan cam",new Vector3(side*.574f,.87f,-.12f),new Vector3(.025f,.24f,.77f),new Color(.44f,.67f,.77f),t);
                foreach(int side in new[]{-1,1}){
                    Box("Trafik ayna",new Vector3(side*.70f,.76f,.40f),new Vector3(.16f,.12f,.17f),ink,t);
                    Box("Trafik kapı kolu",new Vector3(side*.68f,.57f,-.13f),new Vector3(.025f,.055f,.20f),metal,t);
                    Box("Trafik sinyal",new Vector3(side*.60f,.43f,1.27f),new Vector3(.10f,.09f,.04f),brass,t);
                }
                if(i%3==1){
                    RoundBox("Trafik tavan bagajı",new Vector3(0,1.12f,-.15f),new Vector3(.80f,.17f,.83f),ink,t);
                }else if(i%3==2){
                    Box("Taksi tavan tabelası",new Vector3(0,1.15f,0),new Vector3(.55f,.19f,.32f),brass,t);
                }else{
                    Box("Trafik arka spoiler",new Vector3(0,.74f,-1.02f),new Vector3(1.15f,.07f,.22f),ink,t);
                }
                t.rotation=Quaternion.LookRotation(Vector3.right*direction);AmbientNoShadows(t);
                ambientCars[i]=car;
            }
            int made=0;
            // Keep each pedestrian on a verified clear sidewalk segment; no navmesh or per-frame pathfinding.
            for(int j=0;j<5&&made<ambientWalkers.Length;j++){
                for(int side=0;side<2&&made<ambientWalkers.Length;side++){
                    float z=side==0?-31.8f:-40.1f;
                    float from=-41f+j*16.5f,to=from+13.5f;
                    Vector3 a=new Vector3(from,0,z),b=new Vector3(to,0,z);
                    if(!AmbientPathClear(a,b)){z=side==0?-32.1f:-38.0f;a.z=z;b.z=z;}
                    if(!AmbientPathClear(a,b))continue;
                    var t=CityAmbientRoot("Şehir yayası "+made,a);
                    Color shirt=carColors[made%carColors.Length],skin=new Color(.91f,.69f,.49f);
                    Shape("Yaya gövde",PrimitiveType.Capsule,new Vector3(0,.93f,0),new Vector3(.47f,.34f,.36f),shirt,t);
                    Shape("Yaya kafa",PrimitiveType.Sphere,new Vector3(0,1.38f,0),new Vector3(.44f,.46f,.43f),skin,t);
                    Shape("Yaya saç",PrimitiveType.Sphere,new Vector3(0,1.53f,-.03f),new Vector3(.45f,.22f,.44f),dark,t);
                    Transform l=new GameObject("Sol adım").transform,r=new GameObject("Sağ adım").transform;
                    l.SetParent(t,false);r.SetParent(t,false);l.localPosition=new Vector3(-.12f,.65f,0);r.localPosition=new Vector3(.12f,.65f,0);
                    Shape("Yaya bacak",PrimitiveType.Capsule,new Vector3(0,-.27f,0),new Vector3(.18f,.25f,.20f),ink,l);
                    Shape("Yaya bacak",PrimitiveType.Capsule,new Vector3(0,-.27f,0),new Vector3(.18f,.25f,.20f),ink,r);
                    Transform al=new GameObject("Sol kol hareketi").transform,ar=new GameObject("Sağ kol hareketi").transform;
                    al.SetParent(t,false);ar.SetParent(t,false);al.localPosition=new Vector3(-.29f,1.10f,0);ar.localPosition=new Vector3(.29f,1.10f,0);
                    Shape("Yaya kol",PrimitiveType.Capsule,new Vector3(0,-.18f,0),new Vector3(.13f,.24f,.15f),shirt,al);
                    Shape("Yaya kol",PrimitiveType.Capsule,new Vector3(0,-.18f,0),new Vector3(.13f,.24f,.15f),shirt,ar);
                    if(made%3==0)RoundBox("Yaya sırt çantası",new Vector3(0,.98f,-.23f),new Vector3(.34f,.45f,.20f),ink,t);
                    if(made%3==1)Box("Yaya şapka siperi",new Vector3(0,1.53f,.19f),new Vector3(.32f,.045f,.27f),shirt,t);
                    AmbientNoShadows(t);
                    float travel=(made%3)*.25f;t.position=Vector3.Lerp(a,b,travel);t.rotation=Quaternion.LookRotation(Vector3.right);
                    ambientWalkers[made]=new AmbientWalker{root=t,left=l,right=r,armLeft=al,armRight=ar,a=a,b=b,travel=travel,speed=1.3f+(made%4)*.17f};made++;
                }
            }
            for(int i=0;i<CityCrossings.Length;i++){
                Vector3 p=new Vector3(CityCrossings[i]+2.0f,0,-32.6f);
                var t=CityAmbientRoot("Yaya geçidi sinyali",p);
                Box("Sinyal direği",new Vector3(0,.90f,0),new Vector3(.11f,1.8f,.11f),metal,t);
                Box("Sinyal kutusu",new Vector3(0,1.87f,0),new Vector3(.27f,.52f,.23f),ink,t);
                signalRed[i]=Shape("Kırmızı sinyal",PrimitiveType.Sphere,new Vector3(0,1.99f,-.135f),new Vector3(.17f,.17f,.07f),coral,t);
                signalGreen[i]=Shape("Yeşil sinyal",PrimitiveType.Sphere,new Vector3(0,1.75f,-.135f),new Vector3(.17f,.17f,.07f),green,t);
                AmbientNoShadows(t);
            }
        }
        bool AmbientPathClear(Vector3 a,Vector3 b){
            for(float x=a.x;x<=b.x+.01f;x+=.5f)
                if(CityBlocked(new Vector3(x,0,a.z))||CityBlocked(new Vector3(x,0,a.z+.20f))||CityBlocked(new Vector3(x,0,a.z-.20f)))return false;
            return true;
        }
        bool AmbientCarCanMove(AmbientCar c,float next,int count){
            if(CityBlocked(new Vector3(next,0,c.z)))return false;
            if(citySignalRed)foreach(float crossing in CityCrossings){
                float ahead=(crossing-c.x)*c.direction;
                if(ahead>1.8f&&ahead<4.2f)return false;
            }
            if(vehicleRoot!=null){
                Vector3 from=new Vector3(c.x,0,c.z),to=new Vector3(next,0,c.z);
                float before=DeliveryTrafficOverlap(vehiclePark,vehicleRoot.rotation,truckActive,from);
                float after=DeliveryTrafficOverlap(vehiclePark,vehicleRoot.rotation,truckActive,to);
                if(!TrafficContactAllowed(before,after,(from-vehiclePark).sqrMagnitude,(to-vehiclePark).sqrMagnitude))return false;
            }
            if(!vehicleDriving&&player!=null&&Mathf.Abs(player.position.z-c.z)<1.05f&&Mathf.Abs(player.position.x-next)<2.3f&&Mathf.Abs(player.position.x-next)<=Mathf.Abs(player.position.x-c.x))return false;
            for(int j=0;j<count;j++){
                AmbientCar other=ambientCars[j];if(other==null||!other.inTraffic||other==c||other.direction!=c.direction)continue;
                float gap=CityTrafficGap(next,other.x,c.direction),oldGap=CityTrafficGap(c.x,other.x,c.direction);
                if(gap<3.6f&&gap<=oldGap)return false;
            }
            return true;
        }
        float AmbientTargetSpeed(AmbientCar c,int count,float pace){
            float target=c.speed*pace;
            if(!vehicleDriving&&player!=null&&Mathf.Abs(player.position.z-c.z)<1.15f){
                float ahead=(player.position.x-c.x)*c.direction;
                if(ahead>0f&&ahead<9f)target=Mathf.Min(target,Mathf.Max(0f,(ahead-2.8f)*1.35f));
            }
            if(citySignalRed)foreach(float crossing in CityCrossings){
                float ahead=(crossing-c.x)*c.direction;
                if(ahead>1.8f&&ahead<9f)target=Mathf.Min(target,RedApproachSpeed(ahead));
            }
            for(int j=0;j<count;j++){
                AmbientCar other=ambientCars[j];if(other==null||!other.inTraffic||other==c||other.direction!=c.direction)continue;
                float gap=CityTrafficGap(c.x,other.x,c.direction);
                target=Mathf.Min(target,CityFollowSpeed(gap,target));
            }
            return target;
        }
        void TickLivingCity(float dt){
            if(!cityMode||insideBranch>=0||cityRoot==null||player==null)return;
            citySignalClock=Mathf.Repeat(citySignalClock+dt,18f);citySignalRed=citySignalClock>=11f;
            for(int i=0;i<signalRed.Length;i++){
                if(signalRed[i]!=null)SetVisible(signalRed[i],citySignalRed);
                if(signalGreen[i]!=null)SetVisible(signalGreen[i],!citySignalRed);
            }
            int cars=CityActiveCars,walkers=CityActiveWalkers;float view=player.position.x;
            float pace=CityWeatherSpeed(1f,LifeWeather,CityRushHour);
            // Density changes must not spawn a car inside a parked or moving delivery vehicle.
            for(int i=0;i<ambientCars.Length;i++){
                var c=ambientCars[i];if(c==null)continue;
                if(i>=cars){c.inTraffic=false;continue;}
                if(!c.inTraffic){
                    Vector3 pos=new Vector3(c.x,0,c.z);
                    if(vehicleRoot!=null&&DeliveryTrafficOverlap(vehiclePark,vehicleRoot.rotation,truckActive,pos)>0f)continue;
                    if(!vehicleDriving&&Mathf.Abs(player.position.z-c.z)<1.15f&&Mathf.Abs(player.position.x-c.x)<2.8f)continue;
                    bool occupied=false;
                    for(int j=0;j<cars;j++){
                        var other=ambientCars[j];if(other==null||other==c||!other.inTraffic)continue;
                        if(Mathf.Abs(other.z-c.z)<1.54f&&Mathf.Min(CityTrafficGap(c.x,other.x,1),CityTrafficGap(c.x,other.x,-1))<3.6f){occupied=true;break;}
                    }
                    c.inTraffic=!occupied;
                }
            }
            for(int i=0;i<ambientCars.Length;i++){
                var c=ambientCars[i];if(c==null)continue;
                if(i<cars&&c.inTraffic){
                    float target=AmbientTargetSpeed(c,cars,pace),beforeSpeed=c.currentSpeed;
                    c.currentSpeed=Mathf.MoveTowards(c.currentSpeed,target,(target<c.currentSpeed?9f:3f)*dt);
                    float next=c.x+c.direction*c.currentSpeed*Mathf.Min(dt,.10f);
                    if(next>42f)next-=84f;else if(next< -42f)next+=84f;
                    if(AmbientCarCanMove(c,next,cars))c.x=next;else c.currentSpeed=0f;
                    SetCityBrakes(c,c.currentSpeed<beforeSpeed-.025f||c.currentSpeed<.2f);
                    c.root.position=new Vector3(c.x,0,c.z);
                }else{c.currentSpeed=0f;SetCityBrakes(c,false);}
                SetVisible(c.root,i<cars&&c.inTraffic&&Mathf.Abs(c.x-view)<29f);
            }
            for(int i=0;i<ambientWalkers.Length;i++){
                var p=ambientWalkers[i];if(p==null)continue;
                if(i<walkers){
                    Vector3 here=Vector3.Lerp(p.a,p.b,p.travel);
                    Vector3 relative=player.position-here;
                    bool yield=relative.sqrMagnitude<1.6f&&relative.x*p.direction>=0f;
                    p.pause=Mathf.Max(0,p.pause-dt);
                    bool moving=!yield&&p.pause<=0f;
                    if(moving){
                        p.travel+=p.direction*p.speed*pace*dt/Mathf.Max(1f,Vector3.Distance(p.a,p.b));
                        if(p.travel>=1f){p.travel=1f;p.direction=-1;p.pause=.35f+(i%3)*.25f;}else if(p.travel<=0){p.travel=0;p.direction=1;p.pause=.35f+(i%3)*.25f;}
                        p.phase=Mathf.Repeat(p.phase+dt*8f*pace,Mathf.PI*2f);
                        p.root.position=Vector3.Lerp(p.a,p.b,p.travel);
                    }
                    p.root.rotation=Quaternion.Slerp(p.root.rotation,Quaternion.LookRotation(Vector3.right*p.direction),1f-Mathf.Exp(-dt*9f));
                    p.stepBlend=Mathf.MoveTowards(p.stepBlend,moving?1f:0f,dt*6f);
                    if(Mathf.Abs(p.root.position.x-view)<28f){
                        float swing=Mathf.Sin(p.phase)*26f*p.stepBlend;p.left.localRotation=Quaternion.Euler(swing,0,0);p.right.localRotation=Quaternion.Euler(-swing,0,0);
                        p.armLeft.localRotation=Quaternion.Euler(-swing*.65f,0,0);p.armRight.localRotation=Quaternion.Euler(swing*.65f,0,0);
                    }
                }
                SetVisible(p.root,i<walkers&&Mathf.Abs(p.root.position.x-view)<28f);
            }
        }
    }
}
