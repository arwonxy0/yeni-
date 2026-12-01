using System.Collections.Generic;
using UnityEngine;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        sealed class PremiumRig {
            public Transform leftLeg,rightLeg,leftArm,rightArm,head;
            public Transform leftKnee,rightKnee,leftElbow,rightElbow,leftAnkle,rightAnkle;
            public Vector3 headOrigin,torsoOrigin;
            public float motionBlend,carryBlend,blinkOffset,idleOffset,blinkPeriod=3.9f;
            public Transform[] clothing;
            public Vector3[] clothingOrigins;
            public bool pushingCart;
            public bool customer,marketBuyer,marketStaff,staffRest,staffWorking;
            public float staffMotion,staffStep,staffLoad,staffVisualEnergy;
            public int staffSlot;
            public float buyerMotion,buyerStep,buyerWait,buyerGlance;
            public int buyerProfile,buyerPhase;
            public float visualTime, idleClock, actionTime, blinkClock,lastBlink=-1f;
            public int actionKind;
            public Transform[] eyes,eyeHighlights;
            public Vector3[] eyeScales,highlightScales;
            public Transform torso;
        }
        readonly Dictionary<Transform,PremiumRig> premiumRigs=new Dictionary<Transform,PremiumRig>();
        bool showManagement=false,focusCamera;
        Color CustomerSkin(){
            switch(Random.Range(0,4)){
                case 0:return new Color(.95f,.77f,.60f);
                case 1:return new Color(.73f,.48f,.31f);
                case 2:return new Color(.51f,.33f,.23f);
                default:return new Color(.88f,.63f,.44f);
            }
        }
        Color CustomerHair(){
            switch(Random.Range(0,4)){
                case 0:return new Color(.20f,.15f,.12f);
                case 1:return new Color(.49f,.31f,.16f);
                case 2:return new Color(.76f,.54f,.24f);
                default:return dark;
            }
        }
        void PremiumPerson(string n,Transform r,Color shirt,Color skin){
            bool customer=n=="Müşteri";
            Transform head=new GameObject("HeadRig").transform;
            head.SetParent(r,false);head.localPosition=new Vector3(0,1.34f,0);
            string[] faceNames={"Kafa","Saç","Göz","Burun","Kulak","Kaş","Gülümseme","Şapka","Şapka siperliği"};
            for(int i=r.childCount-1;i>=0;i--){
                Transform child=r.GetChild(i);
                if(System.Array.IndexOf(faceNames,child.name)>=0)child.SetParent(head,true);
            }
            var rig=new PremiumRig{leftLeg=r.Find("LegL"),rightLeg=r.Find("LegR"),leftArm=r.Find("ArmL"),rightArm=r.Find("ArmR"),head=head,headOrigin=head.localPosition,customer=customer};
            premiumRigs[r]=rig;
            for(int i=-1;i<=1;i+=2){
                Transform arm=i<0?rig.leftArm:rig.rightArm;
                if(arm!=null)Shape("Kol manşeti",PrimitiveType.Cylinder,new Vector3(0,-.25f,0),new Vector3(.215f,.035f,.215f),Color.Lerp(shirt,ivory,.40f),arm);
                Transform leg=i<0?rig.leftLeg:rig.rightLeg;
                if(leg!=null)Shape("Ayakkabı tabanı",PrimitiveType.Sphere,new Vector3(0,-.39f,.06f),new Vector3(.26f,.065f,.39f),ivory,leg);
                Shape("Göz parıltısı",PrimitiveType.Sphere,new Vector3(i*.13f+.013f,.040f,.341f),Vector3.one*.025f,ivory,head);
            }
            if(customer){
                // Basket stays attached to body; item visuals use the same local space.
                Color basket=new Color(.21f,.53f,.78f);
                Box("Sepet taban",new Vector3(0,.59f,.51f),new Vector3(.56f,.07f,.39f),basket,r);
                for(int i=-1;i<=1;i+=2){
                    Box("Sepet kenarı",new Vector3(i*.26f,.72f,.51f),new Vector3(.07f,.25f,.40f),basket,r);
                    Box("Sepet duvar",new Vector3(0,.72f,.51f+i*.17f),new Vector3(.56f,.25f,.06f),basket,r);
                    Box("Sepet sapı",new Vector3(i*.21f,.90f,.51f),new Vector3(.035f,.17f,.035f),ink,r);
                }
                Box("Sepet tutacağı",new Vector3(0,.985f,.51f),new Vector3(.45f,.045f,.055f),ink,r);
            }else{
                Box("Üniforma yaka",new Vector3(0,1.02f,.25f),new Vector3(.30f,.11f,.07f),ivory,r);
                Box("Üniforma cep çizgisi",new Vector3(.19f,.73f,.27f),new Vector3(.13f,.04f,.04f),ivory,r);
            }
        }
        static void Pose(Transform part,float angle,float roll,float weight){
            if(part!=null)part.localRotation=Quaternion.Slerp(part.localRotation,Quaternion.Euler(angle,0,roll),weight);
        }
        void AnimatePremium(Transform r,bool moving,ref float clock,float dt){
            if(!premiumRigs.TryGetValue(r,out PremiumRig rig))return;
            if(rig.marketBuyer){
                // Phase follows actual distance, independent of render quality and frame rate.
                clock=Mathf.Repeat(clock+rig.buyerStep,Mathf.PI*2f);
            }else if(rig.marketStaff){
                clock=Mathf.Repeat(clock+rig.staffStep,Mathf.PI*2f);
            }else if(moving){float rate=r==player?Mathf.Lerp(7f,13f,visualMove):11f;clock=Mathf.Repeat(clock+dt*rate,Mathf.PI*2f);}
            if(r!=player&&r!=lookPreview){
                float interval=graphicsChoice==2?0f:graphicsChoice==1?.033f:.055f;
                if(cam!=null){
                    Vector3 screen=cam.WorldToViewportPoint(r.position+Vector3.up);
                    if(screen.z<=0||screen.x<-.12f||screen.x>1.12f||screen.y<-.12f||screen.y>1.12f)interval=.15f;
                }
                rig.visualTime+=dt;if(rig.visualTime<interval)return;
                dt=rig.visualTime;rig.visualTime=0f;
            }else if(rig.visualTime>0f){dt+=rig.visualTime;rig.visualTime=0f;}
            AnimateCharacter(r,rig,moving,clock,dt);
        }
        void PremiumZone(float start,float end,Color accent){
            BuildWorldZone(start,end,accent);
            BuildUltraZone(start,end);BuildRevolutionZone(start,end,accent);BuildInteriorZone(start,end,accent);
            BuildMarketLightStrips(start,end);
            // Trim lies outside the navigable floor or flush with it.
            Box("Market ön renk şeridi",new Vector3((start+end)*.5f,-.09f,-6.76f),new Vector3(end-start,.12f,.09f),accent);
            Box("Arka duvar üst şeridi",new Vector3((start+end)*.5f,1.43f,6.65f),new Vector3(end-start,.12f,.40f),ivory);
            // Batched, wider storefront glazing. No additional colliders.
            Transform glazing=UltraRoot(start,end,0);
            var frames=new UltraBatch();var glass=new UltraBatch();var sills=new UltraBatch();var shine=new UltraBatch();var wallBase=new UltraBatch();
            // The rear facade stays open above the cutaway wall. These are stylized opaque glass panels.
            UltraBox(wallBase,new Vector3((start+end)*.5f,.19f,6.43f),new Vector3(end-start-.10f,.30f,.065f));
            for(float center=start+1.6f;center<end-1.1f;center+=3.1f){
                UltraBox(frames,new Vector3(center,.85f,6.46f),new Vector3(2.48f,.88f,.07f));
                UltraBox(glass,new Vector3(center,.85f,6.40f),new Vector3(2.32f,.72f,.035f));
                for(int side=-1;side<=1;side+=2)
                    UltraBox(frames,new Vector3(center+side*.39f,.85f,6.365f),new Vector3(.045f,.72f,.035f));
                UltraBox(frames,new Vector3(center,1.02f,6.365f),new Vector3(2.32f,.035f,.035f));
                UltraBox(sills,new Vector3(center,.40f,6.37f),new Vector3(2.56f,.085f,.16f));
                UltraBox(shine,new Vector3(center-.77f,1.10f,6.355f),new Vector3(.34f,.038f,.014f));
                UltraBox(shine,new Vector3(center-.77f,1.03f,6.355f),new Vector3(.20f,.026f,.014f));
            }
            UltraRenderer(glazing,"Modern vitrin profili",frames,ModernTrim);
            UltraRenderer(glazing,"Modern vitrin camı",glass,new Color(.48f,.68f,.70f));
            UltraRenderer(glazing,"Modern vitrin denizliği",sills,ModernCounter);
            UltraRenderer(glazing,"Vitrin yansıma detayları",shine,new Color(.78f,.87f,.85f));
            UltraRenderer(glazing,"Arka duvar ahşap alt paneli",wallBase,ModernOak);
            // Floor guidance is batched in BuildInteriorZone; no duplicate center markers.
        }
        void UpdateFocusCamera(float dt){
            if(!focusCamera||cam==null||player==null)return;
            float maxX=MarketMaxX;
            Vector3 center=new Vector3(Mathf.Clamp(player.position.x,-6.55f,maxX),0,Mathf.Clamp(player.position.z,-5.5f,5.5f));
            Vector3 offset=VisualFollowOffset();
            float blend=1f-Mathf.Exp(-dt*5f);
            cam.transform.position=Vector3.Lerp(cam.transform.position,center+offset,blend);
            cam.transform.rotation=Quaternion.Slerp(cam.transform.rotation,Quaternion.LookRotation(-offset),blend);
            cam.orthographicSize=Mathf.Lerp(cam.orthographicSize,VisualFollowSize()+(graphicsChoice>0?visualMove*.40f:0f),blend);
        }
        void PremiumGUI(float w,float h){
            float left=w*.5f-240;
            if(PremiumNav(new Rect(left,14,116,46),VisualCameraLabel(),focusCamera))CycleVisualCamera();
            if(PremiumNav(new Rect(left+122,14,116,46),"Yönetim",showManagement)){showManagement=!showManagement;businessPanel=false;}
            if(PremiumNav(new Rect(left+244,14,116,46),"İşletme",businessPanel)){businessPanel=!businessPanel;if(businessPanel){businessHome=true;showManagement=false;dragging=false;touchId=-1;stick=Vector2.zero;}}
            if(PremiumNav(new Rect(left+366,14,114,46),"Duraklat",false))OpenPause();
        }
    }
}
