using System.Collections.Generic;
using UnityEngine;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        static readonly string[] WallThemes={"Orijinal","Okyanus","Gece","Altın","Adaçayı","Tuğla","Buz","Antrasit"};
        static readonly string[] FloorThemes={"Orijinal","Mermer","Ahşap","Grafit","Terrazzo","Kum taşı","Açık meşe","Mavi karo"};
        static readonly string[] BrandThemes={"MINI MARKET","FRESH MARKET","MEGA MARKET","PREMIUM MARKET","CITY MARKET","GREEN MARKET","DAILY MART","ULTIMATE MART"};
        static readonly int[] WallCosts={0,180,320,480,220,260,300,380},FloorCosts={0,160,280,420,210,240,290,330},BrandCosts={0,100,220,350,180,200,230,400};
        static readonly Color[] WallColors={Color.white,new Color(.15f,.36f,.59f),new Color(.14f,.18f,.25f),new Color(.48f,.33f,.18f),new Color(.38f,.51f,.41f),new Color(.56f,.29f,.22f),new Color(.68f,.82f,.86f),new Color(.20f,.22f,.26f)};
        static readonly Color[] TrimColors={Color.white,new Color(.38f,.76f,.93f),new Color(.46f,.58f,.72f),new Color(.91f,.72f,.30f),new Color(.74f,.85f,.68f),new Color(.88f,.62f,.42f),new Color(.38f,.62f,.74f),new Color(.65f,.68f,.72f)};
        static readonly Color[] FloorA={Color.white,new Color(.94f,.95f,.95f),new Color(.72f,.49f,.30f),new Color(.35f,.38f,.43f),new Color(.82f,.78f,.70f),new Color(.80f,.70f,.51f),new Color(.86f,.70f,.48f),new Color(.56f,.72f,.82f)};
        static readonly Color[] FloorB={Color.white,new Color(.78f,.81f,.84f),new Color(.61f,.39f,.22f),new Color(.25f,.28f,.33f),new Color(.66f,.64f,.60f),new Color(.68f,.58f,.40f),new Color(.72f,.55f,.34f),new Color(.40f,.58f,.70f)};
        static readonly Color[] BrandColors={Color.white,new Color(.23f,.58f,.30f),new Color(.26f,.41f,.76f),new Color(.51f,.35f,.15f),new Color(.23f,.44f,.56f),new Color(.23f,.51f,.35f),new Color(.76f,.41f,.18f),new Color(.30f,.24f,.45f)};
        int wallTheme,floorTheme,brandTheme,wallOwned=1,floorOwned=1,brandOwned=1;
        int wallPreview,floorPreview,brandPreview,decorationPage,shelfDesignProduct;
        static readonly string[] ShelfThemeNames={"Orijinal","Zümrüt","Lacivert","Antrasit","Toprak"};
        static readonly Color[] ShelfThemeColors={Color.white,new Color(.16f,.43f,.32f),new Color(.19f,.32f,.54f),new Color(.22f,.26f,.30f),new Color(.53f,.31f,.20f)};
        readonly int[] shelfThemes=new int[ProductCount];
        sealed class ShelfColorTarget {public Renderer renderer;public Material original;}
        readonly Dictionary<int,List<ShelfColorTarget>> shelfColorTargets=new Dictionary<int,List<ShelfColorTarget>>();
        static int DecodeShelfTheme(string encoded,int id){
            if(encoded==null||encoded.Length!=ProductCount||id<0||id>=ProductCount)return 0;
            int value=encoded[id]-'0';
            return value>=0&&value<ShelfThemeNames.Length?value:0;
        }
        static string EncodeShelfThemes(int[] themes){
            var data=new char[ProductCount];
            for(int id=0;id<ProductCount;id++)data[id]=(char)('0'+Mathf.Clamp(themes[id],0,ShelfThemeNames.Length-1));
            return new string(data);
        }
        void ApplyShelfColor(ShelfColorTarget target,int theme){
            if(target.renderer!=null)target.renderer.sharedMaterial=theme==0?target.original:Mat(ShelfThemeColors[theme]);
        }
        void ShelfColorBox(int id,string name,Vector3 position,Vector3 size,Color original){
            var renderer=Shape(name,PrimitiveType.Cube,position,size,original).GetComponent<Renderer>();
            if(!shelfColorTargets.TryGetValue(id,out var targets)){
                targets=new List<ShelfColorTarget>(3);shelfColorTargets.Add(id,targets);
            }
            var target=new ShelfColorTarget{renderer=renderer,original=renderer.sharedMaterial};
            targets.Add(target);ApplyShelfColor(target,shelfThemes[id]);
        }
        int shelfDesignScope;
        static bool ShelfScopeMatches(int scope,int selected,int candidate,int selectedDepartment,int department)=>
            scope==0?selected==candidate:scope==1?selectedDepartment==department:scope==2;
        bool ApplySingleShelfTheme(int id,int theme){
            if(LanRunning||id<0||id>=ProductCount||!IsUnlocked(id)||theme<0||theme>=ShelfThemeNames.Length||shelfThemes[id]==theme)return false;
            shelfThemes[id]=theme;
            if(shelfColorTargets.TryGetValue(id,out var targets))
                foreach(var target in targets)ApplyShelfColor(target,theme);
            return true;
        }
        void SetShelfTheme(int id,int theme){
            if(ApplySingleShelfTheme(id,theme))Save();
        }
        bool ShelfInDesignScope(int selected,int candidate)=>IsUnlocked(candidate)&&ShelfScopeMatches(shelfDesignScope,selected,candidate,ShelfDepartment(selected),ShelfDepartment(candidate));
        int ShelfScopeCount(int selected){int count=0;for(int id=0;id<ProductCount;id++)if(ShelfInDesignScope(selected,id))count++;return count;}
        bool ShelfScopeUsesTheme(int selected,int theme){
            for(int id=0;id<ProductCount;id++)if(ShelfInDesignScope(selected,id)&&shelfThemes[id]!=theme)return false;
            return true;
        }
        void ApplyShelfDesignScope(int selected,int theme){
            if(LanRunning||!IsUnlocked(selected)||theme<0||theme>=ShelfThemeNames.Length)return;
            int changed=0;
            for(int id=0;id<ProductCount;id++)if(ShelfInDesignScope(selected,id)&&ApplySingleShelfTheme(id,theme))changed++;
            if(changed>0){message=changed+" rafın tasarımı değiştirildi.";Save();}
        }
        void SelectShelfDesign(int direction){
            for(int j=1;j<=ProductCount;j++){
                int id=(shelfDesignProduct+direction*j+ProductCount)%ProductCount;
                if(IsUnlocked(id)){shelfDesignProduct=id;return;}
            }
        }
        void ShelfDesignGUI(float left,float y,float area){
            int id=shelfDesignProduct;
            if(!IsUnlocked(id)){shelfDesignProduct=0;id=0;}
            GUI.Label(new Rect(left,y+145,area,30),"Reyon rengini seç",heading);
            if(GUI.Button(new Rect(left,y+185,50,42),"<",secondaryButton))SelectShelfDesign(-1);
            if(GUI.Button(new Rect(left+area-50,y+185,50,42),">",secondaryButton))SelectShelfDesign(1);
            id=shelfDesignProduct;
            GUI.Label(new Rect(left+58,y+185,area-116,42),ProductName(id),uiCentered);
            float scopeWidth=area/3f;
            for(int scope=0;scope<3;scope++)
                if(PremiumNav(new Rect(left+scope*scopeWidth,y+236,scopeWidth-5,32),scope==0?"TEK RAF":scope==1?"KATEGORİ":"TÜM MARKET",shelfDesignScope==scope))shelfDesignScope=scope;
            GUI.Label(new Rect(left,y+272,area,24),$"Kapsam: {ShelfScopeCount(id)} açık raf • Seçili raf: {ShelfThemeNames[shelfThemes[id]]}",small);
            float cell=area/ShelfThemeNames.Length;
            for(int j=0;j<ShelfThemeNames.Length;j++){
                float xx=left+j*cell;
                Color previous=GUI.color;
                GUI.color=j==0?DepartmentTints[ShelfDepartment(id)]:ShelfThemeColors[j];
                GUI.DrawTexture(new Rect(xx+8,y+302,cell-20,40),Texture2D.whiteTexture);
                GUI.color=previous;
                if(PremiumNav(new Rect(xx,y+349,cell-4,38),ShelfThemeNames[j],ShelfScopeUsesTheme(id,j)))ApplyShelfDesignScope(id,j);
            }
            GUI.Label(new Rect(left,y+389,area,35),"Renk seçimi kapsamdaki açık raflara uygulanır. Ücretsizdir; stok korunur.",uiMuted);
            GUI.Label(new Rect(left,y+423,area,28),"Raf konumu için İnşa menüsünü kullan.",uiMuted);
        }
        Transform mainSignRoot;
        sealed class ThemeTarget {public Renderer renderer;public Material original;public int role;}
        readonly List<ThemeTarget> themeTargets=new List<ThemeTarget>();
        static readonly HashSet<string> WallObjects=new HashSet<string>{
            "Arka duvar","Yan duvar","Ek arka duvar","Ek yan duvar","Atölye arka duvar","Atölye yan duvar","Yeni arka duvar","Yeni yan duvar","Fabrika arka duvar","Fabrika yan duvar","Mega arka duvar","Mega yan duvar",
            "Market platformu","Ek platform","Atölye platformu","Yeni market platformu","Fabrika platformu","Mega platform"
        };
        static readonly HashSet<string> TrimObjects=new HashSet<string>{
            "Duvar şeridi","Yan üst şerit","Ek üst şerit","Ek yan şerit","Atölye şerit","Atölye yan şerit","Yeni üst şerit","Market ön renk şeridi","Arka duvar üst şeridi","Bölüm zemin bandı"
        };
        void LoadDecoration(){
            wallOwned=(PlayerPrefs.GetInt("MM.wallOwned",1)&255)|1;floorOwned=(PlayerPrefs.GetInt("MM.floorOwned",1)&255)|1;brandOwned=(PlayerPrefs.GetInt("MM.brandOwned",1)&255)|1;
            wallTheme=OwnedTheme(PlayerPrefs.GetInt("MM.wallTheme",0),wallOwned);
            floorTheme=OwnedTheme(PlayerPrefs.GetInt("MM.floorTheme",0),floorOwned);
            brandTheme=OwnedTheme(PlayerPrefs.GetInt("MM.brandTheme",0),brandOwned);
            wallPreview=wallTheme;floorPreview=floorTheme;brandPreview=brandTheme;
            string encoded=PlayerPrefs.GetString("MM.shelfThemes","");
            for(int id=0;id<ProductCount;id++)shelfThemes[id]=DecodeShelfTheme(encoded,id);
        }
        static int OwnedTheme(int id,int mask)=>id>=0&&id<8&&(mask&(1<<id))!=0?id:0;
        void SaveDecoration(){
            PlayerPrefs.SetInt("MM.wallOwned",wallOwned);PlayerPrefs.SetInt("MM.floorOwned",floorOwned);PlayerPrefs.SetInt("MM.brandOwned",brandOwned);
            PlayerPrefs.SetInt("MM.wallTheme",wallTheme);PlayerPrefs.SetInt("MM.floorTheme",floorTheme);PlayerPrefs.SetInt("MM.brandTheme",brandTheme);
            PlayerPrefs.SetString("MM.shelfThemes",EncodeShelfThemes(shelfThemes));
        }
        void RegisterArchitecture(string name,Renderer renderer){
            if(WallObjects.Contains(name))RegisterThemeTarget(renderer,0);
            else if(TrimObjects.Contains(name))RegisterThemeTarget(renderer,1);
        }
        void RegisterThemeTarget(Renderer renderer,int role){
            var target=new ThemeTarget{renderer=renderer,original=renderer.sharedMaterial,role=role};
            themeTargets.Add(target);ApplyThemeTarget(target);
        }
        void ApplyThemeTarget(ThemeTarget t){
            if(t.renderer==null)return;
            int theme=t.role<=1?wallTheme:floorTheme;
            if(theme==0){t.renderer.sharedMaterial=t.original;return;}
            Color color=t.role==0?WallColors[theme]:t.role==1?TrimColors[theme]:t.role==2?FloorA[theme]:FloorB[theme];
            t.renderer.sharedMaterial=t.role>=2?FinishMaterial(color,0):Mat(color);
        }
        void ApplyArchitecture(){
            for(int j=themeTargets.Count-1;j>=0;j--){
                if(themeTargets[j].renderer==null)themeTargets.RemoveAt(j);else ApplyThemeTarget(themeTargets[j]);
            }
        }
        void BuildBrandSign(Transform zone){
            mainSignRoot=new GameObject("Ana marka tabelası").transform;mainSignRoot.SetParent(zone,false);
            WorldSign(BrandThemes[brandTheme],new Vector3(0,1.94f,6.51f),4.8f,brandTheme==0?teal:BrandColors[brandTheme],mainSignRoot);
        }
        void RefreshBrand(){
            if(mainSignRoot==null)return;
            Transform zone=mainSignRoot.parent;
            foreach(var filter in mainSignRoot.GetComponentsInChildren<MeshFilter>(true)){
                Mesh mesh=filter.sharedMesh;
                if(mesh!=null&&worldSignMeshes.Remove(mesh))Destroy(mesh);
            }
            mainSignRoot.gameObject.SetActive(false);Destroy(mainSignRoot.gameObject);BuildBrandSign(zone);
        }
        void ThemeRow(float x,float y,float width,string label,string[] options,int[] costs,int active,ref int preview,ref int owned,int category){
            GUI.DrawTexture(new Rect(x,y,width,88),premiumDarkTex);
            GUI.Label(new Rect(x+10,y+3,180,28),label,heading);
            GUI.Label(new Rect(x+10,y+34,180,29),options[active]+" • aktif",uiMicro);
            if(GUI.Button(new Rect(x+190,y+18,width-375,48),options[preview]+" >",secondaryButton))preview=(preview+1)%options.Length;
            int cost=(owned&(1<<preview))!=0?0:costs[preview];
            GUI.enabled=preview!=active&&money>=cost;
            if(GUI.Button(new Rect(x+width-175,y+18,165,48),preview==active?"AKTİF":cost==0?"UYGULA":cost+" ₺ • AL",btn)){
                if(cost>0){Spend(cost);owned|=1<<preview;}
                if(category==0){wallTheme=preview;ApplyArchitecture();}
                else if(category==1){floorTheme=preview;ApplyArchitecture();}
                else{brandTheme=preview;RefreshBrand();}
                message=label+" değiştirildi!";Save();
            }
            GUI.enabled=true;
        }
        void DecorationGUI(float x,float y,float width){
            float left=x+20,area=width-40;
            if(PremiumNav(new Rect(left,y+99,area*.5f-4,34),"Market tasarımı",decorationPage==0))decorationPage=0;
            if(PremiumNav(new Rect(left+area*.5f+4,y+99,area*.5f-4,34),"Raf renkleri",decorationPage==1))decorationPage=1;
            if(decorationPage==1){ShelfDesignGUI(left,y,area);return;}
            ThemeRow(left,y+142,area,"Duvar & şerit",WallThemes,WallCosts,wallTheme,ref wallPreview,ref wallOwned,0);
            ThemeRow(left,y+234,area,"Zemin",FloorThemes,FloorCosts,floorTheme,ref floorPreview,ref floorOwned,1);
            ThemeRow(left,y+326,area,"Ana tabela",BrandThemes,BrandCosts,brandTheme,ref brandPreview,ref brandOwned,2);
            GUI.Label(new Rect(left,y+420,area,30),"Satın alınan tasarımları ücretsiz değiştir. Yeni dekorlar İnşa menüsünde.",uiMuted);
        }
        void BuildExtraDecor(int kind,Transform root){
            if(ModularWall(kind)){
                float length=ModularWallLength(kind),height=ModularWallHeight(kind);
                Color frame=kind==12?metal:ModernTrim;
                Color surface=kind==12?new Color(.49f,.72f,.80f):kind==13?ModernOak:ModernWall;
                Box("İç mimari panel",new Vector3(0,height*.5f,0),new Vector3(length-.06f,height,.16f),surface,root);
                Box("İç mimari alt profil",new Vector3(0,.055f,0),new Vector3(length,.11f,.26f),frame,root);
                Box("İç mimari üst profil",new Vector3(0,height-.045f,0),new Vector3(length,.09f,.23f),frame,root);
                for(int side=-1;side<=1;side+=2)
                    Box("İç mimari kenar",new Vector3(side*(length*.5f-.035f),height*.5f,0),new Vector3(.07f,height,.22f),frame,root);
                if(kind==12)Box("Cam orta profil",new Vector3(0,height*.5f,0),new Vector3(.05f,height,.21f),frame,root);
                return;
            }
            if(kind==3){
                RoundBox("Bank oturak",new Vector3(0,.45f,0),new Vector3(1.48f,.14f,.58f),wood,root);
                RoundBox("Bank arkalık",new Vector3(0,.78f,.25f),new Vector3(1.48f,.36f,.12f),timber,root);
                for(int side=-1;side<=1;side+=2)Box("Bank ayağı",new Vector3(side*.54f,.22f,0),new Vector3(.12f,.44f,.45f),ink,root);
            }else if(kind==4){
                RoundBox("Lamba tabanı",new Vector3(0,.09f,0),new Vector3(.46f,.18f,.46f),ink,root);
                Shape("Lamba direği",PrimitiveType.Cylinder,new Vector3(0,.87f,0),new Vector3(.095f,.82f,.095f),metal,root);
                Shape("Lamba küresi",PrimitiveType.Sphere,new Vector3(0,1.74f,0),new Vector3(.42f,.38f,.42f),new Color(1f,.88f,.54f),root);
                // No extra realtime light, preserving mobile rendering cost.
            }else if(kind==5){
                RoundBox("Promosyon standı",new Vector3(0,.43f,0),new Vector3(1.20f,.86f,.67f),teal,root);
                RoundBox("Promosyon paneli",new Vector3(0,.94f,.08f),new Vector3(1.18f,.34f,.15f),brass,root);
                for(int j=-1;j<=1;j++)Box("Promosyon çizgisi",new Vector3(j*.31f,.45f,-.35f),new Vector3(.21f,.31f,.03f),ivory,root);

            }else if(kind==6||kind==7){
                Color frame=kind==6?metal:wood;
                Box("Bölme taban",new Vector3(0,.08f,0),new Vector3(1.48f,.16f,.32f),frame,root);
                Box("Bölme panel",new Vector3(0,.85f,0),new Vector3(1.38f,1.42f,.10f),kind==6?new Color(.49f,.72f,.80f):timber,root);
                for(int side=-1;side<=1;side+=2)Box("Bölme çerçeve",new Vector3(side*.70f,.85f,0),new Vector3(.10f,1.56f,.16f),frame,root);
                Box("Bölme üst",new Vector3(0,1.63f,0),new Vector3(1.48f,.09f,.16f),frame,root);
            }else if(kind==8){
                RoundBox("Soğutucu gövde",new Vector3(0,.72f,0),new Vector3(1.60f,1.44f,.80f),ivory,root);
                Box("Soğutucu cam",new Vector3(0,.93f,-.41f),new Vector3(1.40f,.90f,.07f),new Color(.40f,.64f,.75f),root);
                for(int j=0;j<3;j++)Box("Soğutucu çizgi",new Vector3(0,.65f+j*.29f,-.46f),new Vector3(1.35f,.04f,.04f),metal,root);
                Box("Soğutucu panel",new Vector3(0,.25f,-.42f),new Vector3(1.38f,.24f,.05f),teal,root);
            }else if(kind==9){
                RoundBox("Danışma gövde",new Vector3(0,.45f,0),new Vector3(1.38f,.90f,.79f),wood,root);
                RoundBox("Danışma üst",new Vector3(0,.96f,0),new Vector3(1.44f,.12f,.85f),ivory,root);
                Box("Danışma ekran",new Vector3(.35f,1.23f,0),new Vector3(.40f,.38f,.09f),ink,root);
                Box("Danışma şerit",new Vector3(0,.49f,-.41f),new Vector3(1.19f,.19f,.05f),teal,root);
            }
        }
    }
}
