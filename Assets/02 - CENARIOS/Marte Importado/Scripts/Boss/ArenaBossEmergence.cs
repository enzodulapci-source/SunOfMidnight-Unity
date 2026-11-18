using System.Collections;
using UnityEngine;

/// <summary>Opens the stone gate and walks the arena guardian out once per scene load.</summary>
public sealed class ArenaBossEmergence : MonoBehaviour
{
    public ArenaEntranceCinematic cinematic;
    public Transform player, gate, visual, leftArm, rightArm, leftLeg, rightLeg;
    public ParticleSystem entranceDebris;
    public Collider bodyCollider;
    public Vector3 insidePosition, standingPosition;
    public float gateLift = 13f, openingSeconds = 1.8f, walkSeconds = 4.8f;
    public bool HasEmerged { get; private set; }
    public bool IsEmerging { get; private set; }
    public bool HasStarted { get; private set; }
    [Header("Comportamento apos a entrada")]
    public float detectionRange = 80f, moveSpeed = 3.5f, attackRange = 4.5f;
    public float attackWindup = .9f, attackRecovery = 1.2f, knockbackSpeed = 10f;
    [Header("Alcance e tempo de reação")]
    [Min(1f)] public float attackReachMultiplier=1.25f;
    [Min(1f)] public float windupMultiplier=1.45f;
    [Min(0f)] public float extraPerfectDodgeTime=.08f;
    public float EffectivePerfectDodgeWindow => perfectDodgeWindow+extraPerfectDodgeTime;
    float EffectiveAttackRange => attackRange*attackReachMultiplier;
    [Header("Fluidez e esquiva perfeita")]
    [Min(.02f)] public float strikeSeconds=.16f;
    [Min(.01f)] public float perfectDodgeWindow=.36f;
    [Min(1)] public int perfectDodgesToEmpty=24;
    [Min(.1f)] public float acceleration=7f;
    public int PerfectDodgeCount { get; private set; }
    public int DodgesPerSegment => Mathf.Max(1,Mathf.CeilToInt(perfectDodgesToEmpty/3f));
    public float SegmentRemaining => Mathf.Clamp01(1f-(float)PerfectDodgeCount/(DodgesPerSegment*3));
    public bool SegmentDialoguePending => calming!=null&&!calming.IsPacified&&calming.CalmedStages<3&&PerfectDodgeCount>=(calming.CalmedStages+1)*DodgesPerSegment;
    public bool IsSegmentReadyForDialogue => SegmentDialoguePending&&SegmentFill(displayedSegment,2-calming.CalmedStages)<=.0001f;
    // Consume the right segment completely, then the middle, then the left.
    public float GetSegmentRemaining(int index) => SegmentFill(SegmentRemaining,index);
    static float SegmentFill(float remaining,int index)
    {
        if(index<0||index>2)return 0;
        float fill=remaining*3f-index;
        return fill<.0001f?0:fill>.9999f?1:fill;
    }
    public enum AttackKind { Sweep, Slam, Charge, Spin, Cleave }
    public AttackKind CurrentAttack {get;private set;}
    bool RadialAttack => CurrentAttack==AttackKind.Slam||CurrentAttack==AttackKind.Spin;
    bool LineAttack => CurrentAttack==AttackKind.Charge||CurrentAttack==AttackKind.Cleave;
    float RadialReach => (attackRange+(CurrentAttack==AttackKind.Spin?2f:1.2f))*attackReachMultiplier;
    float LineReach => CurrentAttack==AttackKind.Cleave?8f*attackReachMultiplier:plannedTravel+2.5f;
    float LineHalfWidth => (CurrentAttack==AttackKind.Cleave?1.1f:1.55f)*attackReachMultiplier;
    public string AttackLabel => CurrentAttack==AttackKind.Spin?"GIRO DO GUARDIÃO":CurrentAttack==AttackKind.Cleave?"FENDA DE PEDRA": CurrentAttack==AttackKind.Slam?"IMPACTO NO CHÃO":CurrentAttack==AttackKind.Charge?"INVESTIDA":"VARREDURA";
    public bool IsAngry => calming!=null&&calming.IsAngry;
    public bool IsPacified => calming!=null&&calming.IsPacified;
    public float CurrentWindup => Mathf.Max(.48f,attackWindup*windupMultiplier*(CurrentAttack==AttackKind.Spin?1.4f:CurrentAttack==AttackKind.Cleave?1.3f:CurrentAttack==AttackKind.Slam?1.22f:CurrentAttack==AttackKind.Charge?1.15f:1)*(IsAngry?.94f:1));
    public float CurrentStrikeSeconds => Mathf.Max(.18f,strikeSeconds*(CurrentAttack==AttackKind.Spin?2f:CurrentAttack==AttackKind.Cleave?1.4f:CurrentAttack==AttackKind.Charge?2.5f:CurrentAttack==AttackKind.Slam?1.25f:1));
    public float CurrentRecovery => Mathf.Max(.32f,attackRecovery*(CurrentAttack==AttackKind.Slam?1.15f:CurrentAttack==AttackKind.Sweep?.85f:1)*(IsAngry?.85f:1))+(lastPerfect?.30f:0)+(calming!=null?calming.CalmedStages*.12f:0);
    public float AttackProgress => State==CombatState.Windup?Mathf.Clamp01(combatTime/CurrentWindup):State==CombatState.Striking?1:0;
    public float SecondsUntilImpact => State==CombatState.Windup?Mathf.Max(0,CurrentWindup-combatTime)+CurrentStrikeSeconds:State==CombatState.Striking?Mathf.Max(0,CurrentStrikeSeconds-combatTime):float.PositiveInfinity;
    public bool DodgeCueVisible {get;private set;}
    public bool PerfectDodgeCueVisible => DodgeCueVisible&&SecondsUntilImpact<=Mathf.Max(.01f,EffectivePerfectDodgeWindow-.06f);
    public bool IsDodgeBarDrained => SegmentRemaining<=0&&displayedSegment<=.001f;
    public event System.Action PerfectDodge;
    GuardianCalmingDialogue calming;
    GuardianFightBriefing briefing;
    public bool BriefingOpen => briefing!=null&&briefing.IsOpen;
    readonly float[] attackReadyTimes=new float[5];
    AttackKind previousAttack=AttackKind.Charge;
    Vector3 lastObservedPosition,playerVelocity;
    bool observedPlayer;
    public enum CombatState { Waiting, Chasing, Windup, Recovery, Striking, Repositioning }
    float barVelocity,barTrail=1,trailVelocity;
    [Min(.05f)] public float barSlideSeconds=.24f;
    float chaseSpeed, stridePhase, displayedSegment=1, perfectUntil, impactUntil;
    int rewardedDodge=-1;
    Vector3 attackOrigin,attackForward,repositionDirection;
    Quaternion visualRotationRest;
    float plannedTravel,actualTravel,readyAt,nextChargeAt,repositionTime;
    bool lastPerfect;
    int sweepSerial;float sweepSide=1;
    AttackKind lastAttack=AttackKind.Slam;
    CharacterController playerBody;
    SolPortableDodge playerDodge;
    Transform cachedPlayer;
    ArenaGuardianCombatFX combatFX;
    readonly RaycastHit[] groundHits=new RaycastHit[16];
    LineRenderer attackArc;
    Material attackMaterial;
    Texture2D barGradient,barGlow;
    readonly Color amber=new Color(1,.55f,.12f), cyan=new Color(.35f,1,1);
    public CombatState State { get; private set; }
    public int AttackCount { get; private set; }
    public int HitCount { get; private set; }
    float combatTime, pushTime;
    Vector3 pushDirection;
    Vector3 gateClosed, visualRest;
    Quaternion gateRotation;
    Coroutine entrance;
    float idleTime, bannerUntil;
    bool cached;
    void Awake()
    {
        if(gate!=null){gateClosed=gate.localPosition;gateRotation=gate.localRotation;}
        if(visual!=null){visualRest=visual.localPosition;visualRotationRest=visual.localRotation;visual.gameObject.SetActive(false);}
        if(bodyCollider!=null)bodyCollider.enabled=false;
        calming=GetComponent<GuardianCalmingDialogue>();
        if(calming==null)calming=gameObject.AddComponent<GuardianCalmingDialogue>();
        CreateAttackArc();
        combatFX=gameObject.AddComponent<ArenaGuardianCombatFX>();combatFX.boss=this;
        briefing=GetComponent<GuardianFightBriefing>();if(briefing==null)briefing=gameObject.AddComponent<GuardianFightBriefing>();briefing.Initialize(this);
        cached=true;
    }
    void Update()
    {
        if(!HasStarted){
            bool cinematicReveal=cinematic!=null&&cinematic.IsPlaying&&cinematic.CurrentShot.StartsWith("Boss");
            bool skippedOrFinished=cinematic!=null&&cinematic.HasPlayed&&!cinematic.IsPlaying;
            bool approached=player!=null&&Vector3.Distance(player.position,standingPosition)<70&&(cinematic==null||!cinematic.IsPlaying);
            if(cinematicReveal||skippedOrFinished||approached)TryStartEmergence();
        }
        if(HasEmerged&&visual!=null)UpdateCombat();
        displayedSegment=Mathf.SmoothDamp(displayedSegment,SegmentRemaining,ref barVelocity,barSlideSeconds,Mathf.Infinity,Time.unscaledDeltaTime);
        if(Mathf.Abs(displayedSegment-SegmentRemaining)<.00003f){displayedSegment=SegmentRemaining;barVelocity=0;}
        barTrail=Mathf.SmoothDamp(barTrail,displayedSegment,ref trailVelocity,barSlideSeconds*2.8f,Mathf.Infinity,Time.unscaledDeltaTime);
        if(Mathf.Abs(barTrail-displayedSegment)<.00003f){barTrail=displayedSegment;trailVelocity=0;}
        DodgeCueVisible=HasEmerged&&player!=null&&player.gameObject.activeInHierarchy&&
            !BriefingOpen&&(cinematic==null||!cinematic.IsPlaying)&&(calming==null||(!calming.IsOpen&&!calming.IsPacified))&&
            !SegmentDialoguePending&&SegmentRemaining>0&&(State==CombatState.Windup||State==CombatState.Striking)&&Threatens(player.position);
        UpdateAttackArc();
    }
    bool CombatSuspended => BriefingOpen||player==null||!player.gameObject.activeInHierarchy||(cinematic!=null&&cinematic.IsPlaying)||(calming!=null&&(calming.IsOpen||calming.IsPacified))||SegmentDialoguePending||SegmentRemaining<=0;
    void CachePlayer()
    {
        if(cachedPlayer==player)return;cachedPlayer=player;
        playerBody=player!=null?player.GetComponent<CharacterController>():null;
        playerDodge=player!=null?player.GetComponent<SolPortableDodge>():null;
    }
    void UpdateCombat()
    {
        if(Time.deltaTime<=0)return;CachePlayer();
        if(CombatSuspended){State=CombatState.Waiting;combatTime=pushTime=chaseSpeed=0;RestPose();return;}
        if(pushTime>0){
            if(playerBody!=null&&playerBody.enabled&&(playerDodge==null||!playerDodge.IsInvulnerable))playerBody.Move(pushDirection*knockbackSpeed*Mathf.Min(Time.deltaTime,pushTime));
            pushTime=Mathf.Max(0,pushTime-Time.deltaTime);
        }
        Vector3 delta=player.position-transform.position;delta.y=0;float distance=delta.magnitude;
        Vector3 sample=observedPlayer?(player.position-lastObservedPosition)/Mathf.Max(.001f,Time.deltaTime):Vector3.zero;sample.y=0;playerVelocity=Vector3.Lerp(playerVelocity,Vector3.ClampMagnitude(sample,15),1-Mathf.Exp(-8*Time.deltaTime));lastObservedPosition=player.position;observedPlayer=true;
        if(State==CombatState.Windup){
            combatTime+=Time.deltaTime;chaseSpeed=0;
            float u=Mathf.Clamp01(combatTime/CurrentWindup);
            // Commit early enough for the player to read the complete danger area.
            if(u<.55f&&distance>.01f){transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(delta),Time.deltaTime*115);attackForward=transform.forward;if(CurrentAttack==AttackKind.Charge)PlanCharge(distance);}
            AttackPose(Mathf.SmoothStep(0,1,u),false);
            if(u>=1){combatTime=Mathf.Max(0,combatTime-CurrentWindup);State=CombatState.Striking;}
            return;
        }
        if(State==CombatState.Striking){
            combatTime+=Time.deltaTime;float u=Mathf.Clamp01(combatTime/CurrentStrikeSeconds);
            if(CurrentAttack==AttackKind.Charge){float desired=plannedTravel*Mathf.SmoothStep(0,1,u);float step=Mathf.Max(0,desired-actualTravel);if(step>0){Vector3 before=transform.position;SafeMove(attackForward*step);actualTravel+=Mathf.Max(0,Vector3.Dot(transform.position-before,attackForward));}}
            AttackPose(u,true);
            if(u>=1)ResolveImpact();return;
        }
        if(State==CombatState.Recovery){
            combatTime+=Time.deltaTime;float u=Mathf.Clamp01(combatTime/CurrentRecovery);
            if(lastPerfect)BodyPose(-10*Mathf.Sin(u*Mathf.PI),0,0);else RestBody();float arms=CurrentAttack==AttackKind.Slam?55:30;Pose(leftArm,arms*(1-Mathf.SmoothStep(0,1,u)));Pose(rightArm,arms*(1-Mathf.SmoothStep(0,1,u)));Pose(leftLeg,0);Pose(rightLeg,0);
            if(u>=1){State=CombatState.Repositioning;combatTime=0;repositionTime=CurrentAttack==AttackKind.Slam?.49f:.31f;float side=AttackCount%2==0?1:-1;repositionDirection=CurrentAttack==AttackKind.Slam?-transform.forward*.95f+transform.right*side*.22f:transform.right*side*.9f-transform.forward*.2f;}
            return;
        }
        if(distance>detectionRange||Mathf.Abs(player.position.y-transform.position.y)>6){State=CombatState.Waiting;RestPose();return;}
        if(distance>.01f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(delta),Time.deltaTime*125);
        if(State==CombatState.Repositioning){
            combatTime+=Time.deltaTime;
            Vector3 before=transform.position;SafeMove(repositionDirection.normalized*Mathf.Max(0,moveSpeed)*.8f*Time.deltaTime);WalkPose(Vector3.Distance(before,transform.position));
            if(combatTime>=repositionTime||distance>8){State=CombatState.Waiting;combatTime=0;readyAt=Time.time+.08f;}return;
        }
        if(Time.time>=readyAt&&TryChooseAttack(distance,out AttackKind selected)&&TryStartAttack(selected))return;
        if(distance<=EffectiveAttackRange*.9f){State=CombatState.Waiting;RestPose();return;}
        State=CombatState.Chasing;
        float speed=moveSpeed*(IsAngry?1.12f:1)*(1-(calming!=null?calming.CalmedStages:0)*.04f),stop=EffectiveAttackRange*.88f;
        chaseSpeed=Mathf.MoveTowards(chaseSpeed,Mathf.Min(Mathf.Max(0,speed),Mathf.Sqrt(2*acceleration*Mathf.Max(0,distance-stop))),acceleration*Time.deltaTime);
        float orbit=distance<EffectiveAttackRange+3?.16f*(AttackCount%2==0?1:-1):0;
        Vector3 direction=(delta.normalized+Vector3.Cross(Vector3.up,delta.normalized)*orbit).normalized;
        Vector3 oldPosition=transform.position;MoveWithAvoidance(direction*Mathf.Min(chaseSpeed*Time.deltaTime,Mathf.Max(0,distance-stop)));WalkPose(Vector3.Distance(oldPosition,transform.position));
    }
    bool TryChooseAttack(float distance,out AttackKind selected)
    {
        selected=AttackKind.Sweep;
        if(Blocked(transform.position+Vector3.up*2,player.position+Vector3.up,0))return false;
        float best=float.NegativeInfinity;
        Vector3 toward=player.position-transform.position;toward.y=0;
        float sideSpeed=Mathf.Abs(Vector3.Dot(playerVelocity,transform.right));
        bool behind=toward.sqrMagnitude>.01f&&Vector3.Dot(transform.forward,toward.normalized)<.35f;
        for(int i=0;i<5;i++){
            var kind=(AttackKind)i;if(Time.time<attackReadyTimes[i])continue;
            bool near=distance<=EffectiveAttackRange+.1f;
            if(kind==AttackKind.Charge&&(distance<6*attackReachMultiplier||distance>13*attackReachMultiplier||Time.time<nextChargeAt))continue;
            if(kind==AttackKind.Cleave&&(distance<EffectiveAttackRange*.75f||distance>8*attackReachMultiplier))continue;
            if((kind==AttackKind.Sweep||kind==AttackKind.Slam||kind==AttackKind.Spin)&&!near)continue;
            float score=kind==AttackKind.Sweep?1.1f:kind==AttackKind.Slam?1:kind==AttackKind.Spin?.95f:kind==AttackKind.Cleave?1.15f:1.3f;
            if(kind==lastAttack)score-=1.4f;else if(kind==previousAttack)score-=.45f;
            if(kind==AttackKind.Spin&&(behind||sideSpeed>3))score+=.65f;
            if(kind==AttackKind.Sweep&&sideSpeed>2)score+=.3f;
            if(kind==AttackKind.Charge&&Vector3.Dot(playerVelocity,toward.normalized)>1.5f)score+=.4f;
            score+=.07f*Mathf.Sin((AttackCount+1)*(i+2)*1.7f);
            if(score>best){best=score;selected=kind;}
        }
        return !float.IsNegativeInfinity(best);
    }
    void MoveWithAvoidance(Vector3 step)
    {
        if(SafeMove(step)||step.sqrMagnitude<.000001f)return;
        float preferred=AttackCount%2==0?1:-1;
        for(int i=0;i<4;i++){float angle=(i/2+1)*35*(i%2==0?preferred:-preferred);if(SafeMove(Quaternion.AngleAxis(angle,Vector3.up)*step*.8f))return;}
    }
    public void HoldForBriefing(){State=CombatState.Waiting;combatTime=pushTime=chaseSpeed=0;impactUntil=0;DodgeCueVisible=false;observedPlayer=false;}
    public void ContinueAfterBriefing(){HoldForBriefing();readyAt=Time.time+2.2f;}
    public bool TryStartAttack(AttackKind kind)
    {
        if(!isActiveAndEnabled||!HasEmerged||CombatSuspended||State==CombatState.Windup||State==CombatState.Striking||State==CombatState.Recovery)return false;
        Vector3 delta=player.position-transform.position;delta.y=0;float distance=delta.magnitude;
        if(distance>(kind==AttackKind.Charge?14f*attackReachMultiplier:kind==AttackKind.Cleave?8f*attackReachMultiplier:kind==AttackKind.Spin?(attackRange+2f)*attackReachMultiplier:kind==AttackKind.Slam?(attackRange+1.2f)*attackReachMultiplier:(attackRange+.5f)*attackReachMultiplier))return false;
        if(kind==AttackKind.Sweep)sweepSide=sweepSerial++%2==0?1:-1;
        CurrentAttack=kind;attackOrigin=transform.position;
        if(delta.sqrMagnitude>.01f)transform.rotation=Quaternion.LookRotation(delta);
        attackForward=transform.forward;actualTravel=0;lastPerfect=false;combatTime=chaseSpeed=0;
        if(kind==AttackKind.Charge)PlanCharge(distance);
        State=CombatState.Windup;if(combatFX!=null)combatFX.Prepare(kind);return true;
    }
    void PlanCharge(float distance)
    {
        plannedTravel=Mathf.Clamp(distance-2.3f,2.2f,7.5f*attackReachMultiplier);
        var hits=Physics.SphereCastAll(attackOrigin+Vector3.up*2,1.2f,attackForward,plannedTravel,~0,QueryTriggerInteraction.Ignore);
        foreach(var hit in hits)if(!hit.transform.IsChildOf(transform)&&!hit.transform.IsChildOf(player))plannedTravel=Mathf.Min(plannedTravel,Mathf.Max(0,hit.distance-.12f));
    }
    bool SafeMove(Vector3 step)
    {
        if(step.sqrMagnitude<.0000001f)return false;
        Vector3 next=transform.position+step;
        if(Blocked(transform.position+Vector3.up*2,next+Vector3.up*2,1.2f))return false;
        int count=Physics.RaycastNonAlloc(next+Vector3.up*2,Vector3.down,groundHits,4f,~0,QueryTriggerInteraction.Ignore);
        bool found=false;float level=float.NegativeInfinity;
        for(int i=0;i<count;i++){var hit=groundHits[i];if(hit.transform.IsChildOf(transform)||player!=null&&hit.transform.IsChildOf(player)||hit.normal.y<.7f||Mathf.Abs(hit.point.y+.03f-transform.position.y)>.6f)continue;if(hit.point.y>level){level=hit.point.y;found=true;}}
        if(!found)return false;next.y=Mathf.Lerp(transform.position.y,level+.03f,1-Mathf.Exp(-16*Time.deltaTime));transform.position=next;return true;
    }
    void WalkPose(float travelled)
    {
        stridePhase+=travelled*1.65f;float amplitude=Mathf.Clamp01(travelled/Mathf.Max(.0001f,moveSpeed*Time.deltaTime));float stride=Mathf.Sin(stridePhase)*amplitude;
        visual.localPosition=Vector3.Lerp(visual.localPosition,visualRest+Vector3.up*Mathf.Abs(stride)*.09f,1-Mathf.Exp(-12*Time.deltaTime));
        visual.localRotation=Quaternion.Slerp(visual.localRotation,visualRotationRest*Quaternion.Euler(amplitude*4,0,-stride*2),1-Mathf.Exp(-12*Time.deltaTime));
        Pose(leftArm,stride*20);Pose(rightArm,-stride*20);Pose(leftLeg,-stride*16);Pose(rightLeg,stride*16);
    }
    void AttackPose(float u,bool striking)
    {
        float side=sweepSide;
        if(CurrentAttack==AttackKind.Spin){float spin=striking?Mathf.SmoothStep(0,1,u)*360:-55*u;Pose3(leftArm,-15,0,-80);Pose3(rightArm,-15,0,80);Pose(leftLeg,8);Pose(rightLeg,-8);BodyPose(3,spin,-.15f);}
        else if(CurrentAttack==AttackKind.Cleave){float a=striking?Mathf.Lerp(-160,65,u*u):-160*u;Pose(leftArm,a);Pose(rightArm,a);Pose(leftLeg,-6);Pose(rightLeg,6);BodyPose(striking?18*u:-9*u,0,-.12f);}
        else if(CurrentAttack==AttackKind.Slam){float swing=striking?Mathf.Pow(u,2.5f):u;float angle=striking?Mathf.Lerp(-155,55,swing):-155*u;Pose(leftArm,angle);Pose(rightArm,angle);Pose(leftLeg,0);Pose(rightLeg,0);BodyPose(striking?Mathf.Lerp(-8,14,swing):-8*u,0,striking?-.15f*u:-.28f*u);}
        else if(CurrentAttack==AttackKind.Charge){float arm=striking?Mathf.Lerp(-55,32,u):-55*u;Pose(leftArm,arm);Pose(rightArm,arm);Pose(leftLeg,striking?Mathf.Sin(u*Mathf.PI*3)*16:8*u);Pose(rightLeg,striking?-Mathf.Sin(u*Mathf.PI*3)*16:-8*u);BodyPose(striking?16*(1-u*.4f):16*u,0,-.12f);}
        else{
            float swing=striking?Mathf.SmoothStep(0,1,u):u;var active=side>0?rightArm:leftArm;var other=side>0?leftArm:rightArm;
            Pose3(active,striking?Mathf.Lerp(-35,32,swing):-35*u,striking?Mathf.Lerp(-25,55,swing)*side:-25*u*side,striking?Mathf.Lerp(-82,62,swing)*side:-82*u*side);
            Pose3(other,-12,0,18*side);Pose(leftLeg,0);Pose(rightLeg,0);BodyPose(4,striking?Mathf.Lerp(-22,22,swing)*side:-22*u*side,-.07f);
        }
    }
    void BodyPose(float pitch,float yaw,float drop){visual.localPosition=Vector3.Lerp(visual.localPosition,visualRest+Vector3.up*drop,1-Mathf.Exp(-18*Time.deltaTime));visual.localRotation=Quaternion.Slerp(visual.localRotation,visualRotationRest*Quaternion.Euler(pitch,yaw,0),1-Mathf.Exp(-18*Time.deltaTime));}
    static void Pose3(Transform limb,float x,float y,float z){if(limb!=null)limb.localRotation=Quaternion.Slerp(limb.localRotation,Quaternion.Euler(x,y,z),1-Mathf.Exp(-24*Time.deltaTime));}
    void ResolveImpact()
    {
        AttackCount++;impactUntil=Time.time+.45f;
        bool actualThreat=Threatens(player.position)&&playerBody!=null&&playerBody.enabled;
        bool avoided=playerDodge!=null&&playerDodge.IsDodging&&playerDodge.DodgeAge<=EffectivePerfectDodgeWindow&&playerDodge.DodgeCount!=rewardedDodge&&playerBody!=null&&playerBody.enabled&&(actualThreat||Threatens(playerDodge.DodgeStartPosition));
        bool hit=false;
        if(avoided){rewardedDodge=playerDodge.DodgeCount;PerfectDodgeCount++;perfectUntil=Time.unscaledTime+1f;lastPerfect=true;PerfectDodge?.Invoke();}
        else if(actualThreat&&(playerDodge==null||!playerDodge.IsInvulnerable)){HitCount++;hit=true;Vector3 delta=player.position-transform.position;delta.y=0;pushDirection=delta.sqrMagnitude>.01f?delta.normalized:attackForward;pushTime=CurrentAttack==AttackKind.Slam?.35f:.28f;}
        if(combatFX!=null)combatFX.Impact(CurrentAttack,CurrentAttack==AttackKind.Slam?transform.position:transform.position+attackForward*1.7f,avoided,hit);
        previousAttack=lastAttack;lastAttack=CurrentAttack;attackReadyTimes[(int)CurrentAttack]=Time.time+(CurrentAttack==AttackKind.Spin?4.6f:CurrentAttack==AttackKind.Slam?3.4f:2.35f);if(CurrentAttack==AttackKind.Charge)nextChargeAt=Time.time+3.2f;
        State=CombatState.Recovery;combatTime=0;
    }
    bool Blocked(Vector3 from,Vector3 to,float radius)
    {
        var delta=to-from;if(delta.sqrMagnitude<.000001f)return false;
        var hits=radius>0?Physics.SphereCastAll(from,radius,delta.normalized,delta.magnitude,~0,QueryTriggerInteraction.Ignore):
            Physics.RaycastAll(from,delta.normalized,delta.magnitude,~0,QueryTriggerInteraction.Ignore);
        foreach(var hit in hits)if(!hit.transform.IsChildOf(transform)&&!hit.transform.IsChildOf(player))return true;
        return false;
    }
    void RestPose()
    {
        chaseSpeed=0;RestBody();
        Pose(leftArm,0);Pose(rightArm,0);Pose(leftLeg,0);Pose(rightLeg,0);
    }
    void RestBody(){visual.localRotation=Quaternion.Slerp(visual.localRotation,visualRotationRest,1-Mathf.Exp(-12*Time.deltaTime));visual.localPosition=Vector3.Lerp(visual.localPosition,visualRest+Vector3.up*(Mathf.Sin(Time.time*1.5f)*.045f),1-Mathf.Exp(-12*Time.deltaTime));}
    bool Threatens(Vector3 position)
    {
        Vector3 delta=position-attackOrigin;float height=Mathf.Abs(delta.y);delta.y=0;
        if(height>=3.2f)return false;
        Vector3 from=attackOrigin;
        if(RadialAttack){if(delta.magnitude>RadialReach)return false;}
        else if(LineAttack){float forward=Vector3.Dot(delta,attackForward),side=Mathf.Abs(Vector3.Dot(delta,Vector3.Cross(Vector3.up,attackForward)));float reach=(State==CombatState.Striking?Mathf.Min(plannedTravel,actualTravel):plannedTravel)+2.5f;if(CurrentAttack==AttackKind.Cleave)reach=LineReach;if(forward<0||forward>reach||side>LineHalfWidth)return false;if(CurrentAttack==AttackKind.Charge)from=attackOrigin+attackForward*Mathf.Clamp(forward,0,actualTravel);}
        else if(delta.magnitude>(attackRange+.5f)*attackReachMultiplier||delta.sqrMagnitude>.001f&&Vector3.Dot(attackForward,delta.normalized)<.09f)return false;
        return !Blocked(from+Vector3.up*2,position+Vector3.up,0);
    }
    void CreateAttackArc()
    {
        var go=new GameObject("Aviso do golpe - ambar");go.transform.SetParent(transform,false);
        attackArc=go.AddComponent<LineRenderer>();attackArc.useWorldSpace=true;attackArc.positionCount=41;
        attackArc.widthMultiplier=.07f;attackArc.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        attackArc.receiveShadows=false;
        attackMaterial=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        attackMaterial.SetFloat("_Surface",1);attackMaterial.SetFloat("_ZWrite",0);
        attackMaterial.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        attackMaterial.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        attackMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");attackMaterial.renderQueue=3000;
        attackArc.sharedMaterial=attackMaterial;attackArc.enabled=false;
    }
    void UpdateAttackArc()
    {
        if(attackArc==null)return;
        bool attacking=State==CombatState.Windup||State==CombatState.Striking;
        attackArc.enabled=HasEmerged&&!CombatSuspended&&(attacking||Time.time<impactUntil);
        if(!attackArc.enabled)return;
        Color color=Time.unscaledTime<perfectUntil||PerfectDodgeCueVisible?cyan:CurrentAttack==AttackKind.Slam?new Color(1,.24f,.08f):amber;
        color.a=attacking?.45f+.35f*AttackProgress+.1f*Mathf.Sin(Time.time*(8+AttackProgress*14)):Mathf.Clamp01((impactUntil-Time.time)/.45f);
        attackArc.startColor=attackArc.endColor=color;attackArc.widthMultiplier=State==CombatState.Striking?.14f:.065f+.045f*AttackProgress;
        Vector3 right=Vector3.Cross(Vector3.up,attackForward),origin=attackOrigin+Vector3.up*.09f;
        if(LineAttack){float reach=LineReach;attackArc.loop=true;attackArc.positionCount=4;attackArc.SetPosition(0,origin-right*LineHalfWidth);attackArc.SetPosition(1,origin-right*LineHalfWidth+attackForward*reach);attackArc.SetPosition(2,origin+right*LineHalfWidth+attackForward*reach);attackArc.SetPosition(3,origin+right*LineHalfWidth);}
        else if(RadialAttack){attackArc.loop=true;attackArc.positionCount=64;for(int i=0;i<64;i++){float angle=i*Mathf.PI*2/64;attackArc.SetPosition(i,origin+(right*Mathf.Sin(angle)+attackForward*Mathf.Cos(angle))*RadialReach);}}
        else{attackArc.loop=false;attackArc.positionCount=43;attackArc.SetPosition(0,origin);float half=Mathf.Acos(.09f);for(int i=0;i<=40;i++){float angle=Mathf.Lerp(-half,half,i/40f);attackArc.SetPosition(i+1,origin+(right*Mathf.Sin(angle)+attackForward*Mathf.Cos(angle))*((attackRange+.5f)*attackReachMultiplier));}attackArc.SetPosition(42,origin);}
    }
    public void ResetDodgeBar()
    {
        PerfectDodgeCount=0;perfectUntil=impactUntil=0;readyAt=Time.time+2.6f;
        State=CombatState.Recovery;combatTime=pushTime=chaseSpeed=0;
    }
    public void ContinueAfterDialogue()
    {
        perfectUntil=impactUntil=0;readyAt=Time.time+2.6f;
        State=CombatState.Recovery;combatTime=pushTime=chaseSpeed=0;
    }
    public bool TryStartEmergence()
    {
        if(!isActiveAndEnabled||HasStarted||gate==null||visual==null)return false;
        HasStarted=true;IsEmerging=true;entrance=StartCoroutine(Emerge());return true;
    }
    IEnumerator Emerge()
    {
        transform.position=insidePosition;
        transform.rotation=Quaternion.LookRotation((standingPosition-insidePosition).normalized);
        if(entranceDebris!=null)entranceDebris.Play();
        for(float t=0;t<openingSeconds;t+=Time.deltaTime){
            gate.localPosition=gateClosed+gate.parent.InverseTransformVector(Vector3.up*gateLift)*Mathf.SmoothStep(0,1,t/Mathf.Max(.1f,openingSeconds));
            yield return null;
        }
        gate.localPosition=gateClosed+gate.parent.InverseTransformVector(Vector3.up*gateLift);
        visual.gameObject.SetActive(true);bannerUntil=Time.unscaledTime+walkSeconds+2f;
        for(float t=0;t<walkSeconds;t+=Time.deltaTime){
            float u=Mathf.Clamp01(t/Mathf.Max(.1f,walkSeconds));
            transform.position=Vector3.Lerp(insidePosition,standingPosition,Mathf.SmoothStep(0,1,u));
            float stride=Mathf.Sin(t*5.5f);
            visual.localPosition=visualRest+Vector3.up*(Mathf.Abs(stride)*.13f);
            Pose(leftArm,stride*16);Pose(rightArm,-stride*16);Pose(leftLeg,-stride*13);Pose(rightLeg,stride*13);
            yield return null;
        }
        transform.position=standingPosition;visual.localPosition=visualRest;
        Pose(leftArm,0);Pose(rightArm,0);Pose(leftLeg,0);Pose(rightLeg,0);
        if(bodyCollider!=null)bodyCollider.enabled=true;
        HasEmerged=true;readyAt=Mathf.Max(readyAt,Time.time+1.8f);IsEmerging=false;entrance=null;
    }
    static void Pose(Transform limb,float angle){if(limb!=null)limb.localRotation=Quaternion.Slerp(limb.localRotation,Quaternion.Euler(angle,0,0),1-Mathf.Exp(-24*Time.deltaTime));}
    void OnDisable()
    {
        if(entrance!=null)StopCoroutine(entrance);entrance=null;
        if(!cached)return;
        if(gate!=null){gate.localPosition=gateClosed;gate.localRotation=gateRotation;}
        if(visual!=null){visual.localPosition=visualRest;visual.localRotation=visualRotationRest;visual.gameObject.SetActive(false);}
        if(bodyCollider!=null)bodyCollider.enabled=false;
        HasStarted=HasEmerged=IsEmerging=false;
        State=CombatState.Waiting;combatTime=pushTime=chaseSpeed=0;
        DodgeCueVisible=false;PerfectDodgeCount=0;displayedSegment=barTrail=1;barVelocity=trailVelocity=0;rewardedDodge=-1;perfectUntil=impactUntil=readyAt=nextChargeAt=0;actualTravel=plannedTravel=0;lastPerfect=false;
        if(attackArc!=null)attackArc.enabled=false;
        System.Array.Clear(attackReadyTimes,0,attackReadyTimes.Length);observedPlayer=false;playerVelocity=Vector3.zero;
        if(visual!=null)RestPose();
    }
    void DrawDodgeBar()
    {
        if(!HasEmerged||player==null||(cinematic!=null&&cinematic.IsPlaying)||Vector3.Distance(player.position,transform.position)>detectionRange)return;
        float scale=Mathf.Clamp(Screen.height/810f,.6f,2f),width=Mathf.Min(Screen.width*.84f,1040*scale),gap=12*scale,h=25*scale;
        float x=(Screen.width-width)*.5f,y=Screen.height*.09f;
        Color previous=GUI.color;
        var style=new GUIStyle(GUI.skin.label){font=GuardianUIFonts.BodyStrong,alignment=TextAnchor.MiddleCenter,fontSize=Mathf.RoundToInt(15*scale)};
        style.normal.textColor=Time.unscaledTime<perfectUntil?cyan:amber;
        GUI.Label(new Rect(x,y-25*scale,width,23*scale),(calming!=null&&calming.IsPacified?"GUARDIÃO ACALMADO":calming!=null&&calming.IsAngry?"GUARDIÃO ENFURECIDO":"GUARDIÃO DA ARENA")+"  •  "+(calming!=null?calming.CalmedStages:0)+" / 3",style);
        EnsureBarTextures();
        for(int i=0;i<3;i++){
            float w=(width-2*gap)/3,left=x+i*(w+gap),border=3*scale;
            // Dark red frame and black interior follow the supplied reference.
            GUI.color=new Color(.45f,.005f,.005f,.18f);GUI.DrawTexture(new Rect(left-5*scale,y-5*scale,w+10*scale,h+10*scale),Texture2D.whiteTexture);
            GUI.color=new Color(.28f,.005f,.005f,1);GUI.DrawTexture(new Rect(left,y,w,h),Texture2D.whiteTexture);
            Rect inside=new Rect(left+border,y+border,w-2*border,h-2*border);
            GUI.color=new Color(.018f,.002f,.002f,.98f);GUI.DrawTexture(inside,Texture2D.whiteTexture);
            float fill=SegmentFill(displayedSegment,i),pixels=inside.width*fill;
            float trailPixels=inside.width*SegmentFill(barTrail,i);
            if(trailPixels>pixels){GUI.color=new Color(1,.42f,.15f,.65f);GUI.DrawTexture(new Rect(inside.x+pixels,inside.y,trailPixels-pixels,inside.height),barGradient);}
            if(pixels>0){
                GUI.color=Color.white;GUI.DrawTexture(new Rect(inside.x,inside.y,pixels,inside.height),barGradient);
                GUI.color=new Color(1,.55f,.5f,.42f);GUI.DrawTexture(new Rect(inside.x,inside.y,pixels,scale),Texture2D.whiteTexture);
                GUI.BeginGroup(inside);
                GUI.color=new Color(1,.6f,.53f,.8f);GUI.DrawTexture(new Rect(pixels-12*scale,-3*scale,23*scale,inside.height+6*scale),barGlow);
                GUI.EndGroup();
            }
            if(Time.unscaledTime<perfectUntil&&i==Mathf.Clamp(2-PerfectDodgeCount/DodgesPerSegment,0,2)){
                GUI.color=new Color(1,.65f,.6f,.6f*Mathf.Clamp01(perfectUntil-Time.unscaledTime));
                GUI.DrawTexture(new Rect(left,y,w,2*scale),Texture2D.whiteTexture);
            }
        }
        style.font=GuardianUIFonts.BodyStrong;
        if(State==CombatState.Windup||State==CombatState.Striking){style.fontSize=Mathf.RoundToInt(13*scale);GUI.Label(new Rect(x,y+32*scale,width,26*scale),AttackLabel,style);}
        if(Time.unscaledTime<perfectUntil){style.fontSize=Mathf.RoundToInt(17*scale);GUI.Label(new Rect(x-40*scale,y+37*scale,width+80*scale,35*scale),"ESQUIVA PERFEITA",style);}
        GUI.color=previous;
    }
    void EnsureBarTextures()
    {
        if(barGradient!=null)return;
        barGradient=new Texture2D(1,32,TextureFormat.RGBA32,false){name="Guardian red bar",hideFlags=HideFlags.HideAndDontSave,wrapMode=TextureWrapMode.Clamp};
        for(int y=0;y<32;y++){
            float v=y/31f,light=Mathf.Pow(Mathf.Abs(v-.5f)*2,3);
            Color c=Color.Lerp(new Color(.68f,.005f,.008f),new Color(.24f,.001f,.002f),light);
            if(y>=28)c=Color.Lerp(c,new Color(1,.46f,.4f),.45f);
            barGradient.SetPixel(0,y,c);
        }
        barGradient.Apply();
        barGlow=new Texture2D(32,16,TextureFormat.RGBA32,false){name="Guardian bar tip glow",hideFlags=HideFlags.HideAndDontSave,wrapMode=TextureWrapMode.Clamp};
        for(int y=0;y<16;y++)for(int x=0;x<32;x++){
            float dx=(x-15.5f)/15.5f,dy=(y-7.5f)/7.5f;
            barGlow.SetPixel(x,y,new Color(1,1,1,Mathf.Exp(-dx*dx*9-dy*dy*1.8f)*.75f));
        }
        barGlow.Apply();
    }
    void DrawDodgeCue()
    {
        if(!DodgeCueVisible||calming!=null&&calming.IsOpen)return;
        float scale=Mathf.Clamp(Screen.height/810f,.6f,2f),w=232*scale,h=42*scale;
        float x=(Screen.width-w)*.5f,y=Screen.height-104*scale;
        Color old=GUI.color,color=PerfectDodgeCueVisible?cyan:new Color(1,.78f,.59f);
        GUI.color=new Color(.10f,.075f,.07f,.78f);GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
        var key=new GUIStyle(GUI.skin.label){font=GuardianUIFonts.Body,alignment=TextAnchor.MiddleCenter,fontSize=Mathf.RoundToInt(13*scale)};
        key.normal.textColor=Color.white;
        GUI.color=new Color(1,1,1,.10f);GUI.DrawTexture(new Rect(x+8*scale,y+7*scale,30*scale,27*scale),Texture2D.whiteTexture);GUI.color=Color.white;
        GUI.Label(new Rect(x+8*scale,y+7*scale,30*scale,27*scale),"Q",key);
        var label=new GUIStyle(key){fontSize=Mathf.RoundToInt(14*scale),alignment=TextAnchor.MiddleLeft};label.normal.textColor=color;
        GUI.Label(new Rect(x+48*scale,y+2*scale,w-54*scale,25*scale),PerfectDodgeCueVisible?"ESQUIVE":"PREPARE",label);
        label.fontSize=Mathf.RoundToInt(10*scale);label.normal.textColor=new Color(.85f,.8f,.75f);
        GUI.Label(new Rect(x+48*scale,y+22*scale,w-54*scale,16*scale),"Q / botão direito",label);
        float progress=Mathf.Clamp01(1-SecondsUntilImpact/(CurrentWindup+CurrentStrikeSeconds));
        GUI.color=color;GUI.DrawTexture(new Rect(x,y+h-2*scale,w*progress,2*scale),Texture2D.whiteTexture);GUI.color=old;
    }
    void OnDestroy(){if(attackMaterial!=null)Destroy(attackMaterial);if(barGradient!=null)Destroy(barGradient);if(barGlow!=null)Destroy(barGlow);}
    void OnGUI()
    {
        if(BriefingOpen)return;
        DrawDodgeBar();
        DrawDodgeCue();
        if(calming!=null&&calming.IsOpen)return;
        if(!HasStarted||Time.unscaledTime>bannerUntil||visual==null||!visual.gameObject.activeInHierarchy)return;
        var style=new GUIStyle(GUI.skin.label){font=GuardianUIFonts.Title,fontSize=Mathf.RoundToInt(Screen.height*.035f),alignment=TextAnchor.MiddleCenter};
        style.normal.textColor=new Color(1,.8f,.45f);GUI.Label(new Rect(0,Screen.height*.75f,Screen.width,Screen.height*.07f),"GUARDIÃO DA ARENA",style);
    }
}
