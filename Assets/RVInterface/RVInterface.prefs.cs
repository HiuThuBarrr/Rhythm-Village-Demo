using UnityEngine;
using UnityEngine.UI;
using TMPro;
public partial class RVInterface
{
    int setting,dragBar;
    readonly Image[] bars=new Image[4], thumbs=new Image[4];
    readonly TextMeshProUGUI[] percentages=new TextMeshProUGUI[4];
    TextMeshProUGUI offset,reduce;
    static SettingsData Config=>SettingsManager.Current;
    void Prefs(int where){
        Show(village?"Prefs":"PrefsHome");wasPrefs=true;
        Tabs(3);setting=where;dragBar=-1;
        for(int i=0;i<3;i++){
            int k=i;Hit("Section "+i,84,292+i*96,272,80,()=>Prefs(k));
        }
        Fill(87,298+where*96,5,72,Gold);Fill(92,298+where*96,261,72,Gold,.13f);
        if(!village){
            Hit("Back",64,979,272,70,Home);
            Label("RHYTHM  VILLAGE",64,37,539,69,24,Gold);
        }
        if(village){
            Img("Button_default",85,805,273,73);
            Label("VỀ MENU CHÍNH",85,805,273,73,22,Ink,true);
            Hit("Về menu chính",85,805,273,73,ToTitle,highlight:Highlight.Artwork);
        }
        Hit("Done",1576,984,280,56,FinishPrefs,highlight:Highlight.Capsule);
        if(where==0){
            Label("Âm thanh & nhịp điệu",458,279,1200,68,36,Blue);
            string[] names={"Âm lượng tổng","Nhạc","Hiệu ứng & môi trường","Tiếng phím đàn"};
            for(int i=0;i<4;i++){
                float y=388+i*76;
                Label(names[i],460,y-29,380,58,25,Blue);
                Fill(848,y-3,800,6,Blue,.22f);
                bars[i]=Fill(848,y-3,0,6,Brown);
                thumbs[i]=Fill(848,y-13,15,26,Brown);
                percentages[i]=Label("",1696,y-30,108,60,24,Blue,true);
            }
            Label("Perfect, Good, Miss và nốt bẫy",460,638,854,36,18,Brown);
            Fill(460,682,1330,1,Brown,.4f);
            Label("Độ lệch âm thanh",460,699,840,54,25,Blue);
            Label("Tăng nếu bạn thường bấm trễ, giảm nếu thường bấm sớm.",460,751,970,36,20,Brown);
            Fill(1468,706,321,70,Blue);
            Label("−",1468,706,79,70,32,Cream,true);
            Label("+",1710,706,79,70,32,Cream,true);
            offset=Label("",1547,706,163,70,23,Cream,true);
            Hit("Offset -",1468,706,79,70,()=>SetOffset(-5));
            Hit("Offset +",1710,706,79,70,()=>SetOffset(5));
            Label("Giảm rung & chớp sáng",460,809,1010,61,25,Blue);
            Fill(1658,809,131,61,Blue);
            reduce=Label("",1658,809,131,61,21,Cream,true);
            Hit("Reduce",1658,809,131,61,ToggleMotion);
            RefreshMixer();
        }else if(where==1){
            Label("Điều khiển",458,282,1190,80,36,Blue);
            string[] k={"W A S D   /   Shift","E   /   Space","Chuột phải","Con lăn","I   /   Tab","M","N","Giữ R  •  1 giây","D   F   J   K","Esc"};
            string[] v={"Di chuyển • Giữ Shift để chạy, Space để nhảy","E để bắt chuyện • E hoặc Space để chuyển câu thoại","Giữ và kéo để xoay góc nhìn quanh nhân vật","Lăn để thu phóng • Nhấn để về góc ban đầu","Bộ sưu tập","Bản đồ • Cuộn để phóng to, kéo để di chuyển","Nhảy theo nhạc và xoay góc máy","Thoát kẹt • Trở lại vị trí an toàn gần nhất","Chạm, giữ nốt dài và né bẫy màu đỏ","Đóng bảng hoặc tạm dừng khi đấu nhạc"};
            for(int i=0;i<k.Length;i++){
                Fill(460,371+i*54,1307,1,Brown,.45f);
                Label(k[i],465,373+i*54,361,52,25,Brown);
                Label(v[i],871,373+i*54,900,52,24,Blue);
            }
        }else{
            Label("Hiển thị",458,282,1190,80,36,Blue);
            Label("Giảm rung & chớp sáng",460,410,900,64,29,Blue);
            Label("Giảm hiệu ứng nhấp và hiển thị toàn bộ câu thoại ngay lập tức.",460,484,1286,65,24,Brown);
            Fill(1548,412,185,62,Blue);
            reduce=Label("",1548,412,185,62,24,Cream,true);
            Hit("Reduce motion",1548,412,185,62,ToggleMotion);
            Label("Độ phân giải khung hình",460,632,750,67,28,Blue);
            Label(Screen.width+" × "+Screen.height+" px",1310,632,421,67,27,Brown,true);
            Label("Giao diện tự căn theo khung thiết kế 1920 × 1080.",460,705,1230,64,23,Blue);
            RefreshMixer();
        }
    }
    void ToggleMotion(){Config.reduceShakeAndFlash=!Config.reduceShakeAndFlash;RefreshMixer();}
    void SetOffset(int n){Config.audioOffsetMs=Mathf.Clamp(Config.audioOffsetMs+n,-250,250);RefreshMixer();}
    void FinishPrefs(){if(village)village.CloseMenu();else Home();}
    void PrefsInput(){
        if(Time.frameCount==pageFrame)return;
        if(title&&Esc){Home();return;}
        if(setting!=0 || mouse==null)return;
        var pt=Cursor;
        if(mouse.leftButton.wasPressedThisFrame&&pt.x>=828&&pt.x<=1669){
            for(int i=0;i<4;i++)if(Mathf.Abs(pt.y-388-i*76)<34)dragBar=i;
        }
        if(!mouse.leftButton.isPressed && dragBar>=0){
            if(dragBar==3)SFXManager.Instance?.PlayPerfect();else RVSound.Cue("UI_ADJUST",.22f);
            dragBar=-1;
        }
        if(dragBar<0)return;
        var v=Mathf.Round(Mathf.Clamp01((pt.x-848)/800)*100)/100;
        if(dragBar==0)Config.masterVolume=v;
        else if(dragBar==1)Config.musicVolume=v;
        else if(dragBar==2)Config.sfxVolume=v;
        else Config.keyVolume=v;
        SettingsManager.ApplySettings();RefreshMixer();
    }
    void RefreshMixer(){
        if(setting==1)return;
        reduce.text=Config.reduceShakeAndFlash?"BẬT":"TẮT";
        if(setting!=0)return;
        offset.text=Config.audioOffsetMs+" ms";
        for(int i=0;i<4;i++){
            var v=i==0?Config.masterVolume:i==1?Config.musicVolume:i==2?Config.sfxVolume:Config.keyVolume;
            bars[i].rectTransform.sizeDelta=new Vector2(800*v,6);
            thumbs[i].rectTransform.anchoredPosition=new Vector2(841+800*v,-375-76*i);
            percentages[i].text=Mathf.RoundToInt(100*v)+"%";
        }
    }
}

