using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Linq;
public partial class RVInterface {
    Camera sceneCam,output;
    Transform landscape;
    RenderTexture backdrop,atlas;
    RawImage veil;
    Material frosted,lockedSkin;
    bool panoramic;
    Vector3 look,eye;
    const int Xspan=160,Zspan=108;
    static Vector2 UV(Vector3 w)=>new(.5f+(w.x-17.5f)/Xspan,.5f-(w.z-2.5f)/Zspan);

    void World(){
        sceneCam=Camera.main;
        if(!sceneCam)return;
        panoramic=title||music;
        if(panoramic){
            var model=Resources.Load<GameObject>("Models/Map_Island_NoNPC");
            if(!model)return;
            landscape=Instantiate(model,Vector3.zero,Quaternion.Euler(0,180,0)).transform;
            sceneCam.clearFlags=CameraClearFlags.SolidColor;
            sceneCam.backgroundColor=new Color(.28f,.59f,.72f);
            sceneCam.orthographic=false;
            sceneCam.fieldOfView=44;sceneCam.farClipPlane=280;
            look=title?new Vector3(7,1,4):new Vector3(20,2,2);
            eye=title?new Vector3(21,35,-46):new Vector3(18,12,-16);
            Panorama();
        }else {
            landscape=GameObject.Find("Map_Island_NoNPC")?.transform;
            RefreshResidents();
        }
        if(landscape){
            VillageTerrain.Prepare(landscape,panoramic,sceneCam);
            var world=landscape.gameObject.AddComponent<RVNaturescape>();
            world.Build(panoramic,player);
            if(!panoramic){
                gameObject.AddComponent<RVSound>().Bind(player,residents,landscape);
                StartCoroutine(ProjectVillage());
            }
        }
        // A display camera keeps URP overlay canvases active while the world renders off-screen.
        output=new GameObject("Interface output").AddComponent<Camera>();
        output.enabled=false;output.clearFlags=CameraClearFlags.SolidColor;
        output.backgroundColor=C(Ink);output.cullingMask=0;output.depth=sceneCam.depth+1;
        output.useOcclusionCulling=false;output.allowHDR=false;output.allowMSAA=false;
        veil=Box(root,"Village camera",0,0,1920,1080).gameObject.AddComponent<RawImage>();
        frosted=new Material(Resources.Load<Shader>("RV/Frost"));veil.material=frosted;veil.raycastTarget=false;veil.enabled=false;veil.transform.SetAsFirstSibling();
        veil.rectTransform.anchorMin=veil.rectTransform.anchorMax=veil.rectTransform.pivot=new Vector2(.5f,.5f);
        veil.rectTransform.anchoredPosition=Vector2.zero;
    }
    // Swap only the renderer slots. Never edit the imported skin or the shared rig.
    readonly System.Collections.Generic.Dictionary<Renderer,Material[]> originalSkins = new();
    int lastProgress = -1;
    void RefreshResidents(){
        if(lastProgress==Save.completedQuests.Count)return;
        lastProgress=Save.completedQuests.Count;
        whoNear=null;
        foreach(var n in residents){
            if(!n)continue;
            bool visible=RVOrder.Allowed(n.NpcId);
            foreach(var r in n.GetComponentsInChildren<Renderer>(true)){
                if(!(r is SkinnedMeshRenderer || r is MeshRenderer))continue;
                if(visible){
                    if(originalSkins.Remove(r,out var original))r.sharedMaterials=original;
                }else if(!originalSkins.ContainsKey(r)){
                    if(!lockedSkin)lockedSkin=new Material(Resources.Load<Shader>("RV/Locked")){name="Locked NPC"};
                    var slots=r.sharedMaterials;
                    originalSkins.Add(r,slots);
                    r.sharedMaterials=Enumerable.Repeat(lockedSkin,slots.Length).ToArray();
                }
            }
        }
    }
    void Panorama(){
        float drift=Config.reduceShakeAndFlash?0:Mathf.Sin(Time.unscaledTime*.085f)*(title?8f:2f);
        sceneCam.transform.position=look+Quaternion.Euler(0,drift,0)*(eye-look);sceneCam.transform.LookAt(look);
    }
    void Blur(string id){
        if(!sceneCam||!veil)return;
        int div=id switch{"Home"=>3,"Bag" or "Island"=>14,"Prefs" or "PrefsHome"=>11,"Ready"=>7,"Stage"=>5,"Fail" or "Pass"=>8,"Pause"=>5,_=>0};
        if(div==0){
            if(sceneCam.targetTexture==backdrop)sceneCam.targetTexture=null;
            veil.enabled=false;output.enabled=false;return;
        }
        int width=Mathf.Max(80,Screen.width/div),height=Mathf.Max(45,Screen.height/div);
        if(!backdrop||backdrop.width!=width||backdrop.height!=height){
            sceneCam.targetTexture=null;
            if(backdrop){backdrop.Release();Destroy(backdrop);}
            backdrop=new RenderTexture(width,height,24){filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,name="Village • frosted glass"};
        }
        veil.rectTransform.sizeDelta=canvas.GetComponent<RectTransform>().rect.size;
        veil.texture=backdrop;veil.enabled=true;sceneCam.targetTexture=backdrop;output.enabled=true;
    }
    System.Collections.IEnumerator ProjectVillage(){
        atlas=new RenderTexture(1920,1296,24){filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,name="Village • north"};
        var c=new GameObject("Village cartography").AddComponent<Camera>();
        c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=new Color(.19f,.48f,.61f);
        c.transform.SetPositionAndRotation(new Vector3(17.5f,110,2.5f),Quaternion.Euler(90,0,0));c.orthographic=true;c.orthographicSize=Zspan*.5f;
        c.nearClipPlane=.5f;c.farClipPlane=145;c.targetTexture=atlas;c.aspect=(float)Xspan/Zspan;
        int mask=0;
        foreach(var obj in landscape.GetComponentsInChildren<MeshRenderer>())mask|=1<<obj.gameObject.layer;
        c.cullingMask=mask;
        // Render the terrain once. Actors and moving effects are drawn separately.
        var moving=new System.Collections.Generic.List<Renderer>();
        foreach(var n in residents)moving.AddRange(n.GetComponentsInChildren<Renderer>());
        if(player)moving.AddRange(player.GetComponentsInChildren<Renderer>());
        var keep=sceneCam.cullingMask;
        const int excluded=2;
        var layers=new System.Collections.Generic.Dictionary<GameObject,int>();
        foreach(var r in moving)if(r){layers.TryAdd(r.gameObject,r.gameObject.layer);r.gameObject.layer=excluded;}
        c.cullingMask&=~(1<<excluded);sceneCam.cullingMask=keep|(1<<excluded);
        yield return new WaitForEndOfFrame();
        foreach(var pair in layers)if(pair.Key)pair.Key.layer=pair.Value;
        if(sceneCam)sceneCam.cullingMask=keep;
        if(c){c.enabled=false;c.targetTexture=null;Destroy(c.gameObject);}
    }
    RectTransform Chart(Transform parent,float width,float height){
        var rect=Box(parent,"North up",0,0,width,height);
        var img=rect.gameObject.AddComponent<RawImage>();img.texture=atlas;img.raycastTarget=false;
        return rect;
    }
    void OnDestroy(){
        if(sceneCam && sceneCam.targetTexture==backdrop)sceneCam.targetTexture=null;
        if(backdrop){backdrop.Release();Destroy(backdrop);}
        if(output)Destroy(output.gameObject);
        if(frosted)Destroy(frosted);
        if(lockedSkin)Destroy(lockedSkin);
        if(atlas){atlas.Release();Destroy(atlas);}
    }
    void ToTitle(){
        SettingsManager.SaveSettings();
        GameSession.IsReturningFromBattle=false;GameSession.IsReplay=false;
        Time.timeScale=1;SceneManager.LoadScene("TitleScene");
    }
    static Sprite Face(NPCData n,int expression){
        if(n==null)return null;
        var list=Resources.LoadAll<Sprite>("Icons/"+n.avatar).OrderBy(s=>s.rect.x).ToArray();
        return list.Length>0?list[Mathf.Clamp(expression,0,list.Length-1)]:null;
    }
}
