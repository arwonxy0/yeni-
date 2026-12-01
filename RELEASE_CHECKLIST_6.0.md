> Public build: LAN multiplayer has been removed from this copy.

# MiniMarket Unity 6.0.0 — feature freeze / release candidate

Do not build APK until the following tests pass in Unity and on a target device.
Run Mini Market > 5 - Guvenli kontrol calistir outside Play mode. This checks actual calculation helpers and backup key coverage without changing PlayerPrefs.
Before testing: copy the existing project and existing save backups to a separate safe location. Do not restore an old backup over the only copy of your current progress.

## Manual acceptance gates (not yet executed)
- [ ] Unity opens, no compile errors; enter Play, no unexpected exceptions.
- [ ] Existing save upgrades; balances, stock, workers, unlocked regions, branches, vehicle cargo, loan, contracts, upgrades and decoration retained.
- [ ] Save and restart during pending checkout; basket charged once, no duplicate stock or payment.
- [ ] Save and restart with a loan and active fleet, then check daily payments and actual inventory transfer.
- [ ] Create two new backup generations; verify backup status, restore in disposable test profile, verify fields.
- [ ] Buy and move a construction item, reject overlapping placement, sell and reload.
- [ ] Test all four business menu groups and all 16 pages at supported landscape sizes.
- [ ] Test low/medium/high graphics, city traffic, branch entry/exit, pause/resume and long-session FPS.
- [ ] Play at least three game days, including low funds, empty inventory, multiple branches and end-of-day reports.
- [ ] Only after gates pass: Android packaging, install, launch, touch controls and device acceptance.

Older backup files are readable but cannot reconstruct fields that their original writer omitted. The v6.0 backup allowlist adds those fields for future backups. No APK produced by this source release.

## v6.0.11 recovery acceptance (pending Unity validation)
- [ ] In a disposable test project, create two validated backup slots; damage one slot and verify the other remains readable.
- [ ] Simulate interrupted replacement with an invalid destination and valid .tmp or .previous copy; verify folder preparation recovers the slot.
- [ ] Restore an older backup and confirm a separate pre-restore file exists in YEDEKLER/OyunKayitlari/Kurtarma.
- [ ] Reset only a disposable save; confirm pre-reset archive and restore it using Mini Market > 10 - Kurtarma dosyasi geri yukle.
- [ ] Restart with a reserved basket; ensure exactly one payment and no repeated stock deduction.
- [ ] Run the existing stability checks and perform long-session tests before building APK.
Archives intentionally remain outside the rotating two slots. They contain progress, not cosmetic preferences. SHA-256 validates accidental corruption, not authenticity. The fallback replacement retains source copies but is not atomic. No APK produced by v6.0.11.

## v6.0.12 QA traffic hotfix (not final APK)
- [ ] Drive van and truck toward stationary and moving traffic from front and side; verify vehicle footprints do not overlap.
- [ ] Turn next to traffic, reverse away and verify vehicle is not trapped.
- [ ] Change graphics density and weather; verify newly activated traffic does not appear inside delivery vehicle.
- [ ] Confirm depot pickup and branch delivery remain possible with traffic.
- [ ] Retest pedestrian motion and smooth turns.

## v7.1.0 Graphics Overhaul — manual regression (pending)
- [ ] Inspect ceramic floor and all unlocked floor themes at near and overview camera distances.
- [ ] Move a shelf and confirm wood, metal and label details follow the fixture without collision changes.
- [ ] Inspect glass, metal and wood surfaces and night lighting; compare low/medium/high graphics.
- [ ] Check city, branch, depot, existing save and construction; verify Console has no red errors.
- [ ] Record measured FPS and RAM; compare like-for-like on the same hardware and settings.
The two generated 64x64 mipmapped textures are shared; no new light sources or mesh geometry added. No APK produced.

## v7.2.0 Character Revolution — manual regression (pending)
- [ ] Inspect all six customer variants, uniforms and wardrobe colors.
- [ ] Check walking, idle, blink and action animations in high/medium/low graphics.
- [ ] Check clothing alignment while moving, and pool reuse after several customers leave.
- [ ] Compare basket/cart contents, checkout, stock, and save data with previous release.
- [ ] Change character colors and reopen game; old appearance indices remain stable.
- [ ] Inspect Console and measure frame rate under load; no APK produced.

## v7.3.0 Supermarket Revolution — manual regression (pending)
- [ ] Inspect category labels and trim in all nine departments, especially chilled products and bakery.
- [ ] Confirm shelf movement moves category sign and details with the fixture.
- [ ] Check all original eight product slots remain visible and reachable; inspect bakery product models.
- [ ] Retest manual and automatic checkout, stock, route recovery and save/load.
- [ ] Measure FPS with all departments unlocked; compare prior version on identical settings.
All 60 existing products retain IDs and economy rules. Category signs share nine cached meshes; trim is batched per shelf. No new gameplay departments or APK produced.

## v7.4.0 City Revolution — manual regression (pending)
- [ ] Inspect central and east/west roads, pavements, park and branch facades at medium/high graphics.
- [ ] Switch graphics to low and back; confirm only optional city detail meshes disappear/reappear.
- [ ] Retest delivery van and truck collision, turn, reverse, load/unload, traffic and pedestrian paths.
- [ ] Verify all eleven discovery points and existing branch/warehouse access.
- [ ] Inspect Console and measure city FPS. No new obstacles, vehicles or real-time lights; no APK.

## v7.5.0 Industry Revolution — manual regression (pending)
- [ ] Feed cheese, bread and all five factory recipes; visual belts move only while actual input is processing.
- [ ] Check gray/green/amber status and progress displays with idle, producing and full output buffers.
- [ ] Confirm pause stops animation, movable machines retain panel alignment, low graphics hides optional machine panels.
- [ ] Test depot arrivals, unloading, departures and cancellation; verify stock and economy unchanged.
- [ ] Inspect Console and measure FPS; no APK.
Conveyor panels are decorative representations of existing production, not independent logistics or item-transfer systems.

## v7.6.0 Premium Interface — manual regression (pending)
- [ ] Inspect home, pause, settings and all 16 business tabs; check keyboard and pointer controls.
- [ ] Check HUD balance for large values, separate bag and shelf meters, stock warnings and button contrast.
- [ ] Verify layouts at different window sizes and existing safe-area scaling; ensure no click-through.
- [ ] Retest purchases, settings persistence, save/load and character studio.
- [ ] Confirm Console has no red errors and measure FPS; actual mobile touch testing remains pending. No APK.

## v8.1.0 Dynamic Customers — manual regression (pending)
- [ ] Observe lists across morning, midday, evening, seasons and festival days; confirm only unlocked products are requested.
- [ ] Inspect single-product market and expanded market; confirm repeated units remain possible and lists diversify.
- [ ] Verify missing requested items can be substituted by available same-department items, subject to budget; check exact list scoring remains unchanged.
- [ ] Retest VIP, family, bulk orders, discounts, locked prices, queues, partial baskets and saved pending baskets.
- [ ] Inspect Console and measure FPS. No new save keys, product IDs, or APK.

## v8.2.0 Staff Revolution — manual regression (pending)
- [ ] Observe each restocker with low energy, loaded bags and simultaneous break requests; at most one restocker rests at a time.
- [ ] Verify manual assignments, demand prioritization, old-task aging and safe return of carried products.
- [ ] Exhaust cashier energy with a queue; confirm short break, automatic/manual checkout fallback, resume and no duplicate sales.
- [ ] Inspect employee live status, energy, training and shift controls; check existing salary, training and save values.
- [ ] Inspect Console and measure FPS. No new save keys or APK.

## v8.3.0 Supply Chain Revolution — manual regression (pending)
- [ ] Verify forecast uses current-day sales and waiting lists; incoming orders reduce shortage and auto orders stay within 4 units and available storage.
- [ ] Existing saves default to economic-only supplier selection; explicitly enable smart mode and verify urgent orders use faster suppliers only when full quantity fits cash and accounting limits.
- [ ] Verify 100 cash floor, cancellation refund, partial unloading, all three delivery slots, and depot worker priorities.
- [ ] Reopen game and restore a backup: smartSupply policy persists in new saves; older backups default to economic mode.
- [ ] Inspect Console and measure FPS. No new supplier types, no APK.

## v8.4.0 Rival Revolution — manual regression (pending)
- [ ] Verify ordinary campaign calendar and extra alternating 10% campaign after a day with at least 10 simulated/local transactions and 60% own share.
- [ ] Compare spawn interval and simulated rival activity at low/high stock coverage, hygiene, satisfaction and price ratios.
- [ ] Inspect city rival analysis and market competition panel; confirm own share excludes branches and is simulated, not actual diversion of NPCs.
- [ ] Verify rival sales never change cash, inventory or pending locked prices; reload and check campaign continuity.
- [ ] Inspect Console and measure FPS. No new save keys, no APK.

## v8.5.0 Economy Revolution — manual regression (pending)
- [ ] Inspect Finance > Market > Market Forecast, navigate products, verify current and next-day wholesale prices and coupon-adjusted replacement spread.
- [ ] Advance a day and confirm forecasted state/index become actual; reload current day without rerolling its saved state.
- [ ] Verify manual discounts and price adjustments, locked basket prices, existing delivery prices, cancellation, loans, payroll and cash reserve.
- [ ] Observe changing market states across multiple days. No automatic pricing or changes to base prices, loan terms or backup keys.
- [ ] Inspect Console and measure FPS. No APK.

## v8.6.0 Event Revolution — manual regression (pending)
- [ ] Open Business > Goals > Events; complete rotating game-day sales, units or gross target, claim once and reload.
- [ ] Verify week goal starts at current units on first upgrade, resets at the next 7-day boundary, and persists across saves/backups.
- [ ] On season day 7 complete festival target and claim once; missed rewards expire at day/week boundary.
- [ ] Verify day 3/5 demand boost, existing festival, real-calendar goals, rank and achievements remain separate.
- [ ] Verify no automatic discounts, no branch progress credit, no duplicate rewards after reload. Inspect Console. No APK.

## v8.7.0 Empire Revolution — manual regression (pending)
- [ ] Open Business > Company > Planning and city HQ; inspect all branch cards and closing cash estimate.
- [ ] Verify branch daily overhead against existing manager/cashier payroll and utilities; gross coverage is not net profit.
- [ ] Switch auto branch shipping policy: balanced 2, main-market priority 4, branch growth 1. Check both manager and fleet transfers preserve selected reserve floor; manual transfers unchanged.
- [ ] Reload and restore backup; existing saves default to balanced. Check branch upgrades, contracts, bank, income and no duplicate sales.
- [ ] Inspect Console and measure FPS. No new branches or APK.

## v8.8.0 Performance Revolution — development pause / manual regression (pending)
- [ ] Run Mini Market > 5 - Guvenli kontrol calistir outside Play; no red Console errors.
- [ ] Enable FPS HUD in graphics settings; compare same save, camera, graphics and frame cap before/after. Record FPS, average/worst frame ms and Unity/GC MiB for market, city, depot and branch after warm-up.
- [ ] Check repeated customer lists, substitutions, budgets, checkout and pending basket reload; no stock or price changes.
- [ ] Measure 60-minute play session and memory trend. CPU/process RAM require Unity Profiler or OS monitoring; HUD memory is not total process RAM.
- [ ] Archive current save and verify backup on an isolated test profile. Device tests still pending. No APK, no final release. Pause after v8.8.

## v8.8.1 Simple UI — manual regression (pending)
- [ ] Main menu: continue, new-game confirmation, character studio and settings remain accessible.
- [ ] Business center: four sidebar groups and active four children; verify all sixteen pages, remembered selection, purchases and closing.
- [ ] Check the 980x620 logical minimum canvas and widescreen: sidebar and content do not overlap; test touch, Escape, modal movement blocking and stock rows.
- [ ] Review HUD and pause menu readability. Existing save format and gameplay unchanged. No APK or v9 development.

## v8.8.2 Market Interior — stage 1 (manual regression pending)
- [ ] Inspect main market floor, muted checker pattern, wall palette, checkout and queue lines on all graphics settings.
- [ ] Inspect expanded zones and existing purchased wall/floor themes; reload and verify choices are retained.
- [ ] Confirm customer/staff routes, checkout, stock, construction and camera are unchanged. No new obstacles or changes to logical footprints.
- [ ] Inspect Console and compare FPS; no APK, no v9 feature expansion.

## v8.8.3 Shelf & Product — stage 2 (manual regression pending)
- [ ] Inspect produce/bakery wood finish, cold metal finish and other category colors on all graphics settings.
- [ ] Check product-name header textures and Turkish-character transliteration; long names are shortened visually.
- [ ] Inspect simit in shelf, source, bag and customer basket; shared mesh has real hole and one renderer rather than four.
- [ ] Move an unlocked shelf and reload; ensure trim follows the existing fixture root. Check all 8 product slots, sales and reserve stock.
- [ ] Inspect Console and measure FPS. No changes to product IDs, prices, capacity, saves or routes. No APK.

## v8.8.4 Customer Experience — stage 3 (manual regression pending)
- [ ] Observe main-market customer walking, turning, stopping, and queue head glance across profiles and cart/basket types.
- [ ] Verify step phase tracks actual displacement, idle motion settles, and pooled customers reset when reused; check low/medium/high graphics.
- [ ] Confirm basket/cart positions, purchase gestures, queues, patience, stock reservations, payments and save/load unchanged.
- [ ] Branch customer and employee animation paths are unchanged. Inspect Console and measure FPS; no APK.

## v8.8.5 Checkout Revolution — stage 4 (manual regression pending)
- [ ] Inspect scanner, POS terminal, status strip, receipt printer and paper above the main checkout counter.
- [ ] Complete manual, staffed and self-checkout sales; verify visual feedback follows successful sales, returns to idle, and does not change checkout timing or money.
- [ ] Pause/resume, switch graphics quality, open a save and check main checkout and optional automatic checkout; no new light sources or save keys.
- [ ] Inspect Console, queue spacing, checkout effects and FPS. No APK.

## v8.8.6 Smart Employees — stage 5 (manual regression pending)
- [ ] Inspect all three main-market restockers walking empty/loaded, collecting, stocking, returning excess and resting with carried products.
- [ ] Inspect cleaner sweep gestures while cleaning, security head glance and cashier idle/service poses; verify pauses settle correctly.
- [ ] Compare actual movement speeds, task priorities, salaries, energy, stock, checkout and save/load against prior version; only visual calls changed.
- [ ] Inspect low/medium/high graphics and Console. No new tools, save keys, APK or changes to branch/vehicle logic.

## v8.8.7 Shelf Customization — stage 6 (manual regression pending)
- [ ] Business > Design > Decoration > Shelf colors; choose an unlocked product, select each of five free colors, and restore original. Header, price rail and logo accent should update without moving products.
- [ ] Select another shelf, verify independent selection, move an expanded shelf and verify trim follows it. Unlock new shelves and check default colors.
- [ ] Reload and restore backup on an isolated test profile; old saves default to original. Starting a new game clears shelf themes and missing v8 event/supply-policy keys; verify only on an isolated test profile.
- [ ] Check existing wall/floor/sign themes, stock, price, route, checkout and console. No APK or additional products.

## v8.8.8 Lighting & Atmosphere — stage 7 (manual regression pending)
- [ ] Inspect main-market daylight, overcast/rain/snow and closing time; check readable product colors, neutral ambient fill and reduced evening shadow contrast.
- [ ] Check shared decorative wall strips on all graphics settings; emission is surface-only, no extra realtime lights or postprocessing. Check no overlap with wall signs/windows.
- [ ] Toggle dynamic lighting, enter/exit city/depot/branch, confirm previous external lighting remains unchanged. Check expanded zones and theme colors.
- [ ] Measure FPS and check Console. No gameplay, save or APK changes.

## v8.8.9 Market Optimization — stage 8 (manual regression pending)
- [ ] Run Mini Market > 5 - Guvenli kontrol calistir outside Play; inspect Console.
- [ ] Verify ordinary sales, floating coin and text, rapid sales, idle expiry and repeated effects. Pool retains at most 12 scene coin models; no change in money or timing.
- [ ] In an expanded market with many decorations, verify collision/placement, navigation, staff routes and task assignment. Exact hitbox tests unchanged after conservative broad phase.
- [ ] Compare same save and location, graphics settings, frame cap and warmed-up session; log FPS, frame time, Unity/GC MiB and OS CPU/process RAM. No measured improvement claimed until runtime test.
- [ ] Verify 60-minute play, save/restore on isolated test profile. Market-focused development 8/8 implemented; no final release, APK or new city/branch features.
