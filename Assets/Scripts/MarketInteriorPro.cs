using UnityEngine;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        const int SelfCheckoutCost=450,StaffRoomCost=300;
        bool selfCheckoutOwned,staffRoomOwned;
        int selfCheckoutSales;
        Transform selfCheckoutRoot,staffRoomRoot;
        Renderer selfCheckoutLight,selfCheckoutScreen;
        float selfScanTimer;
        void LoadInterior(){
            selfCheckoutOwned=PlayerPrefs.GetInt("MM.selfCheckoutOwned",0)==1;
            staffRoomOwned=PlayerPrefs.GetInt("MM.staffRoomOwned",0)==1;
            selfCheckoutSales=Mathf.Max(0,PlayerPrefs.GetInt("MM.selfCheckoutSales",0));
        }
        void SaveInterior(){
            PlayerPrefs.SetInt("MM.selfCheckoutOwned",selfCheckoutOwned?1:0);
            PlayerPrefs.SetInt("MM.staffRoomOwned",staffRoomOwned?1:0);
            PlayerPrefs.SetInt("MM.selfCheckoutSales",selfCheckoutSales);
        }
        int InteriorUtilities()=>(selfCheckoutOwned?3:0)+(staffRoomOwned?2:0);
        float StaffRoomRecovery()=>staffRoomOwned?19f:14f;
        bool UseSelfCheckout(Customer b){
            if(!selfCheckoutOwned)return false;
            bool manual=Vector3.Distance(player.position,Till)<2f&&actionTimer<=0;
            return !manual&&(!cashierHired||StaffResting(3)||b.basketCount<=3);
        }
        bool CashierAvailable=>cashierHired&&!StaffResting(3);
        static bool CheckoutAvailable(bool self,bool cashierReady,bool manual)=>self||cashierReady||manual;
        bool CanServeCheckout(Customer b)=>CheckoutAvailable(UseSelfCheckout(b),CashierAvailable,Vector3.Distance(player.position,Till)<2f&&actionTimer<=0);
        void RegisterSelfCheckout(){
            selfCheckoutSales++;selfScanTimer=.65f;
            if(selfCheckoutLight!=null)selfCheckoutLight.sharedMaterial=Mat(brass);
            if(selfCheckoutScreen!=null)selfCheckoutScreen.sharedMaterial=Mat(green);
        }
        void TickInterior(float dt){
            if(selfScanTimer<=0)return;
            selfScanTimer=Mathf.Max(0,selfScanTimer-dt);
            if(selfScanTimer<=0){
                if(selfCheckoutLight!=null)selfCheckoutLight.sharedMaterial=Mat(green);
                if(selfCheckoutScreen!=null)selfCheckoutScreen.sharedMaterial=Mat(new Color(.31f,.79f,.69f));
            }
        }
        void BuildInteriorFacilities(){
            if(selfCheckoutOwned&&selfCheckoutRoot==null){
                // Retrofit within the existing checkout footprint: no new collision or queue reservation.
                selfCheckoutRoot=Root("Otomatik kasa",Vector3.zero);
                selfCheckoutRoot.SetParent(tillRoot,false);selfCheckoutRoot.localPosition=BaseTill+new Vector3(.66f,0,.42f);
                RoundBox("Otomatik kasa gövde",new Vector3(0,.64f,0),new Vector3(.45f,1.28f,.42f),ink,selfCheckoutRoot);
                RoundBox("Otomatik kasa ekran",new Vector3(.05f,1.30f,0),new Vector3(.21f,.37f,.37f),metal,selfCheckoutRoot);
                selfCheckoutScreen=Shape("Otomatik kasa ekran yüzü",PrimitiveType.Cube,new Vector3(.17f,1.30f,0),new Vector3(.025f,.27f,.27f),new Color(.31f,.79f,.69f),selfCheckoutRoot).GetComponent<Renderer>();
                Box("Otomatik kasa tarayıcı",new Vector3(.04f,1.08f,-.21f),new Vector3(.25f,.055f,.19f),dark,selfCheckoutRoot);
                selfCheckoutLight=Shape("Otomatik kasa durum ışığı",PrimitiveType.Cube,new Vector3(0,1.53f,0),new Vector3(.18f,.085f,.18f),green,selfCheckoutRoot).GetComponent<Renderer>();
            }
            if(staffRoomOwned&&staffRoomRoot==null){
                // A visual side annex, outside all existing playable bounds. No NPC teleport.
                staffRoomRoot=Root("Personel dinlenme odası",BaseStaffRoom+Vector3.down*.32f);
                Box("Oda platform",new Vector3(0,-.14f,0),new Vector3(3.2f,.24f,4.2f),ink,staffRoomRoot);
                Box("Oda zemin",new Vector3(0,0,0),new Vector3(3.02f,.06f,4.02f),ivory,staffRoomRoot);
                Box("Oda arka duvar",new Vector3(0,.72f,2),new Vector3(3.15f,1.44f,.13f),teal,staffRoomRoot);
                Box("Oda yan duvar",new Vector3(-1.54f,.72f,0),new Vector3(.13f,1.44f,4.02f),teal,staffRoomRoot);
                RoundBox("Dinlenme koltuğu",new Vector3(-.72f,.28f,.70f),new Vector3(.85f,.55f,1.72f),new Color(.25f,.60f,.53f),staffRoomRoot);
                RoundBox("Koltuk arka",new Vector3(-1.14f,.60f,.70f),new Vector3(.22f,.60f,1.72f),teal,staffRoomRoot);
                RoundBox("Mola masası",new Vector3(.36f,.42f,.55f),new Vector3(.72f,.13f,1.12f),timber,staffRoomRoot);
                Box("Mola masa ayağı",new Vector3(.36f,.20f,.55f),new Vector3(.14f,.42f,.14f),ink,staffRoomRoot);
                for(int i=0;i<2;i++){
                    RoundBox("Personel dolabı",new Vector3(-.85f+i*.95f,.65f,-1.47f),new Vector3(.80f,1.3f,.62f),metal,staffRoomRoot);
                    Box("Dolap kulbu",new Vector3(-.68f+i*.95f,.76f,-1.12f),new Vector3(.055f,.22f,.035f),ink,staffRoomRoot);
                }
                RoundBox("Su sebili",new Vector3(1.02f,.50f,1.45f),new Vector3(.45f,1f,.45f),metal,staffRoomRoot);
                Shape("Su şişesi",PrimitiveType.Cylinder,new Vector3(1.02f,1.18f,1.45f),new Vector3(.32f,.18f,.32f),new Color(.49f,.73f,.86f),staffRoomRoot);
            }
        }
        int InteriorShelfProduct(){
            if(primaryCapture==null)return 0;
            for(int id=1;id<ProductCount;id++)if(primaryShelves[id]==primaryCapture)return id;
            return 0;
        }
        bool ColdShelf(int id)=>id==2||id==3||id==10||id==11||id==14||id>=30&&id<45;
        static string ShelfSignText(string value)=>value.ToUpperInvariant().Replace('İ','I').Replace('ı','I').Replace('Ü','U').Replace('Ö','O').Replace('Ş','S').Replace('Ç','C').Replace('Ğ','G');
        // Category indices are presentation only: existing product IDs, capacity and prices remain unchanged.
        static int ShelfDepartment(int id){
            if(id==0||id>=5&&id<=7||id>=15&&id<=19)return 0;
            if(id==1||id==2||id==3||id==10||id==11)return 1;
            if(id>=30&&id<35)return 2;
            if(id>=35&&id<40)return 3;
            if(id>=40&&id<45)return 4;
            if(id==4||id>=45&&id<50)return 5;
            if(id>=50&&id<55)return 7;
            if(id>=25&&id<30||id>=55)return 8;
            return 6;
        }
        static readonly string[] DepartmentHeaders={"MANAV","SUT","KASAP","BALIK","DONMUS","FIRIN","GIDA","TEKNO","EV"};
        static readonly Color[] DepartmentTints={
            new Color(.22f,.52f,.30f),new Color(.25f,.48f,.65f),new Color(.64f,.20f,.25f),
            new Color(.19f,.43f,.57f),new Color(.26f,.49f,.69f),new Color(.56f,.32f,.16f),
            new Color(.56f,.43f,.23f),new Color(.25f,.32f,.52f),new Color(.37f,.46f,.40f)
        };
        readonly System.Collections.Generic.Dictionary<string,Mesh> departmentMeshes=new System.Collections.Generic.Dictionary<string,Mesh>();
        Mesh ShelfTextMesh(string title){
            if(departmentMeshes.TryGetValue(title,out Mesh cached))return cached;
            var v=new System.Collections.Generic.List<Vector3>();
            var n=new System.Collections.Generic.List<Vector3>();
            var t=new System.Collections.Generic.List<int>();
            float unit=Mathf.Min(.021f,1.42f/(title.Length*6-1));
            float left=-(title.Length*6-2)*unit*.5f;
            for(int j=0;j<title.Length;j++){
                if(!WorldGlyphs.TryGetValue(title[j],out string[] rows))continue;
                for(int y=0;y<7;y++)for(int x=0;x<5;x++){
                    if(rows[y][x]!='1')continue;
                    float a=left+(j*6+x)*unit,b=(3-y)*unit,h=unit*.48f;
                    int k=v.Count;
                    v.Add(new Vector3(a-h,b-h,0));v.Add(new Vector3(a-h,b+h,0));
                    v.Add(new Vector3(a+h,b+h,0));v.Add(new Vector3(a+h,b-h,0));
                    for(int q=0;q<4;q++)n.Add(Vector3.back);
                    t.Add(k);t.Add(k+1);t.Add(k+2);t.Add(k);t.Add(k+2);t.Add(k+3);
                }
            }
            var mesh=new Mesh{name="Reyon kategori "+title};mesh.SetVertices(v);mesh.SetNormals(n);mesh.SetTriangles(t,0);mesh.RecalculateBounds();
            mesh.UploadMeshData(true);worldSignMeshes.Add(mesh);departmentMeshes.Add(title,mesh);return mesh;
        }
        void DepartmentSign(int department,Vector3 position)=>ShelfText(DepartmentHeaders[department],position,Quaternion.identity,ivory);
        void ShelfText(string title,Vector3 position,Quaternion rotation,Color color){
            Transform root=new GameObject("Reyon yazısı "+title).transform;
            if(primaryCapture!=null)root.SetParent(primaryCapture,false);
            root.localPosition=position;root.localRotation=rotation;
            root.gameObject.AddComponent<MeshFilter>().sharedMesh=ShelfTextMesh(title);
            var renderer=root.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=Mat(color);
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        void DepartmentFixture(int department,Vector3 p,float depth,bool cold){
            // Only within the existing front/rear trim; product cells and aisle footprint remain untouched.
            Transform root=new GameObject("Reyon yüzey detayları").transform;
            if(primaryCapture!=null)root.SetParent(primaryCapture,false);
            root.localPosition=p;
            var details=new UltraBatch();var accent=new UltraBatch();
            float front=-depth*.5f-.075f;
            if(cold){
                for(int j=0;j<7;j++)UltraBox(details,new Vector3((j-3)*.18f,.33f,front),new Vector3(.105f,.025f,.012f));
                UltraBox(accent,new Vector3(.65f,.50f,front),new Vector3(.11f,.07f,.018f));
                UltraBox(accent,new Vector3(-.65f,.50f,front),new Vector3(.11f,.07f,.018f));
            }else if(department==0||department==5){
                for(int j=0;j<3;j++)UltraBox(details,new Vector3(0,.27f+j*.10f,front),new Vector3(1.20f,.025f,.018f));
                for(int side=-1;side<=1;side+=2)UltraBox(accent,new Vector3(side*.65f,.38f,front),new Vector3(.065f,.29f,.02f));
            }else{
                UltraBox(details,new Vector3(0,.28f,front),new Vector3(1.24f,.045f,.025f));
                for(int side=-1;side<=1;side+=2)UltraBox(accent,new Vector3(side*.62f,.42f,front),new Vector3(.12f,.09f,.02f));
            }
            UltraRenderer(root,"Reyon servis detayları",details,cold?ink:Color.Lerp(DepartmentTints[department],ink,.32f));
            UltraRenderer(root,"Reyon kategori vurgusu",accent,cold?new Color(.38f,.84f,.72f):Color.Lerp(DepartmentTints[department],ivory,.44f));
        }
        void BuildInteriorShelf(Vector3 p,Color accent,float depth){
            int id=InteriorShelfProduct();bool cold=ColdShelf(id);int department=ShelfDepartment(id);
            Color category=DepartmentTints[department];
            Color frame=cold?new Color(.45f,.59f,.64f):ModernTrim;
            float rear=depth*.5f-.065f;
            // All variants retain the same footprint and eight stock slots.
            // New pieces stay at the perimeter or above/behind the displayed goods.
            if(department==0){
                // Open produce crate: low rear rail and natural oak corners.
                Box("Manav arka ahşap ray",p+new Vector3(0,1.18f,rear),new Vector3(1.76f,.19f,.065f),ModernOak);
                for(int side=-1;side<=1;side+=2)
                    Box("Manav köşe dikmesi",p+new Vector3(side*.87f,1.05f,rear),new Vector3(.075f,.46f,.09f),ModernOak);
                ShelfColorBox(id,"Manav kategori bandı",p+new Vector3(0,1.36f,rear),new Vector3(1.76f,.20f,.075f),category);
                DepartmentSign(department,p+new Vector3(0,1.36f,rear-.053f));
            }else if(department>=2&&department<=4){
                // Open low refrigerated counter: meat, fish and frozen packages stay visible.
                Box("Soğuk vitrin arka panel",p+new Vector3(0,1.12f,rear),new Vector3(1.73f,.48f,.075f),new Color(.72f,.81f,.82f));
                for(int side=-1;side<=1;side+=2)
                    Box("Soğuk vitrin yan çerçeve",p+new Vector3(side*.87f,1.03f,0),new Vector3(.075f,.30f,depth-.12f),frame);
                ShelfColorBox(id,"Soğuk vitrin kategori bandı",p+new Vector3(0,1.44f,rear),new Vector3(1.80f,.23f,.09f),category);
                DepartmentSign(department,p+new Vector3(0,1.44f,rear-.057f));
                Box("Soğuk vitrin ışık rayı",p+new Vector3(0,1.27f,rear-.06f),new Vector3(1.60f,.045f,.055f),ivory);
            }else if(cold){
                // Open-front refrigerated cabinet with pale interior and blue trim.
                Box("Soğutucu arka panel",p+new Vector3(0,1.25f,rear),new Vector3(1.70f,.90f,.065f),new Color(.73f,.84f,.87f));
                for(int side=-1;side<=1;side+=2)
                    Box("Soğutucu yan panel",p+new Vector3(side*.88f,1.24f,.08f),new Vector3(.065f,.80f,depth-.20f),frame);
                // Keep the stock visible from the overhead camera. A narrow rear cap replaces the full roof.
                Box("Soğutucu arka tavan şeridi",p+new Vector3(0,1.74f,rear-.085f),new Vector3(1.83f,.09f,.23f),ModernCounter);
                ShelfColorBox(id,"Soğutucu başlık",p+new Vector3(0,1.76f,rear),new Vector3(1.82f,.24f,.12f),category);
                DepartmentSign(department,p+new Vector3(0,1.76f,rear-.075f));
                Box("Soğutucu üst ışığı",p+new Vector3(0,1.64f,rear-.10f),new Vector3(1.58f,.04f,.07f),ivory);
            }else if(department==5){
                // Bakery: timber frame and raised backboard, without covering bread.
                Box("Fırın ahşap arkalık",p+new Vector3(0,1.28f,rear),new Vector3(1.77f,.61f,.07f),ModernOak);
                for(int side=-1;side<=1;side+=2)
                    Box("Fırın dikmesi",p+new Vector3(side*.86f,1.28f,rear-.025f),new Vector3(.08f,.75f,.08f),ModernTrim);
                ShelfColorBox(id,"Fırın başlığı",p+new Vector3(0,1.65f,rear),new Vector3(1.82f,.25f,.10f),category);
                DepartmentSign(department,p+new Vector3(0,1.65f,rear-.065f));
            }else{
                // Packaged goods gondola: upright central back and upper rail.
                Box("Gondol arkalığı",p+new Vector3(0,1.27f,rear),new Vector3(1.76f,.79f,.065f),ModernCounter);
                for(int side=-1;side<=1;side+=2)
                    Box("Gondol metal dikmesi",p+new Vector3(side*.88f,1.31f,rear),new Vector3(.075f,.93f,.09f),frame);
                Box("Gondol üst rayı",p+new Vector3(0,1.48f,rear-.06f),new Vector3(1.70f,.055f,.14f),ModernOak);
                ShelfColorBox(id,"Gondol başlığı",p+new Vector3(0,1.78f,rear),new Vector3(1.82f,.24f,.10f),category);
                DepartmentSign(department,p+new Vector3(0,1.78f,rear-.065f));
            }
            DepartmentFixture(department,p,depth,cold);
            // Horizontal label on the front rail is legible from both overhead and oblique views.
            // It is attached to the movable fixture, inside its original collision envelope.
            string title=ShelfSignText(ProductName(id));
            float labelZ=-depth*.5f+.09f;
            Box("Ürün isim plakası",p+new Vector3(0,.925f,labelZ),new Vector3(1.66f,.045f,.19f),Color.Lerp(category,ink,.48f));
            ShelfText(title,p+new Vector3(0,.951f,labelZ),Quaternion.Euler(90,0,0),ivory);
        }
        const float MarketAisleCenter=-.2f,MarketAisleOffset=.88f,MarketAisleLineHeight=.033f,MarketAisleLineDepth=.045f;
        static float MarketAisleEdge(int side)=>MarketAisleCenter+side*MarketAisleOffset;
        void BuildInteriorZone(float start,float end,Color accent){
            // Two calm, flush guides per zone. The old centre markers and repeated crosses are removed.
            Transform root=UltraRoot(start,end,0);
            var stripes=new UltraBatch();
            for(int side=-1;side<=1;side+=2)
                UltraBox(stripes,new Vector3((start+end)*.5f,MarketAisleLineHeight,MarketAisleEdge(side)),new Vector3(end-start-.24f,.008f,MarketAisleLineDepth));
            UltraRenderer(root,"Sade koridor kılavuzu",stripes,Color.Lerp(accent,ivory,.62f));
            // Flush department borders: no new collision or route obstacles.
            var borders=new UltraBatch();
            float left=start+.24f,right=end-.24f;
            for(int side=-1;side<=1;side+=2){
                float inner=MarketAisleEdge(side)+side*.18f,outer=side*5.45f;
                float z=(inner+outer)*.5f,depth=Mathf.Abs(outer-inner);
                UltraBox(borders,new Vector3(left,.037f,z),new Vector3(.085f,.009f,depth));
                UltraBox(borders,new Vector3(right,.037f,z),new Vector3(.085f,.009f,depth));
                UltraBox(borders,new Vector3((left+right)*.5f,.037f,outer),new Vector3(right-left,.009f,.085f));
            }
            UltraRenderer(root,"Reyon alan sinirlari",borders,Color.Lerp(accent,ivory,.40f));
        }
        void InteriorLabels(float scale){
            if(selfCheckoutOwned)LabelAt(Till+TillRotation(tillTurn)*new Vector3(.66f,2.0f,.42f),"OTO KASA",scale);
            if(staffRoomOwned)LabelAt(staffRoomRoot.position+Vector3.up*1.87f,"PERSONEL ODASI",scale);
        }
        void InteriorGUI(float x,float y,float width){
            float left=x+20,area=width-40;
            GUI.Label(new Rect(left,y+99,area,34),"MARKET İÇ MEKÂN PRO",heading);
            GUI.Label(new Rect(left,y+145,area,28),"Otomatik kasa istasyonu",heading);
            GUI.Label(new Rect(left,y+177,area,48),"Mevcut kasa sırasını kullanır. Kasiyersiz satış yapar; küçük sepetleri otomatik işler.",uiMuted);
            GUI.enabled=!selfCheckoutOwned&&money>=SelfCheckoutCost;
            if(GUI.Button(new Rect(left,y+231,area,42),selfCheckoutOwned?$"KURULDU • {selfCheckoutSales} otomatik satış":$"OTOMATİK KASA • {SelfCheckoutCost} ₺",btn)){
                Spend(SelfCheckoutCost);selfCheckoutOwned=true;BuildInteriorFacilities();Save();
            }
            GUI.enabled=true;
            GUI.Label(new Rect(left,y+283,area,28),"Personel dinlenme odası",heading);
            GUI.Label(new Rect(left,y+315,area,50),"Mola sırasında enerji kazanımı 14 yerine 19 puan/sn. Çalışanlar mevcut konumlarında mola verir.",uiMuted);
            GUI.enabled=!staffRoomOwned&&money>=StaffRoomCost;
            if(GUI.Button(new Rect(left,y+368,area,42),staffRoomOwned?"DİNLENME ODASI KURULDU":$"PERSONEL ODASI • {StaffRoomCost} ₺",btn)){
                Spend(StaffRoomCost);staffRoomOwned=true;BuildInteriorFacilities();Save();
            }
            GUI.enabled=true;
            GUI.Label(new Rect(left,y+419,area,28),$"Ek günlük bakım: {InteriorUtilities()} ₺ • Raf kapasitesi değişmez.",small);
        }
    }
}
