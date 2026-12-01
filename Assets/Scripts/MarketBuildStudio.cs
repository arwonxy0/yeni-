using System.Collections.Generic;
using UnityEngine;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        bool studioTop,studioTools,studioPan,studioDragMoved;
        Vector3 studioDragOffset;
        // Projected 3D bounds select the actual shelf, not the floor behind it.
        bool PickStudioFixture(Ray ray){
            float nearest=float.PositiveInfinity;int idFound=-1,extraFound=-1;bool sourceFound=false;
            for(int id=0;id<ProductCount;id++){
                if(!IsUnlocked(id))continue;
                for(int k=0;k<2;k++){
                    bool source=k==0;Transform root=source?primarySources[id]:primaryShelves[id];
                    if(root==null)continue;
                    Vector2 half=FixtureHalfAt(id,source);Vector3 p=FixturePosition(id,source);
                    Bounds bounds=new Bounds(p+Vector3.up*.92f,new Vector3(half.x*2f,1.84f,half.y*2f));
                    if(bounds.IntersectRay(ray,out float d)&&d<nearest){nearest=d;idFound=id;sourceFound=source;extraFound=-1;}
                }
            }
            for(int j=0;j<construction.Count;j++){
                var e=construction[j];Vector2 half=BuildHalf(e.kind,e.turn);
                float height=ModularWall(e.kind)?ModularWallHeight(e.kind):1.6f;
                Bounds bounds=new Bounds(BuildPosition(e)+Vector3.up*(height*.5f),new Vector3(half.x*2f,height,half.y*2f));
                if(bounds.IntersectRay(ray,out float d)&&d<nearest){nearest=d;extraFound=j;idFound=-1;}
            }
            if(tillRoot!=null){
                Vector2 h=TillHalf(tillTurn);
                Bounds bounds=new Bounds(Till+Vector3.up*.75f,new Vector3(h.x*2f,1.5f,h.y*2f));
                if(bounds.IntersectRay(ray,out float d)&&d<nearest){idFound=TillFixture;sourceFound=false;extraFound=-1;}
            }
            for(int id=WheatFixture;id<=StaffRoomFixture;id++){
                if(!FacilityPresent(id))continue;
                Vector2 h=FixtureHalfFor(id,false,FixtureTurn(id,false));
                Bounds bounds=new Bounds(FixturePosition(id,false)+Vector3.up*.65f,new Vector3(h.x*2f,1.8f,h.y*2f));
                if(bounds.IntersectRay(ray,out float d)&&d<nearest){nearest=d;idFound=id;sourceFound=false;extraFound=-1;}
            }
            if(entranceRoot!=null){
                Bounds bounds=new Bounds(Door+new Vector3(0,.70f,.25f),new Vector3(3.65f,1.55f,1.25f));
                if(bounds.IntersectRay(ray,out float d)&&d<nearest){nearest=d;idFound=EntranceFixture;sourceFound=false;extraFound=-1;}
            }
            if(idFound>=0){
                primarySelected=idFound;primarySource=sourceFound;primaryTurn=FixtureTurn(idFound,sourceFound);buildSelected=-1;buildPoint=FixturePosition(idFound,sourceFound);buildHasPoint=true;UpdateBuildPreview();return true;
            }
            if(extraFound>=0){
                var e=construction[extraFound];buildSelected=extraFound;primarySelected=-1;buildKind=e.kind;buildProduct=e.product;buildTurn=e.turn;buildPoint=BuildPosition(e);buildHasPoint=true;UpdateBuildPreview();return true;
            }
            return false;
        }
        string StudioMoveReason(){
            if(primarySelected>=0&&primarySelected<TillFixture&&!FreeFixtureFloor(buildPoint,FixtureHalfFor(primarySelected,primarySource,primaryTurn),MarketMaxX))
                return "Market sınırı veya servis noktası korunuyor.";
            string reason=primarySelected>=0?layoutPreviewFailure:extraPreviewFailure;
            return string.IsNullOrEmpty(reason)?"Nesne, kişi veya erişim yolu engelli.":reason;
        }
        GameObject studioAllowedCells;
        Mesh studioAllowedMesh;
        int studioAllowedId=-2,studioAllowedStep=-1,studioAllowedTurn=-1;
        float studioAllowedCenter=-999f,studioAllowedZoom=-1f;
        bool studioAllowedSource;
        // Green dots denote valid fixture CENTER positions, not occupied footprints.
        void RefreshStudioAllowedCells(){
            if(!buildMode||primarySelected<0||primarySelected>=TillFixture||!buildHasPoint){HideStudioAllowedCells();return;}
            if(studioAllowedCells!=null&&studioAllowedId==primarySelected&&studioAllowedStep==gridStep&&studioAllowedSource==primarySource&&studioAllowedTurn==primaryTurn&&studioAllowedCenter==buildCenter&&studioAllowedZoom==studioZoom){studioAllowedCells.SetActive(true);return;}
            studioAllowedId=primarySelected;studioAllowedStep=gridStep;studioAllowedSource=primarySource;studioAllowedTurn=primaryTurn;studioAllowedCenter=buildCenter;studioAllowedZoom=studioZoom;
            if(studioAllowedCells==null){
                studioAllowedCells=new GameObject("Geçerli raf konumları");studioAllowedMesh=new Mesh{name="Güvenli raf merkezi noktaları"};
                studioAllowedCells.AddComponent<MeshFilter>().sharedMesh=studioAllowedMesh;
                var r=studioAllowedCells.AddComponent<MeshRenderer>();r.sharedMaterial=Mat(new Color(.94f,.74f,.22f));r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
            }
            float range=Mathf.Min(28f,studioZoom*cam.aspect+3f);
            float step=GridSteps[gridStep],left=Mathf.Max(-6f,buildCenter-range),right=Mathf.Min(MarketMaxX,buildCenter+range);
            var vertices=new List<Vector3>();var triangles=new List<int>();float radius=Mathf.Min(.09f,step*.23f);
            for(float x=Mathf.Ceil(left/step)*step;x<=right+.001f;x+=step)for(float z=-5f;z<=5f;z+=step){
                Vector3 p=new Vector3(x,0,z);
                // Only mark the old conservative aisle suggestions; actual preview checks full connectivity.
                Vector2 h=FixtureHalfFor(primarySelected,primarySource,primaryTurn);
                if(!ValidPrimaryMove(primarySelected,primarySource,p,true,primaryTurn,false))continue;
                int k=vertices.Count;const float y=.095f;
                vertices.Add(new Vector3(x-radius,y,z-radius));vertices.Add(new Vector3(x-radius,y,z+radius));vertices.Add(new Vector3(x+radius,y,z+radius));vertices.Add(new Vector3(x+radius,y,z-radius));
                triangles.Add(k);triangles.Add(k+1);triangles.Add(k+2);triangles.Add(k);triangles.Add(k+2);triangles.Add(k+3);
            }
            studioAllowedMesh.Clear();studioAllowedMesh.SetVertices(vertices);studioAllowedMesh.SetTriangles(triangles,0);studioAllowedMesh.RecalculateNormals();studioAllowedMesh.RecalculateBounds();studioAllowedCells.SetActive(true);
        }
        void HideStudioAllowedCells(){studioAllowedId=-2;if(studioAllowedCells!=null)studioAllowedCells.SetActive(false);}
        float studioZoom=8.4f;
        Transform studioGhost,studioGhostSource;
        GameObject studioFoot;
        Mesh studioFootMesh;
        readonly List<MeshRenderer> studioGhostRenderers=new List<MeshRenderer>();
        void StudioZoomBy(float delta){studioZoom=Mathf.Clamp(studioZoom+delta,4.5f,19f);UpdateBuildCamera();}
        void ClearStudioPreview(){
            HideStudioAllowedCells();
            if(studioGhost!=null)studioGhost.gameObject.SetActive(false);
            if(studioFoot!=null)studioFoot.SetActive(false);
        }
        void DestroyStudioPreview(){
            if(studioAllowedCells!=null)Destroy(studioAllowedCells);
            if(studioAllowedMesh!=null)Destroy(studioAllowedMesh);
            if(studioGhost!=null)Destroy(studioGhost.gameObject);
            if(studioFoot!=null)Destroy(studioFoot);
            if(studioFootMesh!=null)Destroy(studioFootMesh);
        }
        // Copy only mesh geometry; never clone stock, colliders, scripts or gameplay components.
        void CopyStudioMeshes(Transform src,Transform dst){
            var filter=src.GetComponent<MeshFilter>();var render=src.GetComponent<MeshRenderer>();
            if(filter!=null&&filter.sharedMesh!=null&&render!=null&&render.enabled){
                dst.gameObject.AddComponent<MeshFilter>().sharedMesh=filter.sharedMesh;
                var r=dst.gameObject.AddComponent<MeshRenderer>();r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;studioGhostRenderers.Add(r);
            }
            foreach(Transform child in src){
                if(!child.gameObject.activeSelf)continue;
                var copy=new GameObject("Önizleme parçası").transform;copy.SetParent(dst,false);
                copy.localPosition=child.localPosition;copy.localRotation=child.localRotation;copy.localScale=child.localScale;
                CopyStudioMeshes(child,copy);
            }
        }
        void UpdateStudioPreview(Vector2 half,bool valid){
            RefreshStudioAllowedCells();
            Transform selected=primarySelected>=0?SelectedFixtureRoot(primarySelected,primarySource):buildSelected>=0&&buildSelected<construction.Count?construction[buildSelected].visual:null;
            if(selected!=studioGhostSource||studioGhost==null&&selected!=null){
                if(studioGhost!=null){studioGhost.gameObject.SetActive(false);Destroy(studioGhost.gameObject);}
                studioGhost=null;studioGhostRenderers.Clear();studioGhostSource=selected;
                if(selected!=null){studioGhost=new GameObject("Yerleşim model önizlemesi").transform;CopyStudioMeshes(selected,studioGhost);}
            }
            Color tint=valid?new Color(.22f,.77f,.48f):new Color(.94f,.31f,.29f);
            Material preview=Mat(tint);
            if(studioGhost!=null&&selected!=null){
                studioGhost.gameObject.SetActive(true);
                if(primarySelected>=0){studioGhost.rotation=Quaternion.Euler(0,primaryTurn*90f,0);studioGhost.position=primarySelected==StaffRoomFixture?buildPoint:buildPoint-studioGhost.rotation*OriginalFixture(primarySelected,primarySource);}
                else{studioGhost.position=buildPoint;studioGhost.rotation=Quaternion.Euler(0,buildTurn*90f,0);}
                studioGhost.localScale=selected.lossyScale;
                foreach(var r in studioGhostRenderers){
                    var mf=r.GetComponent<MeshFilter>();int count=Mathf.Max(1,mf.sharedMesh.subMeshCount);
                    var mats=new Material[count];for(int i=0;i<count;i++)mats[i]=preview;r.sharedMaterials=mats;
                }
            }
            if(studioFoot==null){
                studioFoot=new GameObject("Yerleşim kareleri");studioFootMesh=new Mesh{name="Yerleşim ızgara alanı"};
                studioFoot.AddComponent<MeshFilter>().sharedMesh=studioFootMesh;
                var r=studioFoot.AddComponent<MeshRenderer>();r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
            }
            studioFoot.SetActive(true);studioFoot.GetComponent<MeshRenderer>().sharedMaterial=preview;
            float step=GridSteps[gridStep],left=buildPoint.x-half.x,right=buildPoint.x+half.x,bottom=buildPoint.z-half.y,top=buildPoint.z+half.y;
            var v=new List<Vector3>();var indices=new List<int>();
            void Line(float x,float z,float x2,float z2){indices.Add(v.Count);v.Add(new Vector3(x,.08f,z));indices.Add(v.Count);v.Add(new Vector3(x2,.08f,z2));}
            Line(left,bottom,right,bottom);Line(right,bottom,right,top);Line(right,top,left,top);Line(left,top,left,bottom);
            for(float x=Mathf.Ceil(left/step)*step;x<right;x+=step)Line(x,bottom,x,top);
            for(float z=Mathf.Ceil(bottom/step)*step;z<top;z+=step)Line(left,z,right,z);
            studioFootMesh.Clear();studioFootMesh.SetVertices(v);studioFootMesh.SetIndices(indices.ToArray(),MeshTopology.Lines,0);studioFootMesh.RecalculateBounds();
        }
    }
}
