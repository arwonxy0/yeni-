using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        sealed class UltraDetail {
            public GameObject root;
            public float center,halfWidth;
            public int quality;
        }
        sealed class UltraBatch {
            public readonly List<Vector3> vertices=new List<Vector3>();
            public readonly List<Vector3> normals=new List<Vector3>();
            public readonly List<int> indices=new List<int>();
        }
        readonly List<UltraDetail> ultraDetails=new List<UltraDetail>();
        readonly List<Mesh> ultraMeshes=new List<Mesh>();
        readonly HashSet<int> ultraZones=new HashSet<int>();
        Light marketSun;
        bool dynamicLighting=true;
        float ultraClock,visualMove;
        static readonly Color UltraMetal=new Color(.43f,.52f,.56f);
        static readonly Color UltraGold=new Color(.87f,.67f,.32f);
        static readonly Color UltraGlass=new Color(.48f,.70f,.77f);
        static readonly Color UltraStone=new Color(.70f,.76f,.76f);
        static void UltraBox(UltraBatch batch,Vector3 c,Vector3 size){
            Vector3 h=size*.5f;
            TileFace(batch.vertices,batch.normals,batch.indices,c+Vector3.up*h.y,Vector3.right*h.x,Vector3.back*h.z,Vector3.up);
            TileFace(batch.vertices,batch.normals,batch.indices,c+Vector3.down*h.y,Vector3.right*h.x,Vector3.forward*h.z,Vector3.down);
            TileFace(batch.vertices,batch.normals,batch.indices,c+Vector3.forward*h.z,Vector3.right*h.x,Vector3.up*h.y,Vector3.forward);
            TileFace(batch.vertices,batch.normals,batch.indices,c+Vector3.back*h.z,Vector3.left*h.x,Vector3.up*h.y,Vector3.back);
            TileFace(batch.vertices,batch.normals,batch.indices,c+Vector3.right*h.x,Vector3.back*h.z,Vector3.up*h.y,Vector3.right);
            TileFace(batch.vertices,batch.normals,batch.indices,c+Vector3.left*h.x,Vector3.forward*h.z,Vector3.up*h.y,Vector3.left);
        }
        void UltraRenderer(Transform root,string label,UltraBatch batch,Color color){
            if(batch.vertices.Count==0)return;
            var mesh=new Mesh{name=label};
            mesh.SetVertices(batch.vertices);mesh.SetNormals(batch.normals);mesh.SetTriangles(batch.indices,0);mesh.RecalculateBounds();
            ultraMeshes.Add(mesh);
            var obj=new GameObject(label);obj.transform.SetParent(root,false);
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=obj.AddComponent<MeshRenderer>();renderer.sharedMaterial=Mat(color);
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=true;
            mesh.UploadMeshData(true);
        }
        Transform UltraRoot(float start,float end,int quality){
            var obj=new GameObject("Ultra detail L"+quality+" "+start);
            ultraDetails.Add(new UltraDetail{root=obj,center=(start+end)*.5f,halfWidth=(end-start)*.5f,quality=quality});
            return obj.transform;
        }
        void UltraShelf(UltraBatch metalBatch,UltraBatch labelBatch,Vector3 p,float depth){
            float front=-depth*.5f-.135f;
            // Small price rail, metal end caps and shelf skirting inside existing rack dimensions.
            UltraBox(metalBatch,p+new Vector3(0,.255f,front+.05f),new Vector3(1.47f,.045f,.035f));
            for(int side=-1;side<=1;side+=2){
                UltraBox(metalBatch,p+new Vector3(side*.76f,.54f,front+.04f),new Vector3(.045f,.43f,.04f));
                UltraBox(metalBatch,p+new Vector3(side*.83f,.83f,front+.025f),new Vector3(.07f,.12f,.06f));
            }
            for(int i=-1;i<=1;i++){
                UltraBox(labelBatch,p+new Vector3(i*.52f,.785f,front-.02f),new Vector3(.20f,.052f,.012f));
                UltraBox(metalBatch,p+new Vector3(i*.52f,.785f,front-.031f),new Vector3(.08f,.012f,.008f));
            }
        }
        void BuildUltraZone(float start,float end){
            if(!ultraZones.Add(Mathf.RoundToInt(start)))return;
            float mid=(start+end)*.5f,width=end-start;
            Transform standard=UltraRoot(start,end,1),high=UltraRoot(start,end,2);
            var frame=new UltraBatch();var gold=new UltraBatch();var glass=new UltraBatch();var stone=new UltraBatch();
            var fine=new UltraBatch();var landscaping=new UltraBatch();
            // Front edge, wall caps and window crossbars remain non-colliding.
            UltraBox(frame,new Vector3(mid,1.49f,6.65f),new Vector3(width-.08f,.075f,.32f));
            UltraBox(gold,new Vector3(mid,-.115f,-6.84f),new Vector3(width-.10f,.065f,.045f));
            // Glazing now has a single owner: PremiumZone. Avoid overlapping window profiles.
            // Flat guides, sidewalk joints and parking accents.
            for(float x=start+1f;x<end-.3f;x+=2f){
                UltraBox(stone,new Vector3(x,-.292f,-7.75f),new Vector3(.025f,.012f,1.78f));
                UltraBox(fine,new Vector3(x,-.290f,7.58f),new Vector3(.025f,.012f,1.33f));
            }
            for(float x=start+1.4f;x<end-.5f;x+=4.4f){
                UltraBox(landscaping,new Vector3(x,-.58f,9.20f),new Vector3(1.65f,.04f,1.65f));
                for(int j=-1;j<=1;j++){
                    UltraBox(fine,new Vector3(x+j*.30f,-.396f,-9.20f),new Vector3(.07f,.016f,.40f));
                }
            }
            if(start<0){
                // Shelf trim lives exclusively in its movable fixture root.
                for(int side=-1;side<=1;side+=2){
                    UltraBox(frame,new Vector3(side*1.55f,.81f,-6.36f),new Vector3(.20f,1.12f,.045f));
                    UltraBox(gold,new Vector3(side*1.55f,1.36f,-6.39f),new Vector3(.25f,.095f,.04f));
                }
                UltraBox(gold,new Vector3(0,.075f,-5.7f),new Vector3(2.42f,.018f,.045f));
                // Checkout trim is part of the movable checkout group (NextCheckout).
            }
            // Movable fixture details belong to the fixture root, not static zone batches.
            UltraRenderer(standard,"Mimari metal",frame,UltraMetal);
            UltraRenderer(standard,"Raf ve cephe vurgusu",gold,UltraGold);
            UltraRenderer(standard,"Vitrin yansıması",glass,UltraGlass);
            UltraRenderer(standard,"Kaldırım derzleri",stone,UltraStone);
            UltraRenderer(high,"İnce çevre detayları",fine,ivory);
            UltraRenderer(high,"Peyzaj bordürleri",landscaping,new Color(.50f,.43f,.30f));
            ApplyUltraVisibility();
        }
        void ApplyUltraVisibility(){
            float viewX=buildMode?buildCenter:player!=null?player.position.x:0f;
            bool overview=!buildMode&&!focusCamera;
            foreach(var d in ultraDetails){
                if(d.root==null)continue;
                bool visible=!cityMode&&!depotView&&graphicsChoice>=d.quality;
                if(visible&&!overview)visible=Mathf.Abs(viewX-d.center)<=d.halfWidth+(d.quality==2?18f:28f)+(focusCamera&&followDistance==1?10f:0f);
                if(visible&&overview&&megaLevel>=4&&d.quality==2)visible=false;
                if(d.root.activeSelf!=visible)d.root.SetActive(visible);
            }
        }
        // Main-market finish only. One shared emissive material; no extra lights or bloom.
        Material marketStripMaterial;
        int marketStripLevel=-1;
        static float MarketClosingBlend(float day)=>Mathf.SmoothStep(0f,1f,Mathf.Clamp01((day-.64f)/.36f));
        static float MarketAmbientFill(float day,int weather)=>Mathf.Clamp01(.16f+MarketClosingBlend(day)*.46f+(weather==0?0f:.12f));
        static int MarketStripLevel(float day)=>Mathf.Clamp(Mathf.RoundToInt(MarketClosingBlend(day)*8f),0,8);
        Material MarketStripMaterial(){
            if(marketStripMaterial!=null)return marketStripMaterial;
            marketStripMaterial=new Material(Mat(new Color(.83f,.86f,.79f))){name="Ortak market ışık şeridi"};
            if(marketStripMaterial.HasProperty("_EmissionColor")){
                marketStripMaterial.EnableKeyword("_EMISSION");
                marketStripMaterial.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
            }
            marketStripLevel=-1;
            return marketStripMaterial;
        }
        void ApplyMarketInteriorLighting(float day){
            if(cityMode||depotView||insideBranch>=0)return;
            int weather=dynamicLighting?LifeWeather:0;
            float closing=MarketClosingBlend(day),fill=MarketAmbientFill(day,weather);
            Color neutral=Color.Lerp(new Color(.49f,.50f,.47f),new Color(.46f,.47f,.46f),closing);
            RenderSettings.ambientLight=Color.Lerp(RenderSettings.ambientLight,neutral,Mathf.Max(.72f,fill));
            marketSun.color=Color.Lerp(marketSun.color,new Color(1f,.98f,.95f),.58f+closing*.30f);
            marketSun.intensity=Mathf.Clamp(marketSun.intensity,Mathf.Lerp(.46f,.42f,closing),Mathf.Lerp(.72f,.56f,closing));
            marketSun.shadowStrength=graphicsChoice==0?0f:graphicsChoice==2?Mathf.Lerp(.66f,.48f,closing):Mathf.Lerp(.52f,.36f,closing);
            if(buildMode){marketSun.intensity=.68f;marketSun.shadowStrength=graphicsChoice==0?0f:.34f;RenderSettings.ambientLight=new Color(.54f,.55f,.52f);}
            int level=MarketStripLevel(day);
            if(marketStripMaterial!=null&&level!=marketStripLevel){
                marketStripLevel=level;
                if(marketStripMaterial.HasProperty("_EmissionColor"))
                    marketStripMaterial.SetColor("_EmissionColor",new Color(1f,.93f,.77f)*Mathf.Lerp(.09f,.48f,level/8f));
            }
        }
        void BuildMarketLightStrips(float start,float end){
            Transform root=UltraRoot(start,end,0);
            var strips=new UltraBatch();
            for(float x=start+1.6f;x<end-1.1f;x+=3.1f)
                UltraBox(strips,new Vector3(x,1.36f,6.30f),new Vector3(2.25f,.055f,.065f));
            int before=root.childCount;
            UltraRenderer(root,"Market duvar ışık şeritleri",strips,new Color(.83f,.86f,.79f));
            if(root.childCount>before){
                var renderer=root.GetChild(before).GetComponent<Renderer>();
                renderer.sharedMaterial=MarketStripMaterial();renderer.receiveShadows=false;
            }
        }
        void ApplyUltraLighting(){
            if(marketSun==null||cam==null)return;
            float day=dynamicLighting?Mathf.Clamp01(economyElapsed/EconomyDaySeconds):.40f;
            float morning=Mathf.SmoothStep(0f,1f,Mathf.Clamp01(day/.32f));
            float evening=Mathf.SmoothStep(0f,1f,Mathf.Clamp01((day-.64f)/.36f));
            Color light=Color.Lerp(new Color(1f,.86f,.68f),new Color(1f,.97f,.92f),morning);
            light=Color.Lerp(light,new Color(1f,.66f,.42f),evening);
            Color ambient=Color.Lerp(new Color(.52f,.55f,.60f),new Color(.65f,.67f,.69f),morning);
            ambient=Color.Lerp(ambient,new Color(.40f,.43f,.55f),evening);
            Color sky=Color.Lerp(new Color(.72f,.79f,.84f),new Color(.59f,.79f,.85f),morning);
            sky=Color.Lerp(sky,new Color(.48f,.48f,.66f),evening);
            marketSun.color=light;marketSun.intensity=Mathf.Lerp(Mathf.Lerp(.96f,1.20f,morning),.83f,evening);
            marketSun.transform.rotation=Quaternion.Euler(Mathf.Lerp(Mathf.Lerp(35f,58f,morning),29f,evening),Mathf.Lerp(-52f,-12f,day),0f);
            marketSun.shadowStrength=graphicsChoice==2 ? .76f : .52f;
            marketSun.shadowBias=.045f;marketSun.shadowNormalBias=.24f;
            marketSun.shadowStrength=graphicsChoice==0?0f:marketSun.shadowStrength;
            if(graphicsChoice>0){ambient=Color.Lerp(ambient,new Color(.72f,.73f,.74f),cityMode ? .04f : .12f);marketSun.intensity*=cityMode?1f:1.04f;}
            RenderSettings.ambientLight=ambient;cam.backgroundColor=sky;ApplyLifeLighting();
            ApplyMarketInteriorLighting(day);
        }
        void ApplyUltraOptions(){
            if(cam!=null)cam.allowMSAA=graphicsChoice>0;
            QualitySettings.shadowResolution=graphicsChoice==2?ShadowResolution.High:ShadowResolution.Medium;
            ApplyUltraLighting();ApplyUltraVisibility();ApplyCityDetailQuality();
        }
        void TickUltraGraphics(){
            ultraClock+=Time.unscaledDeltaTime;
            if(ultraClock<.20f)return;ultraClock=0f;
            ApplyUltraLighting();ApplyUltraVisibility();
        }
        void DestroyUltraGraphics(){
            foreach(var mesh in ultraMeshes)if(mesh!=null)Destroy(mesh);
            ultraMeshes.Clear();ultraDetails.Clear();ultraZones.Clear();
            foreach(var m in packageMaterials.Values)if(m!=null)Destroy(m);
            foreach(var t in packageTextures)if(t!=null)Destroy(t);
            packageMaterials.Clear();packageTextures.Clear();
            foreach(var mat in finishMaterials.Values)if(mat!=null)Destroy(mat);
            finishMaterials.Clear();
            if(ceramicTexture!=null)Destroy(ceramicTexture);
            if(woodTexture!=null)Destroy(woodTexture);
            if(marketStripMaterial!=null)Destroy(marketStripMaterial);
        }

        // Shared finish palette: one small texture per surface family, not per fixture.
        // Separate cache prevents a glossy shelf from changing characters with the same base color.
        readonly Dictionary<(Color,int),Material> finishMaterials=new Dictionary<(Color,int),Material>();
        Texture2D ceramicTexture,woodTexture;
        static Vector2 TileUV(int vertex){
            switch(vertex&3){case 0:return Vector2.zero;case 1:return Vector2.right;case 2:return Vector2.one;default:return Vector2.up;}
        }
        static float FinishPattern(int kind,float u,float v){
            float a=2f*Mathf.PI*u,b=2f*Mathf.PI*v;
            if(kind==1){
                float grain=Mathf.Sin(a*7f+.65f*Mathf.Sin(b)+.35f*Mathf.Sin(b*3f));
                return .90f+grain*.055f+Mathf.Sin(a*19f+b*2f)*.018f;
            }
            return .95f+.022f*Mathf.Sin(a*3f+b*2f)+.014f*Mathf.Cos(a*7f-b*5f);
        }
        Texture2D FinishTexture(int kind){
            Texture2D current=kind==1?woodTexture:ceramicTexture;if(current!=null)return current;
            const int size=64;
            var tex=new Texture2D(size,size,TextureFormat.RGBA32,true);
            tex.name=kind==1?"Ortak ahşap dokusu":"Ortak seramik dokusu";
            tex.wrapMode=TextureWrapMode.Repeat;tex.filterMode=FilterMode.Trilinear;
            var pixels=new Color32[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                float shade=Mathf.Clamp01(FinishPattern(kind,x/(float)size,y/(float)size));
                pixels[y*size+x]=new Color(shade,shade,shade,1f);
            }
            tex.SetPixels32(pixels);tex.Apply(true,true);
            if(kind==1)woodTexture=tex;else ceramicTexture=tex;
            return tex;
        }
        Material FinishMaterial(Color color,int kind){
            var key=(color,kind);if(finishMaterials.TryGetValue(key,out Material cached))return cached;
            var mat=new Material(Mat(color));mat.name="Market yüzey "+kind;
            float smooth=kind==0?.34f:kind==1?.25f:kind==2?.43f:.63f;
            if(mat.HasProperty("_Glossiness"))mat.SetFloat("_Glossiness",smooth);
            if(mat.HasProperty("_Smoothness"))mat.SetFloat("_Smoothness",smooth);
            if(mat.HasProperty("_Metallic"))mat.SetFloat("_Metallic",kind==2?.16f:0f);
            if(kind<=1){
                Texture2D tex=FinishTexture(kind);
                if(mat.HasProperty("_MainTex"))mat.SetTexture("_MainTex",tex);
                if(mat.HasProperty("_BaseMap"))mat.SetTexture("_BaseMap",tex);
            }
            finishMaterials.Add(key,mat);return mat;
        }
        Material FixtureFinish(string name,Color color){
            switch(name){
                case "Raf ön ahşap çerçeve":case "Duvar ahşap panel":case "Sepet kenarı":case "Fırın ahşap paneli":
                    return FinishMaterial(color,1);
                case "Kasa alt metal profil":case "Soğuk reyon kenarı":case "Raf altı metal bant":case "Raf köşe profili":case "Modern raf metal profili":case "Tedarik alt metal bant":case "Makine profil":case "Çekmece kolu":
                    return FinishMaterial(color,2);
                case "Barkod tarayıcı camı":case "Ödeme ekran yüzü":case "Terminal ekran":case "Fırın camı":case "Vitrin içi":case "Şube vitrin cam":case "Şube cam kapı":
                    return FinishMaterial(color,3);
                default:return Mat(color);
            }
        }

        // Original, tiny package-label textures: one material and one texture per product, reused by all instances.
        readonly Dictionary<int,Material> packageMaterials=new Dictionary<int,Material>();
        readonly List<Texture2D> packageTextures=new List<Texture2D>();
        static string PackageShortName(string name){
            string normalized=name.ToUpperInvariant().Replace('Ç','C').Replace('Ğ','G').Replace('İ','I').Replace('Ö','O').Replace('Ş','S').Replace('Ü','U');
            var result=new System.Text.StringBuilder(9);
            foreach(char ch in normalized){
                if(!WorldGlyphs.ContainsKey(ch))continue;
                result.Append(ch);if(result.Length==9)break;
            }
            return result.ToString();
        }
        // Original category motifs, drawn into the same shared 64x64 textures.
        static bool PackageMotif(int department,int x,int y){
            float dx=x-17f,dy=y-30f;
            switch(department){
                case 0:return dx*dx/64f+dy*dy/81f<=1f||y>=38&&y<=42&&x>=17&&x<=21;
                case 1:return y>=22&&y<=35&&x>=12&&x<=22||y>=35&&y<=39&&x>=14&&x<=20;
                case 2:return dx*dx/81f+dy*dy/36f<=1f;
                case 3:return dx*dx/49f+dy*dy/25f<=1f||x>=22&&x<=26&&Mathf.Abs(dy)<=26-x;
                case 4:return Mathf.Abs(dx)<=1f||Mathf.Abs(dy)<=1f||Mathf.Abs(Mathf.Abs(dx)-Mathf.Abs(dy))<=1f&&Mathf.Abs(dx)<=7f;
                case 5:return dx*dx/81f+dy*dy/49f<=1f&&!(x>=12&&x<=22&&Mathf.Abs((y-30)+(x-17)*.5f)<=1.2f);
                case 6:return x>=12&&x<=22&&y>=22&&y<=37||x>=14&&x<=20&&y>=37&&y<=41;
                case 7:return x>=9&&x<=25&&y>=24&&y<=37&&!(x>=12&&x<=22&&y>=27&&y<=34);
                default:return x>=9&&x<=25&&y>=24&&y<=36||x>=12&&x<=22&&y>=36&&y<=39;
            }
        }
        Material PackageMaterial(int id,Material original){
            if(packageMaterials.TryGetValue(id,out Material cached))return cached;
            // High-contrast category palette, reused across every instance of each SKU.
            Color accent=id<10?Color.Lerp(teal,brass,id/10f):id<15?new Color(.49f,.40f,.71f):id<20?green:id<25?timber:id<30?new Color(.27f,.58f,.78f):id<35?coral:id<40?new Color(.26f,.57f,.73f):id<45?new Color(.43f,.74f,.85f):id<50?brass:id<55?ink:new Color(.37f,.63f,.49f);
            accent=Color.Lerp(DepartmentTints[ShelfDepartment(id)],accent,.45f);
            accent=Color.Lerp(accent,Color.HSVToRGB(Mathf.Repeat(id*.137f+.21f,1f),.65f,.82f),.18f);
            const int size=64;
            var tex=new Texture2D(size,size,TextureFormat.RGBA32,true);
            tex.name="Market ambalaj "+id;tex.filterMode=FilterMode.Trilinear;tex.wrapMode=TextureWrapMode.Clamp;
            var pixels=new Color32[size*size];
            Color shade=Color.Lerp(accent,ink,.58f),paper=new Color(.97f,.96f,.91f);
            int department=ShelfDepartment(id);
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                Color c=paper;
                if(y>=50||y<=6)c=accent;
                if(y>=55&&x>=9&&x<=54)c=(y==55||y==60)?Color.Lerp(accent,ivory,.82f):c;
                if(x>=6&&x<=28&&y>=18&&y<=43){
                    float dx=(x-17f)/11f,dy=(y-30f)/12f;
                    c=dx*dx+dy*dy<1f?Color.Lerp(paper,accent,.20f):paper;
                    if(PackageMotif(department,x,y))c=shade;
                }
                if(x>=34&&x<=55&&y>=33&&y<=44&&(y%5<2))c=shade;
                if(x>=34&&x<=52&&y>=24&&y<=28)c=accent;
                if(y>=11&&y<=19&&x>=34&&x<=55)c=((x*7+id*3)%11)<5?ink:paper;
                if(y>=20&&y<=21&&x>=34&&x<=55)c=Color.Lerp(paper,accent,.35f);
                if(y>=47&&y<=48&&x>=6&&x<=57)c=Color.Lerp(accent,shade,.35f);
                if(y>=9&&y<=10&&x>=6&&x<=28)c=accent;
                // Printed quality seals and subtle side folds; same cached 64px texture budget.
                if(x>=7&&x<=13&&y>=35&&y<=41&&((x-10)*(x-10)+(y-38)*(y-38)<=9))c=Color.Lerp(accent,shade,.35f);
                if(y>=3&&y<=5&&x>=4&&x<=59)c=Color.Lerp(accent,shade,.45f);
                if((x==3||x==60)&&y>=7&&y<=49)c=Color.Lerp(paper,accent,.28f);
                if(x>=36&&x<=51&&y>=25&&y<=27&&((x-36)%4==0))c=Color.Lerp(accent,paper,.70f);
                if(x>=7&&x<=13&&y>=12&&y<=16)c=Color.Lerp(accent,paper,.25f);
                if(x>=16&&x<=22&&y>=12&&y<=16)c=Color.Lerp(accent,paper,.50f);
                if(x<=1||x>=62||y<=1||y>=62)c=shade;
                pixels[y*size+x]=c;
            }
            // Draw a compact product name in the header, once per cached SKU.
            string title=PackageShortName(ProductName(id));int left=(size-title.Length*6+1)/2;
            for(int y=52;y<=61;y++)for(int x=3;x<size-3;x++)pixels[y*size+x]=accent;
            for(int i=0;i<title.Length;i++){
                string[] glyph=WorldGlyphs[title[i]];
                for(int y=0;y<7;y++)for(int x=0;x<5;x++)
                    if(glyph[y][x]=='1')pixels[(60-y)*size+left+i*6+x]=paper;
            }
            tex.SetPixels32(pixels);tex.Apply(true,true);packageTextures.Add(tex);
            var m=new Material(original);m.name="Market ortak etiket "+id;m.color=Color.white;
            if(m.HasProperty("_MainTex"))m.SetTexture("_MainTex",tex);
            if(m.HasProperty("_BaseMap"))m.SetTexture("_BaseMap",tex);
            if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",.34f);
            if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.34f);
            packageMaterials.Add(id,m);return m;
        }
        Transform DetailProductLabel(int id,Transform product){
            if(product==null)return product;
            foreach(Transform child in product){
                if(child.name!="Etiket"&&child.name!="Ürün etiketi"&&child.name!="Mavi etiket"&&child.name!="Paket etiketi")continue;
                Renderer renderer=child.GetComponent<Renderer>();if(renderer==null||renderer.sharedMaterial==null)continue;
                renderer.sharedMaterial=PackageMaterial(id,renderer.sharedMaterial);
            }
            return product;
        }
        void BuildGraphicsZone(float start,float end,Color accent){
            Transform standard=UltraRoot(start,end,1),high=UltraRoot(start,end,2);
            var graphite=new UltraBatch();var trims=new UltraBatch();var glass=new UltraBatch();
            for(float x=start+1.6f;x<end-1.1f;x+=3.1f){
                // Rear-wall highlights and trim: decorative meshes, never obstacles.
                UltraBox(graphite,new Vector3(x,1.05f,6.31f),new Vector3(1.42f,.065f,.035f));
                UltraBox(trims,new Vector3(x,.51f,6.30f),new Vector3(1.40f,.032f,.028f));
                UltraBox(glass,new Vector3(x-.38f,.91f,6.29f),new Vector3(.055f,.30f,.014f));
                UltraBox(glass,new Vector3(x-.24f,.96f,6.29f),new Vector3(.036f,.19f,.014f));
            }
            for(float x=start+1.2f;x<end-1.0f;x+=2.8f){
                UltraBox(trims,new Vector3(x,.032f,-5.34f),new Vector3(.43f,.014f,.055f));
                UltraBox(graphite,new Vector3(x,-.195f,-6.94f),new Vector3(.055f,.14f,.02f));
            }
            UltraRenderer(standard,"Premium mimari profiller",graphite,new Color(.18f,.24f,.28f));
            UltraRenderer(standard,"Premium reyon vurguları",trims,Color.Lerp(accent,ivory,.50f));
            UltraRenderer(high,"Premium cam parıltıları",glass,new Color(.82f,.92f,.93f));
            BuildMarketLightStrips(start,end);
            ApplyUltraVisibility();
        }
    }
}
