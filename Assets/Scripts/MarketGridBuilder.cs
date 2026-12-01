using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        static readonly float[] GridSteps={.25f,.5f,1f};
        int gridStep=1;
        bool gridVisible=true,gridMulti,gridDragging,gridRedo;
        readonly List<int> gridSelected=new List<int>();
        GameObject gridObject;
        Mesh gridMesh;
        static Vector3 GridSnap(Vector3 p,float step)=>new Vector3(Mathf.Round(p.x/step)*step,0,Mathf.Round(p.z/step)*step);
        // Keep legacy half-unit integers; quarter units are expressed as exact .5 values.
        static string EncodeGridCoordinate(float value)=>(Mathf.Round(value*4f)*.5f).ToString("0.#",CultureInfo.InvariantCulture);
        static bool TryGridCoordinate(string encoded,out float value){
            value=0;
            if(!float.TryParse(encoded,NumberStyles.AllowLeadingSign|NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out float units)||
                float.IsNaN(units)||float.IsInfinity(units)||Mathf.Abs(units)>10000f||units*2f!=Mathf.Round(units*2f))return false;
            value=units*.5f;return true;
        }
        void HideBuildGrid(){if(gridObject!=null)gridObject.SetActive(false);}
        void DestroyBuildGrid(){if(gridObject!=null)Destroy(gridObject);if(gridMesh!=null)Destroy(gridMesh);}
        void RefreshBuildGrid(){
            if(!buildMode||!gridVisible){HideBuildGrid();return;}
            if(gridObject==null){
                gridObject=new GameObject("İnşa ızgarası");gridObject.transform.SetParent(transform,false);
                gridMesh=new Mesh{name="Yerel inşa ızgarası"};
                gridObject.AddComponent<MeshFilter>().sharedMesh=gridMesh;
                var r=gridObject.AddComponent<MeshRenderer>();r.sharedMaterial=Mat(new Color(.55f,.65f,.60f));
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
            }
            gridObject.SetActive(true);
            float step=GridSteps[gridStep],left=Mathf.Max(-6f,Mathf.Floor((buildCenter-Mathf.Max(17f,studioZoom*cam.aspect+3f))/step)*step),right=Mathf.Min(MarketMaxX,Mathf.Ceil((buildCenter+Mathf.Max(17f,studioZoom*cam.aspect+3f))/step)*step);
            var vertices=new List<Vector3>();var indices=new List<int>();
            void Line(float x,float z,float x2,float z2){
                indices.Add(vertices.Count);vertices.Add(new Vector3(x,.043f,z));indices.Add(vertices.Count);vertices.Add(new Vector3(x2,.043f,z2));
            }
            for(float x=left;x<=right+.001f;x+=step)Line(x,-6f,x,6f);
            for(float z=-6f;z<=6.001f;z+=step)Line(left,z,right,z);
            gridMesh.Clear();gridMesh.SetVertices(vertices);gridMesh.SetIndices(indices.ToArray(),MeshTopology.Lines,0);gridMesh.RecalculateBounds();
        }
        void ToggleGridShelf(Vector3 p){
            for(int id=1;id<ProductCount;id++){
                if(!IsUnlocked(id)||primaryShelves[id]==null)continue;
                Vector2 half=FixtureHalfAt(id,false);
                if(!InBox(p,ExtraShelf(id),half.x,half.y))continue;
                if(!gridSelected.Remove(id))gridSelected.Add(id);
                buildHint="Seçilen ana raf: "+gridSelected.Count;return;
            }
        }
        void GridToolbar(float w,float scale,Rect safe){
            float bw=Mathf.Min(115f,(w-48f)/8f-4f),x=20f,y=53f;
            if(GUI.Button(new Rect(x,y,bw,30),gridVisible?"Izgara: Açık":"Izgara: Kapalı",secondaryButton)){gridVisible=!gridVisible;RefreshBuildGrid();}
            if(GUI.Button(new Rect(x+(bw+4),y,bw,30),"Ölçü: "+GridSteps[gridStep].ToString("0.##",CultureInfo.InvariantCulture),secondaryButton)){gridStep=(gridStep+1)%GridSteps.Length;RefreshBuildGrid();if(buildHasPoint)UpdateBuildPreview();}
            if(GUI.Button(new Rect(x+2*(bw+4),y,bw,30),gridMulti?"Çoklu: Açık":"Çoklu: Kapalı",secondaryButton)){
                gridMulti=!gridMulti;gridSelected.Clear();CancelBuildSelection();
            }
            GUI.enabled=gridMulti&&gridSelected.Count>=2;
            if(GUI.Button(new Rect(x+3*(bw+4),y,bw,30),"Aynı sıra",secondaryButton))ApplyGridGroup(0);
            if(GUI.Button(new Rect(x+4*(bw+4),y,bw,30),"Aynı sütun",secondaryButton))ApplyGridGroup(1);
            if(GUI.Button(new Rect(x+5*(bw+4),y,bw,30),"Eşit aralık",secondaryButton))ApplyGridGroup(2);
            GUI.enabled=true;
            if(GUI.Button(new Rect(x+6*(bw+4),y,bw,30),"Yerinde",secondaryButton))AlignRegionShelves();
            GUI.enabled=shelfAlignBefore.Count>0;
            if(GUI.Button(new Rect(x+7*(bw+4),y,bw,30),gridRedo?"İleri al":"Geri al",secondaryButton))UndoShelfAlignment();
            GUI.enabled=true;DrawStudioSelected(scale,safe);
        }
        void DrawStudioSelected(float scale,Rect safe){
            if(gridMulti&&cam!=null&&Event.current.type==EventType.Repaint){
                foreach(int id in gridSelected){
                    Vector3 at=cam.WorldToScreenPoint(ExtraShelf(id)+Vector3.up*2f);
                    if(at.z<=0)continue;
                    float sx=(at.x-safe.x)/scale,sy=(safe.yMax-at.y)/scale;
                    GUI.Label(new Rect(sx-20,sy-12,40,24),"✓ "+(gridSelected.IndexOf(id)+1),small);
                }
            }
        }
        void ApplyGridGroup(int mode){
            if(gridSelected.Count<2)return;
            var ids=new List<int>(gridSelected);
            Vector3 anchor=ExtraShelf(ids[0]);float step=GridSteps[gridStep];
            if(mode==2)ids.Sort((a,b)=>ExtraShelf(a).x.CompareTo(ExtraShelf(b).x));
            float left=ExtraShelf(ids[0]).x,right=ExtraShelf(ids[ids.Count-1]).x;
            var targets=new Dictionary<int,Vector3>();var old=new Dictionary<int,Vector3>();
            for(int i=0;i<ids.Count;i++){
                int id=ids[i];Vector3 p=ExtraShelf(id),target=p;
                if(mode==0)target.z=anchor.z;
                else if(mode==1)target.x=anchor.x;
                else target.x=Mathf.Lerp(left,right,(float)i/(ids.Count-1));
                target=GridSnap(target,step);
                if((target-p).sqrMagnitude<.0001f)continue;
                if(!ValidPrimaryMove(id,false,target,true)){buildHint="Toplu işlem iptal: "+ProductName(id)+" için alan güvenli değil.";return;}
                targets[id]=target;old[id]=p;
            }
            foreach(int a in ids)foreach(int b in ids){
                if(a>=b)continue;
                Vector3 p=targets.TryGetValue(a,out Vector3 pa)?pa:ExtraShelf(a),q=targets.TryGetValue(b,out Vector3 pb)?pb:ExtraShelf(b);
                Vector2 ah=FixtureHalfAt(a,false),bh=FixtureHalfAt(b,false);
                if(BuildOverlap(p,ah,q,bh,.10f)||FixtureRouteIntersects(p,ah,q)||FixtureRouteIntersects(q,bh,p)){
                    buildHint="Toplu işlem iptal: raflar veya servis yolları çakışıyor.";return;
                }
            }
            if(targets.Count==0){buildHint="Raflar zaten hizalı.";return;}
            foreach(var pair in targets)ApplyFixturePosition(pair.Key,false,pair.Value);
            if(!LayoutReachable(-1,false,Vector3.zero,0,true)){
                foreach(var pair in old)ApplyFixturePosition(pair.Key,false,pair.Value);
                buildHint="Toplu işlem iptal: bir erişim yolu kapanıyor.";return;
            }
            shelfAlignBefore.Clear();shelfAlignAfter.Clear();gridRedo=false;
            foreach(var pair in targets){
                shelfAlignBefore[pair.Key]=old[pair.Key];shelfAlignAfter[pair.Key]=pair.Value;
                ApplyFixturePosition(pair.Key,false,pair.Value);
                foreach(var b in buyers)if(b.phase==11&&b.product==pair.Key)b.phase=10;
            }
            RefreshShelfRoutesAndSave();buildHint=targets.Count+" raf hizalandı. Stok korundu.";
        }
    }
}
