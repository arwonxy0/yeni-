using UnityEngine;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        readonly bool[] branchCashier=new bool[BranchCount];
        readonly int[] branchManualSales=new int[BranchCount],branchVisits=new int[BranchCount];
        readonly Transform[] branchInterior=new Transform[BranchCount],branchClerk=new Transform[BranchCount],branchLead=new Transform[BranchCount];
        readonly Transform[] branchCustomer=new Transform[BranchCount],branchGoodsRoot=new Transform[BranchCount],branchHeldItem=new Transform[BranchCount];
        readonly Transform[][] branchGoods=new Transform[BranchCount][];
        readonly int[] branchRenderedProduct={-1,-1,-1},branchRenderedStock={-1,-1,-1};
        int insideBranch=-1,branchCustomerPhase;
        float branchCustomerAnim,branchCashierWalk,branchManagerWalk,branchWait,branchServeClock;
        bool branchLocalPanel;
        Vector3 branchCityReturn;
        int BranchCashierCost(int id)=>180+id*120;
        int BranchCashierPayroll(){int total=0;for(int id=0;id<branchCount;id++)if(branchCashier[id])total+=11+id*4;return total;}
        Vector3 BranchOrigin(int id)=>new Vector3(0,0,-88f-id*30f);
        Vector3 BranchLocal(int id,float x,float z)=>BranchOrigin(id)+new Vector3(x,0,z);
        void LoadFranchisePro(){
            for(int id=0;id<branchCount;id++){
                branchCashier[id]=PlayerPrefs.GetInt("MM.branchCashier"+id,0)==1;
                branchManualSales[id]=Mathf.Max(0,PlayerPrefs.GetInt("MM.branchManualSales"+id,0));
                branchVisits[id]=Mathf.Max(0,PlayerPrefs.GetInt("MM.branchVisits"+id,0));
            }
        }
        void SaveFranchisePro(){
            for(int id=0;id<BranchCount;id++){
                PlayerPrefs.SetInt("MM.branchCashier"+id,branchCashier[id]?1:0);
                PlayerPrefs.SetInt("MM.branchManualSales"+id,branchManualSales[id]);
                PlayerPrefs.SetInt("MM.branchVisits"+id,branchVisits[id]);
            }
        }
        static readonly string[] BranchProKeys={"branchCashier","branchManualSales","branchVisits"};
        bool BranchBlocked(Vector3 p){
            if(insideBranch<0)return true;
            Vector3 local=p-BranchOrigin(insideBranch);
            return Mathf.Abs(local.x)>6.35f||Mathf.Abs(local.z)>4.85f||
                InBox(local,new Vector3(-3.4f,0,1.4f),1.25f,1.00f)||
                InBox(local,new Vector3(3.55f,0,1.25f),1.12f,.85f)||
                InBox(local,new Vector3(-3.8f,0,-2.8f),1.10f,.72f);
        }
        void BuildBranchInterior(int id){
            if(branchInterior[id]!=null)return;
            Transform root=Root("Şube iç mekânı "+id,BranchOrigin(id));branchInterior[id]=root;
            Color accent=CityBranchColors[id];
            Box("Şube temel",new Vector3(0,-.17f,0),new Vector3(14,.32f,11),ink,root);
            // Checker tiles are combined into two mesh batches by the existing tile builder only in main market.
            // Here there are just two large floor panels to keep the separate interior inexpensive.
            Box("Şube zemin",new Vector3(0,-.025f,0),new Vector3(13.6f,.06f,10.6f),ivory,root);
            Box("Şube koridor",new Vector3(0,.01f,0),new Vector3(3.1f,.018f,10.4f),Color.Lerp(accent,ivory,.82f),root);
            Box("Şube arka duvar",new Vector3(0,.84f,5.25f),new Vector3(13.8f,1.68f,.22f),accent,root);
            Box("Şube yan duvar",new Vector3(-6.8f,.84f,0),new Vector3(.22f,1.68f,10.5f),accent,root);
            Box("Şube üst şerit",new Vector3(0,1.75f,5.25f),new Vector3(13.8f,.14f,.29f),brass,root);
            for(int j=0;j<4;j++){
                Box("Vitrin çerçevesi",new Vector3(-5.0f+j*3.25f,1.08f,5.11f),new Vector3(2.6f,.80f,.05f),ink,root);
                Box("Vitrin camı",new Vector3(-5.0f+j*3.25f,1.08f,5.06f),new Vector3(2.42f,.64f,.04f),new Color(.56f,.76f,.82f),root);
            }
            RoundBox("Şube satış rafı",new Vector3(-3.4f,.42f,1.4f),new Vector3(2.25f,.84f,1.70f),timber,root);
            Box("Şube raf üstü",new Vector3(-3.4f,.87f,1.4f),new Vector3(2.32f,.11f,1.76f),accent,root);
            Box("Şube raf etiket şeridi",new Vector3(-3.4f,.65f,.52f),new Vector3(2.20f,.17f,.035f),brass,root);
            RoundBox("Şube kasası",new Vector3(3.55f,.42f,1.25f),new Vector3(2.05f,.84f,1.40f),accent,root);
            Box("Şube tezgâhı",new Vector3(3.55f,.87f,1.25f),new Vector3(2.12f,.10f,1.48f),ivory,root);
            RoundBox("POS ekranı",new Vector3(3.62f,1.06f,1.51f),new Vector3(.56f,.31f,.16f),ink,root);
            RoundBox("Şube depo istasyonu",new Vector3(-3.8f,.36f,-2.8f),new Vector3(1.85f,.72f,1.15f),metal,root);
            for(int k=0;k<3;k++)RoundBox("Depo kolisi",new Vector3(-4.38f+k*.55f,.91f,-2.8f),new Vector3(.48f,.38f,.46f),wood,root);
            Box("Giriş paspası",new Vector3(0,.024f,-4.25f),new Vector3(2.3f,.024f,.72f),accent,root);
            branchGoodsRoot[id]=new GameObject("Şube stok görselleri").transform;branchGoodsRoot[id].SetParent(root,false);
            root.gameObject.SetActive(false);
        }
        void SyncBranchVisuals(int id){
            BuildBranchInterior(id);
            if(branchRenderedProduct[id]!=branchProduct[id]){
                Transform goodsRoot=branchGoodsRoot[id];
                for(int j=goodsRoot.childCount-1;j>=0;j--){var child=goodsRoot.GetChild(j);child.gameObject.SetActive(false);Destroy(child.gameObject);}
                branchGoods[id]=new Transform[30];
                for(int j=0;j<30;j++)branchGoods[id][j]=Product(branchProduct[id],new Vector3(-4.20f+(j%5)*.40f,.99f+(j/15)*.20f,.88f+((j/5)%3)*.51f),.28f,goodsRoot);
                branchRenderedProduct[id]=branchProduct[id];branchRenderedStock[id]=-1;
            }
            if(branchRenderedStock[id]!=branchStock[id]){
                branchRenderedStock[id]=branchStock[id];
                for(int j=0;j<branchGoods[id].Length;j++)SetVisible(branchGoods[id][j],j<branchStock[id]);
            }
            if(branchManager[id]&&branchLead[id]==null){
                branchLead[id]=Person("Şube yöneticisi",BranchLocal(id,-3.8f,-1.7f),new Color(.23f,.58f,.37f));branchLead[id].SetParent(branchInterior[id],true);
            }
            if(branchCashier[id]&&branchClerk[id]==null){
                branchClerk[id]=Person("Şube kasiyeri",BranchLocal(id,3.55f,2.4f),new Color(.49f,.33f,.71f));branchClerk[id].SetParent(branchInterior[id],true);
            }
        }
        void EnterBranch(int id){
            if(!cityMode||insideBranch>=0||id<0||id>=branchCount)return;
            branchCityReturn=cityDoors[id].position;
            insideBranch=id;cityBranchPanel=false;branchLocalPanel=false;
            cityRoot.gameObject.SetActive(false);
            SyncBranchVisuals(id);branchInterior[id].gameObject.SetActive(true);
            player.position=BranchLocal(id,0,-3.7f);
            branchCustomerPhase=0;branchServeClock=0;branchWait=0;branchClock[id]=0;
            branchVisits[id]=EmpireInt((long)branchVisits[id]+1);ResetCityPointer();UpdateBranchCamera(true);Save();
        }
        void ResetBranchCustomer(int id){
            if(branchHeldItem[id]!=null){branchHeldItem[id].gameObject.SetActive(false);Destroy(branchHeldItem[id].gameObject);branchHeldItem[id]=null;}
            if(branchCustomer[id]!=null)branchCustomer[id].gameObject.SetActive(false);
            branchCustomerPhase=0;branchServeClock=0;branchWait=0;
        }
        void ExitBranch(){
            if(insideBranch<0)return;
            int id=insideBranch;ResetBranchCustomer(id);
            branchInterior[id].gameObject.SetActive(false);insideBranch=-1;branchLocalPanel=false;
            cityRoot.gameObject.SetActive(true);UpdateCityStatus();player.position=branchCityReturn;
            cityNearBranch=id;ResetCityPointer();UpdateCityCamera(1f,true);Save();
        }
        void UpdateBranchCamera(bool snap=false){
            Vector3 offset=new Vector3(7,15,-18);
            Vector3 target=BranchOrigin(insideBranch)+offset;
            cam.transform.position=target;cam.transform.LookAt(BranchOrigin(insideBranch));
            cam.orthographicSize=Mathf.Max(7.7f,11.4f/Mathf.Max(.1f,cam.aspect));
        }
        bool BranchCustomerWalk(int id,Vector3 target,float dt){
            Transform body=branchCustomer[id];Vector3 before=body.position,delta=target-before;
            if(delta.sqrMagnitude>.0001f)body.rotation=Quaternion.LookRotation(delta);
            body.position=Vector3.MoveTowards(before,target,2.8f*dt);
            Animate(body,(body.position-before).sqrMagnitude>.000001f,ref branchCustomerAnim,dt);
            return (body.position-target).sqrMagnitude<.0025f;
        }
        void RecordBranchSale(int id,bool manual){
            if(branchStock[id]<=0)return;
            int paid=prices[branchProduct[id]];
            branchStock[id]--;branchSales[id]=EmpireInt((long)branchSales[id]+1);branchIncome[id]=EmpireInt((long)branchIncome[id]+paid);branchRevenue=EmpireInt((long)branchRevenue+paid);branchUnits=EmpireInt((long)branchUnits+1);money=EmpireInt((long)money+paid);
            TrackBranchSale(id,paid);
            if(manual)branchManualSales[id]=EmpireInt((long)branchManualSales[id]+1);
            QueueCheckpoint();
        }
        void TickBranchInterior(float dt){
            int id=insideBranch;if(id<0)return;
            SyncBranchVisuals(id);
            if(branchLead[id]!=null)Animate(branchLead[id],false,ref branchManagerWalk,dt);
            if(branchClerk[id]!=null)Animate(branchClerk[id],false,ref branchCashierWalk,dt);
            if(branchCustomerPhase==0){
                branchClock[id]+=dt;
                if(branchClock[id]<Mathf.Max(2f,BranchSaleInterval(id)*.45f))return;
                branchClock[id]=0;
                if(branchStock[id]<=0)return;
                if(branchCustomer[id]==null){
                    branchCustomer[id]=Person("Müşteri",BranchLocal(id,0,-4.3f),new Color(.85f,.50f,.24f));branchCustomer[id].SetParent(branchInterior[id],true);
                }
                branchCustomer[id].position=BranchLocal(id,0,-4.3f);branchCustomer[id].gameObject.SetActive(true);branchCustomerPhase=1;
            }
            switch(branchCustomerPhase){
                case 1:if(BranchCustomerWalk(id,BranchLocal(id,-1.85f,-.2f),dt))branchCustomerPhase=2;break;
                case 2:
                    if(BranchCustomerWalk(id,BranchLocal(id,-1.85f,1.4f),dt)){
                        if(branchStock[id]<=0){branchCustomerPhase=6;break;}
                        branchHeldItem[id]=Product(branchProduct[id],new Vector3(0,.85f,.48f),.23f,branchCustomer[id]);
                        branchCustomerPhase=3;
                    }break;
                case 3:if(BranchCustomerWalk(id,BranchLocal(id,0,-.2f),dt))branchCustomerPhase=4;break;
                case 4:if(BranchCustomerWalk(id,BranchLocal(id,2.05f,.1f),dt)){branchCustomerPhase=5;branchWait=0;branchServeClock=0;}break;
                case 5:
                    branchWait+=dt;
                    bool manual=(player.position-BranchLocal(id,2.05f,1.25f)).sqrMagnitude<2.8f;
                    if(manual||branchCashier[id])branchServeClock+=dt;else branchServeClock=0;
                    if(branchServeClock>=.85f&&branchStock[id]>0){
                        RecordBranchSale(id,manual);PlayCharacterAction(manual?player:branchClerk[id],3);
                        message="Şube satışı: +"+prices[branchProduct[id]]+" ₺";SmartSound(true);Save();
                        branchCustomerPhase=6;
                    }else if(branchWait>=40f||branchStock[id]<=0)branchCustomerPhase=6;
                    if(branchCustomerPhase==6&&branchHeldItem[id]!=null){branchHeldItem[id].gameObject.SetActive(false);Destroy(branchHeldItem[id].gameObject);branchHeldItem[id]=null;}
                    break;
                case 6:if(BranchCustomerWalk(id,BranchLocal(id,0,-.2f),dt))branchCustomerPhase=7;break;
                case 7:if(BranchCustomerWalk(id,BranchLocal(id,0,-4.3f),dt))ResetBranchCustomer(id);break;
            }
        }
        void BranchInteriorGUI(float w,float h,float scale,Rect safe){
            int id=insideBranch;
            if(branchLocalPanel){
                float width=Mathf.Min(710,w-40),x=(w-width)*.5f,y=(h-470)*.5f;
                DrawPremiumBackdrop(w,h);GUI.Box(new Rect(x,y,width,470),"",panel);
                GUI.Label(new Rect(x+18,y+8,width-100,34),"ŞUBE YÖNETİMİ",heading);
                if(GUI.Button(new Rect(x+width-85,y+8,68,34),"KAPAT",secondaryButton)){branchLocalPanel=false;ResetCityPointer();return;}
                FranchiseGUI(x,y,width);return;
            }
            PremiumHUD(w,h);
            GUI.Box(new Rect(w*.5f-220,14,440,48),"",panel);
            GUI.Label(new Rect(w*.5f-208,20,245,36),BranchNames[id],heading);
            if(GUI.Button(new Rect(w*.5f+44,20,164,36),"ŞEHRE ÇIK",secondaryButton)){ExitBranch();return;}
            if(GUI.Button(new Rect(w-243,96,229,42),"YÖNETİM",secondaryButton)){branchPage=id;branchLocalPanel=true;ResetCityPointer();return;}
            if(GUI.Button(new Rect(w-243,145,229,42),"DURAKLAT",secondaryButton)){OpenPause();return;}
            LabelAt(BranchLocal(id,-3.4f,1.4f)+Vector3.up*1.6f,ProductName(branchProduct[id])+" "+branchStock[id]+"/"+BranchCapacity(id),scale);
            LabelAt(BranchLocal(id,3.55f,1.25f)+Vector3.up*1.9f,branchCustomerPhase==5?"KASA • Müşteri bekliyor":"KASA",scale);
            LabelAt(BranchLocal(id,-3.8f,-2.8f)+Vector3.up*1.55f,"MERKEZDEN TEDARİK",scale);
            bool near=(player.position-BranchLocal(id,-3.8f,-1.55f)).sqrMagnitude<3.0f;
            GUI.enabled=near&&reserve[branchProduct[id]]>0&&branchStock[id]<BranchCapacity(id);
            if(GUI.Button(new Rect(w-285,h-79,271,63),"DEPODAN +4 ÜRÜN",btn)){
                if(TransferBranchStock(id,4,false)>0){SyncBranchVisuals(id);Save();}
            }
            GUI.enabled=true;
            Vector2 o=dragging?new Vector2((origin.x-safe.x)/scale,(safe.yMax-origin.y)/scale):new Vector2(78,h-79);
            DrawPremiumStick(o);DrawStatusToast(w,h);
        }
    }
}
