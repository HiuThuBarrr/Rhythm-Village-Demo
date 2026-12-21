using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement25D : MonoBehaviour
{
    public bool canMove = true;
    [SerializeField] private float moveSpeed = 7f;
    [SerializeField] private float rotationSpeed = 15f;
    [SerializeField] private float gravity = 20f;

    [Header("Camera Orbit Khi Nhảy")]
    [SerializeField] private CinemachineCamera orbitCam;
    [SerializeField] private float orbitSpeed = 45f;

    [Header("Input")]
    [SerializeField] private InputAction moveAction;

    private Animator animator;
    private CharacterController controller;
    private Vector3 velocity;
    private CinemachineOrbitalFollow orbitalFollow;
    private bool isDancingAndOrbiting = false;

    private VillageCameraControl view;
    private void Start() => view = new VillageCameraControl(transform);
    private void OnApplicationFocus(bool focused)
    {
        if (!focused) view?.Release();
    }

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponent<Animator>();
        controller.radius=.40f;
        controller.skinWidth=.045f;
        controller.minMoveDistance=0;controller.stepOffset=.34f;
        if(animator)animator.applyRootMotion=false;
        if(animator && animator.isHuman){
            legs=new[]{new Limb(animator,true),new Limb(animator,false)};
            pelvis=animator.GetBoneTransform(HumanBodyBones.Hips);
            chest=animator.GetBoneTransform(HumanBodyBones.Chest);
        }
        spawn=transform.position;

        if (orbitCam != null)
        {
            orbitalFollow = orbitCam.GetComponent<CinemachineOrbitalFollow>();
        }

        if (moveAction == null || moveAction.bindings.Count == 0)
        {
            moveAction = new InputAction("Move", InputActionType.Value);
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");
            moveAction.AddBinding("<Gamepad>/leftStick");
        }
    }

    private void OnEnable()
    {
        moveAction.Enable();
    }

    private void OnDisable()
    {
        view?.Release();
        moveAction.Disable();
    }

    private void ToggleDanceAndOrbit()
    {
        isDancingAndOrbiting = !isDancingAndOrbiting;
        if(isDancingAndOrbiting)RVSound.Cue("ACT_DANCE",.34f);else if(animator)animator.CrossFade("Idle",.12f);

        if (isDancingAndOrbiting)
        {
            if (animator != null)
            {
                animator.ResetTrigger("Dance");
                animator.SetTrigger("Dance");
            }

            if (orbitCam != null)
            {
                // Đặt lại góc bắt đầu xoay ngay phía sau lưng camera chính
                if (orbitalFollow != null)
                {
                    orbitalFollow.HorizontalAxis.Value = 0f;
                }
                orbitCam.Priority = 25; // Cao hơn hẳn CM_PlayerFollow (10)
            }
        }
        else
        {
            StopDanceAndOrbit();
        }
    }

    private void StopDanceAndOrbit()
    {
        isDancingAndOrbiting = false;
        if (orbitCam != null)
        {
            orbitCam.Priority = 0;
        }
    }

    sealed class Limb {
        public Transform upper,knee,foot;
        public float length1,length2;
        public Quaternion flat;
        public Limb(Animator anim,bool left){
            upper=anim.GetBoneTransform(left?HumanBodyBones.LeftUpperLeg:HumanBodyBones.RightUpperLeg);
            knee=anim.GetBoneTransform(left?HumanBodyBones.LeftLowerLeg:HumanBodyBones.RightLowerLeg);
            foot=anim.GetBoneTransform(left?HumanBodyBones.LeftFoot:HumanBodyBones.RightFoot);
            length1=Vector3.Distance(upper.position,knee.position);
            length2=Vector3.Distance(knee.position,foot.position);
            flat=Quaternion.Inverse(anim.transform.rotation)*foot.rotation;
        }
        // Two fixed segments, bending towards the toe. Never scale a bone.
        public void Plant(Vector3 target,Transform body,float blend,float pitch){
            Vector3 from=upper.position,delta=target-from;
            float d=Mathf.Clamp(delta.magnitude,Mathf.Abs(length1-length2)+.01f,length1+length2-.003f);
            var axis=delta.normalized;
            var pole=Vector3.ProjectOnPlane(body.forward,axis).normalized;
            float x=(length1*length1-length2*length2+d*d)/(2*d);
            var bend=from+axis*x+pole*Mathf.Sqrt(Mathf.Max(.0001f,length1*length1-x*x));
            var q=Quaternion.FromToRotation(knee.position-from,bend-from);
            upper.rotation=Quaternion.Slerp(Quaternion.identity,q,blend)*upper.rotation;
            q=Quaternion.FromToRotation(foot.position-knee.position,from+axis*d-knee.position);
            knee.rotation=Quaternion.Slerp(Quaternion.identity,q,blend)*knee.rotation;
            foot.rotation=Quaternion.Slerp(foot.rotation,body.rotation*Quaternion.Euler(pitch,0,0)*flat,blend);
        }
    }
    Transform pelvis,chest;
    Limb[] legs;
    Vector3 spawn,planar;
    float phase,blend,run,airTime,landing,lastFloor=-10,jumpUntil=-10;
    bool airborne,walking;
    int count;
    readonly RaycastHit[] contacts=new RaycastHit[12];
    float Floor(Vector3 foot){
        int n=Physics.RaycastNonAlloc(foot+Vector3.up*.52f,Vector3.down,contacts,1.15f,~0,QueryTriggerInteraction.Ignore);
        float dy=-1;
        for(int i=0;i<n;i++){
            var hit=contacts[i];if(hit.transform.root==transform.root||hit.normal.y<.63f)continue;
            dy=Mathf.Max(dy,hit.point.y-transform.position.y);
        }
        return dy<-.38f?0:Mathf.Min(dy,.25f);
    }
    // Sample only stable, wide ground. Keep several earlier positions in case the
    // newest point is on the wrong side of a gap or a moving obstacle.
    readonly Vector3[] trail=new Vector3[16];
    readonly Collider[] obstacles=new Collider[24];
    int head,recorded;
    float nextSample,blockedTime,holdTime,groundTime,submergedTime;
    bool held;
    Vector3 blockedAt;
    bool Clear(Vector3 feet,float radius){
        var lower=feet+Vector3.up*(radius+.16f);
        var upper=feet+Vector3.up*(controller.height-radius+.05f);
        int n=Physics.OverlapCapsuleNonAlloc(lower,upper,radius,obstacles,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        if(n==obstacles.Length)return false;
        for(int i=0;i<n;i++)if(!obstacles[i].transform.IsChildOf(transform))return false;
        return true;
    }
    bool Supported(Vector3 feet){
        int n=Physics.RaycastNonAlloc(feet+Vector3.up*.38f,Vector3.down,contacts,.65f,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++){
            var hit=contacts[i];
            if(hit.normal.y>.82f && !hit.transform.IsChildOf(transform) &&
               Mathf.Abs(hit.point.y-feet.y)<.23f)return true;
        }
        return false;
    }
    bool Safe(Vector3 pos){
        const float margin=.47f;
        return pos.y>-.5f && Clear(pos,controller.radius+.21f) && Supported(pos)
            && Supported(pos+Vector3.forward*margin) && Supported(pos-Vector3.forward*margin)
            && Supported(pos+Vector3.right*margin) && Supported(pos-Vector3.right*margin);
    }
    void RecordGround(Vector3 pos){
        if(Time.time<nextSample || groundTime<.24f)return;
        nextSample=Time.time+.12f;
        if(recorded>0 && (pos-trail[head]).sqrMagnitude<.81f)return;
        if(!Safe(pos))return;
        head=(head+1)%trail.Length;
        trail[head]=pos;
        recorded=Mathf.Min(recorded+1,trail.Length);
    }
    bool Trapped(Vector3 pos,Vector3 direction,float dt){
        if(direction.sqrMagnitude<.16f || (pos-blockedAt).sqrMagnitude>.04f){
            blockedAt=pos;blockedTime=0;return false;
        }
        blockedTime+=dt;
        if(blockedTime<.85f)return false;
        // Holding forward against a single wall still leaves a route out.
        blockedTime=.55f;
        int exits=0;
        for(int i=0;i<8;i++){
            Vector3 offset=Quaternion.Euler(0,i*45,0)*Vector3.forward*.55f;
            if(Clear(pos+offset,controller.radius-.04f) && ++exits>=2)return false;
        }
        return true;
    }
    void Rescue(){
        var origin=transform.position;
        var target=spawn;
        for(int i=0;i<recorded;i++){
            int slot=(head-i+trail.Length)%trail.Length;
            var candidate=trail[slot];
            if((candidate-origin).sqrMagnitude<2.25f || !Safe(candidate))continue;
            target=candidate;head=slot;recorded-=i;
            break;
        }
        if(target==spawn)recorded=0;
        controller.enabled=false;
        transform.position=target+Vector3.up*.08f;
        controller.enabled=true;
        CinemachineCore.OnTargetObjectWarped(transform,transform.position-origin);
        if(isDancingAndOrbiting)StopDanceAndOrbit();
        planar=velocity=Vector3.zero;
        run=blend=airTime=landing=holdTime=groundTime=blockedTime=submergedTime=0;
        airborne=walking=false;lastFloor=jumpUntil=-10;
        if(animator){animator.speed=1;animator.SetFloat("Speed",0);animator.CrossFade("Idle",.1f);}
    }
    void Update(){
        float dt=Time.deltaTime;if(dt<=0||!controller.enabled){view?.Release();return;}
        var kb=Keyboard.current;
        bool can=canMove && !(DialogueManager.Instance&&DialogueManager.Instance.IsBusy)
             && !(VillageUIController.Instance&&VillageUIController.Instance.IsMenuOpen);
        if(!can&&isDancingAndOrbiting)StopDanceAndOrbit();
        if(can && !airborne && kb!=null && kb.nKey.wasPressedThisFrame)ToggleDanceAndOrbit();
        Vector2 input=can?Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(),1):Vector2.zero;
        bool sprint=can&&kb!=null&&(kb.leftShiftKey.isPressed||kb.rightShiftKey.isPressed);
        bool menuKey=kb!=null&&(kb.iKey.wasPressedThisFrame||kb.mKey.wasPressedThisFrame||
            kb.tabKey.wasPressedThisFrame||kb.escapeKey.wasPressedThisFrame);
        if(!can || menuKey || kb==null || !kb.rKey.isPressed){held=false;holdTime=0;}
        else if(!held && (holdTime+=dt)>=1f){held=true;Rescue();return;}
        bool freeView=can&&!menuKey&&!isDancingAndOrbiting&&!(kb!=null&&kb.eKey.wasPressedThisFrame);
        var heading=view?.ReadView(freeView,dt)??Quaternion.identity;
        var dir=heading*new Vector3(input.x,0,input.y);
        if(can&&kb!=null&&kb.spaceKey.wasPressedThisFrame&&!kb.eKey.wasPressedThisFrame&&!menuKey)jumpUntil=Time.time+.105f;
        if(!can||menuKey)jumpUntil=-1;
        if(controller.isGrounded&&!airborne)lastFloor=Time.time;
        if(jumpUntil>=Time.time && Time.time-lastFloor<.09f && !airborne){
            jumpUntil=lastFloor=-1;airborne=true;airTime=0;
            velocity.y=Mathf.Sqrt(2*gravity*1.18f);
            RVSound.Cue("ACT_SWING",.19f);RVSound.Cue("VO_PLAYER",.14f);
        }
        if(dir.sqrMagnitude>.01f||airborne){
            if(isDancingAndOrbiting){StopDanceAndOrbit();if(animator)animator.CrossFade("Idle",.09f);}
            if(dir.sqrMagnitude>.01f)transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(dir),1-Mathf.Exp(-rotationSpeed*1.8f*dt));
        }
        if(isDancingAndOrbiting&&orbitalFollow!=null)orbitalFollow.HorizontalAxis.Value+=orbitSpeed*dt;
        run=Mathf.MoveTowards(run,sprint?1:0,dt*6);
        planar=can?Vector3.MoveTowards(planar,dir*(moveSpeed*Mathf.Lerp(1,1.77f,run)),dt*(airborne?13:29)):Vector3.zero;
        if(controller.isGrounded&&velocity.y<0)velocity.y=-2;
        float oldY=velocity.y;
        velocity.y-=gravity*dt;
        var from=transform.position;
        // Step assistance in midair can hook onto ledges. Split long frames
        // so a sprint or fall cannot cross an entire narrow collider at once.
        float step=airborne?0f:.34f;
        if(controller.stepOffset!=step)controller.stepOffset=step;
        var displacement=(planar+Vector3.up*((velocity.y+oldY)*.5f))*dt;
        int steps=Mathf.Clamp(Mathf.CeilToInt(displacement.magnitude/.24f),1,12);
        var flags=CollisionFlags.None;
        for(int i=0;i<steps;i++)flags|=controller.Move(displacement/steps);
        if((flags&CollisionFlags.Above)!=0&&velocity.y>0)velocity.y=0;
        if(controller.isGrounded&&velocity.y<=0){
            if(airborne&&airTime>.13f){landing=.165f;RVSound.Cue("ACT_LAND",.38f);RVSound.Step(transform.position,0,.21f);}
            airborne=false;velocity.y=-2;airTime=0;
            groundTime+=dt;
            if(can)RecordGround(transform.position);
        }else{groundTime=0;airTime+=dt;if(airTime>.09f)airborne=true;}
        // The river mesh is solid and can report grounded under the bridges.
        // Rescue below the banks, but allow the shallow hot spring and low paths.
        submergedTime=transform.position.y<-.74f?submergedTime+dt:0;
        if(transform.position.y < -2.5f || submergedTime>.75f || airTime>2f ||
           (groundTime>.18f && Trapped(transform.position,dir,dt))){
            Rescue();return;
        }
        if(freeView)view?.Place(dt);
        var delta=transform.position-from;delta.y=0;
        float travel=Mathf.Min(delta.magnitude,dt*6);
        bool moving=can&&!airborne&&travel>dt*.15f;
        if(animator){
            animator.SetFloat("Speed",moving?1:0,.055f,dt);
            animator.speed=moving?Mathf.Lerp(.84f,1.23f,run):1;
        }
        landing=Mathf.Max(0,landing-dt);
        blend=Mathf.MoveTowards(blend,moving||airborne||landing>0?1:0,dt*10);
        if(moving){
            if(!walking)phase=Mathf.Floor(phase)+.44f;
            float before=phase;
            phase+=travel/Mathf.Lerp(.91f,1.26f,run);
            if(Mathf.FloorToInt(before)!=Mathf.FloorToInt(phase)){
                var side=(Mathf.FloorToInt(phase)&1)==0?-1:1;
                RVSound.Step(transform.position+transform.forward*.23f,side*.085f,Mathf.Lerp(.29f,.39f,run));
                if(++count%4==0)RVSound.Cue("ACT_CLOTH",.066f);
            }
        }
        if(walking&&!moving&&can&&controller.isGrounded&&run>.5f)RVSound.Cue("ACT_STOP",.14f);
        walking=moving;
    }
    void LateUpdate(){
        if(legs==null||isDancingAndOrbiting||!animator.enabled)return;
        // Fade the stride into a planted stance, not back into a frozen walk pose.
        float stride=Mathf.SmoothStep(0f,1f,blend);
        float spring=Mathf.Sin(Mathf.PI*landing/.165f);
        float tuck=airborne?Mathf.Clamp01(airTime*8):0;
        float cycle=phase*Mathf.PI*2;
        float bob=-.054f-.026f*Mathf.Cos(cycle)-spring*.11f;
        var local=transform.InverseTransformPoint(pelvis.position);
        local.x=Mathf.Clamp(local.x,-.036f,.036f);
        local.y=Mathf.Lerp(Mathf.Clamp(local.y,.84f,.88f),.87f+bob,stride);
        local.z=Mathf.Lerp(Mathf.Clamp(local.z,-.04f,.04f),.01f,stride);
        pelvis.position=transform.TransformPoint(local);
        if(chest)chest.rotation=Quaternion.AngleAxis(blend*(6*run+9*spring+6*tuck),transform.right)*chest.rotation;
        for(int i=0;i<2;i++){
            float u=Mathf.Repeat((phase-i)*.5f,1);
            float stance=Mathf.Lerp(.43f,.285f,run);
            float swing=Mathf.Clamp01((u-stance)/(1-stance));
            float arch=Mathf.Sin(Mathf.PI*swing);
            float reach=stance*Mathf.Lerp(.91f,1.26f,run);
            float z=u<stance?reach*(1-2*u/stance):Mathf.Lerp(-reach,reach,Mathf.SmoothStep(0,1,swing));
            float y=.12f+arch*(.19f+.16f*run);
            float pitch=arch*36-9*Mathf.Sin(2*Mathf.PI*u);
            if(airborne){z=Mathf.Lerp(z,i==0?.25f:-.29f,tuck);y+=tuck*(i==0?.24f:.13f);pitch=22*tuck;}
            if(!airborne){
                z=Mathf.Lerp(.015f,z,stride);
                y=Mathf.Lerp(.12f,y,stride);
                pitch*=stride;
            }
            float width=Mathf.Lerp(.118f,.098f,stride);
            var goal=transform.TransformPoint(i==0?-width:width,0,z);
            goal.y+=y+(airborne?0:Floor(goal));
            legs[i].Plant(goal,transform,1f,pitch);
        }
    }
}
