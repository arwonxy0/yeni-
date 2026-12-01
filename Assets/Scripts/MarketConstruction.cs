using System;
using System.Collections.Generic;
using UnityEngine;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        const int BuildLimit=72;
        static readonly string[] BuildNames={"Ek raf","Tedarik makinesi","Dekor bitkisi","Bank","Dekor lamba","Promosyon standı","Cam bölme","Ahşap bölme","Soğutucu vitrin","Danışma masası","Kısa iç duvar","Uzun iç duvar","Cam duvar","Alçak bölme"};
        static readonly int[] BuildCosts={90,140,35,65,85,110,75,60,130,100,45,105,90,70};
        [Serializable] sealed class BuildEntry {
            public int kind,product,turn;
            public float x,z;
            [NonSerialized] public Transform visual;
        }
        readonly List<BuildEntry> construction=new List<BuildEntry>();
        bool buildMode,buildHasPoint,buildPreviousFocus;
        int buildKind,buildProduct,buildTurn,buildSelected=-1;
        float buildCenter;
        Vector3 buildPoint;
        Transform buildPreview;
        string buildHint="";
        int buildRefunds;
        Vector3 BuildPosition(BuildEntry e)=>new Vector3(e.x,0,e.z);
        static bool ModularWall(int kind)=>kind>=10&&kind<=13;
        static float ModularWallLength(int kind)=>kind==10?1f:kind==12?2f:3f;
        static float ModularWallHeight(int kind)=>kind==13?.85f:1.75f;
        static bool ModularWallJoin(int kind,int turn,Vector3 p,int other,int otherTurn,Vector3 q){
            if(!ModularWall(kind)||!ModularWall(other)||turn%2!=otherTurn%2)return false;
            float along=turn%2==0?Mathf.Abs(p.x-q.x):Mathf.Abs(p.z-q.z);
            float across=turn%2==0?Mathf.Abs(p.z-q.z):Mathf.Abs(p.x-q.x);
            return across<.001f&&along+.001f>=(ModularWallLength(kind)+ModularWallLength(other))*.5f;
        }
        static Vector2 BuildHalf(int kind,int turn){
            if(ModularWall(kind)){
                Vector2 wall=new Vector2(ModularWallLength(kind)*.5f,.14f);
                return turn%2==0?wall:new Vector2(wall.y,wall.x);
            }
            Vector2 h=kind==0?new Vector2(.85f,.55f):kind==1?new Vector2(.90f,.65f):kind==3?new Vector2(.78f,.36f):kind==5?new Vector2(.64f,.38f):kind==6||kind==7?new Vector2(.78f,.18f):kind==8?new Vector2(.85f,.45f):kind==9?new Vector2(.75f,.45f):new Vector2(.34f,.34f);
            return turn%2==0?h:new Vector2(h.y,h.x);
        }
        static bool BuildOverlap(Vector3 a,Vector2 ah,Vector3 b,Vector2 bh,float margin){
            return Mathf.Abs(a.x-b.x)<ah.x+bh.x+margin&&Mathf.Abs(a.z-b.z)<ah.y+bh.y+margin;
        }
        // Long modular walls have half-length 1.50; include the .15 navigation clearance.
        const float BuildCollisionBroadLimit=1.66f;
        static bool BuildCollisionCandidate(float dx,float dz)=>Mathf.Abs(dx)<BuildCollisionBroadLimit&&Mathf.Abs(dz)<BuildCollisionBroadLimit;
        bool ConstructionBlocked(Vector3 p){
            foreach(var e in construction){
                float dx=p.x-e.x,dz=p.z-e.z;
                if(!BuildCollisionCandidate(dx,dz))continue;
                Vector2 h=BuildHalf(e.kind,e.turn);
                if(Mathf.Abs(dx)<h.x+.15f&&Mathf.Abs(dz)<h.y+.15f)return true;
            }
            return false;
        }
        bool BuildConflicts(Vector3 p,Vector2 h,Vector3 other,float ox,float oz)=>BuildOverlap(p,h,other,new Vector2(ox,oz),.30f);
        bool BuildNearActor(Vector3 p,Vector2 h,Transform actor)=>actor!=null&&BuildConflicts(p,h,actor.position,.32f,.32f);
        bool ValidBuild(Vector3 p,int kind,int turn,int ignore,bool checkActors){
            placementFailure="";
            if(kind<0||kind>=BuildNames.Length)return false;
            Vector2 h=BuildHalf(kind,turn);
            if(EntranceConflict(p,h,Door))return PlacementReject("Giriş direğiyle çakışıyor.");
            if(p.x-h.x< -6.15f||p.x+h.x>MarketMaxX-.30f||p.z-h.y< -5.95f||p.z+h.y>5.95f)return false;
            // No fixed aisle restriction: preserve actual equipment footprints and reachable service points.
            for(int id=0;id<ProductCount;id++)if(IsUnlocked(id))for(int k=0;k<2;k++){
                bool src=k==0;Vector2 half=FixtureHalfAt(id,src);
                if(BuildOverlap(p,h,FixturePosition(id,src),half,.30f))return PlacementReject(FixtureLabel(id,src)+" ile çakışıyor.");
            }
            if(BuildOverlap(p,h,Till,TillHalf(tillTurn),.30f))return false;
            if(BuildConflicts(p,h,new Vector3(1f,0,4f),.35f,.35f))return false;
            for(int side=-1;side<=1;side+=2)
                if(BuildConflicts(p,h,new Vector3(side*6.2f,0,5.6f),.58f,.58f)||BuildConflicts(p,h,new Vector3(side*6.2f,0,-5.7f),.58f,.58f))return false;
            if(FacilityConflict(p,h))return false;
            for(int j=0;j<construction.Count;j++){
                if(j==ignore)continue;var e=construction[j];
                Vector3 other=BuildPosition(e);
                if(ModularWallJoin(kind,turn,p,e.kind,e.turn,other))continue;
                if(BuildOverlap(p,h,other,BuildHalf(e.kind,e.turn),.45f))return PlacementReject(BuildNames[e.kind]+" ile çakışıyor.");
            }
            if(checkActors){
                if(BuildNearActor(p,h,player)||BuildNearActor(p,h,stockWorker)||BuildNearActor(p,h,secondWorker)||BuildNearActor(p,h,thirdWorker)||BuildNearActor(p,h,cashier)||BuildNearActor(p,h,cleaner)||BuildNearActor(p,h,guard))return false;
                foreach(var buyer in buyers)if(BuildNearActor(p,h,buyer.body))return false;
            }
            return LayoutReachable(-1,false,p,turn,checkActors,kind,ignore);
        }
        bool extraPreviewValid;
        string extraPreviewFailure="";
        bool extraPreviewCached;
        Vector3 extraPreviewPoint;
        int extraPreviewKind,extraPreviewTurn,extraPreviewIgnore;
        bool ExtraPreviewValid(){
            if(!buildHasPoint)return false;
            if(!extraPreviewCached||extraPreviewPoint!=buildPoint||extraPreviewKind!=buildKind||extraPreviewTurn!=buildTurn||extraPreviewIgnore!=buildSelected){
                extraPreviewPoint=buildPoint;extraPreviewKind=buildKind;extraPreviewTurn=buildTurn;extraPreviewIgnore=buildSelected;
                extraPreviewValid=ValidBuild(buildPoint,buildKind,buildTurn,buildSelected,true);extraPreviewFailure=placementFailure;extraPreviewCached=true;
            }
            return extraPreviewValid;
        }
        void BuildVisual(BuildEntry e){
            var root=Root(BuildNames[e.kind],BuildPosition(e));e.visual=root;
            root.rotation=Quaternion.Euler(0,e.turn*90f,0);
            Color c=e.kind==0?teal:e.kind==1?new Color(.44f,.42f,.74f):green;
            if(e.kind==0){
                RoundBox("Ek raf gövde",new Vector3(0,.35f,0),new Vector3(1.55f,.70f,.88f),wood,root);
                RoundBox("Ek raf üst",new Vector3(0,.76f,0),new Vector3(1.65f,.14f,1.02f),cream,root);
                Box("Ek raf panel",new Vector3(0,.40f,-.46f),new Vector3(1.30f,.29f,.07f),c,root);
                Product(e.product,new Vector3(-.25f,1.0f,0),.35f,root);
                Product(e.product,new Vector3(.25f,1.0f,0),.35f,root);
            }else if(e.kind==1){
                RoundBox("Tedarik gövde",new Vector3(0,.50f,0),new Vector3(1.68f,1f,1.18f),dark,root);
                RoundBox("Tedarik üst",new Vector3(0,1.04f,0),new Vector3(1.65f,.12f,1.15f),c,root);
                Box("Tedarik ekran",new Vector3(0,.68f,-.61f),new Vector3(.65f,.30f,.05f),c,root);
                Product(e.product,new Vector3(0,1.31f,0),.38f,root);
            }else if(e.kind==2){
                RoundBox("Dekor saksı",new Vector3(0,.25f,0),new Vector3(.58f,.50f,.58f),wood,root);
                for(int j=0;j<5;j++){
                    float a=j*Mathf.PI*2f/5f;
                    var leaf=Shape("Dekor yaprak",PrimitiveType.Sphere,new Vector3(Mathf.Cos(a)*.17f,.67f,Mathf.Sin(a)*.17f),new Vector3(.28f,.61f,.25f),j%2==0?green:teal,root);
                    leaf.localRotation=Quaternion.Euler(18,j*72,24);
                }
            }else BuildExtraDecor(e.kind,root);
        }
        void LoadConstruction(){
            buildRefunds=Mathf.Max(0,PlayerPrefs.GetInt("MM.buildRefunds",0));
            string encoded=PlayerPrefs.GetString("MM.construction","");
            if(string.IsNullOrEmpty(encoded))return;
            bool rejected=false;
            foreach(string record in encoded.Split(';')){
                if(string.IsNullOrEmpty(record))continue;
                string[] fields=record.Split(',');
                if(fields.Length!=5||!int.TryParse(fields[0],out int kind)||!int.TryParse(fields[1],out int product)||!int.TryParse(fields[2],out int turn)||!TryGridCoordinate(fields[3],out float gx)||!TryGridCoordinate(fields[4],out float gz)){
                    rejected=true;continue;
                }
                var e=new BuildEntry{kind=kind,product=product,turn=turn,x=gx,z=gz};
                if(construction.Count>=BuildLimit||kind<0||kind>=BuildNames.Length||turn<0||turn>3||!IsUnlocked(product)||!ValidBuild(BuildPosition(e),kind,turn,-1,false)){rejected=true;continue;}
                construction.Add(e);BuildVisual(e);
            }
            if(rejected){
                PlayerPrefs.SetString("MM.constructionBackup",encoded);
                Debug.LogWarning("Construction: invalid placement records were backed up.");
            }
        }
        void SaveConstruction(){
            var records=new List<string>();
            foreach(var e in construction)records.Add(e.kind+","+e.product+","+e.turn+","+EncodeGridCoordinate(e.x)+","+EncodeGridCoordinate(e.z));
            PlayerPrefs.SetString("MM.construction",string.Join(";",records));
            PlayerPrefs.SetInt("MM.buildRefunds",buildRefunds);
        }
        void EnterBuild(){
            buildPreviousFocus=focusCamera;buildMode=true;businessPanel=false;showManagement=false;
            dragging=false;touchId=-1;stick=Vector2.zero;
            buildCenter=Mathf.Clamp(player.position.x,0,Mathf.Max(0,MarketMaxX-5f));buildSelected=-1;primarySelected=-1;buildHasPoint=false;
            extraPreviewCached=false;layoutPreviewId=-2;buildCatalog=false;buildHint="Tür ve ürün seç, zemine dokun.";
            gridMulti=false;gridSelected.Clear();gridDragging=false;studioTools=false;studioPan=false;studioZoom=8.4f;UpdateBuildCamera();
        }
        void ExitBuild(){
            if(!buildMode)return;
            HideBuildGrid();ClearStudioPreview();gridSelected.Clear();gridMulti=false;gridDragging=false;studioPan=false;
            buildMode=false;buildCatalog=false;buildHasPoint=false;buildSelected=-1;primarySelected=-1;focusCamera=buildPreviousFocus;
            if(buildPreview!=null)buildPreview.gameObject.SetActive(false);
            cameraRegion=-1;FitCamera();
            if(focusCamera)UpdateFocusCamera(1f);
            Save();
        }
        void UpdateBuildCamera(){
            if(cam==null)return;
            if(studioTop){cam.transform.position=new Vector3(buildCenter,25f,0);cam.transform.rotation=Quaternion.Euler(90,0,0);}
            else{cam.transform.position=new Vector3(buildCenter+5f,18f,-15f);cam.transform.LookAt(new Vector3(buildCenter,0,0));}
            cam.orthographicSize=studioZoom;RefreshBuildGrid();if(primarySelected>=0&&buildHasPoint)RefreshStudioAllowedCells();
        }
        void UpdateBuildPreview(){
            if(!buildHasPoint){extraPreviewCached=false;layoutPreviewId=-2;if(buildPreview!=null)buildPreview.gameObject.SetActive(false);ClearStudioPreview();return;}
            if(buildPreview==null)buildPreview=Shape("Yerleşim önizleme",PrimitiveType.Cube,Vector3.zero,Vector3.one,teal);
            Vector2 h=primarySelected>=0?FixtureHalfFor(primarySelected,primarySource,primaryTurn):BuildHalf(buildKind,buildTurn);
            buildPreview.position=buildPoint+Vector3.up*.055f;
            buildPreview.localScale=new Vector3(h.x*2f,.05f,h.y*2f);
            bool valid=primarySelected>=0?PrimaryPreviewValid():ExtraPreviewValid();
            buildPreview.GetComponent<Renderer>().sharedMaterial=Mat(valid?new Color(.15f,.85f,.38f):new Color(.96f,.18f,.18f));
            buildPreview.gameObject.SetActive(true);
            UpdateStudioPreview(h,valid);
            if(primarySelected>=0||buildSelected>=0)buildHint=valid?"Yeşil: bırak veya TAŞI ile onayla. Sarı noktalar aday konumlar; yeşil önizleme onaydır.":"Kırmızı: "+StudioMoveReason();
        }
        void SelectBuildPoint(Vector3 p){
            if(!buildHasPoint){
                if(SelectPrimary(p))return;
                for(int j=construction.Count-1;j>=0;j--){
                    var e=construction[j];Vector2 h=BuildHalf(e.kind,e.turn);
                    if(InBox(p,BuildPosition(e),h.x+.18f,h.y+.18f)){
                        buildSelected=j;buildKind=e.kind;buildProduct=e.product;buildTurn=e.turn;
                        buildPoint=BuildPosition(e);buildHasPoint=true;buildHint="Nesne seçildi: yeni konum seç veya sat.";UpdateBuildPreview();return;
                    }
                }
            }
            buildPoint=SnapBuildTarget(p);
            buildHasPoint=true;buildHint="Yeşil alan geçerli; kırmızı alan engelli.";UpdateBuildPreview();
        }
        void CancelBuildSelection(){layoutPreviewId=-2;primarySelected=-1;buildSelected=-1;buildHasPoint=false;UpdateBuildPreview();}
        void ConfirmBuild(){
            if(primarySelected>=0){if(!PrimaryPreviewValid()){buildHint="Taşınamadı: "+StudioMoveReason();return;}ConfirmPrimary();return;}
            if(!buildHasPoint||!ValidBuild(buildPoint,buildKind,buildTurn,buildSelected,true)||!IsUnlocked(buildProduct)){buildHint="Taşınamadı: "+StudioMoveReason();return;}
            if(buildSelected>=0){
                var e=construction[buildSelected];e.x=buildPoint.x;e.z=buildPoint.z;e.turn=buildTurn;
                e.visual.position=buildPoint;e.visual.rotation=Quaternion.Euler(0,buildTurn*90f,0);buildHint="Nesne taşındı.";
            }else{
                if(construction.Count>=BuildLimit||money<BuildCosts[buildKind]||investments>int.MaxValue-BuildCosts[buildKind])return;
                var e=new BuildEntry{kind=buildKind,product=buildProduct,turn=buildTurn,x=buildPoint.x,z=buildPoint.z};
                Spend(BuildCosts[buildKind]);construction.Add(e);BuildVisual(e);buildHint="Nesne yerleştirildi.";
            }
            routeRecovery.Clear();CancelBuildSelection();SmartSound(false);Save();
        }
        void SellBuild(){
            if(buildSelected<0||buildSelected>=construction.Count)return;
            var e=construction[buildSelected];int refund=BuildCosts[e.kind]/2;
            if(money>int.MaxValue-refund||buildRefunds>int.MaxValue-refund)return;
            if(e.visual!=null){e.visual.gameObject.SetActive(false);Destroy(e.visual.gameObject);}
            construction.RemoveAt(buildSelected);money+=refund;buildRefunds+=refund;
            routeRecovery.Clear();CancelBuildSelection();buildHint="Nesne satıldı: +"+refund+" ₺";Save();
        }
        void TickConstruction(Vector3 p){
            if(actionTimer>0)return;
            foreach(var e in construction){
                if(e.kind>=2||(p-BuildPosition(e)).sqrMagnitude>3.24f)continue;
                int id=e.product;
                if(e.kind==0&&BagCount(id)>0&&StockCount(id)<ShelfCapacity){
                    if(ManualFill(id))break;
                }
                if(e.kind==1&&TotalBag<Capacity+level*2&&TakeSupply(id)){
                    ChangeBag(id,1);actionTimer=.25f;message=ProductName(id)+" tedarik edildi!";Refresh();break;
                }
            }
        }
        void ConstructionLabels(float scale){
            foreach(var e in construction){
                if(e.kind>=2)continue;
                LabelAt(BuildPosition(e)+Vector3.up*1.65f,e.kind==0?$"{ProductName(e.product)} raf {StockCount(e.product)}/8":$"{ProductName(e.product)} kaynak {SupplyCount(e.product)}",scale);
            }
        }
        void ConstructionGUI(float w,float h,float scale,Rect safe){
            if(buildCatalog){BuildCatalogGUI(w,h);return;}
            float topHeight=studioTools?89f:43f;
            Rect top=new Rect(10,8,w-20,topHeight),bottom=new Rect(10,h-78,w-20,70);
            GUI.Box(top,"",panel);GUI.Box(bottom,"",panel);
            GUI.Label(new Rect(20,13,142,30),"İNŞA • "+money.ToString("N0")+" ₺",small);
            float bx=170f,bw=Mathf.Min(95f,(w-255f)/7f-4f);
            if(GUI.Button(new Rect(bx,15,bw,30),"< Bölge",secondaryButton)){buildCenter=Mathf.Max(0,buildCenter-10);UpdateBuildCamera();}
            if(GUI.Button(new Rect(bx+bw+4,15,bw,30),"Bölge >",secondaryButton)){buildCenter=Mathf.Min(Mathf.Max(0,MarketMaxX-4),buildCenter+10);UpdateBuildCamera();}
            if(GUI.Button(new Rect(bx+2*(bw+4),15,bw,30),studioTop?"3D":"Tepeden",secondaryButton)){studioTop=!studioTop;UpdateBuildCamera();}
            if(GUI.Button(new Rect(bx+3*(bw+4),15,bw,30),"−",secondaryButton))StudioZoomBy(1.2f);
            if(GUI.Button(new Rect(bx+4*(bw+4),15,bw,30),"+",secondaryButton))StudioZoomBy(-1.2f);
            if(GUI.Button(new Rect(bx+5*(bw+4),15,bw,30),studioTools?"Gizle":"Izgara",secondaryButton))studioTools=!studioTools;
            GUI.enabled=CanUndoPrimaryMove();
            if(GUI.Button(new Rect(bx+6*(bw+4),15,bw,30),moveHistoryRedo?"İleri al":"Geri al",secondaryButton))UndoPrimaryMove();
            GUI.enabled=true;
            if(GUI.Button(new Rect(w-84,15,64,30),"Kapat",secondaryButton)){ExitBuild();return;}
            if(studioTools)GridToolbar(w,scale,safe);
            else DrawStudioSelected(scale,safe);
            float y=h-72;
            float cell=Mathf.Max(45f,Mathf.Min(102f,(w-42f)/8f-4f)),x=20f;
            GUI.enabled=!gridMulti&&primarySelected<0&&buildSelected<0;
            if(GUI.Button(new Rect(x,y,cell,29),"Katalog",secondaryButton)){buildCatalog=true;CancelBuildSelection();return;}x+=cell+4;
            if(GUI.Button(new Rect(x,y,cell,29),ProductName(buildProduct)+" >",secondaryButton)){
                for(int j=1;j<=ProductCount;j++){int id=(buildProduct+j)%ProductCount;if(IsUnlocked(id)){buildProduct=id;break;}}UpdateBuildPreview();
            }x+=cell+4;
            GUI.enabled=!gridMulti&&buildSelected>=0&&primarySelected<0;
            if(GUI.Button(new Rect(x,y,cell,29),"Kopyala",secondaryButton)){buildSelected=-1;buildHasPoint=true;UpdateBuildPreview();}x+=cell+4;
            GUI.enabled=!gridMulti&&buildHasPoint&&primarySelected!=EntranceFixture;
            if(GUI.Button(new Rect(x,y,cell,29),"Döndür",secondaryButton)){
                if(primarySelected>=0)primaryTurn=(primaryTurn+1)%4;else buildTurn=(buildTurn+1)%4;UpdateBuildPreview();
            }x+=cell+4;
            if(GUI.Button(new Rect(x,y,cell,29),"İptal",secondaryButton))CancelBuildSelection();x+=cell+4;
            GUI.enabled=!gridMulti&&buildSelected>=0&&primarySelected<0;
            if(GUI.Button(new Rect(x,y,cell,29),"Sat %50",dangerButton))SellBuild();x+=cell+4;
            GUI.enabled=!gridMulti&&(primarySelected>=0?PrimaryPreviewValid():ExtraPreviewValid()&&(buildSelected>=0||(construction.Count<BuildLimit&&money>=BuildCosts[buildKind])));
            if(GUI.Button(new Rect(w-2*cell-24,y,2*cell+4,29),(buildSelected>=0||primarySelected>=0)?"TAŞI":$"İNŞA {BuildCosts[buildKind]} ₺",btn))ConfirmBuild();
            GUI.enabled=true;
            float hintWidth=w-40;
            if(buildHasPoint){
                hintWidth=Mathf.Max(240f,w-300);
                int angle=(primarySelected>=0?primaryTurn:buildTurn)*90;
                GUI.Label(new Rect(w-260,y+32,240,25),$"X {buildPoint.x:0.##} • Z {buildPoint.z:0.##} • {angle}°",uiMicro);
            }
            GUI.Label(new Rect(20,y+32,hintWidth,25),buildHint,uiCardHint);
            Event ev=Event.current;
            bool surface=!top.Contains(ev.mousePosition)&&!bottom.Contains(ev.mousePosition);
            if(ev.type==EventType.MouseUp){
                if(ev.button==0){bool commit=surface&&gridDragging&&studioDragMoved&&(primarySelected>=0||buildSelected>=0);gridDragging=false;studioDragMoved=false;if(commit){ConfirmBuild();ev.Use();return;}}
                if(ev.button==1||ev.button==2)studioPan=false;
            }
            if(surface&&ev.type==EventType.ScrollWheel){StudioZoomBy(ev.delta.y*.65f);ev.Use();return;}
            if(surface&&ev.type==EventType.MouseDown&&(ev.button==1||ev.button==2)){studioPan=true;gridDragging=false;ev.Use();return;}
            if(studioPan&&ev.type==EventType.MouseDrag&&(ev.button==1||ev.button==2)){
                buildCenter=Mathf.Clamp(buildCenter-ev.delta.x*studioZoom*2f/Mathf.Max(1f,h),0,Mathf.Max(0,MarketMaxX-4f));UpdateBuildCamera();ev.Use();return;
            }
            if(cam!=null&&surface&&ev.button==0&&(ev.type==EventType.MouseDown||ev.type==EventType.MouseDrag&&gridDragging)){
                Vector2 at=ev.mousePosition;
                Ray ray=cam.ScreenPointToRay(new Vector3(safe.x+at.x*scale,safe.yMax-at.y*scale,0));
                if(new Plane(Vector3.up,Vector3.zero).Raycast(ray,out float distance)){
                    Vector3 p=ray.GetPoint(distance);
                    if(gridMulti){if(ev.type==EventType.MouseDown)ToggleGridShelf(p);}
                    else if(ev.type==EventType.MouseDown){
                        studioDragMoved=false;
                        if(primarySelected<0&&buildSelected<0&&PickStudioFixture(ray)){}else SelectBuildPoint(p);
                        studioDragOffset=(primarySelected>=0||buildSelected>=0)?buildPoint-p:Vector3.zero;gridDragging=true;
                    }
                    else{studioDragMoved=true;buildPoint=SnapBuildTarget(p+studioDragOffset);buildHasPoint=true;UpdateBuildPreview();}
                }
                ev.Use();
            }
        }

        bool buildCatalog;
        int buildCatalogFilter;
        static bool BuildCatalogMatches(int filter,int kind)=>filter==0||filter==1&&(kind==0||kind==1||kind==8||kind==9)||filter==2&&(kind==2||kind==3||kind==4||kind==5)||filter==3&&(kind==6||kind==7||ModularWall(kind));
        void BuildCatalogGUI(float w,float h){
            float width=Mathf.Min(760,w-60),height=440,x=(w-width)*.5f,y=(h-height)*.5f;
            DrawPremiumBackdrop(w,h);GUI.Box(new Rect(x,y,width,height),"",panel);
            GUI.Label(new Rect(x+18,y+12,width-135,32),"İNŞA KATALOĞU",heading);
            if(GUI.Button(new Rect(x+width-104,y+12,86,32),"KAPAT",secondaryButton)){buildCatalog=false;return;}
            float filterWidth=(width-36)/4f;
            for(int f=0;f<4;f++){
                if(PremiumNav(new Rect(x+18+f*filterWidth,y+58,filterWidth-5,34),f==0?"TÜMÜ":f==1?"EKİPMAN":f==2?"DEKOR":"BÖLMELER",buildCatalogFilter==f))buildCatalogFilter=f;
            }
            float cell=(width-42)*.5f;int shown=0;
            for(int i=0;i<BuildNames.Length;i++){
                if(!BuildCatalogMatches(buildCatalogFilter,i))continue;
                Rect r=new Rect(x+18+(shown%2)*(cell+6),y+100+(shown/2)*38,cell,34);shown++;
                bool affordable=money>=BuildCosts[i]&&investments<=int.MaxValue-BuildCosts[i]&&construction.Count<BuildLimit;
                GUI.enabled=affordable;
                if(PremiumNav(r,BuildNames[i]+" • "+BuildCosts[i]+" ₺",buildKind==i)){
                    buildKind=i;buildTurn=0;buildCatalog=false;CancelBuildSelection();buildHint="Yeni nesne: "+BuildNames[i]+". Zemine dokun.";GUI.enabled=true;return;
                }
                GUI.enabled=true;
            }
            GUI.Label(new Rect(x+18,y+370,width-36,26),$"Kasa {money:N0} ₺ • Yerleştirilen {construction.Count}/{BuildLimit} • Kalan {BuildLimit-construction.Count}",small);
            GUI.Label(new Rect(x+18,y+402,width-36,26),"Modüler duvarları uç uca hizala. Geçiş yollarını açık bırak.",uiMuted);
        }
    }
}
