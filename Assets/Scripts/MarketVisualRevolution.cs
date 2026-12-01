using UnityEngine;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        int followDistance;
        static readonly string[] CameraNames={"YAKIN","ORTA","BÖLGE","YÜKSEK"};
        static readonly Color RevolutionGraphite=new Color(.13f,.19f,.22f);
        static readonly Color RevolutionWhite=new Color(.93f,.95f,.91f);
        void BuildRevolutionZone(float start,float end,Color accent){
            // Two shared batches per quality tier, outside the playable footprint.
            Transform standard=UltraRoot(start,end,1),high=UltraRoot(start,end,2);
            var frame=new UltraBatch();var lights=new UltraBatch();var fine=new UltraBatch();var color=new UltraBatch();
            float mid=(start+end)*.5f,width=end-start;
            UltraBox(frame,new Vector3(mid,1.58f,6.65f),new Vector3(width-.08f,.16f,.48f));
            UltraBox(lights,new Vector3(mid,1.50f,6.38f),new Vector3(width-.20f,.055f,.065f));
            UltraBox(frame,new Vector3(mid,-.24f,-6.86f),new Vector3(width-.10f,.13f,.10f));
            UltraBox(color,new Vector3(mid,-.17f,-6.92f),new Vector3(width-.12f,.045f,.035f));
            // Window mullions and sills are built once by PremiumZone.
            for(float x=start+1.5f;x<end-1f;x+=3.5f){
                UltraBox(color,new Vector3(x,.026f,-5.85f),new Vector3(1.15f,.012f,.10f));
                UltraBox(fine,new Vector3(x,-.275f,-7.77f),new Vector3(1.35f,.012f,.07f));
            }
            UltraRenderer(standard,"Modern cephe profili",frame,RevolutionGraphite);
            UltraRenderer(standard,"Aydınlatma şeritleri",lights,RevolutionWhite);
            UltraRenderer(high,"İnce cephe detayları",fine,RevolutionWhite);
            UltraRenderer(high,"Reyon renk kodları",color,Color.Lerp(accent,ivory,.27f));
        }
        void RevolutionShelf(Vector3 p,Color accent,float depth){
            // Attached to the current movable shelf capture root.
            float front=-depth*.5f-.12f;
            Box("Modern raf ışık şeridi",p+new Vector3(0,.70f,front),new Vector3(1.50f,.035f,.025f),RevolutionWhite);
            Box("Raf altı metal bant",p+new Vector3(0,.19f,front),new Vector3(1.54f,.055f,.035f),UltraMetal);
            Box("Raf marka bandı",p+new Vector3(0,.59f,front-.025f),new Vector3(1.33f,.045f,.025f),Color.Lerp(accent,ivory,.35f));
            for(int side=-1;side<=1;side+=2)
                Box("Modern raf metal profili",p+new Vector3(side*.81f,.46f,front+.03f),new Vector3(.045f,.48f,.05f),RevolutionGraphite);
        }
        void RevolutionPerson(string n,Transform r,Color shirt){
            if(!premiumRigs.TryGetValue(r,out PremiumRig rig))return;
            Color trim=Color.Lerp(shirt,ink,.45f);
            for(int i=-1;i<=1;i+=2){
                Transform leg=i<0?rig.leftLeg:rig.rightLeg;
                if(leg!=null)Box("Ayakkabı renk şeridi",new Vector3(0,-.335f,.235f),new Vector3(.16f,.035f,.035f),RevolutionWhite,leg);
            }
            if(n!="Müşteri"){
                for(int i=-1;i<=1;i+=2){
                    Transform arm=i<0?rig.leftArm:rig.rightArm;
                    if(arm!=null)Box("Personel manşet şeridi",new Vector3(0,-.22f,.103f),new Vector3(.14f,.035f,.023f),trim,arm);
                }
            }
        }
        void CycleVisualCamera(){
            focusCamera=true;
            followDistance=(followDistance+1)%CameraNames.Length;
            message=followDistance==0?"Yakın takip kamerası":followDistance==1?"Orta mesafe takip kamerası":followDistance==2?"Bölge görünümü":"Yüksek açı market görünümü";
        }
        string VisualCameraLabel()=>CameraNames[Mathf.Clamp(followDistance,0,CameraNames.Length-1)];
        Vector3 VisualFollowOffset()=>followDistance==3?new Vector3(7,40,-16):new Vector3(7,18,-16);
        static float CameraSizeForAspect(int mode,float aspect){
            float size=mode==0?6.2f:mode==1?8.3f:mode==2?11.2f:9.6f;
            return Mathf.Max(size,size*1.35f/Mathf.Max(.65f,aspect));
        }
        float VisualFollowSize()=>CameraSizeForAspect(followDistance,cam.aspect);
    }
}
