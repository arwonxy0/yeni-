using UnityEngine;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        int loyalVisits,loyalSales,loyalPool,budgetLimited,fulfilledLists,partialLists,customerPage;
        static readonly string[] PreferenceNames={"Karışık","Taze gıda","Temel gıda","Ev ihtiyaçları","Elektronik"};
        void LoadCustomerPro(){
            loyalVisits=Mathf.Max(0,PlayerPrefs.GetInt("MM.loyalVisits",0));
            loyalSales=Mathf.Max(0,PlayerPrefs.GetInt("MM.loyalSales",0));
            loyalPool=Mathf.Clamp(PlayerPrefs.GetInt("MM.loyalPool",0),0,100);
            budgetLimited=Mathf.Max(0,PlayerPrefs.GetInt("MM.budgetLimited",0));
            fulfilledLists=Mathf.Max(0,PlayerPrefs.GetInt("MM.fulfilledLists",0));
            partialLists=Mathf.Max(0,PlayerPrefs.GetInt("MM.partialLists",0));
            familyOrders=Mathf.Max(0,PlayerPrefs.GetInt("MM.familyOrders",0));vipFullOrders=Mathf.Max(0,PlayerPrefs.GetInt("MM.vipFullOrders",0));exactLists=Mathf.Max(0,PlayerPrefs.GetInt("MM.exactLists",0));missedLists=Mathf.Max(0,PlayerPrefs.GetInt("MM.missedLists",0));
        }
        void SaveCustomerPro(){
            PlayerPrefs.SetInt("MM.loyalVisits",loyalVisits);PlayerPrefs.SetInt("MM.loyalSales",loyalSales);PlayerPrefs.SetInt("MM.loyalPool",loyalPool);
            PlayerPrefs.SetInt("MM.budgetLimited",budgetLimited);PlayerPrefs.SetInt("MM.fulfilledLists",fulfilledLists);PlayerPrefs.SetInt("MM.partialLists",partialLists);
            PlayerPrefs.SetInt("MM.familyOrders",familyOrders);PlayerPrefs.SetInt("MM.vipFullOrders",vipFullOrders);PlayerPrefs.SetInt("MM.exactLists",exactLists);PlayerPrefs.SetInt("MM.missedLists",missedLists);
        }
        int ProductPreference(int id){
            if(id<=3||id>=15&&id<=19||id>=30&&id<=39)return 1;
            if(id>=25&&id<=29||id>=55)return 3;
            if(id>=50&&id<=54)return 4;
            return 2;
        }
        void ConfigureCustomerPro(Customer b){
            b.loyal=loyalPool>0&&Random.Range(0,100)<Mathf.Min(35,loyalPool);
            if(b.loyal)b.patience+=8f;
            b.preference=Random.Range(0,PreferenceNames.Length);
            bool exists=b.preference==0;
            for(int id=0;id<ProductCount;id++)if(IsUnlocked(id)&&ProductPreference(id)==b.preference)exists=true;
            if(!exists)b.preference=0;
            if(expanded&&b.profile==2)b.desiredCount=Random.Range(4,9);
            if(expanded&&b.profile==4)b.desiredCount=Random.Range(5,9);
            b.cart=b.profile==2&&expanded||b.profile==4;
            int minimum=int.MaxValue,maximum=1;
            for(int id=0;id<ProductCount;id++)if(IsUnlocked(id)){minimum=Mathf.Min(minimum,ProductPrice(id));maximum=Mathf.Max(maximum,ProductPrice(id));}
            if(minimum==int.MaxValue)minimum=12;
            int lower=Mathf.Max(1,Mathf.CeilToInt(minimum*1.2f))*b.desiredCount;
            int upper=Mathf.Max(lower,Mathf.CeilToInt(maximum*(b.profile==3?1.20f:.85f))*b.desiredCount);
            b.budget=Random.Range(lower,upper+1);
            if(b.profile==4&&b.requestProduct>=0)b.budget=Mathf.Max(b.budget,PriceQuoteMaximum(b.requestProduct)*b.desiredCount);
            b.listLimited=false;BuildPersonalList(b);
            SetBuyerCart(b);SetFamilyCompanion(b);
        }
        void SetBuyerCart(Customer b){
            if(b.cart&&b.cartRoot==null){
                var root=new GameObject("Alışveriş arabası").transform;root.SetParent(b.body,false);
                b.cartRoot=root;
                Color wire=new Color(.58f,.67f,.72f);
                Box("Araba taban",new Vector3(0,.27f,.92f),new Vector3(.69f,.07f,.76f),metal,root);
                Box("Sepet taban",new Vector3(0,.59f,.95f),new Vector3(.73f,.08f,.75f),wire,root);
                for(int side=-1;side<=1;side+=2){
                    for(int axle=-1;axle<=1;axle+=2){
                        var wheel=Shape("Araba tekeri",PrimitiveType.Cylinder,new Vector3(side*.32f,.11f,.92f+axle*.30f),new Vector3(.19f,.065f,.19f),dark,root);
                        wheel.localRotation=Quaternion.Euler(0,0,90);
                        Box("Araba dikme",new Vector3(side*.30f,.43f,.92f+axle*.28f),new Vector3(.035f,.34f,.035f),metal,root);
                    }
                    for(int j=0;j<4;j++)Box("Tel yan",new Vector3(side*.35f,.72f,.68f+j*.18f),new Vector3(.025f,.26f,.025f),wire,root);
                    Box("Tel üst",new Vector3(side*.35f,.85f,.95f),new Vector3(.038f,.04f,.78f),wire,root);
                    Box("Tutamak dikme",new Vector3(side*.31f,.78f,.51f),new Vector3(.035f,.36f,.035f),metal,root);
                }
                for(int side=-1;side<=1;side+=2){
                    Box("Tel uç",new Vector3(0,.85f,.95f+side*.37f),new Vector3(.73f,.04f,.04f),wire,root);
                    for(int j=-2;j<=2;j++)Box("Tel uç dikme",new Vector3(j*.14f,.72f,.95f+side*.37f),new Vector3(.025f,.26f,.025f),wire,root);
                }
                Box("Araba tutamağı",new Vector3(0,.97f,.51f),new Vector3(.72f,.065f,.065f),teal,root);
            }
            if(b.cartRoot!=null)b.cartRoot.gameObject.SetActive(b.cart);
            if(premiumRigs.TryGetValue(b.body,out PremiumRig rig))rig.pushingCart=b.cart;
            foreach(Transform child in b.body)if(child.name.StartsWith("Sepet"))child.gameObject.SetActive(!b.cart);
        }
        Vector3 BuyerItemPosition(Customer b,int slot)=>b.cart?new Vector3((slot%3-1)*.20f,.75f+(slot/6)*.18f,.76f+((slot/3)%2)*.34f):new Vector3((slot%3-1)*.16f,.80f+(slot/3)*.17f,.51f);
        int BuyerBasketTotal(Customer b){int sum=0;for(int slot=0;slot<b.basketCount;slot++)sum+=b.basketPrices[slot];return sum;}
        bool BuyerAffordable(Customer b){
            if(b.profile==4)return b.requestProduct>=0&&IsUnlocked(b.requestProduct)&&StockCount(b.requestProduct)>=b.desiredCount&&(long)BuyerQuote(b,b.requestProduct)*b.desiredCount<=b.budget;
            for(int id=0;id<ProductCount;id++)if(IsUnlocked(id)&&StockCount(id)>0&&BuyerQuote(b,id)<=b.budget)return true;
            return false;
        }
        // Main-thread scratch buffers are never retained by customers.
        readonly int[] buyerRequestedScratch=new int[ProductCount],buyerActualScratch=new int[ProductCount];
        readonly bool[] buyerMissingDepartment=new bool[9];
        readonly System.Collections.Generic.List<int> buyerOptionsScratch=new System.Collections.Generic.List<int>(ProductCount);
        readonly System.Collections.Generic.List<int> buyerRemainingScratch=new System.Collections.Generic.List<int>(ProductCount);
        readonly float[] buyerWeightScratch=new float[ProductCount];
        static int BuyerSelectionTier(int requested,int actual,bool missingDepartment)=>requested>actual?2:actual==0&&missingDepartment?1:0;
        static bool BuyerNeedsAlternative(int requested,int actual,int stock,int quote,int remaining)=>
            requested>actual&&(stock<=0||quote>remaining);
        static float BuyerValueScore(int quote,int remaining,int profile){
            float share=Mathf.Clamp01(quote/(float)Mathf.Max(1,remaining));
            return -share*(profile==1?2.5f:profile==2?3f:profile==3?.35f:1.6f);
        }
        void PrepareBuyerSelection(Customer b,int remaining){
            System.Array.Clear(buyerRequestedScratch,0,ProductCount);
            System.Array.Clear(buyerActualScratch,0,ProductCount);
            System.Array.Clear(buyerMissingDepartment,0,buyerMissingDepartment.Length);
            for(int j=0;j<b.personalCount;j++)buyerRequestedScratch[b.personalList[j]]++;
            for(int j=0;j<b.basketCount;j++)buyerActualScratch[b.basket[j]]++;
            for(int j=0;j<b.personalCount;j++){
                int id=b.personalList[j];
                if(BuyerNeedsAlternative(buyerRequestedScratch[id],buyerActualScratch[id],StockCount(id),BuyerQuote(b,id),remaining))buyerMissingDepartment[ShelfDepartment(id)]=true;
            }
        }
        int ChooseBuyerProduct(Customer b,int remaining,bool prefer){
            PrepareBuyerSelection(b,remaining);
            int best=-1,bestTier=-1;float score=float.NegativeInfinity;
            for(int id=0;id<ProductCount;id++){
                if(!IsUnlocked(id)||StockCount(id)<=0)continue;
                int quote=BuyerQuote(b,id);if(quote>remaining)continue;
                int repeats=buyerActualScratch[id];
                int tier=BuyerSelectionTier(buyerRequestedScratch[id],repeats,buyerMissingDepartment[ShelfDepartment(id)]);
                if(prefer&&b.preference!=0&&ProductPreference(id)!=b.preference&&tier==0)continue;
                // Exact items outrank substitutions regardless of repeated units and distance.
                float s=Random.value*2f+SeasonalProductScore(id)-repeats*4f-Mathf.Min(4f,Mathf.Abs(3.5f-ProductStop(id).x)*.018f)+BuyerValueScore(quote,remaining,b.profile);
                if(tier>bestTier||tier==bestTier&&s>score){best=id;score=s;bestTier=tier;}
            }
            return best;
        }
        void ReserveBudgetBasket(Customer b){
            int remaining=b.budget;
            for(int i=0;i<b.desiredCount&&i<MaxBasket;i++){
                int id=ChooseBuyerProduct(b,remaining,true);if(id<0)id=ChooseBuyerProduct(b,remaining,false);
                if(id<0){if(AvailableProduct())b.listLimited=true;break;}
                int normal=ProductPrice(id),quote=ApplyBuyerDiscount(normal,b.couponPercent);
                b.basketSaving+=normal-quote;
                ChangeStock(id,-1);remaining-=quote;
                // Keep the locked price paired with the product while sorting the route.
                int j=b.basketCount;
                while(j>0&&b.basket[j-1]>id){b.basket[j]=b.basket[j-1];b.basketPrices[j]=b.basketPrices[j-1];j--;}
                b.basket[j]=id;b.basketPrices[j]=quote;b.basketCount++;
            }
            b.hasItem=b.basketCount>0;
        }
        void CustomerProSale(Customer b,int count,int stars){
            if(b.loyal){loyalVisits=EmpireInt((long)loyalVisits+1);loyalSales=EmpireInt((long)loyalSales+1);}
            if(b.desiredCount>0&&count>=b.desiredCount)fulfilledLists=EmpireInt((long)fulfilledLists+1);else partialLists=EmpireInt((long)partialLists+1);
            if(b.listLimited)budgetLimited=EmpireInt((long)budgetLimited+1);
            bool exact=b.personalSatisfied;
            if(b.profile==2)familyOrders=EmpireInt((long)familyOrders+1);
            if(b.profile==3&&exact&&stars>=4)vipFullOrders=EmpireInt((long)vipFullOrders+1);
            if(b.personalCount>0){if(exact)exactLists=EmpireInt((long)exactLists+1);else missedLists=EmpireInt((long)missedLists+1);}
            if(stars>=4&&exact)loyalPool=Mathf.Min(100,loyalPool+(b.loyal?4:3));
            else if(stars>=4)loyalPool=Mathf.Min(100,loyalPool+1);
            else if(stars<=2)loyalPool=Mathf.Max(0,loyalPool-1);
        }
        void CustomerProLost(Customer b){
            if(b.personalCount>0)missedLists=EmpireInt((long)missedLists+1);
            if(b.loyal){loyalVisits=EmpireInt((long)loyalVisits+1);loyalPool=Mathf.Max(0,loyalPool-3);}
        }
        void SaveCustomerProPending(Customer b,int i){
            PlayerPrefs.SetInt("MM.pendingBudget"+i,b.budget);PlayerPrefs.SetInt("MM.pendingDesired"+i,b.desiredCount);
            PlayerPrefs.SetInt("MM.pendingPreference"+i,b.preference);PlayerPrefs.SetInt("MM.pendingLoyal"+i,b.loyal?1:0);
            PlayerPrefs.SetInt("MM.pendingCart"+i,b.cart?1:0);PlayerPrefs.SetInt("MM.pendingLimited"+i,b.listLimited?1:0);
            PlayerPrefs.SetInt("MM.pendingAdVisitor"+i,b.adVisitor?1:0);PlayerPrefs.SetInt("MM.pendingCardMember"+i,b.cardMember?1:0);PlayerPrefs.SetInt("MM.pendingCoupon"+i,b.couponPercent);PlayerPrefs.SetInt("MM.pendingSaving"+i,b.basketSaving);
            PlayerPrefs.SetInt("MM.pendingPersonalCount"+i,b.personalCount);for(int j=0;j<MaxBasket;j++)PlayerPrefs.SetInt("MM.pendingPersonal"+i+"_"+j,b.personalList[j]);
        }
        void RestoreCustomerProPending(Customer b,int i){
            b.budget=Mathf.Max(BuyerBasketTotal(b),PlayerPrefs.GetInt("MM.pendingBudget"+i,BuyerBasketTotal(b)));
            b.desiredCount=Mathf.Clamp(PlayerPrefs.GetInt("MM.pendingDesired"+i,b.basketCount),b.basketCount,MaxBasket);
            b.preference=Mathf.Clamp(PlayerPrefs.GetInt("MM.pendingPreference"+i,0),0,PreferenceNames.Length-1);
            b.loyal=PlayerPrefs.GetInt("MM.pendingLoyal"+i,0)==1;
            b.cart=PlayerPrefs.GetInt("MM.pendingCart"+i,b.basketCount>5?1:0)==1;
            b.listLimited=PlayerPrefs.GetInt("MM.pendingLimited"+i,0)==1;SetBuyerCart(b);
            b.adVisitor=PlayerPrefs.GetInt("MM.pendingAdVisitor"+i,0)==1;b.cardMember=PlayerPrefs.GetInt("MM.pendingCardMember"+i,0)==1;
            b.couponPercent=Mathf.Clamp(PlayerPrefs.GetInt("MM.pendingCoupon"+i,0),0,10);b.basketSaving=Mathf.Clamp(PlayerPrefs.GetInt("MM.pendingSaving"+i,0),0,BuyerBasketTotal(b));
            b.personalCount=Mathf.Clamp(PlayerPrefs.GetInt("MM.pendingPersonalCount"+i,0),0,MaxBasket);
            for(int j=0;j<MaxBasket;j++)b.personalList[j]=Mathf.Clamp(PlayerPrefs.GetInt("MM.pendingPersonal"+i+"_"+j,0),0,ProductCount-1);
            SetFamilyCompanion(b);
        }
        static readonly string[] PendingProKeys={"pendingBudget","pendingDesired","pendingPreference","pendingLoyal","pendingCart","pendingLimited","pendingAdVisitor","pendingCardMember","pendingCoupon","pendingSaving"};
        static void DeleteCustomerProPending(int i){foreach(string k in PendingProKeys)PlayerPrefs.DeleteKey("MM."+k+i);PlayerPrefs.DeleteKey("MM.pendingPersonalCount"+i);for(int j=0;j<MaxBasket;j++)PlayerPrefs.DeleteKey("MM.pendingPersonal"+i+"_"+j);}
        void CustomerProGUI(float x,float y,float width){
            float left=x+20,area=width-40;
            GUI.Label(new Rect(left,y+147,area,32),"MÜŞTERİ SADAKATİ",heading);
            DrawMeter(new Rect(left,y+184,area,12),loyalPool/100f);
            GUI.Label(new Rect(left,y+201,area,28),$"Sadakat seviyesi {loyalPool}/100 • Geri dönüşler {loyalVisits}",small);
            GUI.Label(new Rect(left,y+239,area,28),$"Sadık müşteri satışları: {loyalSales}",small);
            GUI.Label(new Rect(left,y+278,area,28),$"Tamamlanan listeler: {fulfilledLists} • Kısmi: {partialLists}",small);
            GUI.Label(new Rect(left,y+317,area,28),$"Bütçe nedeniyle kısalan sepetler: {budgetLimited}",small);
            GUI.Label(new Rect(left,y+357,area,75),"Müşteriler bütçeleriyle alışveriş yapar. Aile ve toplu siparişler araba kullanır. Memnun müşteriler sadakat grubunu büyütür.",uiMuted);
        }

        int familyOrders,vipFullOrders,exactLists,missedLists;
        // Time/weather affect the list at entry, not prices or already reserved baskets.
        static float BuyerNeedWeight(int id,int profile,float day,int season,int weather,bool festival){
            float weight=1f;
            int department=ShelfDepartment(id);
            if(day<.30f&&(id==1||id==2||id==3||id==4||id==24||id>=45&&id<=47))weight+=2f;
            if(day>=.30f&&day<.70f&&(id==8||id==14||department==0))weight+=1.35f;
            if(day>=.70f&&(department==2||department==3||department==4||id==21||id==22))weight+=1.8f;
            if(season==1&&(id==8||id==16||id==18||id==42))weight+=1.6f;
            if(season==3&&(id==24||department==4||department==5))weight+=1.5f;
            if(weather>=2&&(id==24||department==5||department==4))weight+=1.1f;
            if(festival&&(id==8||id==48||id==49||id==17))weight+=1.7f;
            if(profile==2&&(department==0||department==1||department==6||department==8))weight+=.85f;
            if(profile==3&&(id==24||id==35||id==47||id==48))weight+=.9f;
            if(profile==1&&(id==8||id==14||id==45||id==46))weight+=1.2f;
            return weight;
        }
        float BuyerSubstitutePriority(Customer b,int id,int already){
            if(already>0)return 0f;
            int department=ShelfDepartment(id);
            for(int j=0;j<b.personalCount;j++){
                int requested=b.personalList[j];
                if(requested==id||ShelfDepartment(requested)!=department)continue;
                int required=0,actual=0;
                for(int k=0;k<b.personalCount;k++)if(b.personalList[k]==requested)required++;
                for(int k=0;k<b.basketCount;k++)if(b.basket[k]==requested)actual++;
                if(actual<required&&StockCount(requested)<=0)return 5f;
            }
            return 0f;
        }
        void BuildPersonalList(Customer b){
            b.personalCount=0;System.Array.Clear(b.personalList,0,MaxBasket);
            if(b.profile==4)return;
            var options=buyerOptionsScratch;options.Clear();
            for(int id=0;id<ProductCount;id++)if(IsUnlocked(id)&&(b.preference==0||ProductPreference(id)==b.preference))options.Add(id);
            if(options.Count==0)return;
            b.personalCount=Mathf.Clamp(b.desiredCount,1,MaxBasket);
            // Sample without replacement within each pass to keep lists diverse.
            // If only one product is unlocked, repeated units remain valid.
            var remaining=buyerRemainingScratch;remaining.Clear();remaining.AddRange(options);
            float day=Mathf.Clamp01(economyElapsed/EconomyDaySeconds);
            int season=LifeSeason,weather=LifeWeather;bool festival=LifeFestival;
            foreach(int id in options)buyerWeightScratch[id]=BuyerNeedWeight(id,b.profile,day,season,weather,festival);
            for(int j=0;j<b.personalCount;j++){
                if(remaining.Count==0)remaining.AddRange(options);
                float total=0f;
                foreach(int id in remaining)total+=buyerWeightScratch[id];
                float roll=Random.value*total;
                int chosen=remaining.Count-1;
                for(int k=0;k<remaining.Count;k++){
                    roll-=buyerWeightScratch[remaining[k]];
                    if(roll<=0f){chosen=k;break;}
                }
                b.personalList[j]=remaining[chosen];remaining.RemoveAt(chosen);
            }
        }
        static float ListPriority(int requested,int already)=>requested>already?30f:0f;
        float PersonalListPriority(Customer b,int id,int already){
            int requested=0;for(int j=0;j<b.personalCount;j++)if(b.personalList[j]==id)requested++;
            return ListPriority(requested,already);
        }
        bool PersonalListComplete(Customer b){
            if(b.personalCount==0)return b.desiredCount>0&&b.basketCount>=b.desiredCount;
            for(int i=0;i<b.personalCount;i++){
                int id=b.personalList[i],required=0,actual=0;
                for(int j=0;j<=i;j++)if(b.personalList[j]==id)required++;
                for(int j=0;j<b.basketCount;j++)if(b.basket[j]==id)actual++;
                if(actual<required)return false;
            }
            return true;
        }
        string PersonalListLabel(Customer b){
            if(b.personalCount==0)return PreferenceNames[b.preference];
            int id=b.personalList[0],same=0;for(int j=0;j<b.personalCount;j++)if(b.personalList[j]==id)same++;
            return ProductName(id)+(same>1?" ×"+same:"")+(same<b.personalCount?" +"+(b.personalCount-same):"");
        }
        void SetFamilyCompanion(Customer b){
            // A lightweight attached companion represents one family shopping party, not a second reservation.
            if(b.profile==2&&b.familyRoot==null){
                Transform root=new GameObject("Aile refakatçisi").transform;root.SetParent(b.body,false);root.localPosition=new Vector3(.66f,0,-.38f);root.localScale=Vector3.one*.66f;b.familyRoot=root;
                Color shirt=new Color(.90f,.58f,.26f),skin=new Color(.91f,.69f,.49f);
                Shape("Refakatçi gövde",PrimitiveType.Capsule,new Vector3(0,.75f,0),new Vector3(.60f,.40f,.48f),shirt,root);
                Shape("Refakatçi kafa",PrimitiveType.Sphere,new Vector3(0,1.30f,0),new Vector3(.69f,.66f,.62f),skin,root);
                Shape("Refakatçi saç",PrimitiveType.Sphere,new Vector3(0,1.50f,-.04f),new Vector3(.70f,.32f,.63f),dark,root);
                for(int side=-1;side<=1;side+=2){
                    Shape("Refakatçi göz",PrimitiveType.Sphere,new Vector3(side*.12f,1.32f,.29f),new Vector3(.065f,.08f,.04f),ink,root);
                    Shape("Refakatçi kol",PrimitiveType.Capsule,new Vector3(side*.37f,.71f,0),new Vector3(.18f,.22f,.19f),shirt,root);
                    Shape("Refakatçi bacak",PrimitiveType.Capsule,new Vector3(side*.16f,.31f,0),new Vector3(.22f,.24f,.24f),dark,root);
                    Shape("Refakatçi ayakkabı",PrimitiveType.Sphere,new Vector3(side*.16f,.10f,.06f),new Vector3(.24f,.15f,.34f),ink,root);
                }
            }
            if(b.familyRoot!=null)b.familyRoot.gameObject.SetActive(b.profile==2);
        }
        void CustomerRevolutionGUI(float x,float y,float width){
            float left=x+20,area=width-40;
            GUI.Label(new Rect(left,y+147,area,32),"ALIŞVERİŞ DENEYİMİ",heading);
            GUI.Label(new Rect(left,y+192,area,30),$"Aile alışverişleri: {familyOrders:N0}",small);
            GUI.Label(new Rect(left,y+230,area,30),$"Memnun ve tam listeli VIP: {vipFullOrders:N0}",small);
            GUI.Label(new Rect(left,y+268,area,30),$"Tam isabetli listeler {exactLists:N0} • Eksik / kaçan {missedLists:N0}",small);
            long total=(long)exactLists+missedLists;float ratio=total>0?(float)exactLists/total:0;
            DrawMeter(new Rect(left,y+306,area,12),ratio);
            GUI.Label(new Rect(left,y+324,area,28),$"Liste başarı oranı %{ratio*100f:0}",small);
            GUI.Label(new Rect(left,y+367,area,70),"Saat, mevsim ve hava alışveriş listesini etkiler. Stok yoksa aynı reyondan alternatif seçilebilir. Tam liste ve hızlı servis sadakati artırır.",uiMuted);
        }
    }
}
