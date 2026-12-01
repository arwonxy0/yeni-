using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        Shader cachedMarketShader;
        readonly Dictionary<PrimitiveType,Mesh> primitiveMeshes=new Dictionary<PrimitiveType,Mesh>();
        readonly List<Mesh> tileMeshes=new List<Mesh>();
        readonly Stack<Customer> customerPool=new Stack<Customer>();
        bool pendingCheckpoint,showPerformance;
        float checkpointAt,perfElapsed,sampledFPS,sampledFrameMs,perfWorstMs;
        readonly int[] frameBuckets=new int[101];
        static int FrameBucket(float ms)=>Mathf.Clamp(Mathf.CeilToInt(ms),0,100);
        static int FramePercentile(int[] bins,int count){
            if(count<=0)return 0;int threshold=(int)System.Math.Ceiling(count*.95),sum=0;
            for(int i=0;i<bins.Length;i++){sum+=bins[i];if(sum>=threshold)return i;}return bins.Length-1;
        }
        string perfFrameText="Ölçülüyor...",perfMemoryText="",perfWorkText="";
        float lastSaveMilliseconds;
        static float FrameMilliseconds(float seconds)=>Mathf.Max(0f,seconds)*1000f;
        void DrawPerformanceHUD(float w,float h){
            if(!showPerformance||Event.current.type!=EventType.Repaint)return;
            GUI.Label(new Rect(14,h-180,205,20),perfFrameText,uiMicro);
            GUI.Label(new Rect(14,h-159,205,20),perfMemoryText,uiMicro);
            GUI.Label(new Rect(14,h-138,205,20),perfWorkText,uiMicro);
        }
        int perfFrames,sampledRefreshRequests,sampledRefreshFlushes,sampledRouteSearches;
        Mesh SharedPrimitive(PrimitiveType type){
            if(primitiveMeshes.TryGetValue(type,out Mesh mesh)&&mesh!=null)return mesh;
            var temp=GameObject.CreatePrimitive(type);temp.SetActive(false);
            mesh=temp.GetComponent<MeshFilter>().sharedMesh;
            primitiveMeshes[type]=mesh;Destroy(temp);return mesh;
        }
        // Generate two meshes per zone, preserving all tile gaps and face geometry.
        // No physics components: the existing logical Blocked method remains authoritative.
        void BuildTileGrid(string name,float x0,float z0,int cols,int rows,float dx,float dz,float sx,float sz,Color a,Color b){
            // Soften the default checker pattern; purchased floor themes still override it.
            Color midpoint=Color.Lerp(a,b,.5f);
            a=Color.Lerp(midpoint,a,.26f);b=Color.Lerp(midpoint,b,.26f);
            for(int parity=0;parity<2;parity++){
                var vertices=new List<Vector3>();var normals=new List<Vector3>();var triangles=new List<int>();
                for(int x=0;x<cols;x++)for(int z=0;z<rows;z++){
                    if((x+z)%2!=parity)continue;
                    Vector3 center=new Vector3(x0+x*dx,.005f,z0+z*dz);
                    Vector3 half=new Vector3(sx*.5f,.0125f,sz*.5f);
                    TileFace(vertices,normals,triangles,center+Vector3.up*half.y,Vector3.right*half.x,Vector3.back*half.z,Vector3.up);
                    TileFace(vertices,normals,triangles,center+Vector3.down*half.y,Vector3.right*half.x,Vector3.forward*half.z,Vector3.down);
                    TileFace(vertices,normals,triangles,center+Vector3.forward*half.z,Vector3.right*half.x,Vector3.up*half.y,Vector3.forward);
                    TileFace(vertices,normals,triangles,center+Vector3.back*half.z,Vector3.left*half.x,Vector3.up*half.y,Vector3.back);
                    TileFace(vertices,normals,triangles,center+Vector3.right*half.x,Vector3.back*half.z,Vector3.up*half.y,Vector3.right);
                    TileFace(vertices,normals,triangles,center+Vector3.left*half.x,Vector3.forward*half.z,Vector3.up*half.y,Vector3.left);
                }
                var mesh=new Mesh{name=name+" "+parity};mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetTriangles(triangles,0);
                var uv=new List<Vector2>(vertices.Count);
                for(int j=0;j<vertices.Count;j++)uv.Add(TileUV(j));
                mesh.SetUVs(0,uv);mesh.RecalculateBounds();
                tileMeshes.Add(mesh);
                var go=new GameObject(mesh.name);go.AddComponent<MeshFilter>().sharedMesh=mesh;
                var render=go.AddComponent<MeshRenderer>();render.sharedMaterial=FinishMaterial(parity==0?a:b,0);RegisterThemeTarget(render,2+parity);
                render.shadowCastingMode=ShadowCastingMode.Off;
                mesh.UploadMeshData(true);
            }
        }
        static void TileFace(List<Vector3> v,List<Vector3> n,List<int> t,Vector3 c,Vector3 u,Vector3 w,Vector3 normal){
            int k=v.Count;v.Add(c-u-w);v.Add(c+u-w);v.Add(c+u+w);v.Add(c-u+w);
            for(int j=0;j<4;j++)n.Add(normal);
            t.Add(k);t.Add(k+1);t.Add(k+2);t.Add(k);t.Add(k+2);t.Add(k+3);
        }
        Customer RentCustomer(Vector3 pos,Color[] shirts){
            if(customerPool.Count==0)return new Customer{body=Person("Müşteri",pos,shirts[Random.Range(0,shirts.Length)])};
            var b=customerPool.Pop();
            b.phase=0;b.hasItem=false;b.product=0;b.basketCount=0;b.visitIndex=0;b.desiredCount=0;b.walk=0;b.wait=0;
            b.queueSlot=-1;b.queueDistance=float.PositiveInfinity;b.queueStall=0f;b.checkoutWait=0f;
            System.Array.Clear(b.basket,0,b.basket.Length);System.Array.Clear(b.basketPrices,0,b.basketPrices.Length);
            b.body.position=pos;b.body.rotation=Quaternion.identity;
            if(premiumRigs.TryGetValue(b.body,out PremiumRig rig)){
                ResetCharacterPose(rig);
                if(rig.leftArm!=null)rig.leftArm.localRotation=Quaternion.identity;
                if(rig.rightArm!=null)rig.rightArm.localRotation=Quaternion.identity;
                if(rig.leftLeg!=null)rig.leftLeg.localRotation=Quaternion.identity;
                if(rig.rightLeg!=null)rig.rightLeg.localRotation=Quaternion.identity;
                if(rig.head!=null)rig.head.localRotation=Quaternion.identity;
                rig.head.localPosition=rig.headOrigin;
            }
            b.body.gameObject.SetActive(true);return b;
        }
        void ReturnCustomer(Customer b){
            routeRecovery.Remove(b.body);
            for(int slot=0;slot<b.itemVisuals.Length;slot++){
                var item=b.itemVisuals[slot];if(item!=null){item.gameObject.SetActive(false);Destroy(item.gameObject);}b.itemVisuals[slot]=null;
            }
            b.body.gameObject.SetActive(false);
            if(customerPool.Count<MaxCustomers)customerPool.Push(b);
            else{premiumRigs.Remove(b.body);Destroy(b.body.gameObject);}
        }
        void QueueCheckpoint(){
            if(pendingCheckpoint)return;
            pendingCheckpoint=true;checkpointAt=Time.unscaledTime+.8f;
        }
        void SamplePerformance(){
            if(!showPerformance){if(perfFrames>0)System.Array.Clear(frameBuckets,0,frameBuckets.Length);perfElapsed=0;perfFrames=0;perfWorstMs=0;refreshRequests=0;refreshFlushes=0;routeSearches=0;fixtureChecks=0;perfFrameText="Ölçülüyor...";perfMemoryText="";perfWorkText="";return;}
            float elapsed=Time.unscaledDeltaTime;
            perfElapsed+=elapsed;perfFrames++;float frameMs=FrameMilliseconds(elapsed);perfWorstMs=Mathf.Max(perfWorstMs,frameMs);frameBuckets[FrameBucket(frameMs)]++;
            if(perfElapsed<1f)return;
            sampledFPS=perfFrames/Mathf.Max(.001f,perfElapsed);sampledFrameMs=1000f/Mathf.Max(.001f,sampledFPS);
            sampledRefreshRequests=refreshRequests;sampledRefreshFlushes=refreshFlushes;sampledRouteSearches=routeSearches;
            long allocated=UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong(),managed=UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong();
            int p95=FramePercentile(frameBuckets,perfFrames);
            perfFrameText=$"{sampledFPS:0} FPS • P95 {p95}{(p95==100?"+":"")} ms";
            perfMemoryText=$"Unity {(allocated>0?(allocated/1048576d).ToString("0"):"—")} / GC {(managed>0?(managed/1048576d).ToString("0"):"—")} MiB";
            perfWorkText=$"Rota {sampledRouteSearches} • Kutu {fixtureChecks:N0}";
            perfFrameText+=$" • K {lastSaveMilliseconds:0}ms";
            System.Array.Clear(frameBuckets,0,frameBuckets.Length);
            refreshRequests=0;refreshFlushes=0;routeSearches=0;fixtureChecks=0;perfElapsed=0;perfFrames=0;perfWorstMs=0;
        }
        void DestroyPerformance(){
            foreach(var mesh in tileMeshes)if(mesh!=null)Destroy(mesh);
            tileMeshes.Clear();primitiveMeshes.Clear();customerPool.Clear();routeRecovery.Clear();
        }
    }
}
