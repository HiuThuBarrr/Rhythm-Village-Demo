using UnityEngine;
using UnityEngine.UI;
using TMPro;
public partial class RVInterface
{
    RectTransform stage;
    Image elapsedBar,chargeBar,face;
    readonly Image[] caps=new Image[4],glows=new Image[4];
    readonly TextMeshProUGUI[] letters=new TextMeshProUGUI[4];
    TextMeshProUGUI timeText,pointsText,comboText,judge,chargeText,bubble;
    int previousScore=-1,previousCombo=-1,second=-1,pauseChoice;
    Button pauseButton;
    readonly Button[] pauseButtons=new Button[4];
    string SongTitle=>GameDatabase.GetSong(GameSession.SelectedSongId)?.name.Split('(')[0].Trim()??"RHYTHM VILLAGE";
    string Artist=>GameDatabase.GetNPC(GameSession.SelectedNpcId)?.name??GameDatabase.GetSong(GameSession.SelectedSongId)?.artist??"Lữ hành";
    string Caption=>Artist.ToUpperInvariant()+"   /   "+(GameSession.IsHardMode?"HARD":"NORMAL");
    void Stage(){
        Show("Stage");stage=page;
        // Both spawn and target are coordinates in the same clipped local space.
        for(int j=1;j<4;j++)Fill(639+j*160,196,2,729,Soft,.105f);
        var field=Box(page,"Four lanes",640,194,640,738);
        field.gameObject.AddComponent<RectMask2D>();
        music.spawnPoints=new RectTransform[4];
        for(int i=0;i<4;i++){
            var p=Box(field,"Lane "+i,0,0,0,0);
            p.anchorMin=p.anchorMax=new Vector2(.5f,.5f);
            p.anchoredPosition=new Vector2(i*160-240,369);
            music.spawnPoints[i]=p;
            glows[i]=Fill(640+i*160,874,160,30,Gold,0);
            caps[i]=Img("Keycap_default",685+i*160,939,72,46);
            letters[i]=Label("DFJK"[i].ToString(),685+160*i,939,72,46,20,Cream,true);
        }
        var hit=Box(field,"Hit line",0,0,0,0);hit.anchorMin=hit.anchorMax=new Vector2(.5f,.5f);
        hit.anchoredPosition=new Vector2(0,563-890);music.hitLine=hit;
        Label(SongTitle.ToUpperInvariant(),92,46,1208,48,24,Gold);
        Label(Caption,92,90,1208,46,23);
        timeText=Label("",1440,88,263,48,26);
        Label("ESC    Dừng",1700,73,150,52,19,Cream,true);
        pauseButton=Hit("Pause",1692,60,166,80,music.PauseGame,null,false);
        elapsedBar=Fill(64,146,0,4,Gold);
        pointsText=Label("000 000",119,276,459,103,70);
        Label("Mục tiêu   "+Num(GameSession.MinScoreToPass),126,375,421,42,22,Soft);
        comboText=Label("000",118,477,464,181,138);
        chargeBar=Fill(126,651,0,7,Gold);
        chargeText=Label("",126,681,377,48,23,Gold);
        judge=Label("",627,727,666,83,43,Gold,true);
        // Portrait and speech panel share the same centre (x=1606). Preserve the entire frame.
        face=Portrait(null,1420,274,372,410);
        // Image.preserveAspect aligns unused space to the pivot, which defaults to top-left in Box.
        face.rectTransform.pivot=new Vector2(.5f,1);
        face.rectTransform.anchoredPosition=new Vector2(1606,-274);
        BuildLights();
        bubble=Label("",1443,711,326,96,23,Cream,false,null,true);
        Label(Artist.ToUpperInvariant(),1444,807,317,30,17,Gold);
    }
    Image keyTrack,keyThumb;
    TextMeshProUGUI keyPercent;
    bool draggingKey;
    void DrawKeyVolume(){
        float amount=Config.keyVolume;
        keyTrack.rectTransform.sizeDelta=new Vector2(324*amount,5);
        keyThumb.rectTransform.anchoredPosition=new Vector2(834+324*amount,-810);
        keyPercent.text=Mathf.RoundToInt(amount*100)+"%";
    }
    void PauseVolume(){
        if(mouse==null)return;
        var pt=Cursor;
        if(mouse.leftButton.wasPressedThisFrame && Mathf.Abs(pt.y-821)<32 && pt.x>=822 && pt.x<=1182)
            draggingKey=true;
        if(!draggingKey)return;
        if(!mouse.leftButton.isPressed){
            draggingKey=false;SettingsManager.SaveSettings();
            SFXManager.Instance?.PlayPerfect();return;
        }
        float amount=Mathf.Round(Mathf.Clamp01((pt.x-840)/324)*100)/100;
        if(Config.keyVolume!=amount){Config.keyVolume=amount;DrawKeyVolume();}
    }
    void RhythmTick(){
        if(music.Finished){
            if(screen!="Pass"&&screen!="Fail")Result();
            else if(Enter&&Time.frameCount>pageFrame){
                if(GameSession.IsStagePassed)music.resultController.OnReturnVillageClicked();
                else music.resultController.OnReplayClicked();
            }
            return;
        }
        if(music.Paused){
            if(screen!="Pause"){
                Show("Pause",false);pauseChoice=0;
                Fill(-4000,-3000,9920,7080,Ink,.68f).raycastTarget=true;
                Fill(612,175,696,730,Gold,.88f);
                Fill(614,177,692,726,Ink);
                Label(SongTitle.ToUpperInvariant(),673,210,574,41,21,Gold);
                Label("TẠM DỪNG",669,251,574,90,54,Cream);
                Label("Sẵn sàng trở lại nhịp điệu?",674,340,574,38,23,Soft);
                string[] options={"TIẾP TỤC","CHƠI LẠI","VỀ LÀNG","VỀ MENU CHÍNH"};
                System.Action[] commands={music.ResumeGame,music.OnPauseRestartClicked,music.OnPauseExitVillageClicked,ToTitle};
                for(int i=0;i<4;i++){
                    int y=410+i*86;
                    if(i==0)Img("Button_default",672,y,576,68);
                    else Fill(672,y,576,68,Blue);
                    Label(options[i],672,y,576,68,23,i==0?Ink:Cream,true);
                    pauseButtons[i]=Hit(options[i],672,y,576,68,commands[i],null,i==3,i==0?Highlight.Artwork:Highlight.Accent);
                }
                selection=Fill(656,424,5,40,Gold);
                Fill(672,770,576,1,Gold,.4f);
                Label("Tiếng phím đàn",672,792,159,58,20,Cream);
                Fill(840,818,324,5,Cream,.35f);
                keyTrack=Fill(840,818,0,5,Gold);keyThumb=Fill(834,810,12,22,Gold);
                keyPercent=Label("",1171,792,85,58,20,Cream,true);
                DrawKeyVolume();
            }else if(keys!=null){
                if(keys.upArrowKey.wasPressedThisFrame)pauseChoice=(pauseChoice+3)%4;
                if(keys.downArrowKey.wasPressedThisFrame)pauseChoice=(pauseChoice+1)%4;
                selection.rectTransform.anchoredPosition=new Vector2(656,-424-pauseChoice*86);
                if(Enter)pauseButtons[pauseChoice].onClick.Invoke();
            }
            PauseVolume();
            return;
        }
        if(screen=="Pause"&&draggingKey){draggingKey=false;SettingsManager.SaveSettings();}
        if(screen=="Pause"){page.gameObject.SetActive(false);Destroy(page.gameObject);page=stage;screen="Stage";targets.Clear();targets.Add(pauseButton);}
        LightsTick();
        float t=music.Elapsed,len=music.musicSource&&music.musicSource.clip?music.musicSource.clip.length:1;
        elapsedBar.rectTransform.sizeDelta=new Vector2(1792*Mathf.Clamp01(t/len),4);
        if(second!=(int)t){second=(int)t;timeText.text=Clock(Mathf.Min(t,len))+" / "+Clock(len);}
        if(previousScore!=music.Points){
            previousScore=music.Points;pointsText.text=previousScore.ToString("D6").Insert(previousScore.ToString("D6").Length-3," ");
        }
        if(previousCombo!=music.Chain){previousCombo=music.Chain;comboText.text=music.Chain.ToString("D3");}
        chargeBar.rectTransform.sizeDelta=new Vector2(3.52f*music.Charge,7);
        chargeBar.color=C(music.Fever?"82DAEB":Gold);
        if(music.Fever)chargeText.text="FEVER   ×2";else chargeText.SetText("FEVER    {0}%",Mathf.RoundToInt(music.Charge));
        var v=music.Verdict;float age=Time.unscaledTime-music.JudgeAt;
        judge.text=v;judge.color=C(v.Contains("GOOD")?"82DAEB":v.Contains("MISS")||v.Contains("TRAP")||v.Contains("SỚM")?"FF8E83":"EBC882",Mathf.Clamp01((.55f-age)*5));
        if(music.imgOpponentAvatar){face.sprite=music.imgOpponentAvatar.sprite;face.enabled=music.imgOpponentAvatar.enabled&&face.sprite!=null;}
        if(music.txtOpponentDialogue)bubble.text=music.txtOpponentDialogue.text=="New Text"?"":music.txtOpponentDialogue.text;
        if(keys!=null)for(int i=0;i<4;i++){
            bool on=i==0?keys.dKey.isPressed:i==1?keys.fKey.isPressed:i==2?keys.jKey.isPressed:keys.kKey.isPressed;
            caps[i].color=on?Color.white:C("213447");
            letters[i].color=C(on?Ink:Cream); glows[i].color=C(Gold,on&&!Config.reduceShakeAndFlash?.36f:0);
        }
    }
    void Result(){
        bool pass=GameSession.IsStagePassed;
        Show(pass?"Pass":"Fail");
        var result=music.resultController;
        Label(Caption,64,pass?150:177,1080,58,23,pass?Gold:"FF8E83");
        Label(GameSession.Score.ToString("D6").Insert(GameSession.Score.ToString("D6").Length-3," "),56,pass?431:529,1010,173,121);
        int[] numbers={GameSession.Perfect,GameSession.Good,GameSession.Miss};
        for(int i=0;i<3;i++)Label(numbers[i].ToString("D2"),88+352*i,pass?687:769,282,84,54);
        if(pass){
            Label(SongTitle,64,300,1070,60,28);
            Label(GameSession.MaxCombo.ToString(),344,799,224,62,29);
            var npc=GameDatabase.GetNPC(GameSession.SelectedNpcId);
            var item=GameDatabase.GetItem(npc?.rewardItemId);
            Label(result.NewReward?"KỶ NIỆM MỚI":"ĐÃ HOÀN THÀNH",1256,193,549,52,22,Brown);
            if(item!=null)Portrait(Icon(item),1386,248,295,295);
            Label(item?.name.ToUpperInvariant()??SongTitle,1270,548,530,83,33,Blue,false,null,true);
            Label(item?.description??"",1270,631,537,101,22,Blue,false,null,true);
            Label(npc?.unlockStoryText??"",1294,745,510,90,21,Brown,false,null,true);
            Hit("Retry",64,920,328,81,result.OnReplayClicked);
            Hit("Village",1224,923,632,76,result.OnReturnVillageClicked,highlight:Highlight.Capsule);
        }else{
            Portrait(Face(GameDatabase.GetNPC(GameSession.SelectedNpcId),4),1376,336,368,314);
            Label("Mục tiêu   "+Num(GameSession.MinScoreToPass),570,481,503,63,26,Gold);
            Hit("Village",64,920,328,81,result.OnReturnVillageClicked);
            Hit("Retry",1264,923,592,76,result.OnReplayClicked,highlight:Highlight.Capsule);
        }
    }
}

