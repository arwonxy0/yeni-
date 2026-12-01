using System.Collections.Generic;
using UnityEngine;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        Mesh roundedFurnitureMesh;
        // Shared bevel mesh. Visual only; gameplay collision stays unchanged.
        Mesh RoundedFurniture(){
            if(roundedFurnitureMesh!=null)return roundedFurnitureMesh;
            var vertices=new List<Vector3>();var normals=new List<Vector3>();var indices=new List<int>();var uv=new List<Vector2>();
            float[] ticks={-.5f,-.38f,-.19f,.19f,.38f,.5f};
            Vector3[] faces={Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back};
            foreach(Vector3 face in faces){
                Vector3 axis=Vector3.Cross(Mathf.Abs(face.y)>.9f?Vector3.forward:Vector3.up,face).normalized;
                Vector3 other=Vector3.Cross(face,axis);
                int start=vertices.Count;
                for(int y=0;y<6;y++)for(int x=0;x<6;x++){
                    Vector3 q=face*.5f+axis*ticks[x]+other*ticks[y];
                    Vector3 core=new Vector3(Mathf.Clamp(q.x,-.38f,.38f),Mathf.Clamp(q.y,-.38f,.38f),Mathf.Clamp(q.z,-.38f,.38f));
                    Vector3 normal=(q-core).normalized;
                    vertices.Add(core+normal*.12f);normals.Add(normal);uv.Add(new Vector2(ticks[x]+.5f,ticks[y]+.5f));
                }
                for(int y=0;y<5;y++)for(int x=0;x<5;x++){
                    int i=start+y*6+x;indices.Add(i);indices.Add(i+1);indices.Add(i+6);indices.Add(i+1);indices.Add(i+7);indices.Add(i+6);
                }
            }
            roundedFurnitureMesh=new Mesh{name="MiniMarket shared bevel"};
            roundedFurnitureMesh.SetVertices(vertices);roundedFurnitureMesh.SetNormals(normals);roundedFurnitureMesh.SetUVs(0,uv);roundedFurnitureMesh.SetTriangles(indices,0);roundedFurnitureMesh.RecalculateBounds();
            return roundedFurnitureMesh;
        }
        void RoundBox(string name,Vector3 p,Vector3 scale,Color color,Transform parent=null){
            if(parent==null)parent=primaryCapture;
            var obj=new GameObject(name);if(parent!=null)obj.transform.SetParent(parent,false);
            obj.transform.localPosition=p;obj.transform.localScale=scale;
            obj.AddComponent<MeshFilter>().sharedMesh=RoundedFurniture();
            obj.AddComponent<MeshRenderer>().sharedMaterial=FixtureFinish(name,color);
        }
        void NextShelfFront(Vector3 p,Color accent,float depth){
            int id=InteriorShelfProduct(),department=ShelfDepartment(id);
            bool cold=ColdShelf(id),wooden=department==0||department==5;
            Color category=DepartmentTints[department];
            float front=-depth*.5f-.025f;
            Color face=cold?Color.Lerp(ModernCounter,metal,.22f):wooden?ModernOak:Color.Lerp(ModernCounter,category,.18f);
            Color frame=cold?metal:wooden?ModernOak:ModernTrim;
            RoundBox("Raf ön panel",p+new Vector3(0,.37f,front),new Vector3(1.48f,.43f,.075f),face);
            for(int i=-1;i<=1;i+=2)
                RoundBox("Raf ön ahşap çerçeve",p+new Vector3(i*.67f,.37f,front-.035f),new Vector3(.12f,.41f,.035f),frame);
            RoundBox("Raf ürün isim bandı",p+new Vector3(0,.37f,front-.045f),new Vector3(1.52f,.20f,.035f),Color.Lerp(category,ink,.64f));
            // Product names, not a fixed price: the existing live economy remains the source of prices.
            ShelfText(ShelfSignText(ProductName(id)),p+new Vector3(0,.37f,front-.067f),Quaternion.identity,ivory);
        }
        Renderer checkoutScanLight,checkoutTerminalScreen,checkoutStatusLight;
        Transform checkoutReceipt;
        Material checkoutReadyMat,checkoutBusyMat,checkoutScanMat,checkoutApprovedMat;
        float checkoutVisualTime,checkoutVisualDuration;
        int checkoutVisualItems=1;
        int checkoutVisualState=-1;
        static int CheckoutVisualPhase(float remaining,float duration){
            if(remaining<=0f||duration<=0f)return 0;
            return remaining/duration>.45f?1:2;
        }
        static float CheckoutReceiptProgress(float remaining,float duration){
            if(remaining<=0f||duration<=0f)return 0f;
            return Mathf.Clamp01((.45f-remaining/duration)/.25f);
        }
        void ApplyCheckoutVisual(int state){
            if(checkoutVisualState==state)return;
            checkoutVisualState=state;
            if(checkoutScanLight!=null)checkoutScanLight.sharedMaterial=state==1?checkoutScanMat:checkoutReadyMat;
            if(checkoutTerminalScreen!=null)checkoutTerminalScreen.sharedMaterial=state==1?checkoutBusyMat:state==2?checkoutApprovedMat:checkoutReadyMat;
            if(checkoutStatusLight!=null)checkoutStatusLight.sharedMaterial=state==1?checkoutBusyMat:state==2?checkoutApprovedMat:checkoutReadyMat;
            if(checkoutReceipt!=null){
                if(state==1)checkoutReceipt.localPosition=BaseTill+new Vector3(-.44f,1.192f,.43f);
                checkoutReceipt.gameObject.SetActive(state==2);
            }
        }
        void StartCheckoutVisual(bool self,float duration,int items){
            if(self)return;
            checkoutVisualItems=Mathf.Clamp(items,1,MaxBasket);
            checkoutVisualDuration=Mathf.Clamp(duration,.3f,2f);
            checkoutVisualTime=checkoutVisualDuration;
            ApplyCheckoutVisual(1);
        }
        readonly Renderer[] checkoutProgressLamps=new Renderer[4];
        static int CheckoutLitSegments(float remaining,float duration,int state){
            if(state==0||duration<=0)return 0;
            if(state==2)return 4;
            return Mathf.Clamp(Mathf.CeilToInt(Mathf.Clamp01(1f-remaining/duration)*4f),0,4);
        }
        void TickCheckoutVisual(float dt){
            if(checkoutVisualTime<=0f)return;
            checkoutVisualTime=Mathf.Max(0f,checkoutVisualTime-dt);
            int state=CheckoutVisualPhase(checkoutVisualTime,checkoutVisualDuration);
            ApplyCheckoutVisual(state);
            int lit=CheckoutLitSegments(checkoutVisualTime,checkoutVisualDuration,state);
            for(int i=0;i<checkoutProgressLamps.Length;i++)if(checkoutProgressLamps[i]!=null)checkoutProgressLamps[i].sharedMaterial=i<lit?(state==2?checkoutApprovedMat:checkoutBusyMat):checkoutReadyMat;
            if(checkoutScanLight!=null){
                float phase=1f-checkoutVisualTime/Mathf.Max(.001f,checkoutVisualDuration);
                bool scan=state==1&&Mathf.Repeat(phase*checkoutVisualItems*2f,1f)<.62f;
                checkoutScanLight.sharedMaterial=scan?checkoutScanMat:checkoutReadyMat;
                checkoutScanLight.transform.localPosition=BaseTill+new Vector3(-.34f,1.194f,-.17f+(state==1?Mathf.Sin(phase*checkoutVisualItems*6.283185f)*.065f:0f));
            }
            if(state==2&&checkoutReceipt!=null){
                float amount=CheckoutReceiptProgress(checkoutVisualTime,checkoutVisualDuration);
                checkoutReceipt.localPosition=BaseTill+new Vector3(-.44f,1.192f,.43f+amount*.14f);
            }
        }
        void NextCheckout(){
            primaryCapture=tillRoot;
            RoundBox("Kasa kontrast panel",Till+new Vector3(0,.48f,-.79f),new Vector3(1.12f,.30f,.045f),ink);
            checkoutReadyMat=Mat(new Color(.29f,.57f,.50f));checkoutBusyMat=Mat(new Color(.96f,.71f,.27f));
            checkoutScanMat=Mat(new Color(1f,.30f,.24f));checkoutApprovedMat=Mat(new Color(.30f,.90f,.54f));
            checkoutStatusLight=Shape("Kasa durum göstergesi",PrimitiveType.Cube,Till+new Vector3(0,.48f,-.826f),new Vector3(.68f,.055f,.025f),teal).GetComponent<Renderer>();
            RoundBox("Kart terminali",Till+new Vector3(.56f,1.15f,-.30f),new Vector3(.24f,.12f,.36f),ink);
            checkoutTerminalScreen=Shape("Terminal ekran",PrimitiveType.Cube,Till+new Vector3(.56f,1.218f,-.34f),new Vector3(.16f,.025f,.14f),teal).GetComponent<Renderer>();
            for(int i=0;i<3;i++)RoundBox("Terminal tuşu",Till+new Vector3(.50f+i*.06f,1.218f,-.22f),new Vector3(.045f,.025f,.045f),i==2?green:ivory);
            // Existing reader base top is 1.16; keep all details above it.
            Box("Barkod tarayıcı çerçeve",Till+new Vector3(-.34f,1.168f,-.17f),new Vector3(.36f,.016f,.30f),ink);
            Box("Barkod tarayıcı camı",Till+new Vector3(-.34f,1.183f,-.17f),new Vector3(.26f,.012f,.20f),new Color(.28f,.42f,.49f));
            checkoutScanLight=Shape("Tarayıcı ışığı",PrimitiveType.Cube,Till+new Vector3(-.34f,1.194f,-.17f),new Vector3(.21f,.009f,.026f),coral).GetComponent<Renderer>();
            RoundBox("Fiş yazıcı",Till+new Vector3(-.44f,1.137f,.43f),new Vector3(.30f,.082f,.27f),ink);
            Box("Fiş yuvası",Till+new Vector3(-.44f,1.181f,.43f),new Vector3(.21f,.008f,.025f),dark);
            checkoutReceipt=Shape("Satış fişi",PrimitiveType.Cube,Till+new Vector3(-.44f,1.192f,.43f),new Vector3(.19f,.009f,.14f),ivory);
            for(int i=0;i<checkoutProgressLamps.Length;i++){
                checkoutProgressLamps[i]=Shape("Kasa işlem ilerleme",PrimitiveType.Cube,Till+new Vector3(-.21f+i*.14f,.39f,-.827f),new Vector3(.105f,.034f,.018f),teal).GetComponent<Renderer>();
                checkoutProgressLamps[i].sharedMaterial=checkoutReadyMat;
            }
            ApplyCheckoutVisual(0);
            // Decorative checkout trim beneath the counter edge; no change to Till or interaction radius.
            Box("Kasa alt metal profil",Till+new Vector3(0,.28f,-.826f),new Vector3(1.18f,.055f,.025f),metal);
            Box("Kasa terminal ayırıcı",Till+new Vector3(.56f,1.222f,-.255f),new Vector3(.15f,.008f,.012f),ink);
            EndFixtureCapture();
        }
        void NextPerson(string n,Transform r,Color shirt,Color skin){
            if(!premiumRigs.TryGetValue(r,out PremiumRig rig))return;
            Transform head=rig.head;
            bool customer=n=="Müşteri",owner=n=="Oyuncu";
            Color blush=Color.Lerp(skin,coral,.25f);
            for(int side=-1;side<=1;side+=2){
                Shape("Yanak",PrimitiveType.Sphere,new Vector3(side*.205f,-.078f,.274f),new Vector3(.13f,.073f,.038f),blush,head);
                if(!customer){
                    Transform arm=side<0?rig.leftArm:rig.rightArm;
                    if(arm!=null)RoundBox("Üniforma omuz şeridi",new Vector3(0,-.045f,.092f),new Vector3(.15f,.08f,.035f),ivory,arm);
                }
            }
            if(customer){
                Color hair=Color.Lerp(ink,timber,shirt.r*.70f);
                var lockShape=Shape("Saç tutamı",PrimitiveType.Sphere,new Vector3(-.11f,.195f,.15f),new Vector3(.36f,.18f,.31f),hair,head);
                lockShape.localRotation=Quaternion.Euler(0,0,-18);
            }else{
                RoundBox("Şapka amblemi",new Vector3(0,.248f,.32f),new Vector3(.18f,.095f,.035f),ivory,head);
                RoundBox("Şapka amblem çizgisi",new Vector3(0,.248f,.341f),new Vector3(.085f,.042f,.015f),owner?teal:shirt,head);
                if(!owner)RoundBox("Personel önlük",new Vector3(0,.69f,.245f),new Vector3(.37f,.37f,.06f),Color.Lerp(shirt,ink,.38f),r);
            }
        }
        void NextAnimal(int id,Vector3 p){
            if(id==1){
                for(int s=-1;s<=1;s+=2){
                    Shape("Tavuk göz",PrimitiveType.Sphere,p+new Vector3(s*.16f,.89f,.53f),Vector3.one*.065f,ink);
                    Shape("Tavuk kanat",PrimitiveType.Sphere,p+new Vector3(s*.38f,.43f,.02f),new Vector3(.20f,.40f,.54f),ivory);
                    RoundBox("Tavuk ayak",p+new Vector3(s*.15f,.06f,.10f),new Vector3(.18f,.12f,.27f),brass);
                }
                Shape("Tavuk kuyruk",PrimitiveType.Sphere,p+new Vector3(0,.57f,-.46f),new Vector3(.32f,.42f,.38f),ivory);
            }else{
                for(int s=-1;s<=1;s+=2){
                    Shape("İnek kulak",PrimitiveType.Sphere,p+new Vector3(.59f,.88f,s*.28f),new Vector3(.22f,.14f,.32f),dark);
                    Shape("İnek göz",PrimitiveType.Sphere,p+new Vector3(.79f,.80f,s*.225f),Vector3.one*.082f,ink);
                    Shape("İnek boynuz",PrimitiveType.Sphere,p+new Vector3(.57f,1.03f,s*.17f),new Vector3(.12f,.22f,.12f),ivory);
                    Shape("İnek burun deliği",PrimitiveType.Sphere,p+new Vector3(1.075f,.61f,s*.12f),new Vector3(.035f,.055f,.065f),Color.Lerp(coral,ink,.48f));
                }
                Shape("İnek ikinci benek",PrimitiveType.Sphere,p+new Vector3(-.28f,.68f,.34f),new Vector3(.49f,.41f,.24f),dark);
            }
        }
    }
}
