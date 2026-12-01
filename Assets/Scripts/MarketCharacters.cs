using System.Collections.Generic;
using UnityEngine;

namespace MarketMVP
{
    public sealed partial class MarketGame
    {
        int characterSerial;
        float cashierVisualClock;
        void BuildCharacterDetails(string name,Transform root,Color shirt,Color skin){
            if(!premiumRigs.TryGetValue(root,out PremiumRig rig))return;
            int variant=characterSerial++%6;
            rig.idleClock=variant*.57f;rig.blinkClock=variant*.63f;
            var eyes=new List<Transform>();var highlights=new List<Transform>();
            foreach(Transform part in rig.head){
                if(part.name=="Göz")eyes.Add(part);
                if(part.name=="Göz parıltısı")highlights.Add(part);
            }
            rig.eyes=eyes.ToArray();rig.eyeHighlights=highlights.ToArray();
            rig.eyeScales=new Vector3[eyes.Count];rig.highlightScales=new Vector3[highlights.Count];
            for(int j=0;j<eyes.Count;j++)rig.eyeScales[j]=eyes[j].localScale;
            for(int j=0;j<highlights.Count;j++)rig.highlightScales[j]=highlights[j].localScale;
            rig.torso=root.Find("Gövde");
            if(rig.torso!=null)rig.torsoOrigin=rig.torso.localPosition;
            rig.blinkOffset=variant*.63f;
            rig.idleOffset=variant*.57f;
            rig.blinkPeriod=3.45f+variant*.19f;
            if(rig.customer){
                Transform hair=rig.head.Find("Saç");
                Color hairColor=hair!=null?hair.GetComponent<Renderer>().sharedMaterial.color:ink;
                Transform oldLock=rig.head.Find("Saç tutamı");if(oldLock!=null)oldLock.gameObject.SetActive(false);
                if(variant==0||variant==3){
                    for(int j=0;j<3;j++){
                        var lockPart=Shape("Dalgalı saç",PrimitiveType.Sphere,new Vector3((j-1)*.19f,.20f,.14f),new Vector3(.28f,.22f,.33f),hairColor,rig.head);
                        lockPart.localRotation=Quaternion.Euler(0,0,-18+j*18);
                    }
                }else if(variant==1||variant==4){
                    Shape("Topuz",PrimitiveType.Sphere,new Vector3(0,.29f,-.21f),new Vector3(.35f,.31f,.33f),hairColor,rig.head);
                }else if(variant==2){
                    for(int side=-1;side<=1;side+=2)Shape("Yan saç",PrimitiveType.Sphere,new Vector3(side*.29f,.015f,-.08f),new Vector3(.19f,.41f,.42f),hairColor,rig.head);
                }else{
                    var lockPart=Shape("Yana taranmış saç",PrimitiveType.Sphere,new Vector3(.10f,.22f,.14f),new Vector3(.53f,.18f,.31f),hairColor,rig.head);
                    lockPart.localRotation=Quaternion.Euler(0,0,18);
                }
                if(variant==2||variant==5){
                    Color frame=ink;
                    for(int side=-1;side<=1;side+=2){
                        float cx=side*.13f;
                        Box("Gözlük üst",new Vector3(cx,.078f,.356f),new Vector3(.18f,.024f,.025f),frame,rig.head);
                        Box("Gözlük alt",new Vector3(cx,-.045f,.356f),new Vector3(.18f,.024f,.025f),frame,rig.head);
                        for(int edge=-1;edge<=1;edge+=2)Box("Gözlük kenar",new Vector3(cx+edge*.083f,.017f,.356f),new Vector3(.024f,.13f,.025f),frame,rig.head);
                    }
                    Box("Gözlük köprü",new Vector3(0,.026f,.357f),new Vector3(.11f,.022f,.025f),frame,rig.head);
                }
                Color trim=Color.Lerp(shirt,ivory,.50f);
                if(variant%2==0){
                    Box("Tişört şerit",new Vector3(0,.83f,.257f),new Vector3(.41f,.075f,.036f),trim,root);
                }else{
                    RoundBox("Gömlek cep",new Vector3(.16f,.79f,.24f),new Vector3(.14f,.13f,.035f),trim,root);
                }
                // Clothing variants are baked once per pooled character, not recreated on each visit.
                Color seam=Color.Lerp(shirt,ink,.25f);
                if(variant==0||variant==3){
                    RoundBox("Günlük yaka",new Vector3(0,1.055f,.205f),new Vector3(.28f,.055f,.075f),trim,root);
                }else if(variant==1||variant==4){
                    Box("Gömlek dikişi",new Vector3(0,.82f,.258f),new Vector3(.024f,.30f,.022f),seam,root);
                    Box("Gömlek düğmesi",new Vector3(0,.89f,.274f),new Vector3(.038f,.038f,.018f),ivory,root);
                }else{
                    RoundBox("Spor yaka",new Vector3(0,1.035f,.218f),new Vector3(.24f,.065f,.068f),seam,root);
                    Box("Spor logo",new Vector3(-.15f,.93f,.253f),new Vector3(.10f,.044f,.022f),trim,root);
                }
                // Existing basket geometry is retained; no changes to basket contents or stock.
                for(int side=-1;side<=1;side+=2)
                    Box("Sepet kontrast çıtası",new Vector3(side*.295f,.79f,.51f),new Vector3(.023f,.04f,.36f),ivory,root);
            }else{
                Color trim=name=="Kasiyer"?new Color(.84f,.72f,.96f):name=="Oyuncu"?teal:new Color(.65f,.82f,.98f);
                Box("Personel kimlik kartı",new Vector3(-.14f,.86f,.29f),new Vector3(.12f,.15f,.025f),ivory,root);
                Box("Kart şeridi",new Vector3(-.14f,.90f,.306f),new Vector3(.09f,.035f,.015f),trim,root);
                Box("Önlük dikişi",new Vector3(0,.52f,.29f),new Vector3(.31f,.025f,.025f),trim,root);
                if(name=="Kasiyer")RoundBox("Kasa rozet",new Vector3(.14f,.84f,.30f),new Vector3(.12f,.11f,.025f),brass,root);
                Color roleTrim=name.Contains("Temizlik")?new Color(.47f,.79f,.69f):name.Contains("Güvenlik")?new Color(.91f,.72f,.32f):name.Contains("Kasiyer")?new Color(.75f,.63f,.91f):Color.Lerp(shirt,ivory,.40f);
                Box("Üniforma rol şeridi",new Vector3(.15f,.94f,.275f),new Vector3(.15f,.036f,.024f),roleTrim,root);
            }
            for(int side=-1;side<=1;side+=2){
                Transform leg=side<0?rig.leftLeg:rig.rightLeg;
                if(leg!=null)Box("Ayakkabı bağı",new Vector3(0,-.282f,.12f),new Vector3(.13f,.025f,.07f),ivory,leg);
            }
        }
        // Articulate existing visual rig without changing actor roots, collision or item anchors.
        static Transform CharacterJoint(Transform parent,string name,Vector3 position){
            var joint=new GameObject(name).transform;joint.SetParent(parent,false);joint.localPosition=position;return joint;
        }
        static void MoveCharacterPart(Transform parent,Transform joint,string name){
            Transform part=parent.Find(name);if(part!=null)part.SetParent(joint,true);
        }
        void ArticulateCharacter(Transform root,Color shirt,Color skin,Color pants){
            if(!premiumRigs.TryGetValue(root,out PremiumRig rig))return;
            for(int side=-1;side<=1;side+=2){
                Transform leg=side<0?rig.leftLeg:rig.rightLeg,arm=side<0?rig.leftArm:rig.rightArm;
                if(leg!=null){
                    Transform upper=leg.Find("Pantolon");
                    if(upper!=null){upper.localPosition=new Vector3(0,-.078f,0);upper.localScale=new Vector3(.23f,.135f,.25f);}
                    Transform knee=CharacterJoint(leg,"Diz",new Vector3(0,-.17f,0));
                    Shape("Alt pantolon",PrimitiveType.Capsule,new Vector3(0,-.075f,0),new Vector3(.20f,.105f,.22f),pants,knee);
                    Transform ankle=CharacterJoint(knee,"Ayak bileği",new Vector3(0,-.15f,0));
                    foreach(string part in new[]{"Ayakkabı","Ayakkabı tabanı","Ayakkabı bağı","Ayakkabı renk şeridi"})MoveCharacterPart(leg,ankle,part);
                    if(side<0){rig.leftKnee=knee;rig.leftAnkle=ankle;}else{rig.rightKnee=knee;rig.rightAnkle=ankle;}
                }
                if(arm!=null){
                    Transform upper=arm.Find("Kol");
                    if(upper!=null){upper.localPosition=new Vector3(0,-.075f,0);upper.localScale=new Vector3(.21f,.13f,.21f);}
                    Transform elbow=CharacterJoint(arm,"Dirsek",new Vector3(0,-.17f,0));
                    Shape("Alt kol",PrimitiveType.Capsule,new Vector3(0,-.07f,0),new Vector3(.18f,.105f,.18f),shirt,elbow);
                    foreach(string part in new[]{"El","Kol manşeti","Personel manşet şeridi"})MoveCharacterPart(arm,elbow,part);
                    if(side<0)rig.leftElbow=elbow;else rig.rightElbow=elbow;
                }
            }
        }
        static float CharacterKnee(float phase,float motion){
            // Flex during the forward swing; keep a smaller stance bend.
            float lift=Mathf.Max(0f,-Mathf.Cos(phase));
            return Mathf.Clamp01(motion)*(5f+lift*32f);
        }
        static float CharacterAnkle(float hip,float knee,float motion){
            return Mathf.Clamp(-(hip+knee)*.60f,-35f,35f)*Mathf.Clamp01(motion);
        }
        static float CharacterActionPulse(float elapsed){
            float x=Mathf.Clamp01(elapsed);
            // Smooth acceleration and return, without affecting gameplay timers.
            float rise=Mathf.SmoothStep(0f,1f,Mathf.Clamp01(x/.30f));
            float fall=1f-Mathf.SmoothStep(0f,1f,Mathf.Clamp01((x-.52f)/.48f));
            return rise*fall;
        }
        void CaptureCharacterClothing(Transform root){
            if(!premiumRigs.TryGetValue(root,out PremiumRig rig))return;
            var parts=new List<Transform>();var origins=new List<Vector3>();
            foreach(Transform child in root){
                // Bags, carts, arms and item positions remain in the original root space.
                switch(child.name){
                    case "Önlük":case "Cep":case "Kemer":case "İsim rozeti":
                    case "Üniforma yaka":case "Üniforma cep çizgisi":case "Personel önlük":
                    case "Personel kimlik kartı":case "Kart şeridi":case "Önlük dikişi":
                    case "Kasa rozet":case "Üniforma rol şeridi":case "Tişört şerit":case "Gömlek cep":
                    case "Günlük yaka":case "Gömlek dikişi":case "Gömlek düğmesi":case "Spor yaka":case "Spor logo":
                        parts.Add(child);origins.Add(child.localPosition);break;
                }
            }
            rig.clothing=parts.ToArray();rig.clothingOrigins=origins.ToArray();
        }
        static void SetClothingOffset(PremiumRig rig,float y){
            if(rig.clothing==null)return;
            for(int j=0;j<rig.clothing.Length;j++){
                if(rig.clothing[j]!=null)rig.clothing[j].localPosition=rig.clothingOrigins[j]+Vector3.up*y;
            }
        }
        static float CharacterBlink(float clock,float period){
            float remaining=period-Mathf.Repeat(clock,period);
            return remaining>=.16f?1f:Mathf.Clamp(Mathf.Abs(remaining-.08f)/.08f,.08f,1f);
        }
        static float CharacterStride(float phase){
            return Mathf.Sin(phase)*.91f+Mathf.Sin(phase*3f)*.09f;
        }
        void PlayCharacterAction(Transform root,int kind){
            if(root==null||!premiumRigs.TryGetValue(root,out PremiumRig rig))return;
            if(rig.actionKind==kind&&rig.actionTime>.12f)return;
            rig.actionKind=kind;rig.actionTime=CharacterActionDuration(kind);
        }
        static float CharacterActionDuration(int kind)=>kind==3?.48f:kind==2?.40f:.36f;
        void ResetCharacterPose(PremiumRig rig){
            rig.visualTime=0;rig.actionTime=0;rig.actionKind=0;
            rig.idleClock=rig.idleOffset;rig.blinkClock=rig.blinkOffset;rig.motionBlend=0;rig.carryBlend=0;rig.pushingCart=false;
            rig.marketBuyer=false;rig.buyerMotion=0;rig.buyerStep=0;rig.buyerWait=0;rig.buyerGlance=0;rig.buyerProfile=0;rig.buyerPhase=0;
            rig.marketStaff=false;rig.staffRest=false;rig.staffWorking=false;rig.staffMotion=0;rig.staffStep=0;rig.staffLoad=0;rig.staffVisualEnergy=0;rig.staffSlot=0;
            foreach(Transform joint in new[]{rig.leftLeg,rig.rightLeg,rig.leftArm,rig.rightArm,rig.leftKnee,rig.rightKnee,rig.leftElbow,rig.rightElbow,rig.leftAnkle,rig.rightAnkle})if(joint!=null)joint.localRotation=Quaternion.identity;
            if(rig.head!=null){rig.head.localPosition=rig.headOrigin;rig.head.localRotation=Quaternion.identity;}
            SetClothingOffset(rig,0f);
            if(rig.torso!=null)rig.torso.localPosition=rig.torsoOrigin;
            SetBlink(rig,1f);
        }
        static void SetBlink(PremiumRig rig,float openness){
            if(Mathf.Abs(rig.lastBlink-openness)<.0001f)return;
            rig.lastBlink=openness;
            if(rig.eyes!=null)for(int j=0;j<rig.eyes.Length;j++){
                if(rig.eyes[j]==null)continue;Vector3 scale=rig.eyeScales[j];scale.y*=openness;rig.eyes[j].localScale=scale;
            }
            if(rig.eyeHighlights!=null)for(int j=0;j<rig.eyeHighlights.Length;j++){
                if(rig.eyeHighlights[j]==null)continue;Vector3 scale=rig.highlightScales[j];scale.y*=openness;rig.eyeHighlights[j].localScale=scale;
            }
        }
        void AnimateCharacter(Transform root,PremiumRig rig,bool moving,float clock,float dt){
            rig.idleClock+=dt;rig.blinkClock=Mathf.Repeat(rig.blinkClock+dt,rig.blinkPeriod);
            SetBlink(rig,CharacterBlink(rig.blinkClock,rig.blinkPeriod));
            float blend=1f-Mathf.Exp(-dt*18f);
            float target=rig.marketBuyer?rig.buyerMotion:rig.marketStaff?rig.staffMotion:moving?(root==player?visualMove:1f):0f;
            rig.motionBlend=Mathf.Lerp(rig.motionBlend,target,1f-Mathf.Exp(-dt*12f));
            float motion=rig.motionBlend;
            float stride=root==player?Mathf.Lerp(26f,Mathf.Min(49f,38f+level*3f),motion):rig.marketBuyer?BuyerStrideAngle(rig.buyerProfile,rig.pushingCart):rig.marketStaff?StaffVisualStride(rig.staffLoad,rig.staffVisualEnergy):32f;
            float swing=CharacterStride(clock)*stride*motion;
            float stepRoll=Mathf.Sin(clock)*2.1f*motion;
            Pose(rig.leftLeg,swing,stepRoll,blend);Pose(rig.rightLeg,-swing,-stepRoll,blend);
            float leftKnee=CharacterKnee(clock,motion),rightKnee=CharacterKnee(clock+Mathf.PI,motion);
            Pose(rig.leftKnee,leftKnee,0f,blend);Pose(rig.rightKnee,rightKnee,0f,blend);
            Pose(rig.leftAnkle,CharacterAnkle(swing,leftKnee,motion),0f,blend);
            Pose(rig.rightAnkle,CharacterAnkle(-swing,rightKnee,motion),0f,blend);
            bool carrying=rig.customer||(root==player&&TotalBag>0)||(root==stockWorker&&workerBag>0)||(root==secondWorker&&secondBag>0)||(root==thirdWorker&&thirdBag>0);
            rig.carryBlend=Mathf.Lerp(rig.carryBlend,carrying?1f:0f,1f-Mathf.Exp(-dt*10f));
            float armSway=Mathf.Lerp(Mathf.Sin(rig.idleClock*1.4f)*1.5f,Mathf.Sin(clock*2f)*3f,motion);
            float grip=rig.pushingCart?-35f:-39f;
            float elbowLeft=Mathf.Lerp(-8f-Mathf.Max(0f,swing)*.20f,-35f,rig.carryBlend),elbowRight=Mathf.Lerp(-8f-Mathf.Max(0f,-swing)*.20f,-35f,rig.carryBlend);
            float left=Mathf.Lerp(-swing*.75f,grip+armSway,rig.carryBlend),right=Mathf.Lerp(swing*.75f,grip-armSway,rig.carryBlend);
            float roll=Mathf.Lerp(3f,rig.pushingCart?4f:9f,rig.carryBlend),headTilt=Mathf.Lerp(Mathf.Sin(rig.idleClock*1.6f)*1.5f,Mathf.Sin(clock)*2.5f,motion);
            float lean=motion*(root==player?8f:5f);
            float glance=0f;
            if(rig.marketBuyer){
                // Basket/cart geometry stays fixed; only head pose and small idle motion vary.
                bool queued=rig.buyerPhase==1||rig.buyerPhase==5;
                float idle=1f-motion;
                float glanceTarget=queued?BuyerIdleGlance(rig.idleClock,rig.buyerWait,rig.buyerProfile,rig.pushingCart)*idle:0f;
                if(rig.actionTime>0)glanceTarget=0f;
                rig.buyerGlance=Mathf.Lerp(rig.buyerGlance,glanceTarget,1f-Mathf.Exp(-dt*5f));
                glance=rig.buyerGlance;
                if(queued)headTilt+=Mathf.Sin(rig.idleClock*1.1f)*idle*1.4f;
            }
            if(rig.marketStaff){
                float idle=1f-motion;
                if(rig.staffRest){
                    lean+=5f*idle;headTilt+=Mathf.Sin(rig.idleClock*1.1f)*2f*idle;
                    if(rig.staffLoad<=0f){left=Mathf.Lerp(left,-8f,idle);right=Mathf.Lerp(right,-8f,idle);}
                }else if(rig.staffSlot==4&&rig.staffWorking&&rig.actionTime<=0){
                    float sweep=StaffCleanWave(rig.idleClock);
                    left=Mathf.Lerp(left,-34f+sweep*9f,idle);
                    right=Mathf.Lerp(right,-58f-sweep*18f,idle);
                    lean+=12f*idle;
                }else if(rig.staffSlot==5){
                    glance+=Mathf.Sin(rig.idleClock*.9f)*Mathf.Lerp(12f,4f,motion);
                }else if(rig.staffSlot==3&&rig.staffWorking){
                    lean+=4f*idle;
                }else if(rig.staffSlot<3&&rig.staffWorking){
                    lean+=4f*idle;
                }
            }
            if(rig.actionTime>0&&!(rig.marketStaff&&rig.staffRest)){
                float duration=CharacterActionDuration(rig.actionKind);
                float pulse=CharacterActionPulse(1f-(rig.actionTime-Mathf.Min(dt,rig.actionTime)*.5f)/duration);
                if(rig.actionKind==1){right=Mathf.Lerp(right,-65f,pulse);left=Mathf.Lerp(left,-30f,pulse);elbowRight=Mathf.Lerp(elbowRight,-36f,pulse);lean+=pulse*9f;}
                else if(rig.actionKind==2){right=Mathf.Lerp(right,-78f,pulse);left=Mathf.Lerp(left,-70f,pulse);elbowLeft=Mathf.Lerp(elbowLeft,-26f,pulse);elbowRight=Mathf.Lerp(elbowRight,-26f,pulse);lean+=pulse*5f;}
                else{right=Mathf.Lerp(right,-72f,pulse);left=Mathf.Lerp(left,-22f,pulse);elbowRight=Mathf.Lerp(elbowRight,-42f,pulse);headTilt+=pulse*4f;}
                rig.actionTime=Mathf.Max(0,rig.actionTime-dt);
            }else if(rig.marketStaff&&rig.staffRest){rig.actionTime=0f;}
            Pose(rig.leftArm,left,-roll,blend);Pose(rig.rightArm,right,roll,blend);
            Pose(rig.leftElbow,elbowLeft,0f,blend);Pose(rig.rightElbow,elbowRight,0f,blend);
            // Loaded characters have less vertical bounce; carried items remain on existing anchors.
            float load=root==player?Mathf.Clamp01(TotalBag/(float)Mathf.Max(1,Capacity+level*2)):rig.marketStaff?Mathf.Clamp01(rig.staffLoad):rig.carryBlend*.35f;
            float bounce=Mathf.Lerp(Mathf.Sin(rig.idleClock*2f)*.009f,(.5f-.5f*Mathf.Cos(clock*2f))*.042f,motion)*Mathf.Lerp(1f,.60f,load);
            if(rig.torso!=null){
                Vector3 body=rig.torsoOrigin;body.y+=bounce*.38f;
                rig.torso.localPosition=Vector3.Lerp(rig.torso.localPosition,body,blend);
                SetClothingOffset(rig,rig.torso.localPosition.y-rig.torsoOrigin.y);
            }
            rig.head.localPosition=Vector3.Lerp(rig.head.localPosition,rig.headOrigin+Vector3.up*bounce,blend);
            rig.head.localRotation=Quaternion.Slerp(rig.head.localRotation,Quaternion.Euler(lean,Mathf.Sin(rig.idleClock*.8f)*Mathf.Lerp(4f,1.8f,motion)*(1f-rig.carryBlend)+glance,headTilt),blend);
        }

        // Cosmetic settings are independent of game progress and use shared materials.
        static readonly string[][] LookNames={
            new[]{"Turkuaz","Kırmızı","Lacivert","Siyah","Mor","Altın","Bordo","Zümrüt","Buz mavisi"},
            new[]{"Lacivert","Siyah","Bej","Gri","Yeşil","Kömür","Koyu kahve"},
            new[]{"Klasik","Kısa","Dalgalı","Topuz"},
            new[]{"Koyu","Kahve","Sarı","Gümüş","Bakır","Kestane"},
            new[]{"Şapka","Yok","Gözlük","Bandana"},
            new[]{"Klasik önlük","Günlük","Premium önlük"},
            new[]{"Sıcak","Açık","Orta","Koyu"}
        };
        static readonly string[] LookLabels={"ÜST GİYSİ","PANTOLON","SAÇ STİLİ","SAÇ RENGİ","AKSESUAR","KIYAFET","TEN RENGİ"};
        static readonly Color[] LookShirts={new Color(.13f,.61f,.52f),new Color(.77f,.24f,.24f),new Color(.20f,.34f,.65f),new Color(.15f,.17f,.20f),new Color(.52f,.30f,.72f),new Color(.87f,.62f,.22f),new Color(.47f,.12f,.25f),new Color(.13f,.46f,.34f),new Color(.43f,.69f,.82f)};
        static readonly Color[] LookPants={new Color(.19f,.29f,.39f),new Color(.12f,.13f,.15f),new Color(.72f,.60f,.42f),new Color(.48f,.50f,.53f),new Color(.25f,.40f,.31f),new Color(.28f,.29f,.31f),new Color(.32f,.22f,.17f)};
        static readonly Color[] LookHair={new Color(.15f,.19f,.22f),new Color(.38f,.21f,.12f),new Color(.78f,.58f,.26f),new Color(.73f,.75f,.78f),new Color(.68f,.32f,.15f),new Color(.30f,.16f,.12f)};
        static readonly Color[] LookSkin={new Color(.91f,.69f,.49f),new Color(.96f,.80f,.66f),new Color(.74f,.49f,.31f),new Color(.49f,.32f,.23f)};
        readonly int[] look=new int[7];
        Transform lookPreview;
        Camera lookCamera;
        RenderTexture lookTexture;
        Light lookLight;
        bool lookActive;
        void LoadPlayerLook(){for(int i=0;i<look.Length;i++)look[i]=Mathf.Clamp(PlayerPrefs.GetInt("MM.look"+i,0),0,LookNames[i].Length-1);}
        void SavePlayerLook(){for(int i=0;i<look.Length;i++)PlayerPrefs.SetInt("MM.look"+i,look[i]);}
        static Transform LookGroup(string name,Transform parent){var t=new GameObject(name).transform;t.SetParent(parent,false);return t;}
        void BuildPlayerLook(Transform root){
            if(!premiumRigs.TryGetValue(root,out PremiumRig rig))return;
            Transform head=rig.head, hair=LookGroup("LookHairDetail",head), glasses=LookGroup("LookGlasses",head), band=LookGroup("LookBand",head);
            Transform wave=LookGroup("LookWave",hair), bun=LookGroup("LookBun",hair);
            for(int j=0;j<3;j++)Shape("LookLock",PrimitiveType.Sphere,new Vector3((j-1)*.19f,.25f,.13f),new Vector3(.28f,.22f,.33f),dark,wave);
            Shape("LookTopuz",PrimitiveType.Sphere,new Vector3(0,.29f,-.21f),new Vector3(.35f,.31f,.33f),dark,bun);
            for(int side=-1;side<=1;side+=2){
                float cx=side*.13f;
                Box("Çerçeve üst",new Vector3(cx,.078f,.356f),new Vector3(.18f,.024f,.025f),ink,glasses);
                Box("Çerçeve alt",new Vector3(cx,-.045f,.356f),new Vector3(.18f,.024f,.025f),ink,glasses);
                for(int edge=-1;edge<=1;edge+=2)Box("Çerçeve kenar",new Vector3(cx+edge*.083f,.017f,.356f),new Vector3(.024f,.13f,.025f),ink,glasses);
            }
            Box("Köprü",new Vector3(0,.026f,.357f),new Vector3(.11f,.022f,.025f),ink,glasses);
            Shape("Bandana",PrimitiveType.Cylinder,new Vector3(0,.19f,0),new Vector3(.75f,.04f,.68f),coral,band);
            ApplyPlayerLook(root);
        }
        void LookPaint(Transform part,Color color){if(part!=null&&part.TryGetComponent<Renderer>(out var r))r.sharedMaterial=Mat(color);}
        void LookPaintNamed(Transform parent,string name,Color color){if(parent==null)return;foreach(Transform child in parent)if(child.name==name)LookPaint(child,color);}
        void LookVisible(Transform part,bool visible){if(part!=null)part.gameObject.SetActive(visible);}
        void ApplyPlayerLook(Transform root){
            if(root==null||!premiumRigs.TryGetValue(root,out PremiumRig rig))return;
            Color shirt=look[0]==0?teal:LookShirts[look[0]],pants=LookPants[look[1]],hairColor=look[3]==0?dark:LookHair[look[3]],skin=LookSkin[look[6]];
            LookPaint(rig.torso,shirt);
            LookPaint(root.Find("Üniforma rol şeridi"),Color.Lerp(shirt,ivory,.40f));
            foreach(Transform arm in new[]{rig.leftArm,rig.rightArm})if(arm!=null){
                LookPaintNamed(arm,"Kol",shirt);
                Transform elbow=arm.Find("Dirsek");
                LookPaintNamed(elbow,"Alt kol",shirt);LookPaintNamed(elbow,"El",skin);LookPaintNamed(elbow,"Kol manşeti",Color.Lerp(shirt,ivory,.40f));
                LookPaintNamed(elbow,"Personel manşet şeridi",Color.Lerp(shirt,ink,.45f));
            }
            foreach(Transform leg in new[]{rig.leftLeg,rig.rightLeg})if(leg!=null){LookPaintNamed(leg,"Pantolon",pants);LookPaintNamed(leg.Find("Diz"),"Alt pantolon",pants);}
            Transform head=rig.head, baseHair=head.Find("Saç");
            LookPaint(baseHair,hairColor);
            if(baseHair!=null)baseHair.localScale=look[2]==1?new Vector3(.73f,.20f,.65f):new Vector3(.74f,.38f,.68f);
            Transform extra=head.Find("LookHairDetail");
            if(extra!=null){
                LookVisible(extra.Find("LookWave"),look[2]==2);LookVisible(extra.Find("LookBun"),look[2]==3);
                foreach(var renderer in extra.GetComponentsInChildren<Renderer>(true))renderer.sharedMaterial=Mat(hairColor);
            }
            foreach(Transform child in head){
                if(child.name=="Kafa"||child.name=="Kulak"||child.name=="Burun")LookPaint(child,skin);
                else if(child.name=="Yanak")LookPaint(child,Color.Lerp(skin,coral,.25f));
                else if(child.name=="Şapka"||child.name=="Şapka siperliği"||child.name=="Şapka amblemi"||child.name=="Şapka amblem çizgisi"){
                    LookVisible(child,look[4]==0);
                    if(child.name=="Şapka"||child.name=="Şapka siperliği"||child.name=="Şapka amblem çizgisi")LookPaint(child,shirt);
                }
            }
            LookVisible(head.Find("LookGlasses"),look[4]==2);LookVisible(head.Find("LookBand"),look[4]==3);
            Transform apron=root.Find("Önlük"),pocket=root.Find("Cep");
            LookVisible(apron,look[5]!=1);LookVisible(pocket,look[5]!=1);LookVisible(root.Find("Önlük dikişi"),look[5]!=1);
            LookPaint(apron,look[5]==2?ink:cream);LookPaint(pocket,look[5]==2?brass:shirt);
        }
        void UpdateLookSelection(){
            ApplyPlayerLook(player);ApplyPlayerLook(lookPreview);SavePlayerLook();PlayerPrefs.Save();
        }
        void OpenLookStudio(int from){
            menuReturn=from;ClearPointer();mobilePage=6;lookActive=true;
            if(lookPreview==null){
                Vector3 origin=new Vector3(1000,0,1000);
                lookPreview=Person("Oyuncu",origin,teal);
                foreach(Transform child in lookPreview.GetComponentsInChildren<Transform>(true))child.gameObject.layer=31;
                lookTexture=new RenderTexture(384,384,16,RenderTextureFormat.ARGB32);lookTexture.Create();
                var cameraObject=new GameObject("Karakter önizleme kamera");
                lookCamera=cameraObject.AddComponent<Camera>();lookCamera.enabled=false;lookCamera.targetTexture=lookTexture;
                lookCamera.orthographic=true;lookCamera.orthographicSize=1.13f;lookCamera.nearClipPlane=.1f;lookCamera.farClipPlane=12f;
                lookCamera.clearFlags=CameraClearFlags.SolidColor;lookCamera.backgroundColor=new Color(.065f,.115f,.14f);lookCamera.cullingMask=1<<31;
                lookCamera.transform.position=origin+new Vector3(2.4f,1.8f,4.6f);lookCamera.transform.LookAt(origin+Vector3.up*.92f);
                lookLight=new GameObject("Karakter önizleme ışığı").AddComponent<Light>();lookLight.type=LightType.Directional;lookLight.intensity=.8f;lookLight.cullingMask=1<<31;lookLight.transform.rotation=Quaternion.Euler(40,-35,0);
            }
            lookPreview.gameObject.SetActive(true);lookLight.enabled=true;lookCamera.enabled=true;ApplyPlayerLook(lookPreview);
        }
        float lookPreviewClock;
        void TickLookPreview(float dt){
            if(mobilePage==6&&lookActive&&lookPreview!=null)Animate(lookPreview,false,ref lookPreviewClock,dt);
        }
        void CloseLookStudio(){
            lookActive=false;if(lookCamera!=null)lookCamera.enabled=false;if(lookLight!=null)lookLight.enabled=false;if(lookPreview!=null)lookPreview.gameObject.SetActive(false);
            mobilePage=menuReturn;SavePlayerLook();PlayerPrefs.Save();ClearPointer();
        }
        void DestroyLookStudio(){
            if(lookCamera!=null){lookCamera.targetTexture=null;Destroy(lookCamera.gameObject);}
            if(lookLight!=null)Destroy(lookLight.gameObject);
            if(lookPreview!=null){premiumRigs.Remove(lookPreview);Destroy(lookPreview.gameObject);}
            if(lookTexture!=null){lookTexture.Release();Destroy(lookTexture);}
        }
        void LookStudioGUI(float w,float h){
            float width=Mathf.Min(780,w-40),height=470,x=(w-width)*.5f,y=(h-height)*.5f;
            GUI.Box(new Rect(x,y,width,height),"",panel);
            GUI.Label(new Rect(x+20,y+10,width-40,38),"KARAKTER STÜDYOSU",heading);
            float previewWidth=width*.38f;
            if(lookTexture!=null)GUI.DrawTexture(new Rect(x+20,y+64,previewWidth,previewWidth),lookTexture,ScaleMode.ScaleToFit);
            GUI.Label(new Rect(x+20,y+72+previewWidth,previewWidth,28),"CANLI 3D ÖNİZLEME",uiCentered);
            if(GUI.Button(new Rect(x+20,y+110+previewWidth,previewWidth,35),"DÖNDÜR",secondaryButton)&&lookPreview!=null)lookPreview.Rotate(0,45,0);
            float left=x+previewWidth+40,area=width-previewWidth-60;
            for(int i=0;i<look.Length;i++){
                float yy=y+62+i*45;
                GUI.Label(new Rect(left,yy,area*.37f,34),LookLabels[i],small);
                if(GUI.Button(new Rect(left+area*.37f,yy,36,34),"<",secondaryButton)){look[i]=(look[i]+LookNames[i].Length-1)%LookNames[i].Length;UpdateLookSelection();}
                GUI.Label(new Rect(left+area*.37f+38,yy,area*.63f-76,34),LookNames[i][look[i]],uiCentered);
                if(GUI.Button(new Rect(left+area-36,yy,36,34),">",secondaryButton)){look[i]=(look[i]+1)%LookNames[i].Length;UpdateLookSelection();}
            }
            if(GUI.Button(new Rect(left,y+384,area*.48f,34),"RASTGELE",secondaryButton)){for(int i=0;i<look.Length;i++)look[i]=Random.Range(0,LookNames[i].Length);UpdateLookSelection();}
            if(GUI.Button(new Rect(left+area*.52f,y+384,area*.48f,34),"SIFIRLA",secondaryButton)){System.Array.Clear(look,0,look.Length);UpdateLookSelection();}
            if(GUI.Button(new Rect(x+20,y+431,width-40,30),"KAYDET VE GERİ",btn))CloseLookStudio();
        }
    }
}
