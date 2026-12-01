using UnityEngine;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        readonly Color ivory = new Color(.97f,.95f,.88f);
        readonly Color ink = new Color(.12f,.25f,.31f);
        readonly Color brass = new Color(.98f,.69f,.22f);
        readonly Color metal = new Color(.65f,.75f,.77f);
        readonly Color timber = new Color(.73f,.47f,.25f);

        // Pure decoration: all shapes use the existing non-colliding helper.
        void ShelfDetails(Vector3 p, Color accent, float depth)
        {
            int id=InteriorShelfProduct(),department=ShelfDepartment(id);
            Color category=DepartmentTints[department];
            Color rim=ColdShelf(id)?metal:department==0||department==5?ModernOak:ModernTrim;
            NextShelfFront(p,category,depth);BuildInteriorShelf(p,category,depth);
            for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2)
                Box("Raf ayağı",p+new Vector3(x*.69f,.10f,z*(depth*.5f-.12f)),new Vector3(.13f,.19f,.13f),ink);
            Box("Raf alt pervaz",p+new Vector3(0,.15f,-depth*.5f-.015f),new Vector3(1.63f,.12f,.07f),ink);
            ShelfColorBox(id,"Fiyat rayı",p+new Vector3(0,.80f,-depth*.5f-.06f),new Vector3(1.79f,.13f,.065f),category);
            // One coherent price-strip detail instead of three competing mini package labels.
            Transform strip=new GameObject("Raf etiket şeridi").transform;
            if(primaryCapture!=null)strip.SetParent(primaryCapture,false);
            strip.localPosition=p;
            var labels=new UltraBatch();var lines=new UltraBatch();
            for(int i=0;i<3;i++){
                UltraBox(labels,new Vector3((i-1)*.52f,.80f,-depth*.5f-.099f),new Vector3(.29f,.095f,.025f));
                UltraBox(lines,new Vector3((i-1)*.52f,.80f,-depth*.5f-.115f),new Vector3(.12f,.015f,.012f));
            }
            UltraRenderer(strip,"Raf etiketleri",labels,ivory);
            UltraRenderer(strip,"Etiket detayları",lines,ink);
            var markers=new UltraBatch();var edges=new UltraBatch();
            for(int i=0;i<3;i++){
                float xx=(i-1)*.52f;
                UltraBox(markers,new Vector3(xx-.112f,.80f,-depth*.5f-.118f),new Vector3(.035f,.067f,.014f));
                for(int j=0;j<4;j++)UltraBox(edges,new Vector3(xx+.040f+j*.018f,.779f,-depth*.5f-.118f),new Vector3(.009f,.023f,.013f));
            }
            UltraRenderer(strip,"Kategori etiketleri",markers,category);
            // Reuse the two label batches for inset rails and legible contrasting detail.
            UltraRenderer(strip,"Etiket barkodları",edges,ink);
            var trim=new UltraBatch();var fittings=new UltraBatch();
            for(int side=-1;side<=1;side+=2){
                UltraBox(trim,new Vector3(side*.82f,.81f,0),new Vector3(.045f,.055f,depth-.08f));
                UltraBox(trim,new Vector3(side*.76f,.22f,-depth*.5f+.025f),new Vector3(.085f,.035f,.055f));
                UltraBox(fittings,new Vector3(side*.72f,.24f,depth*.5f-.09f),new Vector3(.12f,.09f,.12f));
            }
            UltraBox(trim,new Vector3(0,.82f,-depth*.5f+.04f),new Vector3(1.59f,.025f,.045f));
            for(int i=0;i<5;i++)UltraBox(fittings,new Vector3((i-2)*.22f,.18f,-depth*.5f-.021f),new Vector3(.095f,.035f,.012f));
            UltraRenderer(strip,"Raf metal bağlantıları",trim,Color.Lerp(rim,ivory,.27f));
            UltraRenderer(strip,"Raf havalandırma detayları",fittings,ink);
            for(int i=-1;i<=1;i+=2){
                Box("Raf köşe profili",p+new Vector3(i*.86f,.49f,-depth*.5f+.04f),new Vector3(.075f,.57f,.075f),rim);
                Box("Sepet kenarı",p+new Vector3(i*.90f,.94f,0),new Vector3(.07f,.15f,depth),rim);
            }
        }
        void WallDetails(float start, float end)
        {
            // Continuous skirting replaces the repeated decorative wall strips.
            Box("Duvar alt çıta",new Vector3((start+end)*.5f,.12f,6.43f),new Vector3(end-start-.12f,.10f,.055f),ivory);
            Box("Ön platform çizgisi",new Vector3((start+end)*.5f,-.21f,-6.78f),new Vector3(end-start,.13f,.11f),brass);
        }
        void BaseVisuals()
        {
            WallDetails(-7,7);
            CaptureFixture(0,false);ShelfDetails(Shelf,teal,1.15f);EndFixtureCapture();
            primaryCapture=tillRoot;
            Box("Kasa ayaklığı",Till+Vector3.up*.085f,new Vector3(1.45f,.17f,1.35f),ink);
            Box("Kasa çekmecesi",Till+new Vector3(0,.66f,-.79f),new Vector3(1.05f,.24f,.08f),ink);
            Box("Çekmece kolu",Till+new Vector3(0,.66f,-.85f),new Vector3(.25f,.055f,.05f),metal);
            Box("Kasa ödeme ekranı",Till+new Vector3(.53f,1.30f,-.38f),new Vector3(.28f,.38f,.12f),ink);
            Box("Ödeme ekran yüzü",Till+new Vector3(.53f,1.35f,-.45f),new Vector3(.20f,.22f,.025f),teal);
            EndFixtureCapture();
            for(int i=-1;i<=1;i+=2){
                Box("Giriş direk başlığı",new Vector3(i*1.55f,1.47f,-6.2f),new Vector3(.40f,.13f,.40f),brass,entranceRoot);
                Box("Giriş direk tabanı",new Vector3(i*1.55f,.08f,-6.2f),new Vector3(.43f,.16f,.43f),ink,entranceRoot);
            }
            // Low-height decorative trim follows the movable farm.
            CaptureFixture(0,true);
            for(int i=0;i<6;i++){
                Vector3 p=Farm+new Vector3((i%3-1)*.65f,.40f,(i/3-.5f)*.75f);
                Shape("Fide toprağı",PrimitiveType.Cylinder,p,new Vector3(.48f,.055f,.48f),new Color(.31f,.20f,.13f));
                for(int j=0;j<2;j++){
                    var leaf=Shape("Fide yaprağı",PrimitiveType.Sphere,p+new Vector3(j==0?-.19f:.19f,.15f,0),new Vector3(.31f,.085f,.19f),green);
                    leaf.rotation=Quaternion.Euler(0,j==0?35:-35,j==0?18:-18);
                }
            }
            EndFixtureCapture();
        }
        void ExpansionVisuals()
        {
            WallDetails(7,14);
            CaptureFixture(1,false);ShelfDetails(ExtraShelf(1),brass,1.35f);
            CaptureFixture(2,false);ShelfDetails(ExtraShelf(2),new Color(.28f,.57f,.87f),1.35f);EndFixtureCapture();
            for(int id=1;id<=2;id++){
                CaptureFixture(id,true);
                Vector3 p=SourcePos(id); Color c=id==1?timber:metal;
                for(int x=-1;x<=1;x+=2){
                    Box("Üretim köşe direği",p+new Vector3(x*.99f,.53f,.91f),new Vector3(.11f,.63f,.11f),c);
                    Box("Üretim yan kenarı",p+new Vector3(x*1.01f,.43f,.26f),new Vector3(.10f,.18f,1.42f),c);
                }
                Box("Üretim arka kenarı",p+new Vector3(0,.56f,.92f),new Vector3(2,.16f,.11f),c);EndFixtureCapture();
            }
        }
        void ProductionVisuals()
        {
            WallDetails(14,21);
            for(int id=3;id<=4;id++){
                Vector3 p=SourcePos(id);Color accent=id==3?brass:new Color(.89f,.43f,.24f);
                CaptureFixture(id,false);ShelfDetails(ExtraShelf(id),accent,1.35f);CaptureFixture(id,true);
                for(int x=-1;x<=1;x+=2){
                    Box("Makine profil",p+new Vector3(x*1.06f,.55f,-.94f),new Vector3(.11f,.87f,.11f),metal);
                    Box("Makine kaidesi",p+new Vector3(x*.79f,.065f,0),new Vector3(.24f,.13f,1.56f),ink);
                }
                for(int j=0;j<4;j++)Box("Havalandırma",p+new Vector3(-.72f+j*.14f,.22f,-.92f),new Vector3(.065f,.21f,.04f),metal);
                Shape("Baca kapağı",PrimitiveType.Cylinder,p+new Vector3(.62f,1.61f,.22f),new Vector3(.58f,.065f,.58f),metal);
                Box("Makine tutacağı",p+new Vector3(.33f,.43f,-1.01f),new Vector3(.30f,.065f,.07f),metal);
                if(id==4) Box("Fırın camı",p+new Vector3(.12f,.33f,-.99f),new Vector3(.72f,.28f,.045f),new Color(.44f,.24f,.13f));EndFixtureCapture();
            }
        }
        void PolishSupplyFront(Vector3 p,Color accent,float depth,float height){
            // Trim follows the same fixture root as the source, without affecting stock positions.
            float front=-depth*.5f-.035f;
            Box("Tedarik alt metal bant",p+new Vector3(0,.12f,front),new Vector3(1.58f,.07f,.035f),metal);
            Box("Tedarik kontrol şeridi",p+new Vector3(0,height,front-.025f),new Vector3(1.22f,.055f,.025f),Color.Lerp(accent,ivory,.40f));
            Transform detail=new GameObject("Makine servis detayları").transform;
            if(primaryCapture!=null)detail.SetParent(primaryCapture,false);
            detail.localPosition=p;
            var vents=new UltraBatch();var screws=new UltraBatch();
            for(int i=0;i<7;i++)UltraBox(vents,new Vector3((i-3)*.10f,.23f,front-.022f),new Vector3(.055f,.055f,.016f));
            for(int side=-1;side<=1;side+=2){
                UltraBox(screws,new Vector3(side*.72f,.18f,front-.026f),new Vector3(.055f,.055f,.020f));
                UltraBox(screws,new Vector3(side*.65f,height,front-.045f),new Vector3(.035f,.035f,.020f));
            }
            UltraRenderer(detail,"Makine havalandırma ızgarası",vents,ink);
            UltraRenderer(detail,"Makine montaj detayları",screws,metal);
        }
        void PersonVisuals(string n, Transform r, Color shirt, Color skin)
        {
            Shape("Burun",PrimitiveType.Sphere,new Vector3(0,1.29f,.34f),new Vector3(.115f,.10f,.11f),skin,r);
            for(int side=-1;side<=1;side+=2){
                Shape("Kulak",PrimitiveType.Sphere,new Vector3(side*.35f,1.32f,0),new Vector3(.12f,.17f,.13f),skin,r);
                Box("Kaş",new Vector3(side*.13f,1.435f,.305f),new Vector3(.10f,.025f,.035f),ink,r);
            }
            Shape("Gülümseme",PrimitiveType.Sphere,new Vector3(0,1.22f,.315f),new Vector3(.13f,.035f,.04f),new Color(.48f,.25f,.22f),r);
            Box("Kemer",new Vector3(0,.48f,0),new Vector3(.43f,.09f,.35f),ink,r);
            if(n!="Müşteri"){
                Shape("Şapka",PrimitiveType.Cylinder,new Vector3(0,1.59f,-.015f),new Vector3(.67f,.10f,.67f),shirt,r);
                Shape("Şapka siperliği",PrimitiveType.Sphere,new Vector3(0,1.53f,.29f),new Vector3(.54f,.075f,.37f),shirt,r);
                Box("İsim rozeti",new Vector3(.18f,.89f,.23f),new Vector3(.14f,.085f,.045f),ivory,r);
            }
        }
        void LightingVisuals(Light sun)
        {
            cam.backgroundColor=new Color(.64f,.82f,.83f);
            RenderSettings.ambientLight=new Color(.58f,.61f,.65f);
            sun.color=new Color(1f,.98f,.94f);sun.intensity=.72f;sun.shadowStrength=.52f;
            // One main shadow-casting light, no additional realtime lights.
        }
    }
}
