using System;
using System.Collections.Generic;
using UnityEngine;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        bool saveWarning;
        sealed class Recovery {
            public Vector3 goal,bestPosition;
            public float bestDistance,stalled,cooldown;
            public List<Vector3> waypoints;
            public int index;
        }
        readonly Dictionary<Transform,Recovery> routeRecovery=new Dictionary<Transform,Recovery>();
        int lastRouteSearchFrame=-1;
        int[] routePrevious=new int[0];
        readonly Queue<int> routeQueue=new Queue<int>();
        // Reused scratch only; no cached walkability survives a layout change.
        sbyte[] routeClear=new sbyte[0];
        Vector3 StableWalkStep(Transform body,Vector3 dest,float step,float dt){
            Vector3 from=body.position;
            if(!routeRecovery.TryGetValue(body,out Recovery state)||(state.goal-dest).sqrMagnitude>.04f){
                state=new Recovery{goal=dest,bestPosition=from,bestDistance=(dest-from).sqrMagnitude};
                routeRecovery[body]=state;
            }
            if(state.waypoints!=null){
                while(state.index<state.waypoints.Count&&(state.waypoints[state.index]-from).sqrMagnitude<.0064f)state.index++;
                if(state.index<state.waypoints.Count){
                    Vector3 next=Vector3.MoveTowards(from,state.waypoints[state.index],step);
                    if(RoutePointClear(next)&&ClearSegment(from,next))return next;
                }
                state.waypoints=null;state.stalled=0;state.cooldown=1f;
            }
            state.cooldown=Mathf.Max(0,state.cooldown-dt);
            float distance=(dest-from).sqrMagnitude;
            if(distance<state.bestDistance-.04f){state.bestDistance=distance;state.bestPosition=from;state.stalled=0;}
            else state.stalled+=dt;
            if(state.stalled>1.5f&&state.cooldown<=0&&lastRouteSearchFrame!=Time.frameCount){
                lastRouteSearchFrame=Time.frameCount;routeSearches++;
                state.waypoints=FindSafeRoute(from,dest);state.index=0;state.stalled=0;state.cooldown=2f;
                state.bestDistance=distance;
            }
            return SmartStep(body,dest,step);
        }
        bool ClearSegment(Vector3 a,Vector3 b){
            int samples=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(a,b)/.16f));
            for(int k=1;k<=samples;k++)if(!RoutePointClear(Vector3.Lerp(a,b,(float)k/samples)))return false;
            return true;
        }
        // Only invoked after a stall. Four-direction grid search, no diagonal corner cutting.
        List<Vector3> FindSafeRoute(Vector3 from,Vector3 dest){
            if(!RoutePointClear(dest))return null;
            if(ClearSegment(from,dest))return new List<Vector3>{dest};
            const float spacing=.25f;const float minX=-6.5f,minZ=-6.25f;
            int width=Mathf.FloorToInt((MarketMaxX-minX)/spacing)+1,height=50;
            int size=width*height;
            if(routePrevious.Length<size){routePrevious=new int[size];routeClear=new sbyte[size];}
            int[] previous=routePrevious;for(int k=0;k<size;k++)previous[k]=-2;
            System.Array.Clear(routeClear,0,size);
            Vector3 Point(int index)=>new Vector3(minX+(index%width)*spacing,0,minZ+(index/width)*spacing);
            bool PointClear(int index){
                if(routeClear[index]==0)routeClear[index]=(sbyte)(RoutePointClear(Point(index))?1:-1);
                return routeClear[index]>0;
            }
            int start=-1;float best=2.25f;
            // The old search considered points within 1.5 units only; restrict iteration to that box.
            int x0=Mathf.Max(0,Mathf.FloorToInt((from.x-1.5f-minX)/spacing));
            int x1=Mathf.Min(width-1,Mathf.CeilToInt((from.x+1.5f-minX)/spacing));
            int z0=Mathf.Max(0,Mathf.FloorToInt((from.z-1.5f-minZ)/spacing));
            int z1=Mathf.Min(height-1,Mathf.CeilToInt((from.z+1.5f-minZ)/spacing));
            for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++){
                int k=z*width+x;Vector3 p=Point(k);float distance=(p-from).sqrMagnitude;
                if(distance<best&&PointClear(k)&&ClearSegment(from,p)){best=distance;start=k;}
            }
            if(start<0)return null;
            var queue=routeQueue;queue.Clear();queue.Enqueue(start);previous[start]=-1;
            int end=-1;
            while(queue.Count>0){
                int k=queue.Dequeue();Vector3 p=Point(k);
                if((p-dest).sqrMagnitude<=1f&&ClearSegment(p,dest)){end=k;break;}
                int x=k%width,z=k/width;
                for(int direction=0;direction<4;direction++){
                    int nx=x+(direction==0?1:direction==1?-1:0),nz=z+(direction==2?1:direction==3?-1:0);
                    if(nx<0||nx>=width||nz<0||nz>=height)continue;
                    int next=nz*width+nx;
                    if(previous[next]!=-2||!PointClear(next)||!ClearSegment(p,Point(next)))continue;
                    previous[next]=k;queue.Enqueue(next);
                }
            }
            if(end<0)return null;
            var result=new List<Vector3>();for(int k=end;k>=0;k=previous[k])result.Add(Point(k));
            result.Reverse();result.Add(dest);
            // Remove intermediate points only when the direct segment is clear.
            var compact=new List<Vector3>();Vector3 anchor=from;int index=0;
            while(index<result.Count){
                int furthest=index;for(int j=index+1;j<result.Count;j++)if(ClearSegment(anchor,result[j]))furthest=j;else break;
                anchor=result[furthest];compact.Add(anchor);index=furthest+1;
            }
            return compact;
        }
        static int CalculateMarketPrice(int basePrice,int stock,int sold){
            // Smooth the stock adjustment instead of jumping 5-10 points after one unit.
            float adjustment=Mathf.Clamp((4.5f-Mathf.Clamp(stock,0,8))*.028f,-.10f,.10f);
            float demand=Mathf.Min(.10f,Mathf.Max(0,sold)*.01f);
            return Mathf.Max(1,Mathf.RoundToInt(basePrice*Mathf.Clamp(1f+adjustment+demand,.85f,1.20f)));
        }
        static int CalculateOperatingPayment(int cash,int bill)=>Mathf.Min(Mathf.Max(0,bill),Mathf.Max(0,cash-MinimumWorkingCash));

        // Actual game calculation functions, no scene, save keys or runtime objects changed.
        public static string RunStabilityChecks(){
            int passed=0;
            for(int x=-50;x<=50;x++)for(int z=-60;z<=-15;z++){
                Vector2 uv=CityMapUV(new Vector3(x,0,z));
                if(uv.x<0f||uv.x>1f||uv.y<0f||uv.y>1f)throw new InvalidOperationException("City map bounds");passed++;
            }
            for(int step=0;step<40;step++){
                float zoom=.85f+step*.025f;
                if(CityZoomStep(zoom,1)>1.6f||CityZoomStep(zoom,-1)<.85f)throw new InvalidOperationException("City camera zoom");passed++;
            }
            for(int count=1;count<=MaxBasket;count++){
                float pause=BuyerPickupPause(count);
                if(pause<.16f||pause>.61f)throw new InvalidOperationException("Buyer pickup pause");passed++;
            }
            for(int wait=0;wait<=100;wait++)for(int patience=1;patience<=80;patience++){
                float weight=WaitingDemandWeight(wait,patience);
                if(weight<1f||weight>1.651f||WaitingDemandWeight(wait+1,patience)<weight)throw new InvalidOperationException("Waiting demand urgency");passed++;
            }
            for(int d=0;d<=100;d++)for(int stall=0;stall<=40;stall++){
                float distance=d*.1f,seconds=stall*.1f;
                if(CountCheckoutWait(distance,seconds)!=(distance<1f||seconds>=3f))throw new InvalidOperationException("Checkout wait accounting");passed++;
            }
            for(int direction=-1;direction<=1;direction+=2)for(int x=-42;x<=42;x++)for(int gap=0;gap<84;gap++){
                float target=Mathf.Repeat(x+direction*gap+42f,84f)-42f;
                float actual=CityTrafficGap(x,target,direction);
                if(Mathf.Abs(actual-gap)>.001f||CityFollowSpeed(actual,7f)<0f||CityFollowSpeed(actual,7f)>7f)throw new InvalidOperationException("City traffic gap");passed++;
            }
            for(int weather=0;weather<4;weather++)for(int rush=0;rush<2;rush++){
                float pace=CityWeatherSpeed(1f,weather,rush==1);
                if(pace<.72f||pace>1f)throw new InvalidOperationException("City weather speed");passed++;
            }
            for(int layout=0;layout<3;layout++){
                if(Mathf.Abs(DepotBayX(1,layout)-4f)>.001f||DepotBayX(1,layout)-DepotBayX(0,layout)<6f||DepotBayX(2,layout)-DepotBayX(1,layout)<6f)throw new InvalidOperationException("Depot layout");passed++;
            }
            for(int kind=10;kind<=13;kind++)for(int other=10;other<=13;other++)for(int turn=0;turn<4;turn++){
                float gap=(ModularWallLength(kind)+ModularWallLength(other))*.5f;
                Vector3 axis=turn%2==0?Vector3.right:Vector3.forward;
                if(!ModularWallJoin(kind,turn,Vector3.zero,other,turn,axis*gap)||
                    ModularWallJoin(kind,turn,Vector3.zero,other,turn,axis*(gap-.10f))||
                    ModularWallJoin(kind,turn,Vector3.zero,other,turn+1,axis*gap))
                    throw new InvalidOperationException("Modular wall joints");
                passed++;
            }
            for(int x=-16;x<=900;x++){
                Vector3 p=new Vector3(x*.25f,0,-6.2f);
                if(Mathf.Abs(Vector3.Distance(EntrancePost(p,-1),EntrancePost(p,1))-3.10f)>.001f||Mathf.Abs(Vector3.Distance(p,EntranceApproach(p))-.95f)>.001f)throw new InvalidOperationException("Entrance geometry");passed++;
            }
            for(int turn=0;turn<4;turn++){
                Vector2 wheat=FacilityHalf(WheatFixture,turn),room=FacilityHalf(StaffRoomFixture,turn);
                if(Mathf.Abs(wheat.x*wheat.y-1.02f*.72f)>.001f||Mathf.Abs(room.x*room.y-1.75f*2.25f)>.001f)throw new InvalidOperationException("Facility footprint");
                if(Mathf.Abs(WheatAccess(Vector3.zero,turn).magnitude-1.30f)>.001f)throw new InvalidOperationException("Wheat access");passed++;
            }
            for(int turn=0;turn<4;turn++){
                Vector3 p=new Vector3(2f,0,3f),cash=TillCashierPoint(p,turn);
                if(Mathf.Abs(Vector3.Distance(p,cash)-1.23f)>.001f)throw new InvalidOperationException("Checkout cashier rotation");
                for(int slot=0;slot<5;slot++){
                    Vector3 q=p+TillRotation(turn)*Vector3.right*(1.5f+.9f*slot);
                    if(Mathf.Abs(Vector3.Distance(p,q)-(1.5f+.9f*slot))>.001f)throw new InvalidOperationException("Checkout queue rotation");passed++;
                }
            }
            for(int turn=0;turn<4;turn++){
                Vector2 h=FarmHalf(turn);
                if(Mathf.Abs(h.x-(turn%2==0?1.43f:1.28f))>.001f||Mathf.Abs(h.y-(turn%2==0?1.28f:1.43f))>.001f)throw new InvalidOperationException("Farm footprint");passed++;
            }
            for(int id=0;id<ProductCount;id++){
                int groups=0;for(int zone=0;zone<MegaZoneCount;zone++)if(MegaZoneContains(zone,id))groups++;
                if(groups!=(id>=LegacyProductCount?1:0))throw new InvalidOperationException("Mega zone grouping");passed++;
            }
            for(int stock=0;stock<=5*ExtraCapacity;stock++){
                int pct=MegaZoneFillPercent(stock);
                if(pct<0||pct>100||stock==0&&pct!=0||stock==5*ExtraCapacity&&pct!=100)throw new InvalidOperationException("Mega zone occupancy");passed++;
            }
            for(int sold=0;sold<=50;sold++)for(int lost=0;lost<=50;lost++){
                float success=ServiceSuccess(sold,lost);
                if(success<0f||success>1f||sold+lost>0&&Mathf.Abs(ServiceAverage((sold+lost)*5,sold,lost)-5f)>.001f)throw new InvalidOperationException("Service report");passed++;
            }
            for(int opening=0;opening<=100;opening+=10)for(int income=0;income<=100;income+=10)for(int expense=0;expense<=100;expense+=10){
                if(CashDifference(opening+income-expense+17,opening,income,10,expense,0,12,5)!=0)throw new InvalidOperationException("Cash reconciliation");passed++;
            }
            for(int selected=0;selected<ProductCount;selected++)for(int candidate=0;candidate<ProductCount;candidate++){
                int a=ShelfDepartment(selected),b=ShelfDepartment(candidate);
                if(ShelfScopeMatches(0,selected,candidate,a,b)!=(selected==candidate)||ShelfScopeMatches(1,selected,candidate,a,b)!=(a==b)||!ShelfScopeMatches(2,selected,candidate,a,b))throw new InvalidOperationException("Shelf design scope");passed++;
            }
            for(int kind=0;kind<BuildNames.Length;kind++){
                int groups=0;for(int filter=1;filter<=3;filter++)if(BuildCatalogMatches(filter,kind))groups++;
                if(groups!=1||!BuildCatalogMatches(0,kind))throw new InvalidOperationException("Build catalog category");passed++;
            }
            for(int i=0;i<180;i++){
                float clock=i*.1f,remaining=SignalTimeRemaining(clock);
                if(remaining<=0f||remaining>11.01f)throw new InvalidOperationException("Traffic signal timer");passed++;
            }
            float previous=0f;
            for(int i=0;i<=100;i++){
                float speed=RedApproachSpeed(i*.1f);
                if(speed<previous||speed<0f||speed>20f)throw new InvalidOperationException("Traffic approach");previous=speed;passed++;
            }
            if(CityCompass(10,0)!="Doğu"||CityCompass(-10,0)!="Batı"||CityCompass(0,10)!="Kuzey"||CityCompass(0,-10)!="Güney"||CityCompass(0,0)!="Hedefe ulaştın")throw new InvalidOperationException("City waypoint compass");passed++;
            for(int phase=0;phase<=21;phase++)for(int affordable=0;affordable<2;affordable++)for(int held=0;held<2;held++){
                if(QueueCanYield(phase,affordable==1,held==1)!=(phase==1&&affordable==1&&held==0))throw new InvalidOperationException("Queue promotion");passed++;
            }
            for(int requested=0;requested<=40;requested++)for(int stock=0;stock<=8;stock++){
                int unmet=UnmetRestockDemand(requested,stock);
                if(unmet<0||unmet>8||unmet>requested||requested<=stock&&unmet!=0)throw new InvalidOperationException("Restock unmet demand");passed++;
            }
            for(int shelf=0;shelf<=8;shelf++)for(int ready=0;ready<=6;ready++)for(int queued=0;queued<=8;queued++)for(int waiting=0;waiting<=10;waiting++)for(int capacity=2;capacity<=8;capacity+=2){
                int q=FactoryFeedTarget(shelf,ready,queued,waiting,capacity);
                if(q<0||q>Mathf.Max(0,capacity-queued)||q>Mathf.Max(0,8+Mathf.Clamp(waiting,0,6)-shelf-ready-queued))throw new InvalidOperationException("Factory feed target");passed++;
            }
            for(int level=0;level<=3;level++)for(int ready=0;ready<=6;ready++)for(int shelf=0;shelf<=8;shelf++){
                int q=FactoryDispatchAmount(level,ready,shelf);
                if(q<0||q>ready||q>8-shelf||q>2)throw new InvalidOperationException("Factory dispatch");passed++;
            }
            for(int a=0;a<=8;a++)for(int b=0;b<=8;b++){
                if(BundleStockReady(true,a,b)!=(a>=4)||BundleStockReady(false,a,b)!=(a>=2&&b>=2))throw new InvalidOperationException("Bundle stock");passed++;
            }
            for(int shelf=0;shelf<=8;shelf++)for(int reserve=0;reserve<=32;reserve++)for(int budget=0;budget<=100;budget++)for(int floor=0;floor<=4;floor++){
                int q=RapidRestockQuantity(shelf,reserve,budget,floor);
                if(q<0||q>Mathf.Max(0,reserve-floor)||q*RapidRestockFee>budget||q>Mathf.Max(0,4-shelf)||shelf>2&&q!=0)throw new InvalidOperationException("Rapid restock");passed++;
            }
            for(int i=-24;i<=100;i++)for(int turn=0;turn<4;turn++)for(int kind=0;kind<2;kind++){
                float center=i*.25f,half=kind==0?(turn%2==0?1.35f:1.28f):(turn%2==0?1.13f:.90f);
                int first=FixtureBucket(center-half-.001f),last=FixtureBucket(center+half+.001f);
                for(int j=-150;j<=150;j++){
                    float p=center+j*.01f;
                    if(Mathf.Abs(p-center)<half&&(FixtureBucket(p)<first||FixtureBucket(p)>last))throw new InvalidOperationException("Fixture bucket missed collision");passed++;
                }
            }
            for(int preset=0;preset<3;preset++){
                if(PresetGraphics(preset)!=preset||PresetFrameRate(preset)!=(preset==0?30:60))throw new InvalidOperationException("Graphics preset");passed++;
            }
            for(int branch=0;branch<3;branch++)for(int state=0;state<5;state++)for(int department=0;department<9;department++){
                float normal=RegionalDemand(branch,state,department,false),promo=RegionalDemand(branch,state,department,true);
                if(normal<.71999f||normal>1.35001f||promo<.71999f||promo>normal)throw new InvalidOperationException("Regional demand");passed++;
            }
            for(int revenue=0;revenue<=1000;revenue+=25)for(int cost=0;cost<=1000;cost+=25)for(int bill=0;bill<=100;bill+=10){
                if(BranchContribution(revenue,cost,bill)!=revenue-cost-bill)throw new InvalidOperationException("Branch contribution");passed++;
            }
            for(int d=0;d<9;d++){
                int painted=0;for(int y=18;y<=43;y++)for(int x=6;x<=28;x++)if(PackageMotif(d,x,y))painted++;
                if(painted<10||painted>400)throw new InvalidOperationException("Package motif");passed++;
            }
            for(int state=0;state<3;state++)for(int j=0;j<=100;j++){
                int lit=CheckoutLitSegments(j*.01f,1f,state);
                if(lit<0||lit>4||state==0&&lit!=0||state==2&&lit!=4)throw new InvalidOperationException("Checkout progress lamps");passed++;
            }
            for(int upgrade=0;upgrade<=3;upgrade++)for(int available=0;available<=12;available++)for(int room=0;room<=12;room++){
                int amount=ManualTransferAmount(upgrade,available,room);
                if(amount<0||amount>available||amount>room||amount>upgrade+1||ManualTransferDelay(amount)<.25f)throw new InvalidOperationException("Manual transfer");passed++;
            }
            for(int mask=0;mask<=4095;mask++)for(int id=0;id<12;id++){
                bool already=(mask&(1<<id))!=0;
                if(CareerCanClaim(mask,id,10,10)==already||CareerCanClaim(mask,id,9,10))throw new InvalidOperationException("Career reward guard");passed++;
            }
            for(int mask=0;mask<4;mask++)for(int slot=0;slot<2;slot++)for(int stock=0;stock<=8;stock++)for(int price=1;price<=100;price++){
                int q=LocalOrderQuantity(slot),quote=LocalOrderQuote(price,q);
                bool expected=(mask&(1<<slot))==0&&stock>=q;
                if(LocalOrderAllowed(mask,slot,stock,q,0,0,quote)!=expected||LocalOrderAllowed(mask,slot,stock,q,int.MaxValue,0,quote))throw new InvalidOperationException("Local order guard");passed++;
            }
            var businessTabsSeen=new bool[16];foreach(var group in BusinessGroupTabs)foreach(int tab in group){if(tab<0||tab>=16||businessTabsSeen[tab])throw new InvalidOperationException("Business menu mapping");businessTabsSeen[tab]=true;passed++;}
            foreach(bool seen in businessTabsSeen)if(!seen)throw new InvalidOperationException("Missing business page");
            if(BusinessCardTitles.Length!=16||BusinessCardHints.Length!=16)throw new InvalidOperationException("Business menu labels");passed++;
            var frameTest=new int[101];frameTest[16]=95;frameTest[50]=5;
            if(FramePercentile(frameTest,100)!=16||FrameBucket(250f)!=100||FrameBucket(16.1f)!=17)throw new InvalidOperationException("Frame diagnostics");passed++;
            foreach(int fps in new[]{-1,0,30,45,60,90,120,240}){int expected=fps==30||fps==120?fps:60;if(NormalizeFrameChoice(fps)!=expected)throw new InvalidOperationException("Frame choice");passed++;}
            for(int mode=0;mode<4;mode++)for(int a=1;a<=40;a++){
                float aspect=a*.1f,size=CameraSizeForAspect(mode,aspect);
                if(size<=0||float.IsNaN(size)||float.IsInfinity(size)||size<6.2f||size>24f)throw new InvalidOperationException("Camera view size");passed++;
            }
            for(int reserve=0;reserve<=32;reserve++)for(int capacity=1;capacity<=32;capacity++)for(int cargo=0;cargo<=capacity;cargo++)for(int stock=0;stock<=30;stock+=5){
                int q=TargetCargoQuantity(reserve,capacity,cargo,30,stock);
                if(q<0||q>reserve||q>capacity-cargo||q>Mathf.Max(0,30-stock-cargo))throw new InvalidOperationException("Vehicle target cargo");passed++;
            }
            for(int capacity=1;capacity<=30;capacity++)for(int stock=0;stock<=capacity;stock++){
                int score=FleetNeedScore(stock,capacity);
                if(stock>capacity/2?score!=-1:score<50||score>100)throw new InvalidOperationException("Fleet urgency");passed++;
            }
            for(int cash=0;cash<=1000;cash+=10)for(int bill=0;bill<=200;bill+=20)for(int debt=0;debt<=300;debt+=100)for(int installment=0;installment<=150;installment+=50){
                int budget=SafeInvestmentBudget(cash,bill,debt,installment),coverage=CashCoveragePercent(cash,bill,debt,installment);
                long due=(long)bill+Mathf.Min(debt,installment)+MinimumWorkingCash;
                if(budget<0||budget>cash||budget>0&&(long)cash-budget<due||coverage<0||coverage>100)throw new InvalidOperationException("Management cash buffer");passed++;
            }
            for(int requested=0;requested<=6;requested++)for(int actual=0;actual<=6;actual++)for(int stock=0;stock<=8;stock++)for(int quote=1;quote<=20;quote+=3)for(int remaining=0;remaining<=20;remaining+=4){
                if(BuyerNeedsAlternative(requested,actual,stock,quote,remaining)!=(requested>actual&&(stock==0||quote>remaining)))throw new InvalidOperationException("Affordable substitution");passed++;
            }
            for(int request=1;request<=12;request++)for(int available=0;available<=32;available++)for(int room=0;room<=32;room++){
                int moved=StockTransferQuantity(request,available,room);
                if(moved<0||moved>request||moved>available||moved>room||moved!=Mathf.Min(request,Mathf.Min(available,room)))throw new InvalidOperationException("Stock transfer bounds");passed++;
            }
            for(int filter=0;filter<4;filter++)for(int open=0;open<2;open++)for(int shelf=0;shelf<=8;shelf++){
                bool expected=filter==0||open==1&&(filter==1||filter==2&&shelf==0||filter==3&&shelf<=2);
                if(StockFilterMatches(filter,open==1,shelf)!=expected)throw new InvalidOperationException("Stock filter");passed++;
            }
            if(BasketRouteCost(new Vector3(0,0,-.2f),new Vector3(2,0,3))>=BasketRouteCost(new Vector3(0,0,-.2f),new Vector3(8,0,3)))throw new InvalidOperationException("Basket route distance");passed++;
            for(int j=0;j<=360;j++)for(int k=0;k<=10;k++){
                float phase=j*Mathf.Deg2Rad,motion=k*.1f,knee=CharacterKnee(phase,motion),ankle=CharacterAnkle(45f*Mathf.Sin(phase),knee,motion);
                if(knee<0f||knee>37.001f||Mathf.Abs(ankle)>35.001f||k==0&&(knee!=0f||ankle!=0f))throw new InvalidOperationException("Articulated gait bounds");passed++;
            }
            for(int j=0;j<=100;j++){float p=CharacterActionPulse(j*.01f);if(p<0f||p>1f||((j==0||j==100)&&p>.0001f))throw new InvalidOperationException("Action easing bounds");passed++;}
            if(ShelfSignText("Çilek")!="CILEK"||ShelfSignText("Yoğurt")!="YOGURT"||ShelfSignText("Süt")!="SUT")throw new InvalidOperationException("Shelf label normalization");passed++;
            foreach(char glyph in "ABCDEFGHIJKLMNOPQRSTUVWXYZ"){
                if(!WorldGlyphs.ContainsKey(glyph))throw new InvalidOperationException("Shelf label glyph "+glyph);passed++;
            }
            if(!FreeFixtureFloor(new Vector3(25f,0,3f),new Vector2(1.13f,.90f),41.55f)||!FreeFixtureFloor(new Vector3(25f,0,0),new Vector2(1.13f,.90f),41.55f)||FreeFixtureFloor(new Vector3(42f,0,3f),new Vector2(1.13f,.90f),41.55f))throw new InvalidOperationException("Free fixture floor bounds");passed++;
            if(!BaseShelfZone(new Vector3(4.5f,0,1.8f))||!BaseShelfZone(new Vector3(4.5f,0,-3.5f)))throw new InvalidOperationException("Base shelf sales zones");passed++;
            for(int x=10;x<=22;x++)for(int z=-19;z<=19;z++){
                Vector3 p=new Vector3(x*.25f,0,z*.25f);
                if(BaseShelfZone(p)&&(Mathf.Abs(p.z+.2f)<1.40f||Mathf.Abs(p.z+1.45f)<1.39f))throw new InvalidOperationException("Base shelf queue clearance");passed++;
            }
            foreach(float step in GridSteps)for(int j=-240;j<=240;j++){
                float value=j*.073f;Vector3 current=new Vector3(value,0,-value),snapped=GridSnap(current,step);
                if(Mathf.Abs(snapped.x-value)>step*.5001f||Mathf.Abs(snapped.z+value)>step*.5001f)throw new InvalidOperationException("Grid snap bounds");passed++;
            }
            for(int j=-400;j<=1200;j++){
                float p=j*.25f;if(!TryGridCoordinate(EncodeGridCoordinate(p),out float decoded)||decoded!=p)throw new InvalidOperationException("Grid save roundtrip");passed++;
            }
            if(!TryGridCoordinate("25",out float legacy)||legacy!=12.5f||TryGridCoordinate("NaN",out _)||TryGridCoordinate("1.2",out _))throw new InvalidOperationException("Grid legacy compatibility");passed++;
            // Alignment must preserve every half-unit custom position, including non-default rows.
            for(int x=16;x<=500;x++)for(int z=-10;z<=10;z++){
                Vector3 current=new Vector3(x*.5f,0,z*.5f);
                if((SnapShelfInPlace(current)-current).sqrMagnitude>.000001f)throw new InvalidOperationException("Shelf alignment changed saved grid position");
                passed++;
            }
            for(int x=0;x<100;x++)for(int z=-50;z<=50;z++){
                Vector3 current=new Vector3(7+x*.07f,0,z*.1f),target=SnapShelfInPlace(current);
                if(Mathf.Abs(target.x-current.x)>.2501f||Mathf.Abs(target.z-current.z)>.2501f)throw new InvalidOperationException("Shelf alignment exceeded snap distance");
                passed++;
            }
            foreach(int price in prices)
                for(int stock=0;stock<=8;stock++)for(int sold=0;sold<=40;sold++){
                    int p=CalculateMarketPrice(price,stock,sold);
                    if(p<Mathf.RoundToInt(price*.85f)||p>Mathf.RoundToInt(price*1.20f))throw new InvalidOperationException("Price bounds");
                    passed++;
                }
            for(int cash=0;cash<=250;cash++)for(int bill=0;bill<=100;bill++){
                int paid=CalculateOperatingPayment(cash,bill);
                if(paid<0||paid>bill||cash-paid<0||(cash>=20&&cash-paid<20))throw new InvalidOperationException("Cash safety");
                passed++;
            }
            for(int i=0;i<BankAmounts.Length;i++){
                int original=BankAmounts[i]*(100+BankRates[i])/100,debt=original;
                for(int day=0;day<BankTerms[i];day++){int installment=CalculateBankInstallment(debt,original,BankTerms[i]);debt-=installment;passed++;}
                if(debt!=0)throw new InvalidOperationException("Loan amortization");
            }
            for(int cash=0;cash<=400;cash++)for(int debt=0;debt<=3600;debt+=100)for(int requested=0;requested<=250;requested+=50){
                int paid=CalculateBankPayment(cash,debt,requested);
                if(paid<0||paid>debt||paid>requested||cash-paid<0||(cash>=20&&cash-paid<20))throw new InvalidOperationException("Loan cash safety");
                passed++;
            }
            var keys=BackupKeys();
            foreach(string k in new[]{"bankDebt","truckOwned","fleetUnits","tradeState0","employeeTraining0","empireNet0","pendingPersonal0_0","factoryProgress10","vehicleX","rivalDiscountSales"}){
                if(!keys.ContainsKey("MM."+k))throw new InvalidOperationException("Missing backup key: "+k);
                passed++;
            }
            // Restock priority regression checks using the runtime scoring function.
            float baseline=RestockPriority(8,3,5,4,0f,10f,0);
            if(RestockPriority(8,0,5,4,0f,10f,0)<=baseline)throw new InvalidOperationException("Empty shelf priority");passed++;
            if(RestockPriority(8,3,5,4,0f,10f,2)<=baseline)throw new InvalidOperationException("Demand priority");passed++;
            if(RestockPriority(8,3,5,4,20f,10f,0)<=baseline)throw new InvalidOperationException("Task aging");passed++;
            if(RestockPriority(8,3,5,4,0f,20f,0)>=baseline)throw new InvalidOperationException("Travel cost");passed++;
            if(RestockPriority(8,3,1,4,0f,10f,0)>=baseline)throw new InvalidOperationException("Useful load");passed++;
            for(int cash=0;cash<=200;cash++)for(int unit=1;unit<=25;unit++)for(int space=0;space<=6;space++){
                int q=AutoOrderQuantity(cash,unit,space,int.MaxValue);
                if(q<0||q>4||q>space||(q>0&&cash-q*unit<AutoCashFloor))throw new InvalidOperationException("Auto supply bounds");passed++;
            }
            if(AutoOrderQuantity(1000,10,8,19)!=1)throw new InvalidOperationException("Auto supply accounting");passed++;
            foreach(int price in prices)for(int stock=0;stock<=8;stock++)for(int sold=0;sold<=40;sold++){
                int quote=Mathf.RoundToInt(CalculateMarketPrice(price,stock,sold)*1.45f*1.25f);
                if(quote>MaximumLockedQuote(price))throw new InvalidOperationException("Locked quote ceiling");passed++;
            }
            for(int cash=0;cash<=250;cash++)for(int bill=0;bill<=150;bill+=10)for(int due=0;due<=250;due+=25){
                int closing=ForecastClosingCash(cash,bill,3600,due);
                if(closing<0||closing>cash||(cash>=MinimumWorkingCash&&closing<MinimumWorkingCash))throw new InvalidOperationException("Forecast cash safety");passed++;
            }
            float previousResponse=0f;
            for(int j=0;j<=200;j++){
                float response=StickResponse(j/100f);
                if(response<previousResponse||response<0f||response>1f||(j<=10&&response>0f)||(j>=100&&response<.999f))throw new InvalidOperationException("Joystick response");passed++;previousResponse=response;
            }
            float lastBlend=0f;
            for(int j=0;j<=100;j++){
                float mix=AudioCrossfade(j/100f);
                if(mix<lastBlend||mix<0f||mix>1f||Mathf.Abs(mix+AudioCrossfade(1f-j/100f)-1f)>.00001f)throw new InvalidOperationException("Audio crossfade");passed++;lastBlend=mix;
            }
            Quaternion along=Quaternion.Euler(0,90,0);
            if(DeliveryTrafficOverlap(Vector3.zero,along,false,new Vector3(2.8f,0,0))<=0f)throw new InvalidOperationException("Traffic front contact");passed++;
            if(DeliveryTrafficOverlap(Vector3.zero,along,false,new Vector3(3.2f,0,0))>0f)throw new InvalidOperationException("Traffic front clearance");passed++;
            if(DeliveryTrafficOverlap(Vector3.zero,along,false,new Vector3(0,0,1.75f))>0f)throw new InvalidOperationException("Van lane clearance");passed++;
            if(DeliveryTrafficOverlap(Vector3.zero,along,true,new Vector3(0,0,1.75f))<=0f)throw new InvalidOperationException("Truck footprint");passed++;
            if(!TrafficContactAllowed(.3f,.2f,1f,2f)||TrafficContactAllowed(0f,.01f,2f,1f)||TrafficContactAllowed(.2f,.3f,1f,2f))throw new InvalidOperationException("Traffic overlap recovery");passed++;
            for(int kind=0;kind<2;kind++)for(int x=0;x<=16;x++)for(int y=0;y<=16;y++){
                float u=x/16f,v=y/16f,p=FinishPattern(kind,u,v);
                if(p<0f||p>1f||Mathf.Abs(p-FinishPattern(kind,u+1f,v))>.0001f||Mathf.Abs(p-FinishPattern(kind,u,v+1f))>.0001f)throw new InvalidOperationException("Surface texture pattern");passed++;
            }
            if(TileUV(0)!=Vector2.zero||TileUV(1)!=Vector2.right||TileUV(2)!=Vector2.one||TileUV(3)!=Vector2.up||TileUV(4)!=TileUV(0))throw new InvalidOperationException("Floor UV layout");passed++;
            if(LookShirts.Length!=LookNames[0].Length||LookPants.Length!=LookNames[1].Length||LookHair.Length!=LookNames[3].Length)throw new InvalidOperationException("Character palette");passed++;
            for(int j=0;j<=360;j++){
                float phase=j*Mathf.PI/180f,swing=CharacterStride(phase);
                if(Mathf.Abs(swing)>1.00001f||Mathf.Abs(swing+CharacterStride(phase+Mathf.PI))>.00001f)throw new InvalidOperationException("Character stride");passed++;
            }
            for(int variant=0;variant<6;variant++){
                float period=3.45f+variant*.19f;
                if(CharacterBlink(0f,period)!=1f||CharacterBlink(period-.08f,period)>.09f)throw new InvalidOperationException("Character blink");passed++;
            }
            int[] departmentCounts=new int[9];
            for(int id=0;id<ProductCount;id++){
                int department=ShelfDepartment(id);
                if(department<0||department>=DepartmentHeaders.Length)throw new InvalidOperationException("Department mapping");
                departmentCounts[department]++;passed++;
            }
            for(int j=0;j<DepartmentHeaders.Length;j++){
                if(departmentCounts[j]==0)throw new InvalidOperationException("Empty department");
                foreach(char glyph in DepartmentHeaders[j])if(!WorldGlyphs.ContainsKey(glyph))throw new InvalidOperationException("Department glyph");passed++;
            }
            foreach(float z in CityDetailCurbs){
                if(z>=-36.8f&&z<=-33.2f)throw new InvalidOperationException("City curb in driving corridor");passed++;
            }
            for(int input=0;input<=8;input++)for(int ready=0;ready<=6;ready++){
                int expected=ready==6?2:input>0?1:0;
                if(IndustryState(input,ready)!=expected)throw new InvalidOperationException("Industry state");passed++;
            }
            for(int j=0;j<=100;j++){
                float progress=IndustryProgress(j,100f);
                if(Mathf.Abs(progress-j/100f)>.0001f)throw new InvalidOperationException("Industry progress");passed++;
                for(int k=0;k<6;k++){
                    float x=IndustryBeltX(progress,k);
                    if(x<-.6001f||x>.6001f)throw new InvalidOperationException("Industry belt position");passed++;
                }
            }
            if(IndustryBayState(0,0,0)!=0||IndustryBayState(1,1,0)!=1||IndustryBayState(1,0,0)!=2||IndustryBayState(0,0,1)!=3)throw new InvalidOperationException("Industry bay state");passed++;
            for(int cap=1;cap<=100;cap++)for(int count=0;count<=cap;count++){
                int expected=count==0?0:count<=cap/4?1:2;
                if(StockTone(count,cap)!=expected)throw new InvalidOperationException("Stock UI state");passed++;
            }
            if(StockTone(int.MaxValue,int.MaxValue)!=2||StockTone(1,0)!=0)throw new InvalidOperationException("Stock UI bounds");passed++;
            for(int id=0;id<ProductCount;id++)for(int profile=0;profile<5;profile++)for(int phase=0;phase<3;phase++)for(int season=0;season<4;season++)for(int weather=0;weather<4;weather++)for(int festival=0;festival<2;festival++){
                float weight=BuyerNeedWeight(id,profile,phase*.4f,season,weather,festival==1);
                if(weight<1f||weight>12f||float.IsNaN(weight))throw new InvalidOperationException("Customer demand weight");passed++;
            }
            if(BuyerNeedWeight(1,0,.1f,0,0,false)<=BuyerNeedWeight(1,0,.8f,0,0,false)||BuyerNeedWeight(42,0,.8f,1,0,false)<=BuyerNeedWeight(42,0,.8f,0,0,false))throw new InvalidOperationException("Customer demand context");passed++;
            for(int wanted=0;wanted<=MaxBasket;wanted++)for(int already=0;already<=MaxBasket;already++){
                if(ListPriority(wanted,already)!=(wanted>already?30f:0f))throw new InvalidOperationException("Customer exact list priority");passed++;
            }
            for(int shift=0;shift<3;shift++)for(int energy=0;energy<=100;energy++)for(int safe=0;safe<2;safe++){
                bool expected=energy<=(shift==1?40:shift==2?12:24)&&(safe==1||energy<=8);
                if(StaffBreakEligible(energy,shift,safe==1)!=expected)throw new InvalidOperationException("Staff break policy");passed++;
            }
            for(int energy=0;energy<=100;energy++)for(int distance=0;distance<=600;distance+=5){
                float penalty=StaffTravelPenalty(distance,energy);
                if(penalty<0f||penalty>12.001f||(energy>=55&&penalty!=0f))throw new InvalidOperationException("Staff travel penalty");passed++;
            }
            for(int mask=0;mask<8;mask++){
                if(CheckoutAvailable((mask&1)!=0,(mask&2)!=0,(mask&4)!=0)!=(mask!=0))throw new InvalidOperationException("Checkout fallback");passed++;
            }
            for(int sold=0;sold<=60;sold++)for(int waiting=0;waiting<=12;waiting++)for(int elapsed=0;elapsed<=240;elapsed+=30){
                int forecast=SupplyForecast(sold,elapsed,waiting);
                if(forecast<0||forecast>8||forecast<Mathf.Min(8,waiting))throw new InvalidOperationException("Supply forecast");passed++;
            }
            for(int shelf=0;shelf<=8;shelf++)for(int ready=0;ready<=6;ready++)for(int depot=0;depot<=12;depot++)for(int incoming=0;incoming<=12;incoming++)for(int forecast=0;forecast<=8;forecast++){
                int shortage=SupplyShortage(shelf,ready,depot,incoming,forecast);
                if(shortage<0||shortage>4||shortage!=Mathf.Clamp(8+forecast-shelf-ready-depot-incoming,0,4))throw new InvalidOperationException("Supply shortage");passed++;
            }
            for(int cash=90;cash<=200;cash++)for(int room=0;room<=40;room++)for(int qty=1;qty<=4;qty++){
                int supplier=SupplySupplier(true,0,2,0,qty,cash,room,5,8);
                long budget=System.Math.Min((long)cash-100,room);
                int expected=qty*8<=budget?2:qty*5<=budget?1:0;
                if(supplier!=expected||SupplySupplier(false,0,2,0,qty,cash,room,5,8)!=0||SupplySupplier(true,0,2,1,qty,cash,room,5,8)!=0)throw new InvalidOperationException("Smart supplier");passed++;
            }
            for(int day=1;day<=28;day++)for(int own=0;own<=30;own++)for(int rival=0;rival<=30;rival++){
                bool a=RivalCampaign(day,0,own,rival),b=RivalCampaign(day,1,own,rival);
                bool extra=day%2==1&&own+rival>=10&&own*5>=(own+rival)*3;
                if(a&&b||a!=(day%4==0||extra&&day%4==1)||b!=(day%4==2||extra&&day%4==3))throw new InvalidOperationException("Rival campaign calendar");passed++;
            }
            for(int coverage=0;coverage<=10;coverage++)for(int hygiene=0;hygiene<=10;hygiene++)for(int rating=1;rating<=5;rating++){
                float pressure=RivalServicePressure(coverage/10f,hygiene/10f,rating);
                if(pressure<.9399f||pressure>1.3001f||pressure>RivalServicePressure(Mathf.Max(0,coverage-1)/10f,hygiene/10f,rating)+.0001f)throw new InvalidOperationException("Rival service pressure");passed++;
            }
            if(RivalCampaign(int.MaxValue,1,int.MaxValue,int.MaxValue)||!RivalCampaign(int.MaxValue,1,int.MaxValue,0))throw new InvalidOperationException("Rival campaign overflow");passed++;
            for(int day=1;day<=200;day+=5){
                int seen=0;
                for(int j=0;j<5;j++){
                    int state=MarketStateForDay(day+j);
                    if(state<0||state>4||(seen&(1<<state))!=0)throw new InvalidOperationException("Market calendar");
                    seen|=1<<state;passed++;
                }
            }
            for(int index=80;index<=145;index++)for(int state=0;state<5;state++){
                int next=MarketIndexAfter(index,state),wholesale=WholesaleAt(next,state);
                if(next<80||next>145||wholesale<70||wholesale>160||Mathf.Abs(next-index)>5)throw new InvalidOperationException("Market index");
                for(int product=0;product<ProductCount;product++){
                    int cheap=SupplyCostAtIndex(prices[product],SupplierFactors[0],wholesale);
                    int standard=SupplyCostAtIndex(prices[product],SupplierFactors[1],wholesale);
                    int fast=SupplyCostAtIndex(prices[product],SupplierFactors[2],wholesale);
                    if(cheap<1||cheap>standard||standard>fast||fast>1000)throw new InvalidOperationException("Market supply forecast");passed++;
                }
                passed++;
            }
            if(ReplacementDifference(5,8)!=-3||ReplacementDifference(8,5)!=3||MarketStateForDay(int.MaxValue)<0)throw new InvalidOperationException("Market forecast bounds");passed++;
            for(int day=1;day<=280;day++){
                int week=EventWeekNumber(day),kind=GameEventKind(day);
                if(week!=1+(day-1)/7||kind<0||kind>=GameEventGoals.Length)throw new InvalidOperationException("Game event calendar");
                float factor=GameEventDemandFactor(day);
                if(factor<.9299f||factor>1f)throw new InvalidOperationException("Game event demand");passed++;
            }
            for(int period=1;period<=40;period++)for(int claim=0;claim<=40;claim++)for(int progress=0;progress<=45;progress++){
                if(EventRewardAvailable(period,claim,progress,14)!=(claim<period&&progress>=14))throw new InvalidOperationException("Event claim guard");passed++;
            }
            if(EventWeekNumber(int.MaxValue)!=1+(int.MaxValue-1)/7||EventRewardAvailable(0,0,100,14))throw new InvalidOperationException("Event bounds");passed++;
            for(int policy=0;policy<3;policy++)for(int reserveStock=0;reserveStock<=64;reserveStock++)for(int space=0;space<=30;space++)for(int request=1;request<=20;request++){
                int floor=EmpireReserveFloor(policy),q=BranchTransferQuantity(reserveStock,space,request,floor);
                if(q<0||q>request||q>space||q>reserveStock||q>0&&reserveStock-q<floor)throw new InvalidOperationException("Empire stock policy");
                if(policy==0&&q!=Mathf.Min(request,Mathf.Min(Mathf.Max(0,reserveStock-2),space)))throw new InvalidOperationException("Legacy branch policy");passed++;
            }
            for(int id=0;id<BranchCount;id++)for(int rank=0;rank<=3;rank++)for(int mask=0;mask<4;mask++){
                int bill=BranchOverhead(id,rank,(mask&1)!=0,(mask&2)!=0);
                if(bill!=6+id*4+rank*2+((mask&1)!=0?12+id*6:0)+((mask&2)!=0?11+id*4:0))throw new InvalidOperationException("Branch overhead");
                foreach(int price in prices){int q=BranchBillUnits(bill,price);if(q<1||q*price<bill||(q-1)*price>=bill)throw new InvalidOperationException("Branch gross coverage");passed++;}
            }
            for(int requested=0;requested<=MaxBasket;requested++)for(int actual=0;actual<=MaxBasket;actual++)for(int missing=0;missing<2;missing++){
                int expected=requested>actual?2:actual==0&&missing==1?1:0;
                if(BuyerSelectionTier(requested,actual,missing==1)!=expected)throw new InvalidOperationException("Buyer selection tier");passed++;
            }
            if(Mathf.Abs(FrameMilliseconds(.016f)-16f)>.001f||FrameMilliseconds(-1f)!=0f)throw new InvalidOperationException("Frame units");passed++;
            var uiTabs=new System.Collections.Generic.HashSet<int>();
            for(int group=0;group<BusinessGroupTabs.Length;group++){
                if(BusinessGroupTabs[group].Length!=4||BusinessItemTitles[group].Length!=4)throw new InvalidOperationException("Sidebar layout");
                foreach(int tab in BusinessGroupTabs[group])if(tab<0||tab>=16||!uiTabs.Add(tab))throw new InvalidOperationException("Sidebar tab mapping");
                passed++;
            }
            if(uiTabs.Count!=16)throw new InvalidOperationException("Missing sidebar tabs");passed++;
            for(int side=-1;side<=1;side+=2){
                float z=MarketAisleEdge(side);
                if(Mathf.Abs(Mathf.Abs(z-MarketAisleCenter)-MarketAisleOffset)>.0001f||MarketAisleLineDepth>.06f||MarketAisleLineHeight>.04f)throw new InvalidOperationException("Market floor guide");passed++;
            }
            if(PackageShortName("Çöğüş İŞ")!="COGUSIS"||PackageShortName("ABCDEFGHIJK")!="ABCDEFGHI")throw new InvalidOperationException("Package glyph normalization");passed++;
            for(int i=0;i<20;i++)for(int j=0;j<8;j++){
                Vector3 point=SimitVertex(i*Mathf.PI*2f/20,j*Mathf.PI*2f/8);
                float radius=Mathf.Sqrt(point.x*point.x+point.z*point.z);
                if(radius<.1899f||radius>.4701f||Mathf.Abs(point.y)>.1401f)throw new InvalidOperationException("Simit bounds");passed++;
            }
            for(int profile=0;profile<5;profile++)for(int cart=0;cart<2;cart++)for(int step=0;step<=50;step++){
                float distance=step*.01f;
                float motion=BuyerVisualMotion(distance,.05f,3f),phase=BuyerVisualStep(distance,profile,cart==1);
                if(motion<0f||motion>1f||phase<0f||phase>1.8001f||BuyerStrideAngle(profile,cart==1)<25f||BuyerStrideAngle(profile,cart==1)>35f)throw new InvalidOperationException("Buyer gait bounds");
                if(step==0&&(motion!=0f||phase!=0f))throw new InvalidOperationException("Buyer stationary gait");passed++;
            }
            for(int profile=0;profile<5;profile++)for(int cart=0;cart<2;cart++)for(int tick=0;tick<200;tick++){
                float glance=BuyerIdleGlance(tick*.1f,30f,profile,cart==1);
                if(Mathf.Abs(glance)>16.001f)throw new InvalidOperationException("Buyer head glance");passed++;
            }
            if(BuyerVisualMotion(.1f,0f,3f)!=0f||BuyerVisualMotion(.1f,.1f,0f)!=0f||BuyerVisualStep(-1f,0,false)!=0f)throw new InvalidOperationException("Buyer gait edge");passed++;
            for(int duration=1;duration<=200;duration++)for(int tick=0;tick<=duration;tick++){
                float remaining=tick*.01f,length=duration*.01f;
                int phase=CheckoutVisualPhase(remaining,length);
                float progress=CheckoutReceiptProgress(remaining,length);
                if(phase<0||phase>2||progress<0f||progress>1f||tick==0&&(phase!=0||progress!=0f)||phase==1&&progress>.0001f)throw new InvalidOperationException("Checkout visual phase");passed++;
            }
            if(CheckoutVisualPhase(.1f,0f)!=0||CheckoutReceiptProgress(.1f,0f)!=0f)throw new InvalidOperationException("Checkout visual edge");passed++;
            for(int energy=0;energy<=100;energy++)for(int load=0;load<=10;load++){
                float angle=StaffVisualStride(load/10f,energy);
                if(angle<18.85f||angle>32.001f||angle>StaffVisualStride(0f,energy)+.0001f)throw new InvalidOperationException("Staff visual stride");passed++;
            }
            for(int distance=0;distance<=100;distance++)for(int load=0;load<=10;load++){
                float step=StaffVisualStep(distance/100f,load/10f);
                if(step<0f||step>1.958f||distance==0&&step!=0f)throw new InvalidOperationException("Staff visual step");passed++;
            }
            for(int tick=0;tick<200;tick++){
                if(Mathf.Abs(StaffCleanWave(tick*.1f))>1.001f)throw new InvalidOperationException("Staff clean wave");passed++;
            }
            var testShelfThemes=new int[ProductCount];
            for(int theme=0;theme<ShelfThemeNames.Length;theme++){
                for(int id=0;id<ProductCount;id++)testShelfThemes[id]=(id+theme)%ShelfThemeNames.Length;
                string encoded=EncodeShelfThemes(testShelfThemes);
                for(int id=0;id<ProductCount;id++){
                    if(DecodeShelfTheme(encoded,id)!=testShelfThemes[id])throw new InvalidOperationException("Shelf theme roundtrip");passed++;
                }
            }
            if(DecodeShelfTheme("",0)!=0||DecodeShelfTheme(new string('9',ProductCount),0)!=0||DecodeShelfTheme(new string('1',ProductCount),-1)!=0||DecodeShelfTheme(new string('1',ProductCount),ProductCount)!=0)throw new InvalidOperationException("Shelf theme bounds");passed++;
            float prevMarketClosing=0f;
            for(int tick=0;tick<=1000;tick++){
                float daylight=tick/1000f,closing=MarketClosingBlend(daylight);
                if(closing<prevMarketClosing-.0001f||closing<0f||closing>1f||MarketStripLevel(daylight)<0||MarketStripLevel(daylight)>8)throw new InvalidOperationException("Market lighting curve");
                prevMarketClosing=closing;
                for(int weather=0;weather<4;weather++){
                    float fill=MarketAmbientFill(daylight,weather);
                    if(fill<.1199f||fill>.7001f)throw new InvalidOperationException("Market ambient fill");passed++;
                }
            }
            if(MarketClosingBlend(0f)!=0f||MarketClosingBlend(1f)<.9999f||MarketStripLevel(0f)!=0||MarketStripLevel(1f)!=8)throw new InvalidOperationException("Market lighting endpoints");passed++;
            for(int kind=0;kind<BuildNames.Length;kind++)for(int turn=0;turn<4;turn++){
                Vector2 half=BuildHalf(kind,turn);
                if(half.x+.15f>=BuildCollisionBroadLimit||half.y+.15f>=BuildCollisionBroadLimit)throw new InvalidOperationException("Construction broad phase bound");
                for(int gx=-36;gx<=36;gx++)for(int gz=-36;gz<=36;gz++){
                    float dx=gx*.05f,dz=gz*.05f;
                    bool exact=Mathf.Abs(dx)<half.x+.15f&&Mathf.Abs(dz)<half.y+.15f;
                    bool filtered=BuildCollisionCandidate(dx,dz)&&exact;
                    if(exact!=filtered)throw new InvalidOperationException("Construction broad phase collision");passed++;
                }
            }
            return "PASS: "+passed+" economy, backup, staff, logistics, input, audio, traffic, graphics, character and department, city detail and industry, UI and dynamic demand, staff, supply, rival and market forecast, event, empire and performance and sidebar and market interior and shelf model and customer animation and checkout visual and staff animation and shelf customization and market lighting and market optimization checks. PlayerPrefs unchanged.";
        }
    }
}
