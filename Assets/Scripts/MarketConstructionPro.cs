using System.Collections.Generic;
using UnityEngine;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        readonly Transform[] primarySources=new Transform[ProductCount],primaryShelves=new Transform[ProductCount];
        readonly Vector3[] sourceOffsets=new Vector3[ProductCount],shelfOffsets=new Vector3[ProductCount];
        Transform primaryCapture,tillRoot;
        const int TillFixture=ProductCount,WheatFixture=ProductCount+1,StaffRoomFixture=ProductCount+2,EntranceFixture=ProductCount+3;
        Transform entranceRoot;
        float entranceX;
        static Vector3 EntrancePost(Vector3 door,int side)=>door+Vector3.right*(side*1.55f);
        static Vector3 EntranceApproach(Vector3 door)=>door+Vector3.forward*.95f;
        bool EntranceBlocked(Vector3 p)=>InBox(p,EntrancePost(Door,-1),.29f,.29f)||InBox(p,EntrancePost(Door,1),.29f,.29f);
        bool EntranceConflict(Vector3 p,Vector2 h,Vector3 door){
            return BuildOverlap(p,h,EntrancePost(door,-1),new Vector2(.29f,.29f),.15f)||
                BuildOverlap(p,h,EntrancePost(door,1),new Vector2(.29f,.29f),.15f);
        }
        bool ValidEntranceMove(Vector3 p,int turn,bool actors,bool navigation){
            if(entranceRoot==null||LanRunning||turn!=0||Mathf.Abs(p.z-BaseDoor.z)>.06f||p.x-1.95f< -6.55f||p.x+1.95f>MarketMaxX)return PlacementReject("Giriş yalnızca ön cephede taşınabilir.");
            Vector3 door=new Vector3(p.x,0,BaseDoor.z);
            for(int id=0;id<ProductCount;id++)if(IsUnlocked(id))for(int k=0;k<2;k++){
                bool src=k==0;if(EntranceConflict(FixturePosition(id,src),FixtureHalfAt(id,src),door))return PlacementReject(FixtureLabel(id,src)+" giriş direğiyle çakışıyor.");
            }
            if(EntranceConflict(Till,TillHalf(tillTurn),door)||production&&EntranceConflict(WheatField,FacilityHalf(WheatFixture,wheatTurn),door)||RoomInMarket&&EntranceConflict(RoomPosition,FacilityHalf(StaffRoomFixture,roomTurn),door))return PlacementReject("Giriş bir tesisle çakışıyor.");
            foreach(var e in construction)if(EntranceConflict(BuildPosition(e),BuildHalf(e.kind,e.turn),door))return PlacementReject(BuildNames[e.kind]+" girişle çakışıyor.");
            for(int side=-1;side<=1;side+=2)for(int post=-1;post<=1;post+=2)
                if(BuildOverlap(EntrancePost(door,post),new Vector2(.29f,.29f),new Vector3(side*6.2f,0,-5.7f),new Vector2(.58f,.58f),.10f))return PlacementReject("Giriş direği saksıyla çakışıyor.");
            return !navigation||LayoutReachable(EntranceFixture,false,door,0,actors);
        }
        Vector3 SnapBuildTarget(Vector3 p)=>primarySelected==EntranceFixture?new Vector3(Mathf.Round(p.x/GridSteps[gridStep])*GridSteps[gridStep],0,BaseDoor.z):GridSnap(p,GridSteps[gridStep]);
        static readonly Vector3 BaseStaffRoom=new Vector3(-8.8f,0,0);
        Transform wheatRoot;
        Vector3 wheatOffset,roomOffset;
        int wheatTurn,roomTurn;
        Vector3 RoomPosition=>BaseStaffRoom+roomOffset;
        bool RoomInMarket=>staffRoomOwned&&roomOffset.sqrMagnitude>.0001f;
        static Vector2 FacilityHalf(int id,int turn){
            Vector2 h=id==WheatFixture?new Vector2(1.02f,.72f):new Vector2(1.75f,2.25f);
            return turn%2==0?h:new Vector2(h.y,h.x);
        }
        bool FacilityPresent(int id)=>id==WheatFixture?production&&wheatRoot!=null:id==StaffRoomFixture&&staffRoomOwned&&staffRoomRoot!=null;
        static Vector3 WheatAccess(Vector3 p,int turn)=>p+TillRotation(turn)*Vector3.left*1.30f;
        bool FacilityConflict(Vector3 p,Vector2 h,int ignore=-1){
            if(ignore!=WheatFixture&&production&&BuildOverlap(p,h,WheatField,FacilityHalf(WheatFixture,wheatTurn),.2f))return true;
            if(ignore!=StaffRoomFixture&&RoomInMarket&&BuildOverlap(p,h,RoomPosition,FacilityHalf(StaffRoomFixture,roomTurn),.2f))return true;
            return false;
        }
        bool FacilityBlocked(Vector3 p)=>production&&InBox(p,WheatField,FacilityHalf(WheatFixture,wheatTurn).x,FacilityHalf(WheatFixture,wheatTurn).y)||
            RoomInMarket&&InBox(p,RoomPosition,FacilityHalf(StaffRoomFixture,roomTurn).x,FacilityHalf(StaffRoomFixture,roomTurn).y);
        bool ValidFacilityMove(int id,Vector3 p,int turn,bool actors,bool navigation){
            if(!FacilityPresent(id)||turn<0||turn>3||LanRunning)return false;
            Vector2 h=FacilityHalf(id,turn);
            if(EntranceConflict(p,h,Door))return PlacementReject("Giriş direğiyle çakışıyor.");
            bool original=(p-OriginalFixture(id,false)).sqrMagnitude<.0001f&&turn==0;
            if(!original&&(p.x-h.x< -6.15f||p.x+h.x>MarketMaxX-.05f||p.z-h.y< -5.95f||p.z+h.y>5.95f))return false;
            if(id==StaffRoomFixture&&!original&&(p-BaseStaffRoom).sqrMagnitude<.0001f)return false;
            if(FacilityConflict(p,h,id)||BuildOverlap(p,h,Till,TillHalf(tillTurn),.2f))return false;
            for(int i=0;i<ProductCount;i++)if(IsUnlocked(i))for(int k=0;k<2;k++){
                bool src=k==0;
                if(BuildOverlap(p,h,FixturePosition(i,src),FixtureHalfAt(i,src),.15f))return false;
            }
            foreach(var e in construction)if(BuildOverlap(p,h,BuildPosition(e),BuildHalf(e.kind,e.turn),.30f))return false;
            for(int side=-1;side<=1;side+=2)
                if(BuildOverlap(p,h,new Vector3(side*6.2f,0,5.6f),new Vector2(.58f,.58f),.15f)||BuildOverlap(p,h,new Vector3(side*6.2f,0,-5.7f),new Vector2(.58f,.58f),.15f))return false;
            if(actors){
                if(BuildNearActor(p,h,player)||BuildNearActor(p,h,stockWorker)||BuildNearActor(p,h,secondWorker)||BuildNearActor(p,h,thirdWorker)||BuildNearActor(p,h,cashier)||BuildNearActor(p,h,cleaner)||BuildNearActor(p,h,guard))return false;
                foreach(var b in buyers)if(BuildNearActor(p,h,b.body))return false;
            }
            return !navigation||LayoutReachable(id,false,p,turn,actors);
        }
        void ApplyFacilityPosition(int id,Vector3 p,int turn){
            if(id==WheatFixture){wheatOffset=p-BaseWheatField;wheatTurn=turn;wheatRoot.rotation=TillRotation(turn);wheatRoot.position=p-wheatRoot.rotation*BaseWheatField;}
            else{roomOffset=p-BaseStaffRoom;roomTurn=turn;staffRoomRoot.rotation=TillRotation(turn);staffRoomRoot.position=p+Vector3.down*(RoomInMarket?0f:.32f);}
            layoutPreviewId=-2;routeRecovery.Clear();
        }
        Vector3 tillOffset;
        int tillTurn;
        static Quaternion TillRotation(int turn)=>Quaternion.Euler(0,turn*90f,0);
        static Vector2 TillHalf(int turn)=>turn%2==0?new Vector2(1.07f,.99f):new Vector2(.99f,1.07f);
        static Vector3 TillCashierPoint(Vector3 p,int turn)=>p+TillRotation(turn)*new Vector3(-1.23f,0,0);
        Transform SelectedFixtureRoot(int id,bool source)=>id==EntranceFixture?entranceRoot:id==TillFixture?tillRoot:id==WheatFixture?wheatRoot:id==StaffRoomFixture?staffRoomRoot:source?primarySources[id]:primaryShelves[id];
        bool ValidTillMove(Vector3 p,int turn,bool actors,bool navigation){
            if(tillRoot==null||turn<0||turn>3||LanRunning)return false;
            Vector2 h=TillHalf(turn);
            if(EntranceConflict(p,h,Door))return PlacementReject("Giriş direğiyle çakışıyor.");
            if(p.x-h.x< -6.15f||p.x+h.x>MarketMaxX-.05f||p.z-h.y< -5.95f||p.z+h.y>5.95f)return false;
            for(int id=0;id<ProductCount;id++)if(IsUnlocked(id))for(int k=0;k<2;k++){
                bool src=k==0;if(BuildOverlap(p,h,FixturePosition(id,src),FixtureHalfAt(id,src),.15f))return false;
            }
            foreach(var e in construction)if(BuildOverlap(p,h,BuildPosition(e),BuildHalf(e.kind,e.turn),.30f))return false;
            if(FacilityConflict(p,h))return false;
            for(int side=-1;side<=1;side+=2)
                if(BuildOverlap(p,h,new Vector3(side*6.2f,0,5.6f),new Vector2(.58f,.58f),.15f)||BuildOverlap(p,h,new Vector3(side*6.2f,0,-5.7f),new Vector2(.58f,.58f),.15f))return false;
            if(actors){
                Vector3 cashierPoint=TillCashierPoint(p,turn);
                if(cashier!=null&&(BuildNearActor(cashierPoint,new Vector2(.15f,.15f),player)||BuildNearActor(cashierPoint,new Vector2(.15f,.15f),stockWorker)||BuildNearActor(cashierPoint,new Vector2(.15f,.15f),secondWorker)||BuildNearActor(cashierPoint,new Vector2(.15f,.15f),thirdWorker)))return false;
                if(BuildNearActor(p,h,player)||BuildNearActor(p,h,stockWorker)||BuildNearActor(p,h,secondWorker)||BuildNearActor(p,h,thirdWorker)||BuildNearActor(p,h,cleaner)||BuildNearActor(p,h,guard))return false;
                foreach(var b in buyers)if(BuildNearActor(p,h,b.body))return false;
            }
            return !navigation||LayoutReachable(TillFixture,false,p,turn,actors);
        }
        void ApplyTillPosition(Vector3 p,int turn){
            tillOffset=p-BaseTill;tillTurn=turn;
            tillRoot.rotation=TillRotation(turn);tillRoot.position=p-tillRoot.rotation*BaseTill;
            if(cashier!=null){cashier.position=TillCashierPoint(p,turn);cashier.rotation=Quaternion.LookRotation(tillRoot.rotation*Vector3.right);}
            layoutPreviewId=-2;routeRecovery.Clear();
        }
        int primarySelected=-1;
        bool primarySource;
        int primaryTurn;
        readonly int[] sourceTurns=new int[ProductCount],shelfTurns=new int[ProductCount];
        int FixtureTurn(int id,bool source)=>id==EntranceFixture?0:id==TillFixture?tillTurn:id==WheatFixture?wheatTurn:id==StaffRoomFixture?roomTurn:source?sourceTurns[id]:shelfTurns[id];
        Vector2 FixtureHalf(bool source,int turn){Vector2 h=FixtureHalf(source);return turn%2==0?h:new Vector2(h.y,h.x);}
        static Vector2 FarmHalf(int turn)=>turn%2==0?new Vector2(1.43f,1.28f):new Vector2(1.28f,1.43f);
        Vector2 FixtureHalfFor(int id,bool source,int turn)=>id==EntranceFixture?new Vector2(1.82f,.40f):id==TillFixture?TillHalf(turn):id>=WheatFixture?FacilityHalf(id,turn):id==0&&source?FarmHalf(turn):FixtureHalf(source,turn);
        Vector2 FixtureHalfAt(int id,bool source)=>FixtureHalfFor(id,source,FixtureTurn(id,source));
        Vector3 OriginalFixture(int id,bool source)=>id==EntranceFixture?BaseDoor:id==TillFixture?BaseTill:id==WheatFixture?BaseWheatField:id==StaffRoomFixture?BaseStaffRoom:id==0?(source?BaseFarm:BaseShelf):source?DefaultSourcePos(id):DefaultExtraShelf(id);
        Vector3 FixturePosition(int id,bool source)=>id==EntranceFixture?Door:id==TillFixture?Till:id==WheatFixture?WheatField:id==StaffRoomFixture?RoomPosition:id==0?(source?Farm:Shelf):source?SourcePos(id):ExtraShelf(id);
        Vector2 FixtureHalf(bool source)=>source?new Vector2(1.35f,1.28f):new Vector2(1.13f,.90f);
        void CaptureFixture(int id,bool source){
            var roots=source?primarySources:primaryShelves;
            if(roots[id]==null)roots[id]=Root((source?"Ana makine ":"Ana raf ")+ProductName(id),Vector3.zero);
            primaryCapture=roots[id];
        }
        void EndFixtureCapture(){primaryCapture=null;}
        void ApplyFixturePosition(int id,bool source,Vector3 position,int turn=-1){
            if(id==EntranceFixture){entranceX=position.x;entranceRoot.position=Vector3.right*entranceX;layoutPreviewId=-2;routeRecovery.Clear();return;}
            if(id==TillFixture){ApplyTillPosition(position,turn<0?tillTurn:turn);return;}
            if(id>=WheatFixture){ApplyFacilityPosition(id,position,turn<0?FixtureTurn(id,false):turn);return;}
            Vector3 original=OriginalFixture(id,source),offset=position-original;
            if(turn<0)turn=FixtureTurn(id,source);
            Transform root=source?primarySources[id]:primaryShelves[id];
            if(source){sourceOffsets[id]=offset;sourceTurns[id]=turn;}
            else{shelfOffsets[id]=offset;shelfTurns[id]=turn;}
            fixtureCollisionDirty=true;layoutPreviewId=-2;
            Quaternion rotation=Quaternion.Euler(0,turn*90f,0);
            root.rotation=rotation;root.position=position-rotation*original;
        }
        void FixtureRegion(int id,out float start,out float end){
            if(id==0){start=-7f;end=7f;return;}
            start=id<=2?7f:id<=4?14f:id<10?21f:id<15?42f:MegaStart((id-15)/5);
            end=start+(id<=4?7f:21f);
        }
        bool FixtureRouteIntersects(Vector3 center,Vector2 half,Vector3 stop){
            float x=stop.x-1.6f;
            float low=Mathf.Min(-.2f,stop.z),high=Mathf.Max(-.2f,stop.z);
            return Mathf.Abs(center.x-x)<half.x+.10f&&center.z+half.y+.10f>low&&center.z-half.y-.10f<high;
        }
        // Cross-reyon placement keeps the shared corridor and checkout approach open.
        static bool FreeFixtureFloor(Vector3 p,Vector2 h,float maxX){
            if(p.x-h.x< -6.15f||p.x+h.x>maxX-.05f||p.z-h.y< -5.95f||p.z+h.y>5.95f||p.x-1.6f< -6.5f)return false;
            return true;
        }
        // Kept for the earlier regression checks; no longer used as a placement restriction.
        static bool BaseShelfZone(Vector3 p)=>p.x>=2.5f&&p.x<=5.5f&&p.z>=-4.75f&&p.z<=4.75f&&(p.z>=1.25f||p.z<=-2.85f);
        Vector3 BaseShelfService(Vector3 p)=>p+Vector3.left*1.6f;
        bool FixtureConflict(Vector3 p,Vector2 h,Vector3 other,Vector2 oh)=>
            BuildOverlap(p,h,other,oh,.10f)||FixtureRouteIntersects(p,h,other)||FixtureRouteIntersects(other,oh,p);
        // Conservative grid connectivity for the proposed layout. No live transforms are changed.
        struct LayoutBox { public Vector3 p;public Vector2 h; }
        readonly List<LayoutBox> layoutBoxes=new List<LayoutBox>(200);
        readonly List<Vector3> layoutGoals=new List<Vector3>(160);
        readonly List<string> layoutGoalNames=new List<string>(160);
        string placementFailure="";
        bool PlacementReject(string reason){placementFailure=reason;return false;}
        void AddLayoutGoal(Vector3 p,string label){layoutGoals.Add(p);layoutGoalNames.Add(label);}
        string FixtureLabel(int id,bool source)=>id==EntranceFixture?"Market girişi":id==TillFixture?"Kasa":id==WheatFixture?"Buğday tarlası":id==StaffRoomFixture?"Personel odası":ProductName(id)+(source?" makinesi":" rafı");
        byte[] layoutCells=new byte[0];
        int[] layoutQueue=new int[0];
        void LayoutBoxAdd(Vector3 p,Vector2 h)=>layoutBoxes.Add(new LayoutBox{p=p,h=h});
        bool LayoutClear(Vector3 p){
            if(p.x< -6.55f||p.x>MarketMaxX||p.z< -6.25f||p.z>6.15f)return false;
            foreach(var b in layoutBoxes)if(InBox(p,b.p,b.h.x,b.h.y))return false;
            return true;
        }
        bool LayoutSegment(Vector3 a,Vector3 b){
            int count=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(a,b)/.10f));
            for(int i=0;i<=count;i++)if(!LayoutClear(Vector3.Lerp(a,b,(float)i/count)))return false;
            return true;
        }
        Vector3 ProposedService(int id,bool source,Vector3 p,int turn){
            if(id==0&&source&&(p-BaseFarm).sqrMagnitude<.0001f&&turn==0)return BaseFarm+new Vector3(0,0,-1.48f);
            return p+Vector3.left*1.6f;
        }
        bool LayoutReachable(int moving,bool source,Vector3 target,int turn,bool actors,int extraKind=-1,int extraIgnore=-1){
            layoutBoxes.Clear();layoutGoals.Clear();layoutGoalNames.Clear();
            for(int id=0;id<ProductCount;id++)if(IsUnlocked(id))for(int k=0;k<2;k++){
                bool src=k==0,selected=id==moving&&src==source;
                Vector3 p=selected?target:FixturePosition(id,src);
                int rotation=selected?turn:FixtureTurn(id,src);
                LayoutBoxAdd(p,FixtureHalfFor(id,src,rotation));AddLayoutGoal(ProposedService(id,src,p,rotation),FixtureLabel(id,src)+" servis noktası");
            }
            Vector3 proposedTill=moving==TillFixture?target:Till;int proposedTurn=moving==TillFixture?turn:tillTurn;
            LayoutBoxAdd(proposedTill,TillHalf(proposedTurn));
            for(int side=-1;side<=1;side+=2){LayoutBoxAdd(new Vector3(side*6.2f,0,5.6f),new Vector2(.58f,.58f));LayoutBoxAdd(new Vector3(side*6.2f,0,-5.7f),new Vector2(.58f,.58f));}
            if(production){
                Vector3 field=moving==WheatFixture?target:WheatField;int rotation=moving==WheatFixture?turn:wheatTurn;
                LayoutBoxAdd(field,FacilityHalf(WheatFixture,rotation));
                AddLayoutGoal(WheatAccess(field,rotation),"Buğday erişimi");
            }
            if(staffRoomOwned){
                Vector3 room=moving==StaffRoomFixture?target:RoomPosition;int rotation=moving==StaffRoomFixture?turn:roomTurn;
                if((room-BaseStaffRoom).sqrMagnitude>.0001f)LayoutBoxAdd(room,FacilityHalf(StaffRoomFixture,rotation));
            }
            for(int j=0;j<construction.Count;j++){
                if(extraKind>=0&&j==extraIgnore)continue;var e=construction[j];
                LayoutBoxAdd(BuildPosition(e),BuildHalf(e.kind,e.turn)+Vector2.one*.15f);
            }
            if(extraKind>=0)LayoutBoxAdd(target,BuildHalf(extraKind,turn)+Vector2.one*.15f);
            Vector3 proposedDoor=moving==EntranceFixture?target:Door;
            LayoutBoxAdd(EntrancePost(proposedDoor,-1),new Vector2(.29f,.29f));LayoutBoxAdd(EntrancePost(proposedDoor,1),new Vector2(.29f,.29f));
            AddLayoutGoal(proposedDoor,"Market girişi");AddLayoutGoal(EntranceApproach(proposedDoor),"Giriş önü");AddLayoutGoal(Junction,"Müşteri giriş noktası");
            for(int i=0;i<MaxCustomers;i++){AddLayoutGoal(ShelfPosition(i),"Alışveriş kuyruğu "+(i+1));AddLayoutGoal(proposedTill+TillRotation(proposedTurn)*new Vector3(1.5f+i*.90f,0,0),"Kasa kuyruğu "+(i+1));}
            AddLayoutGoal(TillCashierPoint(proposedTill,proposedTurn),"Kasiyer noktası");
            if(actors){
                foreach(var b in buyers)if(b.body!=null)AddLayoutGoal(b.body.position,"Müşteri");
                Transform[] team={player,stockWorker,secondWorker,thirdWorker,cleaner,guard};
                foreach(var t in team)if(t!=null)AddLayoutGoal(t.position,t.name);
            }
            const float step=.25f,minX=-6.5f,minZ=-6.25f;
            int width=Mathf.FloorToInt((MarketMaxX-minX)/step)+1,height=50,size=width*height;
            if(layoutCells.Length<size){layoutCells=new byte[size];layoutQueue=new int[size];}
            System.Array.Clear(layoutCells,0,size);
            Vector3 Point(int index)=>new Vector3(minX+(index%width)*step,0,minZ+(index/width)*step);
            foreach(var b in layoutBoxes){
                int x0=Mathf.Max(0,Mathf.FloorToInt((b.p.x-b.h.x-minX)/step)),x1=Mathf.Min(width-1,Mathf.CeilToInt((b.p.x+b.h.x-minX)/step));
                int z0=Mathf.Max(0,Mathf.FloorToInt((b.p.z-b.h.y-minZ)/step)),z1=Mathf.Min(height-1,Mathf.CeilToInt((b.p.z+b.h.y-minZ)/step));
                for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++){int i=z*width+x;if(InBox(Point(i),b.p,b.h.x,b.h.y))layoutCells[i]=1;}
            }
            int startX=Mathf.RoundToInt((Junction.x-minX)/step),startZ=Mathf.RoundToInt((Junction.z-minZ)/step),start=startZ*width+startX;
            if(layoutCells[start]!=0||!LayoutSegment(Junction,Point(start)))return PlacementReject("Müşteri giriş noktası kapanıyor.");
            int read=0,write=0;layoutCells[start]=2;layoutQueue[write++]=start;
            while(read<write){
                int cell=layoutQueue[read++],x=cell%width,z=cell/width;
                for(int d=0;d<4;d++){
                    int nx=x+(d==0?1:d==1?-1:0),nz=z+(d==2?1:d==3?-1:0);
                    if(nx<0||nx>=width||nz<0||nz>=height)continue;
                    int next=nz*width+nx;if(layoutCells[next]!=0)continue;
                    // Every blocker has width/depth greater than one grid step.
                    layoutCells[next]=2;layoutQueue[write++]=next;
                }
            }
            for(int goalIndex=0;goalIndex<layoutGoals.Count;goalIndex++){
                Vector3 goal=layoutGoals[goalIndex];
                if(!LayoutClear(goal))return PlacementReject(layoutGoalNames[goalIndex]+" kapanıyor.");
                int gx=Mathf.RoundToInt((goal.x-minX)/step),gz=Mathf.RoundToInt((goal.z-minZ)/step);bool reached=false;
                for(int z=Mathf.Max(0,gz-2);z<=Mathf.Min(height-1,gz+2)&&!reached;z++)for(int x=Mathf.Max(0,gx-2);x<=Mathf.Min(width-1,gx+2);x++){
                    int i=z*width+x;if(layoutCells[i]==2&&LayoutSegment(Point(i),goal)){reached=true;break;}
                }
                if(!reached)return PlacementReject(layoutGoalNames[goalIndex]+" için yol yok.");
            }
            return true;
        }
        bool ValidPrimaryMove(int id,bool source,Vector3 p,bool actors,int turn=-1,bool navigation=true){
            placementFailure="";
            if(id==EntranceFixture)return ValidEntranceMove(p,turn<0?0:turn,actors,navigation);
            if(id==TillFixture)return ValidTillMove(p,turn<0?tillTurn:turn,actors,navigation);
            if(id==WheatFixture||id==StaffRoomFixture)return ValidFacilityMove(id,p,turn<0?FixtureTurn(id,false):turn,actors,navigation);
            if(id<0||id>=ProductCount||!IsUnlocked(id)||(source?primarySources[id]:primaryShelves[id])==null)return false;
            if(turn<0)turn=FixtureTurn(id,source);
            Vector2 h=FixtureHalfFor(id,source,turn);
            bool original=(p-OriginalFixture(id,source)).sqrMagnitude<.0001f&&turn==0;
            if(!original&&!FreeFixtureFloor(p,h,MarketMaxX))return PlacementReject("Market sınırı veya sol servis boşluğu.");
            if(EntranceConflict(p,h,Door))return PlacementReject("Giriş direğiyle çakışıyor.");
            if(BuildOverlap(p,h,Till,TillHalf(tillTurn),.45f)||
               BuildOverlap(p,h,new Vector3(1f,0,4f),new Vector2(.65f,.65f),.25f))return false;
            for(int side=-1;side<=1;side+=2)
                if(BuildOverlap(p,h,new Vector3(side*6.2f,0,5.6f),new Vector2(.58f,.58f),.15f)||
                   BuildOverlap(p,h,new Vector3(side*6.2f,0,-5.7f),new Vector2(.58f,.58f),.15f))return false;
            for(int j=0;j<ProductCount;j++){
                if(!IsUnlocked(j))continue;
                for(int k=0;k<2;k++){
                    bool otherSource=k==0;if(j==id&&source==otherSource)continue;
                    if((otherSource?primarySources[j]:primaryShelves[j])==null)continue;
                    Vector2 otherHalf=FixtureHalfAt(j,otherSource);
                    if(BuildOverlap(p,h,FixturePosition(j,otherSource),otherHalf,.10f))return PlacementReject(FixtureLabel(j,otherSource)+" ile çakışıyor.");

                }
            }
            if(FacilityConflict(p,h))return PlacementReject("Buğday tarlası veya personel odası ile çakışıyor.");
            foreach(var e in construction){
                Vector2 eh=BuildHalf(e.kind,e.turn);
                if(BuildOverlap(p,h,BuildPosition(e),eh,.30f))return PlacementReject(BuildNames[e.kind]+" ile çakışıyor.");
            }
            if(actors){
                if(BuildNearActor(p,h,player)||BuildNearActor(p,h,stockWorker)||BuildNearActor(p,h,secondWorker)||BuildNearActor(p,h,thirdWorker)||BuildNearActor(p,h,cashier)||BuildNearActor(p,h,cleaner)||BuildNearActor(p,h,guard))return false;
                foreach(var b in buyers)if(BuildNearActor(p,h,b.body))return PlacementReject("Müşteri çok yakın.");
            }
            return !navigation||LayoutReachable(id,source,p,turn,actors);
        }
        bool SelectPrimary(Vector3 p){
            for(int id=0;id<ProductCount;id++){
                if(!IsUnlocked(id))continue;
                for(int k=0;k<2;k++){
                    bool source=k==0;if((source?primarySources[id]:primaryShelves[id])==null)continue;Vector3 pos=FixturePosition(id,source);Vector2 h=FixtureHalfAt(id,source);
                    if(!InBox(p,pos,h.x,h.y))continue;
                    primarySelected=id;primarySource=source;primaryTurn=FixtureTurn(id,source);buildPoint=pos;buildHasPoint=true;
                    buildHint=ProductName(id)+(source?" ana makine":" ana raf")+" • Yeni konum seç. Ücretsiz taşıma.";
                    UpdateBuildPreview();return true;
                }
            }
            return false;
        }
        int layoutPreviewId=-2,layoutPreviewTurn=-1;
        bool layoutPreviewSource,layoutPreviewResult;
        string layoutPreviewFailure="";
        Vector3 layoutPreviewPoint;
        bool PrimaryPreviewValid(){
            if(primarySelected<0){layoutPreviewId=-2;return false;}
            if(layoutPreviewId!=primarySelected||layoutPreviewSource!=primarySource||layoutPreviewTurn!=primaryTurn||layoutPreviewPoint!=buildPoint){
                layoutPreviewId=primarySelected;layoutPreviewSource=primarySource;layoutPreviewTurn=primaryTurn;layoutPreviewPoint=buildPoint;
                layoutPreviewResult=ValidPrimaryMove(primarySelected,primarySource,buildPoint,true,primaryTurn);
                layoutPreviewFailure=placementFailure;
            }
            return layoutPreviewResult;
        }
        int moveHistoryId=-1,moveHistoryFromTurn,moveHistoryToTurn;
        bool moveHistorySource,moveHistoryRedo;
        Vector3 moveHistoryFrom,moveHistoryTo;
        void RememberPrimaryMove(int id,bool source,Vector3 position,int turn){
            moveHistoryId=id;moveHistorySource=source;moveHistoryFrom=FixturePosition(id,source);moveHistoryFromTurn=FixtureTurn(id,source);
            moveHistoryTo=position;moveHistoryToTurn=turn;moveHistoryRedo=false;
        }
        bool CanUndoPrimaryMove()=>moveHistoryId>=0&&!LanRunning&&
            (FixturePosition(moveHistoryId,moveHistorySource)-moveHistoryTo).sqrMagnitude<.0001f&&FixtureTurn(moveHistoryId,moveHistorySource)==moveHistoryToTurn;
        void UndoPrimaryMove(){
            if(!CanUndoPrimaryMove())return;
            if(!ValidPrimaryMove(moveHistoryId,moveHistorySource,moveHistoryFrom,true,moveHistoryFromTurn)){buildHint="Geri alma engellendi: yeni yerleşim veya kişi ile çakışıyor.";return;}
            ApplyFixturePosition(moveHistoryId,moveHistorySource,moveHistoryFrom,moveHistoryFromTurn);
            Vector3 p=moveHistoryFrom;moveHistoryFrom=moveHistoryTo;moveHistoryTo=p;
            int turn=moveHistoryFromTurn;moveHistoryFromTurn=moveHistoryToTurn;moveHistoryToTurn=turn;
            moveHistoryRedo=!moveHistoryRedo;
            foreach(var b in buyers)if(b.phase==11&&b.product==moveHistoryId)b.phase=10;
            CancelBuildSelection();RefreshShelfRoutesAndSave();buildHint="Ana nesne yerleşimi değiştirildi. Stok korundu.";
        }
        void ConfirmPrimary(){
            if(primarySelected<0||!ValidPrimaryMove(primarySelected,primarySource,buildPoint,true,primaryTurn))return;
            RememberPrimaryMove(primarySelected,primarySource,buildPoint,primaryTurn);
            ApplyFixturePosition(primarySelected,primarySource,buildPoint,primaryTurn);
            // Workers already at a machine/rail restart their travel without dropping their goods.
            if(workerPhase!=0)workerPhase=workerBag>0?3:0;
            if(secondPhase!=0)secondPhase=secondBag>0?3:0;
            if(thirdPhase!=0)thirdPhase=thirdBag>0?3:0;
            foreach(var b in buyers)if(b.phase==11&&b.product==primarySelected)b.phase=10;
            routeRecovery.Clear();buildHint="Ana nesne taşındı. Stok korundu.";CancelBuildSelection();SmartSound(false);Save();
        }
        // Snap the actual current position, never the default row.
        static Vector3 SnapShelfInPlace(Vector3 current)=>new Vector3(Mathf.Round(current.x*2f)*.5f,0,Mathf.Round(current.z*2f)*.5f);
        readonly Dictionary<int,Vector3> shelfAlignBefore=new Dictionary<int,Vector3>();
        readonly Dictionary<int,Vector3> shelfAlignAfter=new Dictionary<int,Vector3>();
        // Optional alignment respects saved custom fixtures, other furniture and actor clearance.
        void AlignRegionShelves(){
            int moved=0,skipped=0;
            var before=new Dictionary<int,Vector3>();var after=new Dictionary<int,Vector3>();
            for(int id=1;id<ProductCount;id++){
                if(!IsUnlocked(id)||primaryShelves[id]==null)continue;
                FixtureRegion(id,out float start,out float end);
                if(Mathf.Abs(FixturePosition(id,false).x-buildCenter)>studioZoom*cam.aspect+3f)continue;
                Vector3 old=ExtraShelf(id);
                Vector3 target=GridSnap(old,GridSteps[gridStep]);
                if((target-old).sqrMagnitude<.0001f)continue;
                if(!ValidPrimaryMove(id,false,target,true)){skipped++;continue;}
                before[id]=old;after[id]=target;
                ApplyFixturePosition(id,false,target);moved++;
                foreach(var b in buyers)if(b.phase==11&&b.product==id)b.phase=10;
            }
            if(moved>0){
                gridRedo=false;shelfAlignBefore.Clear();shelfAlignAfter.Clear();
                foreach(var pair in before)shelfAlignBefore.Add(pair.Key,pair.Value);
                foreach(var pair in after)shelfAlignAfter.Add(pair.Key,pair.Value);
                RefreshShelfRoutesAndSave();
            }
            CancelBuildSelection();
            buildHint=$"Yerinde hizalama: {moved} raf, {skipped} engelli. Mevcut reyon korundu.";
        }
        void RefreshShelfRoutesAndSave(){
            if(workerPhase!=0)workerPhase=workerBag>0?3:0;
            if(secondPhase!=0)secondPhase=secondBag>0?3:0;
            if(thirdPhase!=0)thirdPhase=thirdBag>0?3:0;
            routeRecovery.Clear();Save();
        }
        void UndoShelfAlignment(){
            int moved=0,skipped=0;
            var restored=new List<int>();
            foreach(var pair in shelfAlignBefore){
                int id=pair.Key;
                // Do not overwrite any manual relocation made after aligning.
                if(!IsUnlocked(id)||primaryShelves[id]==null||(ExtraShelf(id)-shelfAlignAfter[id]).sqrMagnitude>.0001f||
                    !ValidPrimaryMove(id,false,pair.Value,true)){skipped++;continue;}
                ApplyFixturePosition(id,false,pair.Value);restored.Add(id);moved++;
                foreach(var b in buyers)if(b.phase==11&&b.product==id)b.phase=10;
            }
            if(moved>0){
                // History contains only successfully restored shelves; swap endpoints for redo.
                var old=new Dictionary<int,Vector3>();var next=new Dictionary<int,Vector3>();
                foreach(int id in restored){old[id]=shelfAlignAfter[id];next[id]=shelfAlignBefore[id];}
                shelfAlignBefore.Clear();shelfAlignAfter.Clear();
                foreach(int id in restored){shelfAlignBefore[id]=old[id];shelfAlignAfter[id]=next[id];}
                gridRedo=!gridRedo;RefreshShelfRoutesAndSave();
            }
            CancelBuildSelection();
            buildHint=$"Geri al: {moved} raf, {skipped} engelli veya sonradan taşınmış.";
        }
        void SavePrimaryLayout(){
            var rows=new List<string>();
            for(int id=0;id<ProductCount;id++)for(int k=0;k<2;k++){
                bool source=k==0;Vector3 offset=source?sourceOffsets[id]:shelfOffsets[id];
                int turn=FixtureTurn(id,source);if(offset.sqrMagnitude<.0001f&&turn==0)continue;
                Vector3 p=FixturePosition(id,source);
                rows.Add(id+","+k+","+EncodeGridCoordinate(p.x)+","+EncodeGridCoordinate(p.z)+(turn==0?"":","+turn));
            }
            if(tillOffset.sqrMagnitude>.0001f||tillTurn!=0)rows.Add(TillFixture+",1,"+EncodeGridCoordinate(Till.x)+","+EncodeGridCoordinate(Till.z)+","+tillTurn);
            if(wheatOffset.sqrMagnitude>.0001f||wheatTurn!=0)rows.Add(WheatFixture+",1,"+EncodeGridCoordinate(WheatField.x)+","+EncodeGridCoordinate(WheatField.z)+","+wheatTurn);
            if(roomOffset.sqrMagnitude>.0001f||roomTurn!=0)rows.Add(StaffRoomFixture+",1,"+EncodeGridCoordinate(RoomPosition.x)+","+EncodeGridCoordinate(RoomPosition.z)+","+roomTurn);
            if(Mathf.Abs(entranceX)>.001f)rows.Add(EntranceFixture+",1,"+EncodeGridCoordinate(entranceX)+","+EncodeGridCoordinate(-6.25f)+",0");
            PlayerPrefs.SetString("MM.primaryLayout",string.Join(";",rows));
        }
        struct SavedFixtureMove {public int id,turn;public bool source;public Vector3 position;}
        bool SavedFixtureAvailable(int id,bool source){
            if(id==EntranceFixture)return entranceRoot!=null;
            if(id==TillFixture)return tillRoot!=null;
            if(id==WheatFixture||id==StaffRoomFixture)return FacilityPresent(id);
            return IsUnlocked(id)&&SelectedFixtureRoot(id,source)!=null;
        }
        void LoadPrimaryLayout(){
            string layout=PlayerPrefs.GetString("MM.primaryLayout","");
            if(string.IsNullOrEmpty(layout))return;
            var seen=new HashSet<int>();var moves=new List<SavedFixtureMove>();bool invalid=false;
            foreach(string record in layout.Split(';')){
                string[] f=record.Split(',');
                if((f.Length!=4&&f.Length!=5)||!int.TryParse(f[0],out int id)||!int.TryParse(f[1],out int kind)||!TryGridCoordinate(f[2],out float gx)||!TryGridCoordinate(f[3],out float gz)||id<0||id>EntranceFixture||kind<0||kind>1||id>=TillFixture&&kind!=1||!seen.Add(id*2+kind)){invalid=true;break;}
                int turn=0;if(f.Length==5&&(!int.TryParse(f[4],out turn)||turn<0||turn>3)){invalid=true;break;}
                bool source=kind==0;Vector3 p=new Vector3(gx,0,gz);
                if(!SavedFixtureAvailable(id,source)||float.IsNaN(gx)||float.IsInfinity(gx)||float.IsNaN(gz)||float.IsInfinity(gz)||gx< -10f||gx>MarketMaxX+1f||Mathf.Abs(gz)>6.25f){invalid=true;break;}
                if(id==EntranceFixture){if(Mathf.Abs(gz+6.25f)>.001f||turn!=0){invalid=true;break;}p=new Vector3(gx,0,BaseDoor.z);}
                moves.Add(new SavedFixtureMove{id=id,source=source,turn=turn,position=p});
            }
            if(!invalid){
                // Apply the complete snapshot before validating any individual placement.
                foreach(var m in moves)ApplyFixturePosition(m.id,m.source,m.position,m.turn);
                foreach(var m in moves)if(!ValidPrimaryMove(m.id,m.source,m.position,false,m.turn,false)){invalid=true;break;}
                if(!invalid&&!LayoutReachable(-1,false,Vector3.zero,0,false))invalid=true;
                if(!invalid)return;
                foreach(var m in moves)ApplyFixturePosition(m.id,m.source,OriginalFixture(m.id,m.source),0);
            }
            // Keep the rejected snapshot in the existing backup field; recover legacy records individually.
            PlayerPrefs.SetString("MM.primaryLayoutBackup",layout);
            foreach(var m in moves)if(ValidPrimaryMove(m.id,m.source,m.position,false,m.turn))ApplyFixturePosition(m.id,m.source,m.position,m.turn);
            Debug.LogWarning("Primary layout: invalid snapshot backed up; safe records recovered.");
        }
        Vector3 SafeMarketSpawn(Vector3 preferred){
            if(RoutePointClear(preferred))return preferred;
            // Junction is a required reachable point for every accepted layout.
            for(int radius=1;radius<=8;radius++){
                for(int dz=-radius;dz<=radius;dz++)for(int dx=-radius;dx<=radius;dx++){
                    if(Mathf.Abs(dx)!=radius&&Mathf.Abs(dz)!=radius)continue;
                    Vector3 p=preferred+new Vector3(dx*.25f,0,dz*.25f);
                    if(RoutePointClear(p)&&ClearSegment(Junction,p))return p;
                }
            }
            return Junction;
        }
    }
}
