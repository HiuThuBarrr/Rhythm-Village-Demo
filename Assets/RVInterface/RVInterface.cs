using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

// UI artwork is authored in Illustrator coordinates, origin at top left.
// Bind after Awake, before Start, so gameplay continues to own all session state.
[DefaultExecutionOrder(300)]
public partial class RVInterface : MonoBehaviour
{
    const string Cream="FFF4DF", Gold="F1D69F", Blue="253647", Ink="122536", Brown="77502A", Soft="D8E3E6";
    static readonly Dictionary<string,Sprite> sprites=new();
    static TMP_FontAsset font;
    static RVInterface live;
    public static bool Running => live!=null;
    public static Sprite Art(string key){
        if(!sprites.TryGetValue(key,out var sp)||!sp) sprites[key]=sp=Resources.Load<Sprite>("RV/"+key);
        return sp;
    }
    static Color C(string hex,float a=1){
        ColorUtility.TryParseHtmlString("#"+hex,out var c); c.a=a; return c;
    }
    static void FontSetup(){
        if(font) return;
        var fallback=TMP_FontAsset.CreateFontAsset(Resources.Load<Font>("RV/segoeuib"));
        var symbol=TMP_FontAsset.CreateFontAsset(Resources.Load<Font>("RV/seguisym"));
        fallback.fallbackFontAssetTable=new List<TMP_FontAsset>{symbol};
        font=TMP_FontAsset.CreateFontAsset("HYWenHei","85W",72);
        if(!font)font=fallback;
        else font.fallbackFontAssetTable=new List<TMP_FontAsset>{fallback};
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook(){
        SceneManager.sceneLoaded-=Mount;
        SceneManager.sceneLoaded+=Mount;
    }
    static void Mount(Scene scene,LoadSceneMode mode){
        if(scene.name!="TitleScene" && scene.name!="VillageScene" && scene.name!="RhythmScene")return;
        if(live && live.gameObject.scene==scene)return;
        var go=new GameObject("Rhythm Village • UI",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        SceneManager.MoveGameObjectToScene(go,scene);
        live=go.AddComponent<RVInterface>(); live.Setup(scene);
    }
    static T Find<T>() where T:Component=>FindFirstObjectByType<T>(FindObjectsInactive.Include);
    RectTransform root, page, fx;
    Canvas canvas;
    Keyboard keys=>Keyboard.current;
    Mouse mouse=>Mouse.current;
    TitleUIController title;
    VillageUIController village;
    DialogueManager talk;
    PreRhythmController ready;
    RhythmManager music;
    PlayerMovement25D player;
    NPCInteract[] residents;
    string screen="";
    int pageFrame;
    float pulseTime=-1;
    Image pulse;
    readonly List<Button> targets=new();
    bool wasPrefs;
    Vector2 Cursor {
        get {
            if(mouse==null)return Vector2.negativeInfinity;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root,mouse.position.ReadValue(),null,out var pt);
            return new Vector2(960+pt.x,540-pt.y);
        }
    }
    void Setup(Scene scene){
        FontSetup();
        if(scene.name=="TitleScene")tracked=null;
        if(scene.name=="VillageScene")RVOrder.Align();
        title=Find<TitleUIController>();
        // Own input on the live UI. Both legacy canvases can contain inactive controllers.
        if(scene.name=="VillageScene")village=gameObject.AddComponent<VillageUIController>();
        talk=Find<DialogueManager>(); ready=Find<PreRhythmController>(); music=Find<RhythmManager>();
        player=Find<PlayerMovement25D>(); residents=FindObjectsByType<NPCInteract>(FindObjectsInactive.Exclude,FindObjectsSortMode.None);
        canvas=GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=31000;
        var scale=GetComponent<CanvasScaler>();scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scale.referenceResolution=new Vector2(1920,1080);scale.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        foreach(var obj in scene.GetRootGameObjects())
        foreach(var old in obj.GetComponentsInChildren<Canvas>(true)){
            if(old==canvas||old.renderMode==RenderMode.WorldSpace)continue;
            var group=old.GetComponent<CanvasGroup>();
            if(!group)group=old.gameObject.AddComponent<CanvasGroup>();
            group.alpha=0; group.blocksRaycasts=false;group.interactable=false;
            var gr=old.GetComponent<GraphicRaycaster>(); if(gr)gr.enabled=false;
        }
        root=Box(transform,"1920 × 1080",0,0,1920,1080);
        root.anchorMin=root.anchorMax=root.pivot=new Vector2(.5f,.5f);root.anchoredPosition=Vector2.zero;
        fx=Box(root,"Feedback",0,0,1920,1080);
        pulse=Img(null,0,0,154,154,fx);pulse.enabled=false;
        Debug.Log("[RV UI] "+scene.name+"  "+font.faceInfo.familyName+" • "+residents.Length+" NPC");
        World();
        if(scene.name=="TitleScene") Home();
        else if(scene.name=="VillageScene") {Calibrate();Hud();}
        else Stage();
    }
    static RectTransform Box(Transform par,string id,float x,float y,float w,float h){
        var rt=new GameObject(id,typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(par,false);rt.anchorMin=rt.anchorMax=rt.pivot=new Vector2(0,1);
        rt.anchoredPosition=new Vector2(x,-y);rt.sizeDelta=new Vector2(w,h);return rt;
    }
    Image Img(string asset,float x,float y,float w,float h,Transform par=null){
        var v=Box(par?par:page,asset??"Image",x,y,w,h).gameObject.AddComponent<Image>();
        v.raycastTarget=false;if(asset!=null)v.sprite=Art(asset);return v;
    }
    Image Fill(float x,float y,float w,float h,string hex,float a=1,Transform par=null){
        var img=Img(null,x,y,w,h,par);img.color=C(hex,a);return img;
    }
    Image Portrait(Sprite sp,float x,float y,float w,float h,Transform par=null){
        var img=Img(null,x,y,w,h,par);img.sprite=sp;img.preserveAspect=true;img.enabled=sp!=null;return img;
    }
    TextMeshProUGUI Label(string value,float x,float y,float w,float h,float size,string color=Cream,bool center=false,Transform par=null,bool wrap=false){
        var t=Box(par?par:page,"Label",x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
        t.font=font;t.fontSize=size;t.enableAutoSizing=true;t.fontSizeMax=size;t.fontSizeMin=Mathf.Min(14,size);
        t.textWrappingMode=wrap?TextWrappingModes.Normal:TextWrappingModes.NoWrap;
        t.overflowMode=TextOverflowModes.Ellipsis;t.alignment=center?TextAlignmentOptions.Center:TextAlignmentOptions.MidlineLeft;
        t.raycastTarget=false;t.richText=false;t.color=C(color);t.text=value??"";return t;
    }
    // Keep raycast surfaces transparent. Only the artwork or its inset accent responds to focus.
    enum Highlight { Accent, Artwork, Capsule, None }
    static Sprite roundMask;
    static Sprite CapsuleMask(){
        if(roundMask)return roundMask;
        var mask=Art("Minimap_Mask").texture;
        // The white disc has 10 px of transparent padding in the 236 px source.
        roundMask=Sprite.Create(mask,new Rect(10,10,216,216),Vector2.one*.5f,100,0,
            SpriteMeshType.FullRect,new Vector4(107,107,107,107));
        return roundMask;
    }
    Button Hit(string name,float x,float y,float w,float h,Action act,Transform par=null,bool click=true,
               Highlight highlight=Highlight.Accent){
        var v=Fill(x,y,w,h,Gold,0,par);v.name=name;v.raycastTarget=true;
        var b=v.gameObject.AddComponent<Button>();
        Image tint=null;
        if(highlight==Highlight.Artwork)
            tint=Img("Button_default",0,0,w,h,v.transform);
        else if(highlight==Highlight.Capsule){
            tint=Img(null,1,1,w-2,h-2,v.transform);
            tint.sprite=CapsuleMask();tint.type=Image.Type.Sliced;
            tint.pixelsPerUnitMultiplier=216f/(h-2);
        }else if(highlight==Highlight.Accent){
            float length=Mathf.Min(64,w*.48f);
            tint=Fill((w-length)*.5f,h-7,length,2,Gold,0,v.transform);
        }
        if(tint)tint.color=Color.clear;
        b.targetGraphic=tint;
        b.navigation=new Navigation{mode=Navigation.Mode.None};b.transition=Selectable.Transition.None;
        b.onClick.AddListener(()=>{if(click)SFXManager.Instance?.PlayClick();act?.Invoke();});
        targets.Add(b);return b;
    }
    static bool Over(RectTransform r,Vector2 pt)=>RectTransformUtility.RectangleContainsScreenPoint(r,pt,null);
    void Show(string id,bool clear=true){
        if(wasPrefs && id!="Prefs"){SettingsManager.SaveSettings();wasPrefs=false;}
        if(clear && page){page.gameObject.SetActive(false); Destroy(page.gameObject);}
        targets.Clear();screen=id;pageFrame=Time.frameCount;
        page=Box(root,id,0,0,1920,1080);fx.SetAsLastSibling();
        if(id!="Hud"&& id!="Speech"&&id!="Pause"){
            var matte=Fill(-4000,-3000,9920,7080,Ink,id=="Home"?.04f:id=="Stage"?.27f:.17f);
            matte.raycastTarget=true;
        }
        Blur(id);
        if(id=="Hud")BuildHudArt();
        else if(id!="Pause")Img(id,0,0,1920,1080);
        if(id!="Hud" && id!="Speech" && id!="Pause") Debug.Log("[RV UI] "+id);
    }
    void Feedback(){
        if(mouse==null)return;
        var pt=mouse.position.ReadValue();bool down=mouse.leftButton.isPressed;
        if(mouse.leftButton.wasPressedThisFrame && Config.reduceShakeAndFlash) pulseTime=Time.unscaledTime;
        
        foreach(var b in targets){
            if(!b || !b.isActiveAndEnabled)continue;
            bool over=(!confirm || b.transform.parent==confirm) && Over((RectTransform)b.transform,pt);
            var tint=b.image;
            if(tint){
                if(!over)tint.color=Color.clear;
                else if(!tint.sprite)tint.color=C(down?Cream:Gold,.92f);
                else tint.color=down?C(Ink,.21f):C(Cream,.16f);
            }
            if(over&&mouse.leftButton.wasPressedThisFrame&&!SettingsManager.Current.reduceShakeAndFlash){
                pulseTime=Time.unscaledTime;var pos=Cursor;
                pulse.rectTransform.anchoredPosition=new Vector2(pos.x-77,77-pos.y);
            }
        }
        float t=Time.unscaledTime-pulseTime;pulse.enabled=t<.21f&&!Config.reduceShakeAndFlash;
        if(pulse.enabled)pulse.sprite=Art(t<.055f?"ClickFX_000ms":t<.13f?"ClickFX_055ms":"ClickFX_130ms");
    }
    void LateUpdate(){
        if(screen=="")return;
        if(panoramic&&sceneCam)Panorama();
        if(veil&&veil.enabled)Blur(screen);
        if(village) VillageTick();
        if(music) RhythmTick();
        if(title && screen=="Home") HomeInput();
        if(screen=="Prefs" || screen=="PrefsHome") PrefsInput();
        Feedback();
    }
    static string Num(int n)=>n.ToString("N0",System.Globalization.CultureInfo.InvariantCulture).Replace(',',' ');
    static string Clock(float s)=>$"{(int)s/60:00}:{(int)s%60:00}";
    bool Enter=>keys!=null && (keys.enterKey.wasPressedThisFrame||keys.numpadEnterKey.wasPressedThisFrame);
    bool Esc=>keys!=null && keys.escapeKey.wasPressedThisFrame;
    int cursor;
    readonly TextMeshProUGUI[] homeText=new TextMeshProUGUI[4];
    Image active;
    RectTransform confirm;
    bool saveExists;
    // Gold has a transparent margin and a 5 px drop shadow below its face.
    static Rect HomeButton(int i)=>new Rect(119,539+i*72,304,68);
    void Home(){
        Show("Home");saveExists=SaveManager.Current.hasSave;cursor=0;confirm=null;
        active=Img("Gold",114,535,316,86);
        string[] names={"Chơi ngay","Tiếp tục","Cài đặt","Thoát game"};
        for(int i=0;i<4;i++){
            int k=i;homeText[i]=Label(names[i],120,541+i*72,225,64,28);
            var rect=HomeButton(i);
            if(i!=1||saveExists)Hit(names[i],rect.x,rect.y,rect.width,rect.height,()=>Choose(k),highlight:Highlight.None);
        }
        if(!saveExists)Label("Chưa có bản lưu",305,615,144,56,17,Soft);
    }
    void Choose(int i){
        if(confirm || (i==1&&!saveExists))return;
        if(i==0 && saveExists){
            confirm=Box(page,"Confirm",0,0,1920,1080);
            Fill(0,0,1920,1080,Ink,.72f,confirm).raycastTarget=true;
            Img("Panel_Objective",578,363,764,342,confirm);
            Label("BẮT ĐẦU LẠI?",615,401,690,69,41,Ink,true,confirm);
            Label("Chơi mới sẽ thay thế tiến trình hiện tại.",615,476,690,50,26,Blue,true,confirm);
            Img("Button_default",969,561,284,65,confirm);
            Label("Quay lại",667,561,246,65,23,Brown,true,confirm);
            Label("Chơi mới",969,561,284,65,23,Ink,true,confirm);
            Hit("Cancel",667,561,246,65,Cancel,confirm);Hit("New",969,561,284,65,title.OnNewGameClicked,confirm,highlight:Highlight.Artwork);return;
        }
        if(i==0)title.OnNewGameClicked();
        if(i==1)title.OnContinueClicked();
        if(i==2)Prefs(0);
        if(i==3){
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#else
            title.OnQuitClicked();
#endif
        }
    }
    void Cancel(){if(confirm){Destroy(confirm.gameObject);confirm=null;targets.RemoveAll(x=>!x||x.transform.parent!=page);}}
    void HomeInput(){
        if(confirm){if(Esc)Cancel();return;}
        if(keys!=null){
            int d=keys.downArrowKey.wasPressedThisFrame?1:keys.upArrowKey.wasPressedThisFrame?-1:0;
            cursor=(cursor+4+d)%4;if(cursor==1&&!saveExists)cursor+=d;
            if(Enter && Time.frameCount>pageFrame){Choose(cursor);return;}
        }
        if(mouse!=null && mouse.delta.ReadValue().sqrMagnitude>0){
            var pt=Cursor;
            for(int i=0;i<4;i++)if((i!=1||saveExists)&&HomeButton(i).Contains(pt))cursor=i;
        }
        active.rectTransform.anchoredPosition=new Vector2(114,-535-cursor*72);
        bool pressed=mouse!=null && mouse.leftButton.isPressed && HomeButton(cursor).Contains(Cursor);
        active.color=pressed?C("D6BE97"):Color.white;
        for(int i=0;i<4;i++){
            var t=homeText[i];t.color=C(i==cursor?Ink:Cream,i==1&&!saveExists?.48f:1);
            t.rectTransform.anchoredPosition=new Vector2(i==cursor?166:120,-541-i*72);
        }
    }
}

