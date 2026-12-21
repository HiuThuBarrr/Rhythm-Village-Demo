using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public partial class RVInterface
{
    static PlayerSaveData Save=>SaveManager.Current;
    static GameDatabaseData DB=>GameDatabase.Data;
    QuestData Quest=>RVOrder.Next;
    TextMeshProUGUI line,who,idx,area,nearText,goal,location,progress,tip,normal,hard,mission;
    Image person,selection;
    RectTransform prompt;
    string oldLine;
    bool hardChoice;
    int tab;
    void VillageTick(){
        RefreshResidents();
        if(ready&&ready.IsOpen){
            if(screen!="Ready")Ready();
            else if(keys!=null){
                if(Esc){ready.OnCancelClicked();return;}
                if(keys.leftArrowKey.wasPressedThisFrame||keys.rightArrowKey.wasPressedThisFrame)Difficulty(!hardChoice);
                if(Enter)ready.OnReadyClicked();
            }
        }else if(talk&&talk.Talking){
            if(screen!="Speech")Speech();
            if(oldLine!=talk.Sentence){
                oldLine=talk.Sentence;line.text=oldLine;RVSound.Dialogue(talk.Speaker,talk.LineIndex);
                idx.text=$"{talk.LineIndex:00} / {talk.LineCount:00}";
            }
            line.maxVisibleCharacters=SettingsManager.Current.reduceShakeAndFlash?9999:talk.Visible;
        }else if(village.IsMenuOpen){
            if(tab!=village.ActiveTab){
                if(tab!=0)RVSound.Cue("UI_TAB",.14f);
                tab=village.ActiveTab;
                if(tab==1)Bag(0);
                if(tab==2)Map();
                if(tab==3)Prefs(0);
            }
            if(screen=="Bag")BagInput();
            if(screen=="Island")MapInput();
        }else{
            if(tab!=0)RVSound.Cue("UI_CLOSE",.17f);
            tab=0;
            if(screen=="Speech")RVSound.Cue("DL_END",.17f);
            if(screen!="Hud")Hud();
            UpdateHud();
        }
    }
    void Tabs(int current){
        if(!village)return;
        for(int i=0;i<4;i++){
            int k=i;
            Hit("Tab "+i,579+250*i,24,219,86,()=>{if(k==0)village.CloseMenu();else if(k!=current)village.SwitchTab(k);});
        }
        Hit("Back",54,978,254,74,village.CloseMenu);
        Label("ESC",1774,41,82,53,18,Soft,true);
        Hit("Close",1774,41,82,53,village.CloseMenu);
    }
    CanvasGroup shortcutBar;
    float lastShortcutInput;
    const float HintDelay=3f, HintFade=1.15f;
    void BuildHudArt(){
        // The original illustration has an empty band through its middle.
        // Split it there so only the shortcuts and their lower gradient fade.
        void Half(Transform parent,Image.OriginVertical from){
            var art=Img("Hud",0,0,1920,1080,parent);
            art.type=Image.Type.Filled;
            art.fillMethod=Image.FillMethod.Vertical;
            art.fillOrigin=(int)from;
            art.fillAmount=.5f;
        }
        Half(page,Image.OriginVertical.Top);
        var bottom=Box(page,"Phím tắt",0,0,1920,1080);
        shortcutBar=bottom.gameObject.AddComponent<CanvasGroup>();
        Half(bottom,Image.OriginVertical.Bottom);
        lastShortcutInput=Time.unscaledTime;
        Hit("Inventory",1362,945,143,78,()=>village.OpenMenu(1),bottom);
        Hit("Map",1510,945,127,78,()=>village.OpenMenu(2),bottom);
        Hit("Menu",1645,945,209,78,()=>village.OpenMenu(3),bottom);
    }

    void UpdateShortcuts(){
        var pad=UnityEngine.InputSystem.Gamepad.current;
        bool active=(keys!=null && (keys.anyKey.isPressed || keys.wasUpdatedThisFrame))
            || (mouse!=null && (mouse.delta.ReadValue().sqrMagnitude>.25f ||
                mouse.scroll.ReadValue().sqrMagnitude>0 || mouse.leftButton.isPressed ||
                mouse.rightButton.isPressed || mouse.middleButton.isPressed || mouse.leftButton.wasPressedThisFrame))
            || (pad!=null && pad.leftStick.ReadValue().sqrMagnitude>.01f);
        float now=Time.unscaledTime;
        if(active)lastShortcutInput=now;
        float t=Mathf.Clamp01((now-lastShortcutInput-HintDelay)/HintFade);
        float alpha=t>0 ? 1f-Mathf.SmoothStep(0f,1f,t)
            : Mathf.MoveTowards(shortcutBar.alpha,1f,Time.unscaledDeltaTime*9f);
        if(shortcutBar.alpha!=alpha)shortcutBar.alpha=alpha;
        if(shortcutBar.blocksRaycasts!=(alpha>0))shortcutBar.blocksRaycasts=alpha>0;
    }

    void Hud(){
        Show("Hud");Mini();
        whoNear=null;var q=Quest;
        goal=Label(q?.name??"Tự do khám phá",1467,119,357,45,30);
        mission=Label("",1467,164,357,50,21,Soft,false,null,true);
        Label($"{Save.completedQuests.Count} / {DB.quests.Length} thử thách",1467,236,260,53,21);
        for(int i=0;i<DB.quests.Length;i++){
            var m=Fill(1709+i*21,257,10,10,Save.completedQuests.Contains(DB.quests[i].id)?Gold:"607887");
            m.rectTransform.localEulerAngles=new Vector3(0,0,45);
        }
        Fill(66,300,232,48,Ink,.84f);
        location=Label("",72,300,220,48,22,Cream,true);
        prompt=Box(page,"NPC prompt",0,0,434,72);
        Fill(0,0,434,72,Ink,.96f,prompt);
        Fill(0,70,434,2,Gold,.88f,prompt);
        Img("Button_default",10,11,50,50,prompt);
        Label("E",10,11,50,50,24,Ink,true,prompt);
        nearText=Label("",70,0,350,70,22,Cream,true,prompt);
        Hit("Minimap",64,62,236,236,()=>village.OpenMenu(2));
        if(!string.IsNullOrEmpty(Save.equippedAccessoryId)){
            var item=GameDatabase.GetItem(Save.equippedAccessoryId);
            if(item!=null){Fill(1446,300,402,59,Ink,.78f);Portrait(Icon(item),1458,304,49,49);Label(item.name,1518,304,311,49,18,Gold);}
        }
        var tracked=TrackQuest;
        if(tracked!=null){goal.text=tracked.name;mission.text="Gặp "+GameDatabase.GetNPC(tracked.targetNpcId)?.name;}
        else mission.text="Bạn đã hoàn thành hành trình.";
    }
    void UpdateHud(){
        UpdateShortcuts();
        if(!player)return;
        MiniTick();
        NPCInteract close=null;
        float nearest=float.MaxValue;
        foreach(var npc in residents)if(npc&&npc.InRange){
            float d=(npc.transform.position-player.transform.position).sqrMagnitude;
            if(d<nearest){nearest=d;close=npc;}
        }
        bool visible=close!=null && Camera.main!=null;
        prompt.gameObject.SetActive(visible);
        if(!visible){whoNear=null;return;}
        var v=Camera.main.WorldToScreenPoint(close.transform.position+Vector3.up*2.06f);
        if(v.z<=0){prompt.gameObject.SetActive(false);return;}
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root,v,null,out var pos);
        float left=Mathf.Clamp(960+pos.x-217,32,1454);
        float top=Mathf.Clamp(540-pos.y-88,36,840);
        if(top<350)left=Mathf.Clamp(left,322,984);
        prompt.anchoredPosition=new Vector2(left,-top);
        string name=GameDatabase.GetNPC(close.NpcId)?.name;
        if(whoNear!=name){
            bool can=RVOrder.Allowed(close.NpcId);
            nearText.text=can?"Trò chuyện với "+name:"Gặp "+GameDatabase.GetNPC(Quest?.targetNpcId)?.name+" trước";
            nearText.color=C(can?Cream:Gold);whoNear=name;
            RVSound.Cue(can?"DL_HINT":"UI_LOCKED",.23f);
        }
    }
    string whoNear;
    void Speech(){
        Show("Speech");oldLine=null;whoNear=null;
        var quest=GameDatabase.GetQuest(talk.Speaker.linkedQuestId);
        Label(GameDatabase.GetLocation(quest?.mapLocationId)?.name??"Ngôi làng",76,53,850,56,25);
        person=Portrait(talk.Portrait,454,745,218,232);
        who=Label(talk.Speaker.name,687,770,750,50,32,Brown);
        line=Label("",687,820,755,81,25,Blue,false,null,true);
        idx=Label("",1315,923,134,50,20,Brown,true);
    }
    void Ready(){
        Show("Ready");RVSound.Cue("DL_CHALLENGE",.23f);
        var s=ready.Track; var npc=ready.Opponent;
        var clip=Resources.Load<AudioClip>(s.audioPath);
        Label(s.name.Split('(')[0].Trim().ToUpperInvariant(),64,183,1750,83,52);
        Label(npc.name+"   /   "+(s.name.Contains("(")?s.name.Split('(')[1].TrimEnd(')')+"   /   ":"")+s.bpm+" BPM   /   "+Clock(clip?clip.length:0),64,267,1750,45,27,Soft);
        var faces=Resources.LoadAll<Sprite>("Icons/"+npc.avatar);
        var circle=Img("Minimap_Mask",212,415,376,376);
        circle.gameObject.AddComponent<Mask>().showMaskGraphic=false;
        Portrait(faces.OrderBy(f=>f.rect.x).FirstOrDefault(),27,-12,322,424,circle.transform);
        Label(npc.name,90,810,620,74,29,Gold,true);
        normal=Label("NORMAL",832,436,402,56,37);
        hard=Label("HARD",1344,436,454,56,37);
        selection=Img("Filter_Selected",800,416,488,174);
        selection.color=new Color(1,1,1,.24f);selection.transform.SetSiblingIndex(3);
        tip=Label("",800,835,1020,53,24,Gold);
        Hit("Normal",800,414,488,180,()=>Difficulty(false));
        Hit("Hard",1312,414,544,180,()=>Difficulty(true));
        Hit("Start",1312,902,544,76,ready.OnReadyClicked);
        Hit("Back",1650,30,232,92,ready.OnCancelClicked);
        Difficulty(false);
    }
    void Difficulty(bool difficult){
        ready.SelectDifficulty(difficult);hardChoice=difficult;
        normal.color=C(difficult?Cream:Gold);hard.color=C(difficult?Gold:Cream);
        normal.text=difficult?"NORMAL":"NORMAL   •";hard.text=difficult?"HARD   •":"HARD";
        selection.rectTransform.anchoredPosition=new Vector2(difficult?1312:800,-416);
        selection.rectTransform.sizeDelta=new Vector2(difficult?544:488,174);
        tip.text="Né nốt đỏ   /   Điểm qua màn   "+Num(difficult?ready.Track.minScoreHard:ready.Track.minScoreNormal);
    }
    static Sprite Icon(ItemData it)=>Resources.Load<Sprite>("Icons/"+it.icon);
    int filter,focus,selected;
    ItemData[] items;
    Image[] slots;
    RectTransform details;
    Button equip;
    static int Group(ItemData it)=>it.id switch {
        "item_ukulele" or "item_trong"=>1, "item_kinhram" or "item_mu_hoa"=>2, "item_chia_khoa" or "item_huy_hieu"=>3,
        _=>it.category=="Instrument"?1:it.category=="Accessory"?2:3 };
    void Bag(int f,int index=-1){
        if(screen!="Bag"){
            RVSound.Cue("ACT_POUCH",.16f);RVSound.Cue("UI_OPEN",.15f);
        }
        Show("Bag");Tabs(1);filter=f;
        items=DB.items.Where(t=>f==0||Group(t)==f).ToArray();
        for(int i=0;i<4;i++){
            int k=i;
            if(i==filter){Fill(78,295+i*94,5,74,Gold);Fill(83,295+i*94,185,74,Gold,.13f);}
            Hit("Filter "+i,74,295+i*94,196,81,()=>Bag(k));
        }
        Label(Save.unlockedItems.Count+" / "+DB.items.Length+" KỶ VẬT",1056,191,200,48,19,Gold,true);
        slots=new Image[items.Length]; details=null;equip=null;
        int preferred=Array.FindIndex(items,t=>Save.newlyUnlockedItems.Contains(t.id));
        if(preferred<0)preferred=Array.FindIndex(items,t=>Save.unlockedItems.Contains(t.id));
        selected=focus=Mathf.Clamp(index<0?preferred:index,0,Mathf.Max(0,items.Length-1));
        for(int i=0;i<12;i++){
            int k=i;float x=320+i%4*232,y=270+i/4*220;
            if(i>=items.Length){Img("Slot_empty",x,y,208,196);Img("Icon_Empty",x+90,y+84,28,28);continue;}
            var it=items[i];bool has=Save.unlockedItems.Contains(it.id);
            slots[i]=Img("Slot_default",x,y,208,196);
            var art=Portrait(Icon(it),x+36,y+15,136,132);
            if(!has)art.color=new Color(.65f,.72f,.8f,.56f);
            Label(it.name,x+8,y+147,192,42,18,has?Cream:Soft,true,null,true);
            string badge=!has?"locked":it.id==Save.equippedAccessoryId?"equipped":Save.newlyUnlockedItems.Contains(it.id)?"new":"";
            if(badge!="")Img("Badge_"+badge,x+161,y+10,36,30).preserveAspect=true;
            Hit(it.id,x,y,208,196,()=>Select(k,true));
        }
        if(items.Length>0)Select(selected,false);
    }
    void Select(int k,bool read){
        if(k<0||k>=items.Length)return;
        if(read)RVSound.Cue(Save.unlockedItems.Contains(items[k].id)?"UI_ITEM":"UI_LOCKED",.15f);
        selected=focus=k;
        if(details){details.gameObject.SetActive(false);Destroy(details.gameObject);}
        if(equip)targets.Remove(equip);
        details=Box(page,"Item details",1280,270,576,656);
        var it=items[k];bool has=Save.unlockedItems.Contains(it.id);bool on=it.id==Save.equippedAccessoryId;
        var g=new[]{"","NHẠC CỤ","PHỤ KIỆN","KỶ VẬT"};
        Img("Panel_Detail",0,0,576,656,details);
        Label(g[Group(it)],31,15,280,45,19,Brown,false,details);
        Label(!has?"CHƯA MỞ":on?"ĐANG DÙNG":Save.newlyUnlockedItems.Contains(it.id)?"MỚI":"ĐÃ NHẬN",352,15,197,45,18,Brown,true,details);
        Portrait(Icon(it),154,57,268,246,details);
        Label(it.name.ToUpperInvariant(),32,308,512,65,30,Blue,false,details,true);
        Label(has?it.description:"Hoàn thành thử thách để nhận kỷ vật này.",32,372,512,129,22,Blue,false,details,true);
        Label(it.sourceText,32,502,512,64,19,Brown,false,details,true);
        Img(has?"Button_default":"Button_disabled",30,571,516,73,details);
        Label(!has?"CHƯA MỞ":on?"THÁO RA":"TRANG BỊ",30,574,516,65,23,has?Blue:Soft,true,details);
        if(has) equip=Hit("Equip",30,571,516,73,()=>{
            RVSound.Cue("UI_EQUIP",.23f);Save.equippedAccessoryId=on?"":it.id;
            Save.newlyUnlockedItems.Remove(it.id);SaveManager.SaveGame();Bag(filter,k);
        },details);
        if(read&&has&&Save.newlyUnlockedItems.Remove(it.id)){RVSound.Cue("DL_MEMORY",.16f);SaveManager.SaveGame();Bag(filter,k);}
    }
    void BagInput(){
        if(keys!=null&&items.Length>0&&Time.frameCount>pageFrame){
            int d=keys.leftArrowKey.wasPressedThisFrame?-1:keys.rightArrowKey.wasPressedThisFrame?1:keys.upArrowKey.wasPressedThisFrame?-4:keys.downArrowKey.wasPressedThisFrame?4:0;
            focus=Mathf.Clamp(focus+d,0,items.Length-1);
            if(Enter)Select(focus,true);
        }
        for(int i=0;i<slots.Length;i++){
            bool over=mouse!=null&&Over(slots[i].rectTransform,mouse.position.ReadValue());
            string state=i==focus&&focus!=selected?"focus":i==selected?"selected":over?"hover":!Save.unlockedItems.Contains(items[i].id)?"locked":Save.equippedAccessoryId==items[i].id?"equipped":"default";
            slots[i].sprite=Art("Slot_"+state);
        }
    }
}

