using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering;

public class RVNaturescape:MonoBehaviour {
    public static readonly Vector3[] River={new(-9,0,19),new(-8,0,14),new(-9,0,7),new(-9.5f,0,1),new(-9.5f,0,-5),new(-10,0,-11),new(-11,0,-15),new(-13,0,-20),new(-15,0,-25),new(-15,0,-30),new(-16,0,-37),new(-17,0,-41)};
    public static readonly Vector3[] Rocks={new(-12.3f,-.79f,-11.9f),new(-12.2f,-.79f,-14.4f),new(-8.2f,-.79f,-22.5f),new(-8.6f,-.79f,-24)};
    public static readonly Vector3[] Peaks={new(54.95f,13.12f,24.74f),new(50.36f,7.8f,31.12f),new(57,5.34f,30.5f)};
    readonly List<Material> flow=new();
    readonly List<ParticleSystem> particles=new();
    Material glow,wing,sky,priorSky;
    Light daylight;
    float wind;
    Mesh bird,butterfly;
    Transform hero;
    bool vista;
    class Flock {
        public Transform body,left,right;
        public Vector3 home;
        public float seed;
        public bool bird;
    }
    readonly List<Flock> flock=new();
    public void Build(bool panoramic,PlayerMovement25D actor){
        hero=actor?actor.transform:null;vista=panoramic;
        var shaderSky=Resources.Load<Shader>("RV/VillageSky");
        var sunDirection=new Vector3(-.36f,.29f,.89f).normalized;
        if(shaderSky && Camera.main){
            priorSky=RenderSettings.skybox;
            sky=new Material(shaderSky);
            sky.SetVector("_SunDir",sunDirection);
            RenderSettings.skybox=sky;
            Camera.main.clearFlags=CameraClearFlags.Skybox;
        }
        Light sun=null;
        foreach(var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            if(l.type==LightType.Directional&&l.isActiveAndEnabled){sun=l;break;}
        if(sun&&sun.type==LightType.Directional){
            sun.color=new Color(1,.92f,.79f);
            sun.intensity=1.62f;sun.shadows=LightShadows.Soft;
            daylight=sun;
            // A higher fill angle keeps readable shadows in the small village streets.
            sun.transform.rotation=Quaternion.LookRotation(new Vector3(-sunDirection.x,-.96f,-sunDirection.z));sun.shadowStrength=.72f;
            sun.shadowNormalBias=.34f;sun.shadowBias=.06f;
        }
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.73f,.83f,.96f);
        RenderSettings.ambientEquatorColor=new Color(.55f,.61f,.71f);
        RenderSettings.ambientGroundColor=new Color(.39f,.36f,.32f);
        RenderSettings.fog=false;
        glow=new Material(Resources.Load<Shader>("RV/Dust"));
        wing=new Material(glow);wing.SetFloat("_Disc",0);
        var shader=Resources.Load<Shader>("RV/Island");
        foreach(var r in GetComponentsInChildren<MeshRenderer>()){
            bool lava=r.name.StartsWith("RV_Volcano");
            if(!lava && r.name!="nuoc nong" && (!r.sharedMaterial || r.sharedMaterial.name!="water"))continue;
            var mat=new Material(shader);
            mat.SetFloat("_Mode",lava?2:r.name=="Plane"?0:1);
            if(lava){
                var b=r.bounds;mat.mainTexture=r.sharedMaterial.mainTexture;
                mat.SetVector("_Center",new Vector4(b.center.x,b.center.y,b.center.z,b.size.y));
            }
            r.sharedMaterial=mat;flow.Add(mat);
        }
        foreach(var pt in Rocks)Mist("Whitewater",pt,13,.52f,.095f,new Color(.81f,.96f,1,.9f),.4f,2.4f,1);
        foreach(var pt in River)Mist("Foam",pt+Vector3.down*.81f,3,1.05f,.075f,new Color(.84f,1,1,.77f),.86f,.09f,0);
        Mist("Spring",new Vector3(17,.18f,28.4f),8,2.2f,1.04f,new Color(.81f,.98f,1,.14f),3.8f,.7f,0);
        foreach(var pt in Peaks){
            Mist("Sparks",pt,15,1.6f,.18f,new Color(1,.43f,.055f,.95f),.75f,3.1f,.15f);
            Mist("Plume",pt,4,3.3f,2.15f,new Color(.29f,.22f,.22f,.22f),1.2f,1.25f,0);
            var l=new GameObject("Crater light").AddComponent<Light>();l.transform.SetParent(transform);
            l.transform.position=pt+Vector3.up;l.color=new Color(1,.22f,.025f);l.range=10;l.intensity=5;
        }
        foreach(var pt in new[]{new Vector3(-31,14,27),new Vector3(-13,14,29),new Vector3(-36,13,12)})Mist("Snow",pt,93,8,.091f,new Color(.94f,.985f,1,.92f),12,-1.65f,0);
        bird=Wing(true);butterfly=Wing(false);
        var patches=new[]{new Vector3(9,1,-32),new Vector3(18,1,-30),new Vector3(29,1,-34),new Vector3(60,3.6f,-11),new Vector3(12,1,8),new Vector3(41,1,-24),new Vector3(-21,1,-22),new Vector3(22,1,24),new Vector3(4,1,-38)};
        foreach(var pt in patches){
            Mist("Pollen",pt,3,3,.062f,new Color(1,.86f,.46f,.72f),3,.16f,0);
            for(int i=0;i<4;i++)Flyer(pt,false);
        }
        for(int i=0;i<5;i++){
            Flyer(new Vector3(9+i*.7f,4.7f+i*.31f,-27),true);
            Flyer(new Vector3(16,6.7f+i*.4f,7),true);
            Flyer(new Vector3(-15,5+i*.43f,-6),true);
        }
    }
    void Mist(string id,Vector3 pos,float rate,float life,float size,Color color,float radius,float speed,float gravity){
        var p=new GameObject(id).AddComponent<ParticleSystem>();
        p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        p.transform.SetParent(transform);p.transform.position=pos;p.transform.rotation=Quaternion.Euler(-90,0,0);
        var m=p.main;m.startLifetime=new ParticleSystem.MinMaxCurve(life*.75f,life);
        m.startColor=color;m.startSize=new ParticleSystem.MinMaxCurve(size*.5f,size*1.4f);
        m.maxParticles=Mathf.CeilToInt(rate*life+10);m.simulationSpace=ParticleSystemSimulationSpace.World;
        m.startSpeed=new ParticleSystem.MinMaxCurve(Mathf.Min(speed*.76f,speed),Mathf.Max(speed*.76f,speed));m.gravityModifier=gravity;
        m.prewarm=true;m.loop=true;m.cullingMode=ParticleSystemCullingMode.Automatic;
        var sh=p.shape;sh.shapeType=ParticleSystemShapeType.Cone;sh.radius=radius;sh.angle=id=="Snow"?9:id=="Whitewater"?36:14;
        var e=p.emission;e.rateOverTime=rate;
        var g=new Gradient();g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.14f),new GradientAlphaKey(.82f,.65f),new GradientAlphaKey(0,1)});
        var col=p.colorOverLifetime;col.enabled=true;col.color=g;
        if(id=="Snow"||id=="Spring"||id=="Pollen"||id=="Plume"){
            var noise=p.noise;noise.enabled=true;noise.strength=.32f;noise.frequency=.42f;noise.scrollSpeed=.28f;noise.quality=ParticleSystemNoiseQuality.Low;
        }
        var r=p.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=glow;r.shadowCastingMode=ShadowCastingMode.Off;
        particles.Add(p);p.Play();
    }
    Mesh Wing(bool big){
        var m=new Mesh();
        m.vertices=big?new Vector3[]{new(0,0,.18f),new(.36f,.06f,.14f),new(.69f,0,-.14f),new(.31f,0,-.07f),new(0,0,-.15f),new(0,0,-.38f),new(.1f,0,-.32f)}
          :new Vector3[]{new(0,0,.038f),new(.147f,0,.143f),new(.177f,0,.051f),new(.094f,0,-.016f),new(.13f,0,-.088f),new(.074f,0,-.119f),new(0,0,-.052f)};
        m.triangles=big?new[]{0,1,3,1,2,3,0,3,4,4,6,5,3,6,4}:new[]{0,1,2,0,2,3,0,3,6,3,4,5,3,5,6};
        var c=big?new Color(.13f,.19f,.26f):new Color(1,.56f,.045f);
        var edge=big?new Color(.92f,.91f,.77f):new Color(.14f,.09f,.18f);
        m.colors=new[]{c,c,edge,c,edge,edge,c};m.RecalculateBounds();return m;
    }
    void Flyer(Vector3 home,bool big){
        var f=new Flock{body=new GameObject(big?"Swallow":"Butterfly").transform,seed=flock.Count*7.733f,home=home,bird=big};
        f.body.SetParent(transform);f.body.position=home;
        Transform Side(int sign){
            var node=new GameObject("Wing",typeof(MeshFilter),typeof(MeshRenderer));
            node.transform.SetParent(f.body,false);node.transform.localScale=new Vector3(sign,1,1);
            node.GetComponent<MeshFilter>().sharedMesh=big?bird:butterfly;
            var r=node.GetComponent<MeshRenderer>();r.sharedMaterial=wing;r.shadowCastingMode=ShadowCastingMode.Off;
            if(!big&&flock.Count%3==0){var block=new MaterialPropertyBlock();block.SetColor("_Tint",new Color(.95f,.27f,.35f));r.SetPropertyBlock(block);}
            return node.transform;
        }
        f.left=Side(-1);f.right=Side(1);flock.Add(f);
    }
    void Update(){
        bool quiet=SettingsManager.Current.reduceShakeAndFlash;
        float t=Time.time;
        if(sky){
            wind+=Time.deltaTime*(quiet?.004f:.026f);
            float coverage=.48f+.28f*Mathf.Sin(wind*.95f)+.13f*Mathf.Sin(wind*2.37f);
            sky.SetFloat("_Wind",wind);
            sky.SetFloat("_Weather",coverage);
            if(daylight)daylight.intensity=quiet?1.62f:Mathf.Lerp(1.78f,1.42f,coverage);
        }
        if(Time.frameCount%15==0){
            foreach(var m in flow)m.SetFloat("_Still",quiet?1:0);
            foreach(var s in particles){
                bool on=vista||!hero||(hero.position-s.transform.position).sqrMagnitude<1250;
                if(on&&!s.isPlaying)s.Play();if(!on&&s.isPlaying)s.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }
        foreach(var f in flock){
            bool big=f.bird;
            bool active=vista||!hero||(hero.position-f.home).sqrMagnitude<(big?1450:450);
            if(active!=f.body.gameObject.activeSelf)f.body.gameObject.SetActive(active);
            if(!active)continue;
            float a=t*(big?.48f:.91f)+f.seed;
            float r=big?8.6f:1.7f+.38f*Mathf.Sin(a*1.65f);
            f.body.position=f.home+new Vector3(r*Mathf.Cos(a),.34f*Mathf.Sin(a*2.33f),r*.62f*Mathf.Sin(a));
            f.body.rotation=Quaternion.LookRotation(new Vector3(-Mathf.Sin(a),.11f*Mathf.Cos(a*2.33f),.62f*Mathf.Cos(a)))*Quaternion.Euler(0,0,big?-13:11*Mathf.Sin(a));
            float flap=big?7+23*Mathf.Sin(17*t+f.seed)*Mathf.Clamp01(.55f+Mathf.Sin(a)):43+35*Mathf.Sin(t*32+f.seed);
            f.left.localRotation=Quaternion.Euler(0,0,-flap);f.right.localRotation=Quaternion.Euler(0,0,flap);
        }
    }
    void OnDestroy(){
        if(sky){
            if(RenderSettings.skybox==sky)RenderSettings.skybox=priorSky;
            Destroy(sky);
        }
        foreach(var m in flow)Destroy(m);
        if(wing)Destroy(wing);if(glow)Destroy(glow);
        if(bird)Destroy(bird);if(butterfly)Destroy(butterfly);
    }
}
