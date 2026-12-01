using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        readonly List<Mesh> worldSignMeshes=new List<Mesh>();
        readonly HashSet<int> decoratedZones=new HashSet<int>();
        readonly Color landscapeGrass=new Color(.40f,.65f,.34f);
        readonly Color landscapeRoad=new Color(.28f,.33f,.37f);
        readonly Color landscapeWalk=new Color(.74f,.79f,.76f);
        readonly Color landscapeLeaf=new Color(.23f,.53f,.31f);
        readonly Color landscapeLeafLight=new Color(.45f,.72f,.33f);

        // A zone is created only when the corresponding playable market area unlocks.
        // All exterior objects are outside the existing playable rectangle, except flat trim.
        void BuildWorldZone(float start,float end,Color accent){
            if(!decoratedZones.Add(Mathf.RoundToInt(start)))return;
            Transform zone=Root("WORLD "+start,Vector3.zero);
            float mid=(start+end)*.5f,width=end-start;
            WorldBox("Çim tabanı",new Vector3(mid,-.77f,0),new Vector3(width,.24f,29.4f),landscapeGrass,zone);
            WorldBox("Ön kaldırım",new Vector3(mid,-.39f,-7.75f),new Vector3(width,.18f,1.9f),landscapeWalk,zone);
            WorldBox("Arka kaldırım",new Vector3(mid,-.39f,7.58f),new Vector3(width,.18f,1.45f),landscapeWalk,zone);
            WorldBox("Asfalt yol",new Vector3(mid,-.48f,-11.55f),new Vector3(width,.15f,3.8f),landscapeRoad,zone);
            WorldBox("Otopark",new Vector3(mid,-.49f,-9.20f),new Vector3(width,.14f,1.2f),landscapeRoad,zone);
            WorldBox("Yol çizgisi",new Vector3(mid,-.398f,-13.20f),new Vector3(width,.018f,.065f),ivory,zone);
            for(float x=start+1.1f;x<end-.3f;x+=2.4f){
                WorldBox("Yol şeridi",new Vector3(x,-.398f,-11.55f),new Vector3(1.25f,.018f,.09f),ivory,zone);
                if(start>=0||Mathf.Abs(x)>2.0f)
                    WorldBox("Park çizgisi",new Vector3(x,-.407f,-9.20f),new Vector3(.055f,.018f,1.08f),ivory,zone);
            }
            // Continuous trim without putting solid obstacles into the customer corridor.
            WorldBox("Bölüm zemin bandı",new Vector3(mid,.027f,5.75f),new Vector3(width-.24f,.014f,.15f),Color.Lerp(accent,ivory,.40f),zone);
            for(float x=start+1.65f;x<end-1f;x+=4.4f){
                WorldTree(new Vector3(x,-.63f,9.20f),zone);
                WorldFlowerBed(new Vector3(x,-.29f,7.65f),accent,zone);
            }
            for(float x=start+1.15f;x<end-.6f;x+=7f){
                WorldLamp(new Vector3(x,-.30f,-7.95f),zone);
            }
            if(start<0){
                WorldBox("Sol bahçe",new Vector3(-8.8f,-.77f,0),new Vector3(3.6f,.24f,29.4f),landscapeGrass,zone);
                WorldTree(new Vector3(-8.7f,-.63f,4.7f),zone);
                WorldTree(new Vector3(-8.7f,-.63f,-4.8f),zone);
                WorldBench(new Vector3(-4.0f,-.30f,-7.65f),zone);
                WorldBench(new Vector3(4.0f,-.30f,-7.65f),zone);
                for(int i=0;i<5;i++)
                    WorldBox("Yaya geçidi",new Vector3(0,-.394f,-12.95f+i*.65f),new Vector3(1.75f,.025f,.30f),ivory,zone);
                WorldBox("Giriş rampası",new Vector3(0,-.16f,-6.99f),new Vector3(2.42f,.23f,.67f),landscapeWalk,zone);
                BuildBrandSign(zone);
            }else{
                string name=start<14f?"CIFTLIK":start<21f?"URETIM":start<42f?"GIDA":start<63f?"FABRIKA":start<84f?"MANAV":start<105f?"KURU GIDA":start<126f?"TEMIZLIK":SupermarketSigns[Mathf.Clamp(Mathf.RoundToInt((start-126f)/21f),0,SupermarketSigns.Length-1)];
                WorldSign(name,new Vector3(mid,1.88f,6.51f),Mathf.Min(width-.7f,5.8f),accent,zone);
            }
            // Keep shared primitive and bevel meshes; avoid runtime batching copies.
        }
        void WorldBox(string n,Vector3 p,Vector3 s,Color c,Transform root){
            var t=Shape(n,PrimitiveType.Cube,p,s,c,root);
            var col=t.GetComponent<Collider>();if(col!=null)Destroy(col);
            if(s.y<=.25f)t.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        }
        void WorldTree(Vector3 p,Transform zone){
            Shape("Ağaç gövdesi",PrimitiveType.Cylinder,p+Vector3.up*.62f,new Vector3(.25f,.62f,.25f),timber,zone);
            Shape("Ağaç taç",PrimitiveType.Sphere,p+Vector3.up*1.52f,new Vector3(1.48f,1.35f,1.40f),landscapeLeaf,zone);
            Shape("Ağaç yaprak",PrimitiveType.Sphere,p+new Vector3(-.34f,1.88f,.07f),new Vector3(.92f,.90f,.94f),landscapeLeafLight,zone);
            Shape("Ağaç yaprak",PrimitiveType.Sphere,p+new Vector3(.40f,1.63f,-.12f),new Vector3(.80f,.82f,.86f),green,zone);
        }
        void WorldFlowerBed(Vector3 p,Color accent,Transform zone){
            RoundBox("Çiçeklik",p+Vector3.up*.14f,new Vector3(1.36f,.28f,.48f),timber,zone);
            for(int i=0;i<3;i++){
                Vector3 center=p+new Vector3((i-1)*.38f,.37f,0);
                Shape("Çiçek yaprağı",PrimitiveType.Sphere,center,new Vector3(.30f,.29f,.30f),landscapeLeaf,zone);
                Shape("Çiçek",PrimitiveType.Sphere,center+Vector3.up*.15f,new Vector3(.20f,.13f,.20f),i==1?brass:Color.Lerp(accent,ivory,.25f),zone);
            }
        }
        void WorldLamp(Vector3 p,Transform zone){
            Shape("Lamba kaidesi",PrimitiveType.Cylinder,p+Vector3.up*.07f,new Vector3(.35f,.07f,.35f),ink,zone);
            Shape("Lamba direği",PrimitiveType.Cylinder,p+Vector3.up*.72f,new Vector3(.095f,.72f,.095f),ink,zone);
            RoundBox("Lamba başlığı",p+new Vector3(0,1.43f,.12f),new Vector3(.37f,.18f,.42f),ink,zone);
            RoundBox("Lamba camı",p+new Vector3(0,1.33f,.12f),new Vector3(.27f,.05f,.31f),ivory,zone);
        }
        void WorldBench(Vector3 p,Transform zone){
            for(int side=-1;side<=1;side+=2)
                RoundBox("Bank ayağı",p+new Vector3(side*.48f,.19f,0),new Vector3(.13f,.38f,.42f),ink,zone);
            for(int i=0;i<3;i++)
                RoundBox("Bank oturağı",p+new Vector3(0,.39f,(i-1)*.13f),new Vector3(1.25f,.09f,.12f),timber,zone);
            RoundBox("Bank sırtı",p+new Vector3(0,.65f,.20f),new Vector3(1.25f,.25f,.10f),timber,zone);
        }
        // Lightweight vector-style letters: no external font, textures or shader dependencies.
        static readonly Dictionary<char,string[]> WorldGlyphs=new Dictionary<char,string[]>{
            {'B',new[]{"11110","10001","10001","11110","10001","10001","11110"}},
            {'L',new[]{"10000","10000","10000","10000","10000","10000","11111"}},
            {'Y',new[]{"10001","10001","01010","00100","00100","00100","00100"}},
            {'Z',new[]{"11111","00001","00010","00100","01000","10000","11111"}},
            {'A',new[]{"01110","10001","10001","11111","10001","10001","10001"}},
            {'C',new[]{"01111","10000","10000","10000","10000","10000","01111"}},
            {'D',new[]{"11110","10001","10001","10001","10001","10001","11110"}},
            {'E',new[]{"11111","10000","10000","11110","10000","10000","11111"}},
            {'F',new[]{"11111","10000","10000","11110","10000","10000","10000"}},
            {'G',new[]{"01111","10000","10000","10111","10001","10001","01111"}},
            {'H',new[]{"10001","10001","10001","11111","10001","10001","10001"}},
            {'I',new[]{"11111","00100","00100","00100","00100","00100","11111"}},
            {'K',new[]{"10001","10010","10100","11000","10100","10010","10001"}},
            {'M',new[]{"10001","11011","10101","10101","10001","10001","10001"}},
            {'N',new[]{"10001","11001","10101","10011","10001","10001","10001"}},
            {'O',new[]{"01110","10001","10001","10001","10001","10001","01110"}},
            {'P',new[]{"11110","10001","10001","11110","10000","10000","10000"}},
            {'R',new[]{"11110","10001","10001","11110","10100","10010","10001"}},
            {'S',new[]{"01111","10000","10000","01110","00001","00001","11110"}},
            {'T',new[]{"11111","00100","00100","00100","00100","00100","00100"}},
            {'U',new[]{"10001","10001","10001","10001","10001","10001","01110"}},
            {'V',new[]{"10001","10001","10001","10001","01010","01010","00100"}},
            {'J',new[]{"00111","00010","00010","00010","10010","10010","01100"}},
            {'Q',new[]{"01110","10001","10001","10001","10101","10010","01101"}},
            {'W',new[]{"10001","10001","10001","10101","10101","11011","10001"}},
            {'X',new[]{"10001","10001","01010","00100","01010","10001","10001"}}
        };
        void WorldSign(string title,Vector3 pos,float width,Color accent,Transform zone){
            RoundBox("Tabela çerçeve",pos,new Vector3(width,.76f,.23f),ink,zone);
            RoundBox("Tabela yüzü",pos+new Vector3(0,0,-.127f),new Vector3(width-.16f,.60f,.06f),accent,zone);
            var verts=new List<Vector3>();var normals=new List<Vector3>();var triangles=new List<int>();
            float unit=Mathf.Min(.065f,(width-.40f)/(title.Length*6-1));
            float left=-(title.Length*6-1)*unit*.5f;
            for(int i=0;i<title.Length;i++){
                if(!WorldGlyphs.TryGetValue(title[i],out string[] rows))continue;
                for(int y=0;y<7;y++)for(int x=0;x<5;x++){
                    if(rows[y][x]!='1')continue;
                    float a=left+(i*6+x)*unit,b=(3-y)*unit;
                    float h=unit*.46f;int index=verts.Count;
                    verts.Add(new Vector3(a-h,b-h,0));verts.Add(new Vector3(a-h,b+h,0));
                    verts.Add(new Vector3(a+h,b+h,0));verts.Add(new Vector3(a+h,b-h,0));
                    for(int j=0;j<4;j++)normals.Add(Vector3.back);
                    triangles.Add(index);triangles.Add(index+1);triangles.Add(index+2);
                    triangles.Add(index);triangles.Add(index+2);triangles.Add(index+3);
                }
            }
            var mesh=new Mesh{name="World sign "+title};mesh.SetVertices(verts);mesh.SetNormals(normals);mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();
            worldSignMeshes.Add(mesh);
            var text=new GameObject("Tabela yazısı");text.transform.SetParent(zone,false);text.transform.localPosition=pos+new Vector3(0,0,-.162f);
            text.AddComponent<MeshFilter>().sharedMesh=mesh;text.AddComponent<MeshRenderer>().sharedMaterial=Mat(ivory);
        }
        void DestroyWorldMeshes(){foreach(var mesh in worldSignMeshes)if(mesh!=null)Destroy(mesh);worldSignMeshes.Clear();}
    }
}
