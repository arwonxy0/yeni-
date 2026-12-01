using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        static readonly string[] SeasonNames={"İlkbahar","Yaz","Sonbahar","Kış"};
        static readonly string[] WeatherNames={"Güneşli","Bulutlu","Yağmurlu","Karlı"};
        static readonly string[] FestivalNames={"Bahar şenliği","Yaz festivali","Hasat günü","Yıl sonu şenliği"};
        int LifeSeason=>((Mathf.Max(1,economyDay)-1)/7)%4;
        int LifeDay=>1+(Mathf.Max(1,economyDay)-1)%7;
        int LifeYear=>1+(Mathf.Max(1,economyDay)-1)/28;
        bool LifeFestival=>LifeDay==7;
        int LifeWeather{
            get {
                int segment=Mathf.Clamp(Mathf.FloorToInt(economyElapsed/60f),0,3);
                uint hash=unchecked((uint)economyDay*747796405u+(uint)segment*2891336453u+277803737u);
                hash^=hash>>16;hash=unchecked(hash*2246822519u);hash^=hash>>13;
                int roll=(int)(hash%100u);
                switch(LifeSeason){
                    case 0:return roll<45?0:roll<70?1:2;
                    case 1:return roll<75?0:roll<90?1:2;
                    case 2:return roll<30?0:roll<60?1:2;
                    default:return roll<20?0:roll<48?1:3;
                }
            }
        }
        float LifeDemandFactor(){
            int weather=LifeWeather;
            return (weather==2?1.13f:weather==3?1.22f:weather==1?1.04f:1f)*(LifeFestival ? .84f : 1f)*GameEventDemandFactor(economyDay);
        }
        float SeasonalProductScore(int id){
            int season=LifeSeason;float score=0;
            if(season==0&&(id==0||id>=15&&id<=19))score+=1.35f;
            if(season==1&&(id==42||id==17||id==18||id==15||id==16||id==2))score+=1.8f;
            if(season==2&&(id>=20&&id<=24||id>=30&&id<=34))score+=1.35f;
            if(season==3&&(id==24||id>=40&&id<=49))score+=1.65f;
            if(LifeFestival&&(id>=45&&id<=49||id==17||id==24))score+=1.4f;
            return score;
        }
        sealed class SeasonalSurface {public Renderer renderer;public Material original;public bool grass;}
        readonly List<SeasonalSurface> seasonalSurfaces=new List<SeasonalSurface>();
        int lifeAppliedSeason=-1,lifeAppliedFestival=-1;
        Material SeasonalMaterial(SeasonalSurface s){
            if(LifeSeason==0)return s.original;
            if(s.grass){
                return Mat(LifeSeason==1?new Color(.44f,.67f,.27f):LifeSeason==2?new Color(.54f,.51f,.27f):new Color(.76f,.83f,.85f));
            }
            return Mat(LifeSeason==1?new Color(.31f,.60f,.25f):LifeSeason==2?new Color(.79f,.43f,.19f):new Color(.60f,.72f,.73f));
        }
        void RegisterSeasonSurface(string name,Renderer renderer){
            bool grass=name=="Çim tabanı"||name=="Sol bahçe"||name=="Şehir zemin tabanı"||name=="Yeni mahalle zemin"||name=="Park zemini";
            if(!grass&&name!="Ağaç taç"&&name!="Ağaç yaprak"&&name!="Çiçek yaprağı")return;
            var surface=new SeasonalSurface{renderer=renderer,original=renderer.sharedMaterial,grass=grass};
            seasonalSurfaces.Add(surface);renderer.sharedMaterial=SeasonalMaterial(surface);
        }
        Transform lifeFestivalDecor;
        void BuildLifeCityDecor(){
            if(lifeFestivalDecor!=null)return;
            lifeFestivalDecor=new GameObject("Mevsim şenliği").transform;
            lifeFestivalDecor.SetParent(cityRoot,false);
            for(int i=0;i<8;i++){
                float x=-3.6f+i*1.03f;
                Box("Şenlik bayrağı",new Vector3(x,2.1f,-38.8f),new Vector3(.65f,.34f,.045f),i%2==0?brass:coral,lifeFestivalDecor);
                Box("Şenlik feneri",new Vector3(x,1.77f,-38.8f),new Vector3(.14f,.22f,.13f),ivory,lifeFestivalDecor);
            }
            Box("Şenlik askısı",new Vector3(0,2.35f,-38.8f),new Vector3(8.4f,.035f,.035f),metal,lifeFestivalDecor);
            for(int side=-1;side<=1;side+=2)
                Box("Şenlik direği",new Vector3(side*4.25f,1.15f,-38.8f),new Vector3(.11f,2.30f,.11f),metal,lifeFestivalDecor);
            lifeFestivalDecor.gameObject.SetActive(LifeFestival);
        }
        void ApplyLifeLighting(){
            if(cam==null||marketSun==null||!dynamicLighting)return;
            int weather=LifeWeather;
            if(weather!=0){
                float weight=weather==1 ? .24f : weather==2 ? .48f : .37f;
                Color cloud=weather==3?new Color(.77f,.83f,.89f):new Color(.43f,.51f,.61f);
                cam.backgroundColor=Color.Lerp(cam.backgroundColor,cloud,weight);
                RenderSettings.ambientLight=Color.Lerp(RenderSettings.ambientLight,new Color(.47f,.52f,.61f),weight);
                marketSun.intensity*=1f-weight*.62f;
            }
            float night=Mathf.SmoothStep(0f,1f,Mathf.Clamp01((economyElapsed/EconomyDaySeconds-.83f)/.17f));
            cam.backgroundColor=Color.Lerp(cam.backgroundColor,new Color(.13f,.19f,.32f),night*.8f);
            RenderSettings.ambientLight=Color.Lerp(RenderSettings.ambientLight,new Color(.29f,.33f,.45f),night*.6f);
            marketSun.intensity=Mathf.Lerp(marketSun.intensity,.43f,night);
            // Indoor ambient fill remains readable at closing time; no extra lights or shadows.
            if(!cityMode&&!depotView&&graphicsChoice>0)
                RenderSettings.ambientLight=Color.Lerp(RenderSettings.ambientLight,new Color(.61f,.62f,.60f),night*.24f);
        }
        const int LifeParticleMax=96;
        Transform weatherRoot;
        Mesh weatherMesh;
        MeshRenderer weatherRenderer;
        readonly Vector3[] weatherVertices=new Vector3[LifeParticleMax*4];
        readonly Vector3[] weatherNormals=new Vector3[LifeParticleMax*4];
        readonly float[] weatherX=new float[LifeParticleMax],weatherZ=new float[LifeParticleMax],weatherHeight=new float[LifeParticleMax];
        float lifeFxClock;
        int lifeFxType=-1,lifeFxCount=-1;
        void EnsureWeatherMesh(){
            if(weatherRoot!=null)return;
            weatherRoot=Root("Hava efektleri",Vector3.zero);
            weatherMesh=new Mesh{name="Weather dynamic mesh"};weatherMesh.MarkDynamic();
            weatherMesh.vertices=weatherVertices;
            for(int i=0;i<weatherNormals.Length;i++)weatherNormals[i]=Vector3.up;
            weatherMesh.normals=weatherNormals;
            weatherRoot.gameObject.AddComponent<MeshFilter>().sharedMesh=weatherMesh;
            weatherRenderer=weatherRoot.gameObject.AddComponent<MeshRenderer>();
            weatherRenderer.shadowCastingMode=ShadowCastingMode.Off;weatherRenderer.receiveShadows=false;
            for(int i=0;i<LifeParticleMax;i++){
                weatherX[i]=Mathf.Repeat(i*.618034f,1f);weatherZ[i]=Mathf.Repeat(i*.414214f,1f);
                weatherHeight[i]=Mathf.Repeat(i*.732051f,1f)*7f;
            }
        }
        void ConfigureWeatherMesh(int weather,int count){
            if(weather==lifeFxType&&count==lifeFxCount)return;
            lifeFxType=weather;lifeFxCount=count;
            int[] triangles=new int[count*12];
            for(int i=0;i<count;i++){
                int a=i*4,t=i*12;
                triangles[t]=a;triangles[t+1]=a+1;triangles[t+2]=a+2;triangles[t+3]=a;triangles[t+4]=a+2;triangles[t+5]=a+3;
                triangles[t+6]=a+2;triangles[t+7]=a+1;triangles[t+8]=a;triangles[t+9]=a+3;triangles[t+10]=a+2;triangles[t+11]=a;
            }
            weatherMesh.triangles=triangles;
            weatherRenderer.sharedMaterial=Mat(weather==3?new Color(.95f,.97f,1f):new Color(.61f,.76f,.87f));
        }
        void TickLifeVisual(float dt){
            if(lifeAppliedSeason!=LifeSeason){
                lifeAppliedSeason=LifeSeason;
                foreach(var s in seasonalSurfaces)if(s.renderer!=null)s.renderer.sharedMaterial=SeasonalMaterial(s);
            }
            if(lifeAppliedFestival!=(LifeFestival?1:0)){
                lifeAppliedFestival=LifeFestival?1:0;
                if(lifeFestivalDecor!=null)lifeFestivalDecor.gameObject.SetActive(LifeFestival);
            }
            int weather=LifeWeather;
            bool show=mobilePage==0&&insideBranch<0&&!buildMode&&(weather==2||weather==3)&&graphicsChoice>0&&cam!=null;
            if(!show){if(weatherRoot!=null)weatherRoot.gameObject.SetActive(false);lifeFxClock=0;return;}
            EnsureWeatherMesh();weatherRoot.gameObject.SetActive(true);
            lifeFxClock+=dt;if(lifeFxClock<.05f)return;float step=Mathf.Min(lifeFxClock,.15f);lifeFxClock=0;
            int count=graphicsChoice==2?96:48;
            ConfigureWeatherMesh(weather,count);
            Vector3 center=depotView?new Vector3(4,0,-15):cityMode?player.position:new Vector3(Mathf.Clamp(cam.transform.position.x-8f,-5f,MarketMaxX),0,-10.9f);
            float width=Mathf.Clamp(cam.orthographicSize*2f,14f,42f),depth=cityMode?17f:depotView?7f:5.6f;
            weatherRoot.position=center;
            Vector3 right=cam.transform.right;
            float size=weather==3 ? .11f : .027f,length=weather==3 ? .13f : .60f;
            for(int i=0;i<count;i++){
                weatherHeight[i]=Mathf.Repeat(weatherHeight[i]-(weather==3?1.15f:7.6f)*step,7f);
                Vector3 p=new Vector3((weatherX[i]-.5f)*width+Mathf.Sin(weatherHeight[i]*.75f+i)*.3f,.12f+weatherHeight[i],(weatherZ[i]-.5f)*depth);
                Vector3 side=right*size,up=Vector3.up*length+right*(weather==3 ? .035f : .13f);
                int a=i*4;weatherVertices[a]=p-side;weatherVertices[a+1]=p+side;weatherVertices[a+2]=p+side+up;weatherVertices[a+3]=p-side+up;
            }
            weatherMesh.vertices=weatherVertices;
            weatherMesh.bounds=new Bounds(new Vector3(0,3.8f,0),new Vector3(width+3f,9f,depth+2f));
        }
        void DestroyLifeVisuals(){
            if(weatherMesh!=null)Destroy(weatherMesh);
            if(weatherRoot!=null)Destroy(weatherRoot.gameObject);
            seasonalSurfaces.Clear();
        }
        string LifeHUDText()=>SeasonNames[LifeSeason]+" • "+WeatherNames[LifeWeather]+(LifeFestival?" • Şenlik":LifeDay==3||LifeDay==5?" • Etkinlik":"");
        void LifeGUI(float x,float y,float width){
            float left=x+20,area=width-40;
            GUI.Label(new Rect(left,y+99,area,32),$"YIL {LifeYear} • {SeasonNames[LifeSeason]} • {LifeDay}/7. gün",heading);
            DrawMeter(new Rect(left,y+139,area,10),((LifeDay-1)+economyElapsed/EconomyDaySeconds)/7f);
            GUI.Label(new Rect(left,y+166,area,32),"HAVA: "+WeatherNames[LifeWeather],heading);
            float next=60f-(economyElapsed%60f);
            GUI.Label(new Rect(left,y+202,area,28),$"Sonraki hava aralığı: {Mathf.CeilToInt(next)} sn • Saat {MarketTimeText()}",small);
            GUI.Label(new Rect(left,y+239,area,28),LifeFestival?"BUGÜN: "+FestivalNames[LifeSeason]:"Yaklaşan: "+FestivalNames[LifeSeason]+" • "+(7-LifeDay)+" gün sonra",small);
            GUI.Label(new Rect(left,y+279,area,28),"Öne çıkan ürünler: "+(LifeSeason==0?"Sebze ve meyve":LifeSeason==1?"Dondurma, meyve, süt":LifeSeason==2?"Kuru gıda, et":"Kahve, donmuş ürün, fırın"),small);
            GUI.Label(new Rect(left,y+316,area,28),$"Hava / etkinlik geliş aralığı çarpanı: %{LifeDemandFactor()*100f:0}",small);
            GUI.Label(new Rect(left,y+357,area,82),"7 gün bir mevsim, 28 gün bir yıl. Hava 60 oyun saniyesinde yeniden hesaplanır. Orta/yüksek grafiklerde dış mekân yağmur ve kar efektleri gösterilir.",uiMuted);
        }
    }
}
