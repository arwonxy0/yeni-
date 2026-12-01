using UnityEngine;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        static readonly string[] SupermarketSigns={"MEAT","FISH","FROZEN","BAKERY","ELECTRONIC","HOME"};
        static readonly Color[] SupermarketColors={
            new Color(.73f,.24f,.27f),new Color(.79f,.38f,.34f),new Color(.94f,.66f,.43f),new Color(.66f,.23f,.27f),new Color(.60f,.18f,.15f),
            new Color(.94f,.53f,.36f),new Color(.47f,.68f,.77f),new Color(.28f,.48f,.65f),new Color(.94f,.60f,.50f),new Color(.36f,.68f,.73f),
            new Color(.50f,.68f,.84f),new Color(.34f,.61f,.84f),new Color(.81f,.52f,.71f),new Color(.37f,.70f,.45f),new Color(.67f,.77f,.88f),
            new Color(.76f,.42f,.17f),new Color(.91f,.65f,.30f),new Color(.85f,.52f,.19f),new Color(.88f,.63f,.73f),new Color(.65f,.41f,.23f),
            new Color(.24f,.36f,.53f),new Color(.29f,.28f,.39f),new Color(.67f,.52f,.25f),new Color(.40f,.48f,.53f),new Color(.75f,.78f,.82f),
            new Color(.94f,.74f,.25f),new Color(.35f,.48f,.42f),new Color(.68f,.73f,.78f),new Color(.43f,.68f,.82f),new Color(.73f,.43f,.30f)
        };
        Mesh simitMesh;
        static Vector3 SimitVertex(float angle,float tube){
            float radius=.33f+.14f*Mathf.Cos(tube);
            return new Vector3(radius*Mathf.Cos(angle),.14f*Mathf.Sin(tube),radius*Mathf.Sin(angle));
        }
        Mesh SharedSimitMesh(){
            if(simitMesh!=null)return simitMesh;
            const int around=20,section=8;
            var vertices=new Vector3[(around+1)*(section+1)];
            var normals=new Vector3[vertices.Length];
            var indices=new int[around*section*6];int t=0;
            for(int i=0;i<=around;i++)for(int j=0;j<=section;j++){
                float a=i*Mathf.PI*2f/around,b=j*Mathf.PI*2f/section;
                int k=i*(section+1)+j;vertices[k]=SimitVertex(a,b);
                normals[k]=new Vector3(Mathf.Cos(b)*Mathf.Cos(a),Mathf.Sin(b),Mathf.Cos(b)*Mathf.Sin(a));
                if(i==around||j==section)continue;
                int next=k+section+1;
                indices[t++]=k;indices[t++]=k+1;indices[t++]=next;
                indices[t++]=k+1;indices[t++]=next+1;indices[t++]=next;
            }
            simitMesh=new Mesh{name="Ortak simit halka modeli"};
            simitMesh.vertices=vertices;simitMesh.normals=normals;simitMesh.triangles=indices;
            simitMesh.RecalculateBounds();ultraMeshes.Add(simitMesh);simitMesh.UploadMeshData(true);
            return simitMesh;
        }
        Transform SupermarketProduct(int id,Vector3 p,float size,Transform parent){
            Color c=SupermarketColors[id-30];
            if(id>=45&&id<=49){
                if(id==45){
                    // One shared torus instead of four overlapping spheres.
                    var ring=Shape(ProductName(id),PrimitiveType.Sphere,p,Vector3.one*size,c,parent);
                    ring.GetComponent<MeshFilter>().sharedMesh=SharedSimitMesh();
                    return ring;
                }
                var pastry=Shape(ProductName(id),PrimitiveType.Sphere,p,new Vector3(size*(id==47?1.26f:1.12f),size*(id==49?.38f:.65f),size*.86f),c,parent);
                for(int j=-1;j<=1;j++){
                    var mark=Shape("Fırın dokusu",id==49?PrimitiveType.Sphere:PrimitiveType.Cube,new Vector3(j*.23f,.40f,0),new Vector3(.10f,.07f,id==49?.12f:.33f),id==49?timber:Color.Lerp(c,ivory,.50f),pastry);
                    if(id==47)mark.localRotation=Quaternion.Euler(0,j*18f,0);
                }
                return pastry;
            }
            if(id==37||id==52||id==57){
                var can=Shape(ProductName(id),PrimitiveType.Cylinder,p,new Vector3(size*.70f,size*.43f,size*.70f),c,parent);
                Shape("Metal kapak",PrimitiveType.Cylinder,new Vector3(0,1.01f,0),new Vector3(.92f,.025f,.92f),metal,can);
                return can;
            }
            if(id<=39){
                var tray=Shape(ProductName(id),PrimitiveType.Cube,p,new Vector3(size*1.12f,size*.32f,size*.88f),ivory,parent);
                Shape("Paket içeriği",PrimitiveType.Sphere,new Vector3(0,.78f,0),new Vector3(.78f,.90f,.75f),c,tray);
                Box("Paket etiketi",new Vector3(.25f,.53f,-.2f),new Vector3(.28f,.035f,.46f),Color.Lerp(c,ivory,.72f),tray);
                return tray;
            }
            var pack=Shape(ProductName(id),PrimitiveType.Cube,p,new Vector3(size*(id==55?1.12f:.85f),size*(id>=50&&id<=54 ? .94f : .72f),size*.75f),c,parent);
            Box("Ürün etiketi",new Vector3(0,0,-.515f),new Vector3(.67f,.48f,.025f),ivory,pack);
            Box("Ürün marka bandı",new Vector3(0,.35f,-.531f),new Vector3(.70f,.10f,.018f),Color.Lerp(c,ink,.40f),pack);
            return pack;
        }
        void SupermarketFixture(int id,Vector3 p,Vector3 q,Color c){
            if(id<45){
                Box("Soğuk reyon paneli",q+new Vector3(0,.50f,-.62f),new Vector3(1.62f,.34f,.055f),Color.Lerp(DepartmentTints[ShelfDepartment(id)],metal,.30f));
                Box("Soğuk reyon kenarı",q+new Vector3(0,.92f,.57f),new Vector3(1.74f,.12f,.10f),metal);
            }else if(id<50){
                Box("Fırın ahşap paneli",q+new Vector3(0,.50f,-.62f),new Vector3(1.62f,.34f,.055f),timber);
            }else{
                Box("Reyon kategori paneli",q+new Vector3(0,.50f,-.62f),new Vector3(1.62f,.34f,.055f),c);
            }
        }
        void SupermarketSourceFixture(Vector3 p){
            Box("Tedarik gösterge",p+new Vector3(.68f,.53f,-.99f),new Vector3(.24f,.16f,.035f),teal);
        }
        void GoToMegaZone(int zone){
            if(cityMode||buildMode||player==null||zone>=megaLevel||zone< -1)return;
            Vector3 dest=zone<0?new Vector3(0,0,-.6f):new Vector3(MegaStart(zone)+1f,0,-.2f);
            if(!RoutePointClear(dest)){message="Reyon girişine ulaşılamıyor.";return;}
            player.position=dest;focusCamera=true;businessPanel=false;showManagement=false;dragging=false;touchId=-1;stick=Vector2.zero;
            cameraRegion=-1;FitCamera();UpdateFocusCamera(1f);ApplyUltraVisibility();
            message=zone<0?"Ana market":"Reyon: "+MegaNames[zone];
        }
    }
}
