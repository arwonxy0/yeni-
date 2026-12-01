using UnityEngine;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        const float EconomyDaySeconds=240f;
        const int MinimumWorkingCash=20;
        int economyDay=1,financePage,pricePage;
        float economyElapsed;
        int economyGrossStart,economyBonusStart,economyInvestmentStart,economyOpeningCash,economyRefundStart;
        int economyPaidTotal,economyWaivedTotal;
        int lastDay,lastRevenue,lastBonus,lastInvestment,lastPayroll,lastUtilities,lastPaid,lastWaived,lastOpening,lastClosing;
        readonly int[] dailyProductSales=new int[ProductCount];
        int MarketPrice(int id){
            int stock=StockCount(id);
            return MarketQuote(id,CalculateMarketPrice(prices[id],stock,dailyProductSales[id]));
        }
        void LoadEconomy(){
            economyDay=Mathf.Max(1,PlayerPrefs.GetInt("MM.economyDay",1));
            economyElapsed=Mathf.Clamp(PlayerPrefs.GetFloat("MM.economyElapsed",0),0,EconomyDaySeconds-.01f);
            economyGrossStart=Mathf.Clamp(PlayerPrefs.GetInt("MM.economyGrossStart",gross),0,gross);
            economyBonusStart=Mathf.Clamp(PlayerPrefs.GetInt("MM.economyBonusStart",bonuses),0,bonuses);
            economyInvestmentStart=Mathf.Clamp(PlayerPrefs.GetInt("MM.economyInvestmentStart",investments),0,investments);
            buildRefunds=Mathf.Max(0,PlayerPrefs.GetInt("MM.buildRefunds",0));economyRefundStart=Mathf.Clamp(PlayerPrefs.GetInt("MM.economyRefundStart",buildRefunds),0,buildRefunds);
            economyLogisticsStart=Mathf.Max(0,PlayerPrefs.GetInt("MM.economyLogisticsStart",NetSupplyCosts));
            economyOpeningCash=Mathf.Max(0,PlayerPrefs.GetInt("MM.economyOpeningCash",money));
            economyBranchStart=Mathf.Clamp(PlayerPrefs.GetInt("MM.economyBranchStart",branchRevenue),0,branchRevenue);
            economyPaidTotal=Mathf.Max(0,PlayerPrefs.GetInt("MM.economyPaidTotal",0));
            economyWaivedTotal=Mathf.Max(0,PlayerPrefs.GetInt("MM.economyWaivedTotal",0));
            lastDay=PlayerPrefs.GetInt("MM.economyLastDay",0);
            lastRevenue=PlayerPrefs.GetInt("MM.economyLastRevenue",0);
            lastBonus=PlayerPrefs.GetInt("MM.economyLastBonus",0);
            lastInvestment=PlayerPrefs.GetInt("MM.economyLastInvestment",0);
            lastPayroll=PlayerPrefs.GetInt("MM.economyLastPayroll",0);
            lastUtilities=PlayerPrefs.GetInt("MM.economyLastUtilities",0);
            lastPaid=PlayerPrefs.GetInt("MM.economyLastPaid",0);
            lastWaived=PlayerPrefs.GetInt("MM.economyLastWaived",0);
            lastOpening=PlayerPrefs.GetInt("MM.economyLastOpening",0);
            lastClosing=PlayerPrefs.GetInt("MM.economyLastClosing",0);
            for(int id=0;id<ProductCount;id++)dailyProductSales[id]=Mathf.Max(0,PlayerPrefs.GetInt("MM.economyDemand"+id,0));
            LoadEconomyPro();LoadMarketing();LoadTradeContracts();LoadBank();LoadGameEvents();
        }
        void SaveEconomy(){
            PlayerPrefs.SetInt("MM.economyDay",economyDay);
            PlayerPrefs.SetFloat("MM.economyElapsed",economyElapsed);
            PlayerPrefs.SetInt("MM.economyGrossStart",economyGrossStart);
            PlayerPrefs.SetInt("MM.economyBonusStart",economyBonusStart);
            PlayerPrefs.SetInt("MM.economyInvestmentStart",economyInvestmentStart);PlayerPrefs.SetInt("MM.economyRefundStart",economyRefundStart);PlayerPrefs.SetInt("MM.economyLogisticsStart",economyLogisticsStart);
            PlayerPrefs.SetInt("MM.economyOpeningCash",economyOpeningCash);PlayerPrefs.SetInt("MM.economyBranchStart",economyBranchStart);
            PlayerPrefs.SetInt("MM.economyPaidTotal",economyPaidTotal);
            PlayerPrefs.SetInt("MM.economyWaivedTotal",economyWaivedTotal);
            PlayerPrefs.SetInt("MM.economyLastDay",lastDay);
            PlayerPrefs.SetInt("MM.economyLastRevenue",lastRevenue);
            PlayerPrefs.SetInt("MM.economyLastBonus",lastBonus);
            PlayerPrefs.SetInt("MM.economyLastInvestment",lastInvestment);
            PlayerPrefs.SetInt("MM.economyLastPayroll",lastPayroll);
            PlayerPrefs.SetInt("MM.economyLastUtilities",lastUtilities);
            PlayerPrefs.SetInt("MM.economyLastPaid",lastPaid);
            PlayerPrefs.SetInt("MM.economyLastWaived",lastWaived);
            PlayerPrefs.SetInt("MM.economyLastOpening",lastOpening);
            PlayerPrefs.SetInt("MM.economyLastClosing",lastClosing);
            for(int id=0;id<ProductCount;id++)PlayerPrefs.SetInt("MM.economyDemand"+id,dailyProductSales[id]);
            SaveEconomyPro();SaveMarketing();SaveBank();SaveGameEvents();
        }
        int DailyPayroll(){
            return (restockerHired?12+workerLevel*3:0)+(secondHired?12+workerLevel*3:0)+(cashierHired?15+cashierLevel*3:0)+ExtraStaffPayroll()+BranchPayroll()+(fleetHired?18:0);
        }
        int DailyUtilities(){
            return 3+(expanded?4:0)+(production?6:0)+(businessWing?8:0)+(factoryOpen?10+factoryLevel*2:0)+(warehouseOpen?2+warehouseLevel:0)+megaLevel*6+BranchUtilities()+InteriorUtilities();
        }
        string MarketTimeText(){
            int minutes=9*60+Mathf.FloorToInt(Mathf.Clamp01(economyElapsed/EconomyDaySeconds)*13*60);
            return $"{minutes/60:00}:{minutes%60:00}";
        }
        void TickEconomy(float dt){
            TickMarketing(dt);TickEconomyPro(dt);economyElapsed+=dt;
            if(economyElapsed<EconomyDaySeconds)return;
            economyElapsed-=EconomyDaySeconds;
            CloseEconomyDay();
        }
        void CloseEconomyDay(){
            lastDay=economyDay;
            lastRevenue=EmpireInt((long)gross-economyGrossStart+branchRevenue-economyBranchStart);lastBonus=bonuses-economyBonusStart;
            lastInvestment=NetInvestmentToday();lastOpening=economyOpeningCash;
            lastPayroll=DailyPayroll();lastUtilities=DailyUtilities();CloseBranchMetrics();CloseServiceReport();
            int bill=lastPayroll+lastUtilities;
            lastPaid=CalculateOperatingPayment(money,bill);
            lastWaived=bill-lastPaid;money-=lastPaid;
            economyPaidTotal=EmpireInt((long)economyPaidTotal+lastPaid);economyWaivedTotal=EmpireInt((long)economyWaivedTotal+lastWaived);CloseBankDay();lastClosing=money;RecordEmpireDay();
            economyDay=EmpireInt((long)economyDay+1);AdvanceEconomyPro();CloseMarketingDay();AdvanceTradeContracts();SyncGameEventWeek();SyncLocalOrders();economyOpeningCash=money;
            economyGrossStart=gross;economyBonusStart=bonuses;economyInvestmentStart=investments;economyRefundStart=buildRefunds;economyLogisticsStart=NetSupplyCosts;economyBranchStart=branchRevenue;
            System.Array.Clear(dailyProductSales,0,dailyProductSales.Length);
            message=$"Gün {lastDay} bitti • Gider {lastPaid} ₺ • Kredi ödeme {bankLastPaid} ₺ • Net {(long)lastClosing-lastOpening} ₺";
            ActionAudio(dayTone);Save();
        }
        int NetInvestmentToday()=>EmpireInt((long)investments-economyInvestmentStart-(buildRefunds-economyRefundStart)+NetSupplyCosts-economyLogisticsStart);
        static int ForecastClosingCash(int cash,int operatingBill,int debt,int installment){
            int afterOperating=cash-CalculateOperatingPayment(cash,operatingBill);
            return afterOperating-CalculateBankPayment(afterOperating,debt,installment);
        }
        void FinanceLine(float x,float y,float width,string label,int amount,bool negative=false){
            GUI.Label(new Rect(x,y,width-165,28),label,small);
            long signed=negative?-(long)amount:amount;
            GUI.Label(new Rect(x+width-165,y,155,28),$"{signed:N0} ₺",heading);
        }
        // Advice only: existing payment, accounting and purchase rules remain authoritative.
        static int SafeInvestmentBudget(int cash,int bill,int debt,int installment){
            long due=(long)Mathf.Max(0,bill)+Mathf.Min(Mathf.Max(0,debt),Mathf.Max(0,installment))+MinimumWorkingCash;
            return (int)System.Math.Max(0L,(long)Mathf.Max(0,cash)-due);
        }
        static int CashCoveragePercent(int cash,int bill,int debt,int installment){
            long due=(long)Mathf.Max(0,bill)+Mathf.Min(Mathf.Max(0,debt),Mathf.Max(0,installment));
            return due==0?100:(int)System.Math.Min(100L,System.Math.Max(0L,(long)cash-MinimumWorkingCash)*100L/due);
        }
        // Read-only cash reconciliation and daily product volume analysis.
        static long CashDifference(int actual,int opening,int revenue,int bonus,int invested,int paid,int borrowed,int repaid)=>
            (long)actual-((long)opening+revenue+bonus-invested-paid+borrowed-repaid);
        readonly int[] topDailyProducts=new int[5];
        void SalesAnalysisGUI(float x,float y,float width){
            float left=x+24,area=width-48;
            int market=EmpireInt((long)gross-economyGrossStart),branch=EmpireInt((long)branchRevenue-economyBranchStart);
            int total=EmpireInt((long)market+branch);
            GUI.Label(new Rect(left,y+142,area,28),"GÜNLÜK SATIŞ ANALİZİ",heading);
            GUI.Label(new Rect(left,y+174,area,28),$"Ana market {market:N0} ₺ • Şubeler {branch:N0} ₺",small);
            for(int k=0;k<topDailyProducts.Length;k++){
                int best=-1;
                for(int id=0;id<ProductCount;id++){
                    if(!IsUnlocked(id)||dailyProductSales[id]<=0)continue;
                    bool used=false;for(int j=0;j<k;j++)if(topDailyProducts[j]==id){used=true;break;}
                    if(!used&&(best<0||dailyProductSales[id]>dailyProductSales[best]))best=id;
                }
                topDailyProducts[k]=best;if(best<0)break;
                float yy=y+209+k*30;
                GUI.Label(new Rect(left,yy,area*.48f,28),ProductName(best),small);
                DrawToneMeter(new Rect(left+area*.49f,yy+11,area*.33f,8),dailyProductSales[best]/(float)Mathf.Max(1,dailyProductSales[topDailyProducts[0]]),premiumAccentTex);
                GUI.Label(new Rect(left+area*.84f,yy,area*.16f,28),dailyProductSales[best]+" adet",uiMicro);
            }
            if(topDailyProducts[0]<0)GUI.Label(new Rect(left,y+215,area,30),"Bugün henüz ürün satılmadı.",uiMuted);
            long difference=CashDifference(money,economyOpeningCash,total,bonuses-economyBonusStart,NetInvestmentToday(),0,bankTodayBorrowed,bankTodayPaid);
            GUI.Label(new Rect(left,y+369,area,30),difference==0?"Nakit hareketleri dengede":$"Nakit hareketleri farkı {difference:+0;-0;0} ₺",difference==0?uiStockGood:uiStockWarning);
            GUI.Label(new Rect(left,y+407,area,39),"Ürün sıralaması ana market ve kayıtlı özel siparişlerin adetlerini gösterir; şube ürünleri dahil değildir. Nakit farkı denetim amaçlıdır.",uiMuted);
        }
        void EconomyGUI(float x,float y,float width){
            string[] tabs={"BUGÜN","GÜN SONU","FİYATLAR","TOPLAM","PAZAR","BANKA","ANALİZ"};
            for(int j=0;j<tabs.Length;j++)if(PremiumNav(new Rect(x+20+j*(width-40)/tabs.Length,y+99,(width-40)/tabs.Length-5,34),tabs[j],financePage==j))financePage=j;
            float left=x+24,area=width-48;
            if(financePage==5){BankGUI(x,y,width);return;}
            if(financePage==6){SalesAnalysisGUI(x,y,width);return;}
            if(financePage==0){
                int bill=DailyPayroll()+DailyUtilities();
                int safeBudget=SafeInvestmentBudget(money,bill,bankDebt,BankInstallment);
                int coverage=CashCoveragePercent(money,bill,bankDebt,BankInstallment);
                GUI.Label(new Rect(left,y+142,area,27),$"Gün {economyDay} • {MarketTimeText()} • Kasa {money:N0} ₺",heading);
                GUI.Label(new Rect(left,y+172,area,25),$"Güvenli yatırım bütçesi: {safeBudget:N0} ₺  •  Gider karşılama %{coverage}",coverage<100?uiStockWarning:uiStockGood);
                DrawToneMeter(new Rect(left,y+196,area,5),coverage/100f,coverage<100?premiumAmberTex:premiumAccentTex);
                FinanceLine(left,y+202,area,"Market + şube satışı",EmpireInt((long)gross-economyGrossStart+branchRevenue-economyBranchStart));
                FinanceLine(left,y+232,area,"Görev ödülleri",bonuses-economyBonusStart);
                FinanceLine(left,y+262,area,"Yatırım + net tedarik",NetInvestmentToday(),true);
                FinanceLine(left,y+292,area,"Tahmini maaşlar",DailyPayroll(),true);
                FinanceLine(left,y+322,area,"Tahmini elektrik ve bakım",DailyUtilities(),true);
                FinanceLine(left,y+355,area,"Tahmini nakit değişimi",EmpireInt((long)ForecastClosingCash(money,DailyPayroll()+DailyUtilities(),bankDebt,BankInstallment)-economyOpeningCash));
                GUI.Label(new Rect(left,y+383,area,26),$"Bugünkü kredi +{bankTodayBorrowed} ₺ / ödeme -{bankTodayPaid} ₺",small);
                int closing=ForecastClosingCash(money,bill,bankDebt,BankInstallment);
                GUI.Label(new Rect(left,y+409,area,35),$"Tahmini kapanış {closing:N0} ₺ • Yeni satışlar hariç; 20 ₺ kasa koruması.",uiMuted);
            }else if(financePage==1){
                if(lastDay==0){GUI.Label(new Rect(left,y+168,area,60),"İlk işletme günü henüz tamamlanmadı.",tip);return;}
                GUI.Label(new Rect(left,y+142,area,28),$"GÜN {lastDay} RAPORU",heading);
                FinanceLine(left,y+175,area,"Açılış bakiyesi",lastOpening);
                FinanceLine(left,y+204,area,"Satış + ödül",EmpireInt((long)lastRevenue+lastBonus));
                FinanceLine(left,y+233,area,"Yatırım + net tedarik",lastInvestment,true);
                FinanceLine(left,y+262,area,$"Maaş {lastPayroll} + elektrik/bakım {lastUtilities}",lastPayroll+lastUtilities,true);
                FinanceLine(left,y+291,area,"Muaf tutulan gider",lastWaived);
                FinanceLine(left,y+320,area,"Ödenen işletme gideri",lastPaid,true);
                FinanceLine(left,y+349,area,"Net nakit değişimi",EmpireInt((long)lastClosing-lastOpening));
                FinanceLine(left,y+385,area,"Kapanış bakiyesi",lastClosing);
                GUI.Label(new Rect(left,y+418,area,27),$"Kredi girişi {bankLastBorrowed} ₺ • Kredi ödemesi {bankLastPaid} ₺",small);
            }else if(financePage==2){
                GUI.Label(new Rect(left,y+142,area,26),"ÜRÜN                          NORMAL     GÜNCEL     SATILAN",uiMicro);
                for(int id=pricePage*8;id<Mathf.Min(ProductCount,pricePage*8+8);id++){
                    float yy=y+173+(id-pricePage*8)*27;
                    if(id%2==0)GUI.DrawTexture(new Rect(left-4,yy,area+8,26),premiumDarkTex);
                    GUI.Label(new Rect(left,yy,220,26),ProductName(id),small);
                    GUI.Label(new Rect(left+220,yy,100,26),$"{prices[id]} ₺",small);
                    string current=IsUnlocked(id)?ProductPrice(id)+" ₺":"Kilitli";
                    GUI.Label(new Rect(left+330,yy,120,26),current,small);
                    GUI.Label(new Rect(left+465,yy,100,26),$"{dailyProductSales[id]}",small);
                }
                if(GUI.Button(new Rect(left,y+397,165,32),$"SAYFA {pricePage+1}/{CatalogPages} >",secondaryButton))pricePage=(pricePage+1)%CatalogPages;
                GUI.Label(new Rect(left+178,y+397,area-178,38),"Stok ve satış talebi fiyatı değiştirir.",uiMuted);
            }else if(financePage==4){EconomyProGUI(x,y,width);
            }else{
                FinanceLine(left,y+151,area,"Market + şube satışı",EmpireInt((long)gross+branchRevenue));
                FinanceLine(left,y+182,area,"Toplam görev ödülleri",bonuses);
                FinanceLine(left,y+213,area,"Yatırım + net tedarik",EmpireInt((long)investments-buildRefunds+NetSupplyCosts),true);
                FinanceLine(left,y+244,area,"Ödenen işletme giderleri",economyPaidTotal,true);
                FinanceLine(left,y+275,area,"Net nakit değişimi",EmpireInt((long)gross+branchRevenue+bonuses-investments+buildRefunds-NetSupplyCosts-economyPaidTotal+bankTotalBorrowed-bankTotalPaid));
                FinanceLine(left,y+306,area,"Muaf tutulan giderler",economyWaivedTotal);
                GUI.Label(new Rect(left,y+348,area,26),ratingVotes>0?$"Müşteri puanı {(float)ratingPoints/ratingVotes:0.0}/5  •  {ratingVotes} değerlendirme":"Henüz değerlendirme yok",small);
                GUI.Label(new Rect(left,y+377,area,26),$"{unitsSold} ürün  •  {basketOrders} alışveriş  •  {lostCustomers} vazgeçen",small);
                GUI.Label(new Rect(left,y+408,area,36),$"Toplam kredi {bankTotalBorrowed:N0} ₺ • Ödeme {bankTotalPaid:N0} ₺ • Borç {bankDebt:N0} ₺",uiMuted);
            }
        }

        // Game-only fixed-cost business credit. One outstanding loan, no compounding or negative cash.
        static readonly int[] BankAmounts={500,1500,3000};
        static readonly int[] BankRates={10,15,20};
        static readonly int[] BankTerms={5,10,15};
        int bankDebt,bankPlan,bankOriginal,bankMissed,bankTotalBorrowed,bankTotalPaid,bankTodayBorrowed,bankTodayPaid,bankLastBorrowed,bankLastPaid,bankSelected;
        static int CalculateBankInstallment(int debt,int original,int term)=>debt<=0?0:Mathf.Min(debt,(original+term-1)/term);
        int BankInstallment=>CalculateBankInstallment(bankDebt,bankOriginal,BankTerms[bankPlan]);
        int BankCashAvailable=>Mathf.Max(0,money-MinimumWorkingCash);
        void LoadBank(){
            bankPlan=Mathf.Clamp(PlayerPrefs.GetInt("MM.bankPlan",0),0,BankAmounts.Length-1);
            bankOriginal=Mathf.Clamp(PlayerPrefs.GetInt("MM.bankOriginal",0),0,3600);
            bankDebt=Mathf.Clamp(PlayerPrefs.GetInt("MM.bankDebt",0),0,bankOriginal);
            bankMissed=Mathf.Max(0,PlayerPrefs.GetInt("MM.bankMissed",0));
            bankTotalBorrowed=Mathf.Max(0,PlayerPrefs.GetInt("MM.bankTotalBorrowed",0));bankTotalPaid=Mathf.Max(0,PlayerPrefs.GetInt("MM.bankTotalPaid",0));
            bankTodayBorrowed=Mathf.Max(0,PlayerPrefs.GetInt("MM.bankTodayBorrowed",0));bankTodayPaid=Mathf.Max(0,PlayerPrefs.GetInt("MM.bankTodayPaid",0));
            bankLastBorrowed=Mathf.Max(0,PlayerPrefs.GetInt("MM.bankLastBorrowed",0));bankLastPaid=Mathf.Max(0,PlayerPrefs.GetInt("MM.bankLastPaid",0));
        }
        void SaveBank(){
            PlayerPrefs.SetInt("MM.bankPlan",bankPlan);PlayerPrefs.SetInt("MM.bankOriginal",bankOriginal);PlayerPrefs.SetInt("MM.bankDebt",bankDebt);
            PlayerPrefs.SetInt("MM.bankMissed",bankMissed);PlayerPrefs.SetInt("MM.bankTotalBorrowed",bankTotalBorrowed);PlayerPrefs.SetInt("MM.bankTotalPaid",bankTotalPaid);
            PlayerPrefs.SetInt("MM.bankTodayBorrowed",bankTodayBorrowed);PlayerPrefs.SetInt("MM.bankTodayPaid",bankTodayPaid);PlayerPrefs.SetInt("MM.bankLastBorrowed",bankLastBorrowed);PlayerPrefs.SetInt("MM.bankLastPaid",bankLastPaid);
        }
        int BankQuote(int plan)=>BankAmounts[plan]*(100+BankRates[plan])/100;
        bool BankEligible(int plan)=>plan>=0&&plan<BankAmounts.Length&&bankDebt==0&&!LanRunning&&economyDay>=2&&sales>=10&&(plan==0||expanded)&&(plan<2||businessWing)&&money<=int.MaxValue-BankAmounts[plan];
        void TakeBankLoan(int plan){
            if(!BankEligible(plan))return;
            int amount=BankAmounts[plan];money+=amount;bankPlan=plan;bankOriginal=BankQuote(plan);bankDebt=bankOriginal;
            bankTotalBorrowed=EmpireInt((long)bankTotalBorrowed+amount);bankTodayBorrowed=EmpireInt((long)bankTodayBorrowed+amount);
            message="İşletme kredisi: +"+amount+" ₺";SmartSound(false);Save();
        }
        static int CalculateBankPayment(int cash,int debt,int requested)=>Mathf.Min(Mathf.Max(0,requested),Mathf.Min(Mathf.Max(0,debt),Mathf.Max(0,cash-MinimumWorkingCash)));
        int PayBankDebt(int requested){
            int paid=CalculateBankPayment(money,bankDebt,requested);
            if(paid<=0)return 0;
            money-=paid;bankDebt-=paid;bankTotalPaid=EmpireInt((long)bankTotalPaid+paid);bankTodayPaid=EmpireInt((long)bankTodayPaid+paid);
            return paid;
        }
        void CloseBankDay(){
            int due=BankInstallment;
            if(due>0&&PayBankDebt(due)<due)bankMissed=EmpireInt((long)bankMissed+1);
            bankLastBorrowed=bankTodayBorrowed;bankLastPaid=bankTodayPaid;bankTodayBorrowed=0;bankTodayPaid=0;
        }
        void BankGUI(float x,float y,float width){
            float left=x+24,area=width-48;
            GUI.Label(new Rect(left,y+142,area,29),"İŞLETME BANKASI",heading);
            FinanceLine(left,y+176,area,"Mevcut nakit",money);
            FinanceLine(left,y+205,area,"Kalan kredi borcu",bankDebt);
            if(bankDebt>0){
                DrawMeter(new Rect(left,y+239,area,10),1f-(float)bankDebt/Mathf.Max(1,bankOriginal));
                GUI.Label(new Rect(left,y+260,area,27),$"Gün sonu taksiti {BankInstallment} ₺ • Eksik ödeme günü {bankMissed}",small);
                GUI.enabled=!LanRunning&&BankCashAvailable>0;
                if(GUI.Button(new Rect(left,y+301,area*.5f-4,44),"EK ÖDEME",btn)){int paid=PayBankDebt(BankInstallment);message="Kredi ödemesi "+paid+" ₺";Save();}
                if(GUI.Button(new Rect(left+area*.5f+4,y+301,area*.5f-4,44),"BORCU ÖDE",secondaryButton)){int paid=PayBankDebt(bankDebt);message="Kredi ödemesi "+paid+" ₺";Save();}
                GUI.enabled=true;
                GUI.Label(new Rect(left,y+365,area,66),"Ek ödeme borcu azaltır; gün sonu taksiti ayrıca uygulanır. 20 ₺ nakit korunur, gecikme cezası yoktur.",uiMuted);
            }else{
                for(int i=0;i<BankAmounts.Length;i++)if(PremiumNav(new Rect(left+i*area/3,y+244,area/3-4,35),BankAmounts[i]+" ₺",bankSelected==i))bankSelected=i;
                int p=bankSelected;
                GUI.Label(new Rect(left,y+291,area,29),$"Sabit faiz %{BankRates[p]} • Toplam {BankQuote(p)} ₺ • {BankTerms[p]} gün",small);
                GUI.enabled=BankEligible(p);
                if(GUI.Button(new Rect(left,y+329,area,43),"KREDİ AL • "+BankAmounts[p]+" ₺",btn))TakeBankLoan(p);
                GUI.enabled=true;
                GUI.Label(new Rect(left,y+384,area,61),"Gerekli: 2. gün, 10 satış. Orta kredi: genişleme; büyük kredi: işletme bölümü. Tek aktif kredi.",uiMuted);
            }
        }
    }
}
