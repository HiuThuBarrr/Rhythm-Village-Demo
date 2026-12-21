using UnityEngine;
using UnityEngine.UI;
public partial class RVInterface {
    [System.Serializable] class Tempo { public float[] beats,energy; }
    Tempo tempo;
    int beat=-1;
    Image[] beams=new Image[4],halo=new Image[4];
    Image[] stars=new Image[64];
    Vector2[] speed=new Vector2[64],origin=new Vector2[64];
    float[] born=new float[64];
    Color[] shade=new Color[64];
    float[] struck={-1,-1,-1,-1};
    int nextStar;
    Image rim;
    float clock=>Mathf.Max(0,music.Elapsed-Config.audioOffsetMs*.001f);
    void BuildLights(){
        var t=Resources.Load<TextAsset>("Data/"+(GameSession.SelectedSongId??"stage_01")+"_lights");
        if(t)tempo=JsonUtility.FromJson<Tempo>(t.text);
        rim=Fill(640,884,640,6,Gold,.72f);
        for(int i=0;i<4;i++){
            beams[i]=Fill(648+160*i,203,144,678,Gold,0);
            beams[i].transform.SetSiblingIndex(3);
            halo[i]=Fill(657+160*i,862,126,40,Gold,0);
        }
        for(int i=0;i<stars.Length;i++){
            stars[i]=Img("ClickFX_055ms",0,0,9,9);
            stars[i].rectTransform.pivot=Vector2.one*.5f;
            stars[i].enabled=false;born[i]=-5;
        }
    }
    public static void Burst(int lane,bool perfect){
        if(!live||!live.music||live.screen!="Stage"||Config.reduceShakeAndFlash)return;
        live.Fire(lane,perfect);
    }
    void Fire(int lane,bool perfect){
        struck[lane]=clock;
        for(int i=0;i<(perfect?14:8);i++){
            int j=nextStar++%stars.Length;
            origin[j]=new Vector2(720+160*lane+Random.Range(-45,45),-885);
            speed[j]=new Vector2(Random.Range(-219,219),Random.Range(120,590));
            born[j]=clock;
            shade[j]=C(i%3==0?Cream:perfect?"FFD274":"74EAFF");
            stars[j].sprite=i%3==0?Art("ClickFX_055ms"):null;
        }
    }
    void LightsTick(){
        float now=clock;
        bool calm=Config.reduceShakeAndFlash;
        float power=0;
        if(tempo?.beats!=null){
            while(beat+1<tempo.beats.Length && now>=tempo.beats[beat+1])beat++;
            if(beat>=0&&!calm)power=tempo.energy[beat]*Mathf.Exp(-9*(now-tempo.beats[beat]));
        }
        string tone=music.Fever?"93F3FF":Gold;
        rim.color=C(tone,.57f+power*.42f);
        rim.rectTransform.sizeDelta=new Vector2(640,5+power*6);
        for(int i=0;i<4;i++){
            float f=calm?0:Mathf.Exp(-12*Mathf.Max(0,now-struck[i]));
            beams[i].color=C(i%2==0?"8FE9FF":"FFD180",power*(music.Fever?.14f:.075f)+f*.17f);
            halo[i].color=C(tone,f*.59f);
        }
        for(int i=0;i<stars.Length;i++){
            float t=now-born[i];bool on=!calm&&t>=0&&t<.47f;
            var star=stars[i];star.enabled=on;if(!on)continue;
            var c=shade[i];c.a=Mathf.Clamp01((.47f-t)*3);star.color=c;
            var r=star.rectTransform;
            r.anchoredPosition=origin[i]+speed[i]*t+Vector2.down*(660*t*t);
            r.localRotation=Quaternion.Euler(0,0,45+t*270);
            float size=(i%3==0?54:8)*(.47f-t)*2.12f;
            r.sizeDelta=new Vector2(size,i%3==0?size:size*1.55f);
        }
    }
}
