using System.Collections.Generic;
using UnityEngine;

// Listener at the traveller's feet, stereo axis from the current camera.
// Local emitters of the same type share one voice, even inside dense vegetation.
[DefaultExecutionOrder(220)]
public class RVSound:MonoBehaviour {
    static RVSound current;
    class Zone {
        public string id;
        public List<Vector3> anchors=new();
        public float radius,gain,delay,next;
        public AudioSource source;
        public bool loop;
    }
    readonly Dictionary<string,List<AudioClip>> bank=new();
    readonly Dictionary<string,int> previous=new();
    readonly Dictionary<string,Zone> zones=new();
    readonly AudioSource[] voices=new AudioSource[14];
    Transform hero;
    Camera cam;
    byte[] surface;
    int counter;
    float mix=1;
    readonly Dictionary<string,Transform> npcs=new();
    AudioSource Source(){
        var s=gameObject.AddComponent<AudioSource>();s.playOnAwake=false;s.dopplerLevel=0;s.spatialBlend=0;s.volume=0;return s;
    }
    void Add(string id,float range,float gain,float seconds,params Vector3[] where){
        if(!zones.TryGetValue(id,out var z)){
            z=new Zone{id=id,radius=range,gain=gain,delay=seconds,loop=seconds==0,next=Time.time+Random.Range(.4f,2f),source=Source()};
            zones.Add(id,z);z.source.loop=z.loop;z.source.priority=z.loop?145:170;
        }
        z.anchors.AddRange(where);
    }
    public void Bind(PlayerMovement25D p,NPCInteract[] people,Transform map){
        if(!p)return;
        hero=p.transform;cam=Camera.main;
        var data=Resources.Load<TextAsset>("RV/Ground");
        surface=data?data.bytes:null;
        if(surface==null || surface.Length<320*220)surface=new byte[320*220];
        foreach(var clip in Resources.LoadAll<AudioClip>("Soundscape")){
            int split=clip.name.LastIndexOf('_');if(split<=0)continue;
            string id=clip.name.Substring(0,split);
            if(!bank.TryGetValue(id,out var list))bank[id]=list=new();
            list.Add(clip);if(clip.loadState==AudioDataLoadState.Unloaded)clip.LoadAudioData();
        }
        for(int i=0;i<voices.Length;i++){voices[i]=Source();voices[i].priority=58;}
        current=this;
        foreach(var npc in people)if(npc&&!string.IsNullOrEmpty(npc.NpcId))npcs[npc.NpcId]=npc.transform;
        var gate=new Vector3(6.35f,1,-40.38f);var stage=new Vector3(20,2,2);
        var pond=new Vector3(17.8f,0,28.3f);var mill=new Vector3(70,4,-7.5f);
        var bridge=new[]{new Vector3(-19,0,-23.4f),new Vector3(-9.6f,0,-4.3f)};
        Add("AMB_VILLAGE",28,.099f,0,gate,new(17,0,-21),stage,new(43,0,-16),new(-26,0,-9),new(12,0,19));
        Add("ENV_GATE",9,.21f,6,gate);Add("OBJ_GATE",6,.15f,14,gate);
        Add("ENV_LANTERN",7,.13f,8,gate+Vector3.right*3,gate-Vector3.right*3);
        Add("ENV_FLAGS",10,.175f,4,stage+new Vector3(4,1,1),stage+new Vector3(-4,1,1));
        Add("ENV_CURTAIN",8,.16f,6,stage+Vector3.forward*3);
        Add("ENV_CROWD",10,SaveManager.Current.completedQuests.Count>0?.085f:.047f,0,stage);
        Add("ENV_BRIDGE",7,.17f,4,bridge);Add("ENV_CHAIN",6,.13f,7,bridge);
        Add("ENV_SPRING",15,.31f,0,pond);Add("ENV_STEAM",10,.19f,6,pond+Vector3.right*3);
        Add("ENV_DROP",10,.2f,5,pond-Vector3.forward*3);Add("ANI_FROG",12,.16f,9,pond,bridge[0]);
        Add("ENV_MILL",17,.29f,0,mill);Add("ENV_BLADE",16,.22f,2.8f,mill+Vector3.up*2);
        Add("AMB_HILL",19,.18f,0,new Vector3(65,2,-6));
        Add("ANI_CAT",11,.18f,15,new Vector3(64,3,0));
        foreach(var pt in RVNaturescape.River){
            Add("ENV_STREAM",16,.32f,0,pt);Add("ENV_RIPPLE",8,.19f,0,pt);
        }
        Add("ENV_SPLASH",10,.22f,4,RVNaturescape.Rocks);
        foreach(var peak in RVNaturescape.Peaks){
            var b=new Vector3(peak.x,1,peak.z);
            Add("ENV_VOLCANO",23,.26f,0,b);Add("ENV_LAVA",12,.26f,3,b+Vector3.back*5);
            Add("ENV_ROCK",14,.19f,8,b+Vector3.left*4);
        }
        for(int x=-44;x<=0;x+=9)for(int z=13;z<45;z+=9){
            var b=new Vector3(x,6,z);
            if((b-new Vector3(-23,6,27)).sqrMagnitude>23*23)continue;
            Add("AMB_SNOW",15,.22f,0,b);Add("ENV_GUST",17,.16f,7,b);Add("ENV_SNOWFALL",10,.12f,4,b);
        }
        Add("ANI_RAPTOR",25,.14f,16,new Vector3(-24,12,28),new Vector3(45,7,27));
        foreach(var r in map.GetComponentsInChildren<MeshRenderer>()){
            var b=r.bounds;var c=b.center;string n=r.name;
            if(n.StartsWith("nha ")){c.y-=1;Add("ENV_HOUSE",10,.17f,7,c);}
            if(n.StartsWith("Wild White")||n.StartsWith("FLOWER")){
                Add("ANI_BEE",5,.108f,6,c);Add("ENV_BUSH",5,.12f,3,c);
            }
            if(n.StartsWith("Icosphere")&&b.size.y>2.2f || n.StartsWith("Circle")&&b.size.y>1.5f){
                c.y-=b.extents.y*.52f;
                Add(n.StartsWith("Circle")?"ENV_PINE":"ENV_LEAVES",12,.13f,0,c);
                Add("ANI_BIRD",19,.17f,5,c+Vector3.up*2);
                Add("ANI_WINGS",8,.105f,8,c);
            }
        }
        for(int i=1;i<319;i+=4)for(int j=1;j<219;j+=4){
            int k=i+320*j;
            if(surface[k]!=5 && (surface[k+1]==5||surface[k-1]==5||surface[k+320]==5||surface[k-320]==5))
                Add("AMB_SHORE",16,.20f,0,new Vector3(i*.5f-62.5f,0,53-j*.5f));
        }
        foreach(var n in people)Add("NPC_SHUFFLE",5,.1f,7,n.transform.position);
        if(npcs.TryGetValue("npc_truong",out var gateNpc))Add("NPC_BRUSH",6,.11f,9,gateNpc.position);
        if(npcs.TryGetValue("npc_sungado",out var snowNpc))Add("NPC_KEY",6,.13f,7,snowNpc.position);
        if(npcs.TryGetValue("npc_emtippy",out var stageNpc))Add("NPC_BATON",6,.12f,8,stageNpc.position);
        Debug.Log("[RV Sound] "+zones.Count+" groups, "+bank.Count+" clip sets");
    }
    AudioClip Pick(string id){
        if(!bank.TryGetValue(id,out var list)||list.Count==0)return null;
        previous.TryGetValue(id,out int last);
        int i=list.Count==1?0:(last+Random.Range(1,list.Count))%list.Count;
        previous[id]=i;return list[i];
    }
    static float Falloff(float d,float r)=>1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.5f,r,d));
    float Pan(Vector3 diff)=>cam?Mathf.Clamp(Vector3.Dot(diff,cam.transform.right)/Mathf.Max(3,diff.magnitude)*1.1f,-.91f,.91f):0;
    public static void Cue(string id,float gain,float pan=0){
        if(!current)return;
        var c=current.Pick(id);if(!c)return;
        var s=current.voices[current.counter++%current.voices.Length];
        s.clip=c;s.panStereo=pan;s.pitch=id.StartsWith("STEP")?Random.Range(.961f,1.039f):1;
        s.volume=gain*SettingsManager.Current.sfxVolume;s.Play();
    }
    public static void Dialogue(NPCData n,int index){
        if(!current||n==null||!current.npcs.TryGetValue(n.id,out var tr))return;
        var d=tr.position-current.hero.position;
        string id=n.id switch{"npc_truong"=>"VO_GATE","npc_banh"=>"VO_MILL","npc_honghoa"=>"VO_BRIDGE","npc_phuonghang"=>"VO_SPRING","npc_sungado"=>"VO_SNOW",_=>"VO_BOSS"};
        Cue(index==1?"DL_OPEN":"DL_NEXT",.12f);
        Cue(id,.42f*Falloff(d.magnitude,8),current.Pan(d)*.65f);
    }
    public static void Step(Vector3 p,float pan,float gain){
        if(!current)return;
        int x=Mathf.Clamp((int)((p.x+62.5f)*2),0,319),y=Mathf.Clamp((int)((53-p.z)*2),0,219);
        string id=current.surface[x+320*y] switch{1=>"STEP_DIRT",2=>"STEP_SNOW",3=>"STEP_WATER",4=>"STEP_CINDER",_=>"STEP_GRASS"};
        float dx=p.x+19;
        if(Mathf.Abs(dx)<3.65f&&Mathf.Abs(p.z+23.43f+.25f*dx)<1.85f||Mathf.Abs(p.x+9.6f)<3.7f&&Mathf.Abs(p.z+4.3f)<1.65f)id="STEP_WOOD";
        else if((new Vector2(p.x-20,p.z-2)).sqrMagnitude<101)id=p.y>.58f?"STEP_STAGE":"STEP_STONE";
        else if(p.x>51&&p.x<59&&p.z<-1&&p.z>-12)id="STEP_STONE";
        else if(p.z>9&&p.x<0&&p.y>2)id="STEP_SNOW";
        else if(id=="STEP_WATER"&&p.y>-.15f)id="STEP_GRAVEL";
        Cue(id,gain,pan);
    }
    void LateUpdate(){
        if(!hero||current!=this)return;
        bool quiet=VillageUIController.Instance&&VillageUIController.Instance.IsMenuOpen||DialogueManager.Instance&&DialogueManager.Instance.IsBusy;
        mix=Mathf.MoveTowards(mix,quiet?.32f:1,Time.unscaledDeltaTime*3);
        var here=hero.position;
        foreach(var z in zones.Values){
            float best=z.radius*z.radius;Vector3 delta=Vector3.zero;
            foreach(var pos in z.anchors){
                var d=pos-here;d.y*=.55f;
                if(d.sqrMagnitude<best){best=d.sqrMagnitude;delta=d;}
            }
            float level=Falloff(Mathf.Sqrt(best),z.radius)*z.gain*SettingsManager.Current.sfxVolume*mix;
            var s=z.source;
            if(level<.0001f){s.volume=0;if(s.isPlaying)s.Stop();continue;}
            float pan=z.id=="AMB_VILLAGE"?0:Pan(delta)*(z.id.StartsWith("AMB_")?.48f:1);
            if(!s.isPlaying && (z.loop||Time.time>=z.next)){
                s.clip=Pick(z.id);if(!s.clip)continue;
                s.panStereo=pan;s.volume=z.loop?0:level;
                if(z.loop)s.time=Random.Range(0,s.clip.length*.81f);
                s.Play();z.next=Time.time+z.delay*Random.Range(.76f,1.45f);
            }
            if(s.isPlaying){
                s.panStereo=Mathf.Lerp(s.panStereo,pan,1-Mathf.Exp(-Time.deltaTime*11));
                s.volume=Mathf.MoveTowards(s.volume,level,Time.deltaTime*1.4f);
            }
        }
    }
    void OnDestroy(){if(current==this)current=null;}
}
