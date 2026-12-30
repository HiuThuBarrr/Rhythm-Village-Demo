using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
public partial class RVInterface
{
    readonly Vector2[] marks=new Vector2[6];
    readonly string[] zones={"Đầu làng","Cối xay gió","Cầu gỗ","Hồ nước nóng","Đỉnh tuyết","Sân khấu"};
    Transform[] points;
    static string tracked;
    int nearestZone,markerIndex;
    QuestData TrackQuest=>tracked==null||Save.completedQuests.Contains(tracked)?Quest:GameDatabase.GetQuest(tracked)??Quest;
    void Calibrate(){
        points=new Transform[marks.Length];
        for(int i=0;i<points.Length&&i<DB.quests.Length;i++)
        foreach(var n in residents)if(n.NpcId==DB.quests[i].targetNpcId){
            points[i]=n.transform;marks[i]=UV(n.transform.position);
        }
    }
    Vector2 Position(){
        if(!player)return marks[0];
        var world=player.transform.position;
        float best=float.PositiveInfinity;
        for(int i=0;i<points.Length;i++){
            if(!points[i])continue;
            float d=(world-points[i].position).sqrMagnitude;
            if(d<best){nearestZone=i;best=d;}
        }
        return UV(world);
    }
    RectTransform mini,arrow,tracker,mapSurface,playerMark;
    Image[] pins;
    float zoom;
    Vector2 pan,lastPointer;
    bool dragging;
    static void CenterPivot(RectTransform t){t.pivot=new Vector2(.5f,.5f);}
    void Mini(){
        var mask=Img("Minimap_Mask",64,62,236,236);
        mask.gameObject.AddComponent<Mask>().showMaskGraphic=false;
        Fill(0,0,236,236,"317C9C",1,mask.transform);
        mini=Chart(mask.transform,1600,1080);
        tracker=Img("Pin_selected",0,0,52,52,mask.transform).rectTransform;
        arrow=Img("PlayerArrow",94,94,48,48,mask.transform).rectTransform;
        Img("Minimap_Rim",64,62,236,236);
        Label("N",168,47,28,34,19,Cream,true);
        whoNear=null;
    }
    void MiniTick(){
        Vector2 p=Position();location.text=zones[nearestZone];
        mini.anchoredPosition=new Vector2(118-p.x*1600,p.y*1080-118);
        CenterPivot(arrow);arrow.anchoredPosition=new Vector2(118,-118);arrow.localRotation=Quaternion.Euler(0,0,-player.transform.eulerAngles.y);
        int i=Array.IndexOf(DB.quests,TrackQuest);
        tracker.gameObject.SetActive(i>=0&&i<marks.Length);
        if(i>=0&&i<marks.Length){
            var rel=Vector2.ClampMagnitude(Vector2.Scale(marks[i]-p,new Vector2(1600,1080)),86);
            tracker.anchoredPosition=new Vector2(92+rel.x,-92-rel.y);
        }
    }
    TextMeshProUGUI mapName,mapText,mapStatus,trackLabel;
    Image trackButton;
    void Map(){
        Show("Island");Tabs(2);
        var clip=Box(page,"Viewport",80,286,1208,624);
        clip.gameObject.AddComponent<RectMask2D>();
        mapSurface=Chart(clip,1208,815.4f);
        zoom=1;pan=Vector2.Scale(new Vector2(.5f,.5f)-Position(),new Vector2(1208,815.4f));dragging=false;
        pins=new Image[Mathf.Min(marks.Length,DB.quests.Length)];
        for(int i=0;i<pins.Length;i++){
            int k=i;
            pins[i]=Img("Pin_idle",0,0,84,84,mapSurface);
            Hit(zones[i],8,8,68,68,()=>{RVSound.Cue(Locked(k)?"UI_LOCKED":"UI_PIN",.18f);MapSelect(k);},pins[i].transform,false,Highlight.None);
        }
        playerMark=Img("PlayerArrow",0,0,43,43,mapSurface).rectTransform;
        mapStatus=Label("",1360,282,460,50,20,Brown);
        mapName=Label("",1360,333,460,58,34,Blue);
        mapText=Label("",1360,390,454,110,23,Blue,false,null,true);
        // The line in Island spans x=1360..1824, centred on y=632.
        int completed=0;
        foreach(var quest in DB.quests)if(Save.completedQuests.Contains(quest.id))completed++;
        Label($"{completed} / {DB.quests.Length} thử thách",1360,560,464,62,32,Blue);
        float fraction=completed/(float)Math.Max(1,DB.quests.Length);
        Fill(1360,628,464f*fraction,8,Brown);
        Position();
        Label("Vị trí hiện tại • "+zones[nearestZone],1360,854,452,50,21,Blue);
        trackButton=Img("Button_default",1613,697,224,71);
        trackLabel=Label("",1613,697,224,71,18,Blue,true);
        Hit("Track",1613,697,224,71,()=>{
            if(!Locked(markerIndex)){
                RVSound.Cue("UI_QUEST",.17f);tracked=DB.quests[markerIndex].id;MapSelect(markerIndex);
                zoom=1.5f;pan=Vector2.Scale(new Vector2(.5f,.5f)-marks[markerIndex],new Vector2(1208,815.4f))*zoom;
            }
        },highlight:Highlight.Artwork);
        Label("Cuộn để phóng to   •   Kéo để di chuyển   •   Chọn mốc để xem nhiệm vụ",420,982,1024,55,19,Soft,true);
        Hit("Back to village",1515,970,325,78,village.CloseMenu);
        MapSelect(Mathf.Max(0,Array.IndexOf(DB.quests,TrackQuest)));
    }
    bool Locked(int i)=>!RVOrder.Allowed(DB.quests[i].targetNpcId);
    void MapSelect(int i){
        markerIndex=i;var q=DB.quests[i];bool done=Save.completedQuests.Contains(q.id);
        mapStatus.text=Locked(i)?"CHƯA MỞ KHÓA":done?"ĐÃ HOÀN THÀNH":"MỤC TIÊU TIẾP THEO";
        mapName.text=zones[i].ToUpperInvariant();
        mapText.text=Locked(i)?"Hoàn thành nhiệm vụ “"+DB.quests[Mathf.Max(0,i-1)].name+"” để tiếp tục.":q.description;
        trackLabel.text=Locked(i)?"CHƯA MỞ":TrackQuest==q?"ĐANG THEO DÕI":"THEO DÕI";
        trackButton.sprite=Art(Locked(i)?"Button_disabled":"Button_default");
        trackLabel.color=C(Locked(i)?Cream:Blue);
    }
    void MapInput(){
        Vector2 pt=Cursor;
        if(mouse!=null){
            bool inside=new Rect(80,286,1208,624).Contains(pt);
            if(inside){
                float dz=mouse.scroll.ReadValue().y;
                if(dz!=0){float prev=zoom;zoom=Mathf.Clamp(zoom+Mathf.Sign(dz)*.25f,1,3);
                    var delta=pt-new Vector2(684,598);pan=delta-(delta-pan)*(zoom/prev);}
                if(mouse.leftButton.wasPressedThisFrame){dragging=true;lastPointer=pt;}
            }
            if(!mouse.leftButton.isPressed)dragging=false;
            if(dragging){pan+=pt-lastPointer;lastPointer=pt;}
        }
        Vector2 size=new Vector2(1208,815.4f)*zoom;
        var lim=(size-new Vector2(1208,624))*.5f;
        pan=Vector2.Max(-lim,Vector2.Min(lim,pan));
        mapSurface.sizeDelta=size;mapSurface.anchoredPosition=new Vector2(pan.x-lim.x,lim.y-pan.y);
        for(int i=0;i<pins.Length;i++){
            var pos=Vector2.Scale(marks[i],size);
            pins[i].rectTransform.anchoredPosition=new Vector2(pos.x-42,42-pos.y);
            bool over=mouse!=null&&Over(pins[i].rectTransform,mouse.position.ReadValue());
            string state=Locked(i)?"locked":i==markerIndex?"selected":over?"hover":Save.completedQuests.Contains(DB.quests[i].id)?"completed":"idle";
            pins[i].sprite=Art("Pin_"+state);
        }
        var loc=Vector2.Scale(Position(),size);
        CenterPivot(playerMark);playerMark.anchoredPosition=new Vector2(loc.x,-loc.y);
        if(player)playerMark.localRotation=Quaternion.Euler(0,0,-player.transform.eulerAngles.y);
    }
}

