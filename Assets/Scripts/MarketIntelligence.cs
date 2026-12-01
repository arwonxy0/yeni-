using UnityEngine;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        readonly float[] taskAge=new float[ProductCount];
        int unitsSold,basketOrders;
        void ConfigureBuyer(Customer b){
            SetupBuyerProfile(b);ConfigureCustomerPro(b);
        }
        void ReserveBuyerBasket(Customer b){
            b.basketCount=0;b.visitIndex=0;b.basketSaving=0;
            if(ReserveSpecialBuyer(b))return;
            ReserveBudgetBasket(b);
        }
        // Plan a short sequence using actual shelf positions, preserving every price/product pair.
        // Called only before any basket visuals are created.
        static float BasketRouteCost(Vector3 from,Vector3 to)=>Mathf.Abs(from.x-to.x)+Mathf.Abs(from.z-to.z);
        static float BuyerPickupPause(int count)=>.16f+.055f*Mathf.Clamp(count,1,MaxBasket);
        static float WaitingDemandWeight(float wait,float patience)=>1f+Mathf.Clamp01(wait/Mathf.Max(1f,patience))*.65f;
        readonly float[] urgentDemand=new float[ProductCount];
        void OrderBasketVisits(Customer b){
            if(b.visitIndex!=0||b.basketCount<2)return;
            Vector3 from=b.body.position;
            int first=0;
            while(first<b.basketCount){
                int best=first;float cost=float.PositiveInfinity;
                for(int j=first;j<b.basketCount;j++){
                    float d=BasketRouteCost(from,ProductStop(b.basket[j]));if(d<cost){best=j;cost=d;}
                }
                int product=b.basket[best],end=first;
                // Group repeated items so one shelf visit collects them all.
                for(int j=first;j<b.basketCount;j++){
                    if(b.basket[j]!=product)continue;
                    int savedProduct=b.basket[j],savedPrice=b.basketPrices[j];
                    b.basket[j]=b.basket[end];b.basketPrices[j]=b.basketPrices[end];
                    b.basket[end]=savedProduct;b.basketPrices[end]=savedPrice;end++;
                }
                from=ProductStop(product);first=end;
            }
        }
        void BeginBasketRoute(Customer b){
            OrderBasketVisits(b);
            // Tomato is a real visit too, including when its shelf is relocated.
            if(b.visitIndex<b.basketCount){b.product=b.basket[b.visitIndex];b.phase=10;}
            else{checkoutQueue.Add(b);b.phase=3;}
        }
        void CollectBasketStop(Customer b){
            int before=b.visitIndex;
            while(b.visitIndex<b.basketCount&&b.basket[b.visitIndex]==b.product){AddBuyerItem(b,b.visitIndex);b.visitIndex++;}
            b.pickupPause=BuyerPickupPause(b.visitIndex-before);
            PlayCharacterAction(b.body,1);
        }
        void AdvanceBasketRoute(Customer b){
            if(b.visitIndex<b.basketCount){b.product=b.basket[b.visitIndex];b.phase=10;}
            else b.phase=13;
        }
        int CompleteBasket(Customer b){
            int amount=0;
            for(int slot=0;slot<b.basketCount;slot++){
                amount+=b.basketPrices[slot];
                dailyProductSales[b.basket[slot]]=EmpireInt((long)dailyProductSales[b.basket[slot]]+1);
                if(b.itemVisuals[slot]!=null){b.itemVisuals[slot].gameObject.SetActive(false);Destroy(b.itemVisuals[slot].gameObject);}
                b.itemVisuals[slot]=null;
            }
            unitsSold=EmpireInt((long)unitsSold+b.basketCount);basketOrders=EmpireInt((long)basketOrders+1);b.basketCount=0;b.hasItem=false;return amount;
        }
        void RestoreBasket(int index){
            var b=NewCustomer(CheckoutPosition(index));b.phase=5;
            // Legacy single-product saves have only pendingProductN, no count.
            int legacy=Mathf.Clamp(PlayerPrefs.GetInt("MM.pendingProduct"+index,0),0,ProductCount-1);
            int count=Mathf.Clamp(PlayerPrefs.GetInt("MM.pendingCount"+index,1),1,MaxBasket);
            b.profile=Mathf.Clamp(PlayerPrefs.GetInt("MM.pendingProfile"+index,0),0,BuyerNames.Length-1);
            b.wait=Mathf.Clamp(PlayerPrefs.GetFloat("MM.pendingWait"+index,0),0,600f);
            b.checkoutWait=Mathf.Clamp(PlayerPrefs.GetFloat("MM.pendingCheckoutWait"+index,0),0,600f);
            for(int slot=0;slot<count;slot++){
                int id=Mathf.Clamp(PlayerPrefs.GetInt("MM.pendingItem"+index+"_"+slot,legacy),0,ProductCount-1);
                b.basket[slot]=IsUnlocked(id)?id:0;
                int basePrice=prices[b.basket[slot]];
                b.basketPrices[slot]=Mathf.Clamp(PlayerPrefs.GetInt("MM.pendingPrice"+index+"_"+slot,basePrice),1,PriceQuoteMaximum(b.basket[slot]));
            }
            b.basketCount=count;b.visitIndex=count;b.product=b.basket[0];b.hasItem=true;
            RestoreCustomerProPending(b,index);
            for(int slot=0;slot<count;slot++)AddBuyerItem(b,slot);
            checkoutQueue.Add(b);
        }
        readonly System.Collections.Generic.HashSet<Customer> pendingSeen=new System.Collections.Generic.HashSet<Customer>();
        void SavePendingBaskets(){
            int pending=0;
            // Preserve customers already in checkout order first, then reserved baskets on the way.
            var seen=pendingSeen;seen.Clear();
            foreach(var b in checkoutQueue)if(b.hasItem&&b.basketCount>0&&seen.Add(b))WritePendingBasket(b,ref pending);
            foreach(var b in buyers){
                if(!b.hasItem||b.basketCount==0||!seen.Add(b))continue;
                WritePendingBasket(b,ref pending);
            }
            seen.Clear();PlayerPrefs.SetInt("MM.pending",pending);
            for(int i=pending;i<MaxCustomers;i++){
                PlayerPrefs.DeleteKey("MM.pendingProduct"+i);PlayerPrefs.DeleteKey("MM.pendingCount"+i);PlayerPrefs.DeleteKey("MM.pendingProfile"+i);PlayerPrefs.DeleteKey("MM.pendingWait"+i);PlayerPrefs.DeleteKey("MM.pendingCheckoutWait"+i);DeleteCustomerProPending(i);
                for(int slot=0;slot<MaxBasket;slot++){PlayerPrefs.DeleteKey("MM.pendingItem"+i+"_"+slot);PlayerPrefs.DeleteKey("MM.pendingPrice"+i+"_"+slot);}
            }
        }
        void WritePendingBasket(Customer b,ref int pending){
            if(pending>=MaxCustomers)return;
            PlayerPrefs.SetInt("MM.pendingProduct"+pending,b.basket[0]);
            PlayerPrefs.SetInt("MM.pendingCount"+pending,b.basketCount);SaveCustomerProPending(b,pending);
            PlayerPrefs.SetInt("MM.pendingProfile"+pending,b.profile);PlayerPrefs.SetFloat("MM.pendingWait"+pending,b.wait);PlayerPrefs.SetFloat("MM.pendingCheckoutWait"+pending,b.checkoutWait);
            for(int slot=0;slot<b.basketCount;slot++){PlayerPrefs.SetInt("MM.pendingItem"+pending+"_"+slot,b.basket[slot]);PlayerPrefs.SetInt("MM.pendingPrice"+pending+"_"+slot,b.basketPrices[slot]);}
            pending++;
        }
        void BasketLabels(float scale){
            foreach(var b in checkoutQueue)if(b.hasItem&&b.basketCount>1)
                LabelAt(b.body.position+Vector3.up*1.82f,$"{b.basketCount} ürün",scale);
        }
        void UpdateTaskAges(float dt){
            for(int id=0;id<ProductCount;id++){
                if(IsUnlocked(id)&&StockCount(id)<ShelfCapacity&&SupplyCount(id)>0)taskAge[id]=Mathf.Min(180f,taskAge[id]+dt);
                else taskAge[id]=0;
            }
        }
        readonly float[] staffTaskRetry=new float[3];
        readonly int[] restockDemand=new int[ProductCount];
        int RestockerSlot(Transform worker)=>worker==stockWorker?0:worker==secondWorker?1:2;
        bool StaffTaskStillNeeded(int id)=>IsUnlocked(id)&&StockCount(id)<ShelfCapacity&&SupplyCount(id)>0;
        bool ShortStaffRoute(Transform worker,Vector3 target){
            return (target-worker.position).sqrMagnitude<=25f&&ClearSegment(worker.position,target);
        }
        static int UnmetRestockDemand(int requested,int stock)=>Mathf.Clamp(requested-stock,0,8);
        static float RestockPriority(int capacity,int stock,int supply,int carry,float age,float distance,int demand){
            int delivered=Mathf.Min(capacity-stock,Mathf.Min(supply,carry));
            return (capacity-stock)*4f+(stock==0?18f:0f)+delivered*1.5f+age*.60f+Mathf.Clamp(demand,0,8)*5f-distance*.24f;
        }
        int ChooseTask(Transform worker,int start,int reserved){
            if(worker==null)return -1;
            int slot=RestockerSlot(worker);
            if(Time.time<staffTaskRetry[slot])return -1;
            int best=-1;float bestScore=float.NegativeInfinity;
            System.Array.Clear(restockDemand,0,restockDemand.Length);
            System.Array.Clear(urgentDemand,0,urgentDemand.Length);
            foreach(var buyer in shelfQueue){
                if(buyer.hasItem||buyer.phase!=0&&buyer.phase!=1)continue;
                float urgency=WaitingDemandWeight(buyer.wait,buyer.patience+SecurityPatience)-1f;
                if(buyer.profile==4){
                    int requested=buyer.requestProduct;
                    if(IsUnlocked(requested)&&(long)BuyerQuote(buyer,requested)*buyer.desiredCount<=buyer.budget){restockDemand[requested]+=buyer.desiredCount;urgentDemand[requested]+=buyer.desiredCount*urgency;}
                    continue;
                }
                int remaining=buyer.budget;
                for(int j=0;j<buyer.personalCount;j++){
                    int requested=buyer.personalList[j];
                    if(!IsUnlocked(requested))continue;
                    int quote=BuyerQuote(buyer,requested);
                    if(quote<=remaining){restockDemand[requested]++;urgentDemand[requested]+=urgency;remaining-=quote;}
                }
            }
            int assignment=StaffAssignment(worker);
            int capacity=worker==thirdWorker?ThirdCapacity:WorkerCapacity;
            Vector3 position=worker.position;
            for(int n=0;n<ProductCount;n++){
                int id=(start+n)%ProductCount;
                if(id==reserved||!IsUnlocked(id))continue;
                int stock=StockCount(id);
                if(stock>=ShelfCapacity||OtherStaffReserved(worker,id)||!AssignmentAllowed(assignment,id))continue;
                int supply=SupplyCount(id);
                if(supply<=0)continue;
                Vector3 source=WorkerSource(id),shelf=WorkerShelf(id);
                float distance=Mathf.Abs(position.x-source.x)+Mathf.Abs(position.z-source.z)+Mathf.Abs(source.x-shelf.x)+Mathf.Abs(source.z-shelf.z);
                float score=RestockPriority(ShelfCapacity,stock,supply,capacity,taskAge[id],distance,UnmetRestockDemand(restockDemand[id],stock))-StaffTravelPenalty(distance,staffEnergy[slot])+Mathf.Min(8f,urgentDemand[id])*4f;
                if(score>bestScore){bestScore=score;best=id;}
            }
            staffTaskRetry[slot]=best<0?Time.time+.35f:0f;
            return best;
        }
        bool RoutePointClear(Vector3 p){
            // The entrance is the only intentional point beyond the normal player bounds.
            return p.x>=-6.55f&&p.x<=MarketMaxX&&p.z>=-6.25f&&p.z<=6.15f&&!Blocked(p);
        }
    }
}
