using UnityEngine;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        const int MaxBasket=8;
        static readonly string[] BuyerNames={"Normal","Sabırsız","Aile","VIP","Toplu sipariş"};
        readonly int[] profileSales=new int[5],profileLost=new int[5];
        int vipTips,specialOrders,specialUnits;
        float satisfactionScore=3.5f;
        void LoadCustomerStats(){
            satisfactionScore=Mathf.Clamp(PlayerPrefs.GetFloat("MM.satisfactionScore",ratingVotes>0?(float)ratingPoints/ratingVotes:3.5f),1f,5f);
            LoadCustomerPro();
            vipTips=Mathf.Max(0,PlayerPrefs.GetInt("MM.vipTips",0));
            specialOrders=Mathf.Max(0,PlayerPrefs.GetInt("MM.specialOrders",0));
            specialUnits=Mathf.Max(0,PlayerPrefs.GetInt("MM.specialUnits",0));
            for(int k=0;k<BuyerNames.Length;k++){
                profileSales[k]=Mathf.Max(0,PlayerPrefs.GetInt("MM.profileSales"+k,0));
                profileLost[k]=Mathf.Max(0,PlayerPrefs.GetInt("MM.profileLost"+k,0));
            }
        }
        void SaveCustomerStats(){
            SaveCustomerPro();
            PlayerPrefs.SetFloat("MM.satisfactionScore",satisfactionScore);
            PlayerPrefs.SetInt("MM.vipTips",vipTips);PlayerPrefs.SetInt("MM.specialOrders",specialOrders);PlayerPrefs.SetInt("MM.specialUnits",specialUnits);
            for(int k=0;k<BuyerNames.Length;k++){
                PlayerPrefs.SetInt("MM.profileSales"+k,profileSales[k]);PlayerPrefs.SetInt("MM.profileLost"+k,profileLost[k]);
            }
        }
        static float BuyerVisualMotion(float distance,float dt,float speed){
            if(dt<=0f||speed<=0f||distance<=.001f)return 0f;
            return Mathf.Clamp01(distance/(dt*speed));
        }
        static float BuyerVisualStep(float distance,int profile,bool cart){
            // Shorter family/cart strides, quicker steps for express customers.
            float cadence=cart?4.5f:profile==1?4.2f:profile==2?4.0f:3.75f;
            return Mathf.Clamp(distance,0f,.40f)*cadence;
        }
        static float BuyerStrideAngle(int profile,bool cart)=>cart?25f:profile==1?35f:profile==2?29f:32f;
        static float BuyerIdleGlance(float clock,float wait,int profile,bool cart){
            float amount=cart?8f:profile==1?12f:10f;
            float concern=Mathf.Clamp01(wait/25f);
            return Mathf.Sin(clock*(profile==1?1.65f:1.10f))*(amount+concern*4f);
        }
        void AnimateMarketBuyer(Customer b,Vector3 before,float dt){
            float distance=Vector3.Distance(b.body.position,before);
            bool moving=distance>.001f;
            if(premiumRigs.TryGetValue(b.body,out PremiumRig rig)){
                rig.marketBuyer=true;rig.buyerMotion=BuyerVisualMotion(distance,dt,b.speed);
                rig.buyerStep=BuyerVisualStep(distance,b.profile,b.cart);
                rig.buyerPhase=b.phase;rig.buyerProfile=b.profile;
                rig.buyerWait=b.phase==5?b.checkoutWait:b.phase==1?b.wait:0f;
            }
            Animate(b.body,moving,ref b.walk,dt);
        }
        void SetupBuyerProfile(Customer b){
            int roll=Random.Range(0,100);
            b.profile=roll<35?0:roll<55?1:roll<75?2:roll<90?3:4;
            if(!expanded&&b.profile==4)b.profile=0;
            b.requestProduct=-1;b.wait=0;b.checkoutWait=0;b.nextQueueYield=5f;
            switch(b.profile){
                case 1:b.desiredCount=1;b.patience=18f;b.speed=3.35f;break;
                case 2:b.desiredCount=Random.Range(3,5);b.patience=55f;b.speed=2.65f;break;
                case 3:b.desiredCount=Random.Range(2,4);b.patience=35f;b.speed=3.05f;break;
                case 4:b.desiredCount=Random.Range(4,6);b.patience=65f;b.speed=2.85f;
                    int unlocked=0;
                    for(int id=0;id<ProductCount;id++)if(IsUnlocked(id))unlocked++;
                    int pick=Random.Range(0,unlocked);
                    for(int id=0;id<ProductCount;id++)if(IsUnlocked(id)&&pick--==0){b.requestProduct=id;break;}
                    break;
                default:b.desiredCount=Random.Range(1,4);b.patience=40f;b.speed=2.95f;break;
            }
            if(!expanded)b.desiredCount=Mathf.Min(b.desiredCount,2);
        }
        bool CanFillBuyer(Customer b){
            return BuyerAffordable(b);
        }
        static bool CountCheckoutWait(float distanceSquared,float stalledSeconds)=>distanceSquared<1f||stalledSeconds>=3f;
        static bool QueueCanYield(int phase,bool affordable,bool hasItem)=>phase==1&&affordable&&!hasItem;
        bool YieldSpecialQueue(Customer b,int q){
            if(q!=0||CanFillBuyer(b)||b.wait<b.nextQueueYield||shelfQueue.Count<2)return false;
            for(int j=1;j<shelfQueue.Count;j++){
                Customer candidate=shelfQueue[j];
                if(candidate.phase!=1||candidate.hasItem||!QueueCanYield(candidate.phase,CanFillBuyer(candidate),candidate.hasItem))continue;
                // Promote just the first serviceable waiting customer; preserve all other queue positions in order.
                b.nextQueueYield=b.wait+2f;
                shelfQueue.RemoveAt(j);shelfQueue.Insert(0,candidate);
                b.queueSlot=-1;candidate.queueSlot=-1;
                routeRecovery.Remove(b.body);routeRecovery.Remove(candidate.body);
                return true;
            }
            return false;
        }
        bool ReserveSpecialBuyer(Customer b){
            if(b.profile!=4)return false;
            if(!CanFillBuyer(b))return true;
            int id=b.requestProduct;
            int normal=ProductPrice(id),locked=ApplyBuyerDiscount(normal,b.couponPercent);
            b.basketSaving=(normal-locked)*b.desiredCount;
            ChangeStock(id,-b.desiredCount);
            for(int slot=0;slot<b.desiredCount;slot++){b.basket[slot]=id;b.basketPrices[slot]=locked;}
            b.basketCount=b.desiredCount;b.hasItem=true;return true;
        }
        int BuyerTip(Customer b,int amount){
            return b.profile==3&&b.wait+b.checkoutWait<=25f?Mathf.Max(1,Mathf.RoundToInt(amount*.10f)):0;
        }
        int serviceDay,serviceLastDay;
        // sold, lost, rating sum, total seconds (rounded per completed customer)
        readonly int[] serviceToday=new int[4],serviceYesterday=new int[4];
        static float ServiceSuccess(int sold,int lost){
            long total=(long)Mathf.Max(0,sold)+Mathf.Max(0,lost);
            return total==0?0f:Mathf.Max(0,sold)/(float)total;
        }
        static float ServiceAverage(int sum,int sold,int lost){
            long total=(long)Mathf.Max(0,sold)+Mathf.Max(0,lost);
            return total==0?0f:Mathf.Max(0,sum)/(float)total;
        }
        void LoadServiceReport(){
            serviceDay=PlayerPrefs.GetInt("MM.serviceDay",0);
            serviceLastDay=Mathf.Clamp(PlayerPrefs.GetInt("MM.serviceLastDay",0),0,economyDay);
            for(int i=0;i<4;i++){
                serviceToday[i]=serviceDay==economyDay?Mathf.Max(0,PlayerPrefs.GetInt("MM.serviceToday"+i,0)):0;
                serviceYesterday[i]=Mathf.Max(0,PlayerPrefs.GetInt("MM.serviceYesterday"+i,0));
            }
            serviceDay=economyDay;
        }
        void SaveServiceReport(){
            PlayerPrefs.SetInt("MM.serviceDay",serviceDay);PlayerPrefs.SetInt("MM.serviceLastDay",serviceLastDay);
            for(int i=0;i<4;i++){PlayerPrefs.SetInt("MM.serviceToday"+i,serviceToday[i]);PlayerPrefs.SetInt("MM.serviceYesterday"+i,serviceYesterday[i]);}
        }
        void RecordServiceResult(bool sold,int stars,float wait){
            if(serviceDay!=economyDay){System.Array.Clear(serviceToday,0,4);serviceDay=economyDay;}
            int kind=sold?0:1;
            serviceToday[kind]=EmpireInt((long)serviceToday[kind]+1);
            serviceToday[2]=EmpireInt((long)serviceToday[2]+Mathf.Clamp(stars,1,5));
            int seconds=float.IsNaN(wait)||float.IsInfinity(wait)?0:Mathf.RoundToInt(Mathf.Clamp(wait,0f,1200f));
            serviceToday[3]=EmpireInt((long)serviceToday[3]+seconds);
        }
        void CloseServiceReport(){
            System.Array.Copy(serviceToday,serviceYesterday,4);System.Array.Clear(serviceToday,0,4);
            serviceLastDay=economyDay;serviceDay=EmpireInt((long)economyDay+1);
        }
        void DrawServiceReportRow(float left,float y,float area,string label,int[] data){
            GUI.DrawTexture(new Rect(left,y,area,105),premiumDarkTex);
            GUI.Label(new Rect(left+12,y+4,area-24,28),label,heading);
            long total=(long)data[0]+data[1];
            GUI.Label(new Rect(left+12,y+33,area-24,25),$"Alışveriş {data[0]} • Vazgeçen {data[1]} • Başarı %{ServiceSuccess(data[0],data[1])*100f:0}",small);
            GUI.Label(new Rect(left+12,y+59,area-24,25),total==0?"Henüz müşteri sonucu yok":$"Puan {Mathf.Clamp(ServiceAverage(data[2],data[0],data[1]),1f,5f):0.0}/5 • Bekleme {ServiceAverage(data[3],data[0],data[1]):0.0} sn",uiMuted);
            DrawToneMeter(new Rect(left+12,y+90,area-24,5),ServiceSuccess(data[0],data[1]),premiumAccentTex);
        }
        void ServiceReportGUI(float x,float y,float width){
            float left=x+20,area=width-40;
            DrawServiceReportRow(left,y+148,area,"BUGÜN • Gün "+economyDay,serviceToday);
            if(serviceLastDay>0)DrawServiceReportRow(left,y+266,area,"ÖNCEKİ GÜN • Gün "+serviceLastDay,serviceYesterday);
            else GUI.Label(new Rect(left,y+272,area,42),"İlk ölçüm günü henüz tamamlanmadı.",uiMuted);
            GUI.Label(new Rect(left,y+393,area,53),"Ana market müşterileri; raf ve kasa bekleme süreleri. Ölçüm bu sürümden itibaren başlar. Şubeler ve özel siparişler hariç.",uiMuted);
        }
        void BuyerSaleStats(Customer b,int count,int paid){
            int tip=BuyerTip(b,paid);
            if(tip>0){money=EmpireInt((long)money+tip);bonuses=EmpireInt((long)bonuses+tip);vipTips=EmpireInt((long)vipTips+tip);}
            profileSales[b.profile]=EmpireInt((long)profileSales[b.profile]+1);
            if(b.profile==4){specialOrders=EmpireInt((long)specialOrders+1);specialUnits=EmpireInt((long)specialUnits+count);}
            float wait=b.wait+b.checkoutWait;
            int stars=wait<7f?5:wait<15f?4:wait<25f?3:2;
            if(b.profile==1&&wait>12f)stars=Mathf.Min(stars,2);
            if(b.personalCount>0&&!b.personalSatisfied)stars=Mathf.Min(stars,3);
            if(Hygiene<.50f)stars=Mathf.Max(1,stars-1);
            CustomerProSale(b,count,stars);MarketingSale(b,paid);RecordRating(stars);RecordServiceResult(true,stars,wait);
        }
        void BuyerLostStats(Customer b){profileLost[b.profile]=EmpireInt((long)profileLost[b.profile]+1);CustomerProLost(b);RecordRating(1);RecordServiceResult(false,1,b.wait+b.checkoutWait);}
        void CustomerWorldLabels(float scale){
            if(Event.current.type!=EventType.Repaint)return;
            foreach(var b in buyers){
                if(b.phase==9||b.phase==7||b.phase==8||b.phase==20||b.phase==21)continue;
                string label=(b.loyal?"Sadık • ":"")+BuyerNames[b.profile];
                if(b.couponPercent>0)label+=" %"+b.couponPercent;
                if(b.phase==5&&b.checkoutWait>=8f)label="Kasada bekliyor • "+b.basketCount+" ürün";
                else if(b.phase==1&&b.profile==4&&b.requestProduct>=0)label=ProductName(b.requestProduct)+" "+b.desiredCount+" adet";
                else if(b.hasItem)label+=" • "+b.basketCount+"/"+b.desiredCount+" ürün";
                else if(b.phase==1)label=PersonalListLabel(b)+" • "+b.desiredCount+" ürün";
                LabelAt(b.body.position+Vector3.up*1.82f,label,scale);
            }
        }
        void CustomerStatsGUI(float x,float y,float width){
            float left=x+20,area=width-40;
            string[] tabs={"PROFİLLER","SADAKAT / BÜTÇE","ALIŞVERİŞ LİSTESİ","GÜNLÜK RAPOR"};
            for(int i=0;i<tabs.Length;i++)if(PremiumNav(new Rect(left+i*area/4,y+99,area/4-4,34),tabs[i],customerPage==i))customerPage=i;
            if(customerPage==3){ServiceReportGUI(x,y,width);return;}
            if(customerPage==2){CustomerRevolutionGUI(x,y,width);return;}
            if(customerPage==1){CustomerProGUI(x,y,width);return;}
            GUI.Label(new Rect(left,y+140,area,28),$"MEMNUNİYET • {satisfactionScore:0.0}/5",heading);
            DrawMeter(new Rect(left,y+174,area,10),satisfactionScore/5f);
            GUI.Label(new Rect(left,y+189,area,26),$"Tüm zamanlar: {(ratingVotes>0?(float)ratingPoints/ratingVotes:0f):0.0}/5 • Ayrılan {lostCustomers}",small);
            for(int k=0;k<BuyerNames.Length;k++){
                float yy=y+219+k*32;
                GUI.DrawTexture(new Rect(left,yy,area,28),premiumDarkTex);
                GUI.Label(new Rect(left+10,yy,area-250,32),BuyerNames[k],small);
                GUI.Label(new Rect(left+area-235,yy,220,32),$"Satış {profileSales[k]} • Ayrılan {profileLost[k]}",small);
            }
            GUI.Label(new Rect(left,y+388,area,29),$"VIP bahşişi: {vipTips} ₺ • Toplu sipariş: {specialOrders} / {specialUnits} ürün",small);
            GUI.Label(new Rect(left,y+420,area,30),"Profil istatistikleri v2.5 sonrası tutulur.",uiMuted);
        }
    }
}
