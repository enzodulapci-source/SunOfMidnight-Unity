using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using StarterAssets;

public sealed class SolPortableDodge : MonoBehaviour
{
    public float duration=.32f,speed=9,cooldown=1.3f;
    [Header("Animacao do personagem")]
    public AnimationClip dodgeAnimation;
    public string animationState="Base Layer.Esquiva";
    public string locomotionState="Base Layer.Idle Walk Run Blend";
    public bool IsDodging {get;private set;}
    public bool IsInvulnerable => IsDodging||Time.time<safeUntil;
    public float CooldownRemaining => Mathf.Max(0,readyAt-Time.time);
    public int DodgeCount {get;private set;}
    public bool AnimationAvailable => animator!=null&&animator.enabled&&dodgeAnimation!=null&&animator.HasState(0,Animator.StringToHash(animationState));
    public string LastEntryState {get;private set;}
    public string LastExitState {get;private set;}
    const float EntrySeconds=.07f, EntryEnd=.18f;
    float readyAt,safeUntil;
    SolPortableController movement;
    CharacterController controller;
    SolPortableInputs inputs;
    Animator animator;
    bool movementWasEnabled,animated,cancelling;
    bool Moving => inputs!=null&&inputs.move.sqrMagnitude>.0001f;
    void Awake(){movement=GetComponent<SolPortableController>();controller=GetComponent<CharacterController>();inputs=GetComponent<SolPortableInputs>();animator=GetComponent<Animator>();}
    void Update()
    {
        if(Time.timeScale<=0)return;
        bool key=Keyboard.current!=null&&Keyboard.current.qKey.wasPressedThisFrame;
        bool mouse=Mouse.current!=null&&Mouse.current.rightButton.wasPressedThisFrame;
        if(!key&&!mouse)return;
        var direction=inputs!=null?inputs.move:Vector2.zero;var camera=Camera.main;
        Vector3 forward=camera!=null?camera.transform.forward:transform.forward,right=camera!=null?camera.transform.right:transform.right;
        forward.y=right.y=0;Vector3 delta=forward.normalized*direction.y+right.normalized*direction.x;
        TryDodge(delta.sqrMagnitude>.05f?delta:transform.forward);
    }
    public bool TryDodge(Vector3 direction)
    {
        if(!isActiveAndEnabled||IsDodging||Time.time<readyAt||Time.timeScale<=0||movement==null||!movement.enabled||controller==null||!controller.enabled||!movement.Grounded)return false;
        direction.y=0;if(direction.sqrMagnitude<.01f)direction=transform.forward;
        StartCoroutine(Dash(direction.normalized));return true;
    }
    bool HasState(string state)=>animator!=null&&animator.enabled&&animator.HasState(0,Animator.StringToHash(state));
    void PlayCore(float seconds,float entryTime)
    {
        animator.SetFloat("DodgeSpeed",dodgeAnimation.length*(1-EntryEnd)/Mathf.Max(.02f,seconds-entryTime));
        animator.CrossFadeInFixedTime(Animator.StringToHash(animationState),.025f,0,dodgeAnimation.length*EntryEnd);
    }
    IEnumerator Dash(Vector3 direction)
    {
        IsDodging=true;DodgeCount++;readyAt=Time.time+cooldown;movementWasEnabled=movement.enabled;movement.enabled=false;
        if(inputs!=null)inputs.jump=false;
        float seconds=Mathf.Max(.05f,duration),entryTime=Mathf.Min(EntrySeconds,seconds*.25f);
        animated=AnimationAvailable;
        bool entering=false;
        LastEntryState=Moving?"Base Layer.Esquiva entrada caminhada":"Base Layer.Esquiva entrada parado";
        LastExitState=null;
        if(animated){
            animator.SetBool("Jump",false);animator.SetBool("FreeFall",false);
            entering=HasState(LastEntryState);
            if(entering)animator.CrossFadeInFixedTime(Animator.StringToHash(LastEntryState),.025f,0);
            else {animator.SetFloat("DodgeSpeed",dodgeAnimation.length/seconds);animator.CrossFadeInFixedTime(Animator.StringToHash(animationState),.035f,0,0);}
        }
        Quaternion initialRotation=transform.rotation,targetRotation=Quaternion.LookRotation(direction);
        var follow=Camera.main!=null?Camera.main.GetComponent<SolPortableCamera>():null;
        bool rotate=follow==null||follow.currentMode!=SolPortableCamera.CameraMode.FirstPerson;
        float elapsed=0;
        try{
            while(elapsed<seconds){
                float dt=Mathf.Min(Time.deltaTime,Mathf.Max(0,seconds-elapsed));
                if(dt>0){
                    var next=transform.position+direction*speed*dt;
                    if(!Physics.Raycast(next+Vector3.up*.65f,Vector3.down,1.4f,movement.GroundLayers,QueryTriggerInteraction.Ignore))break;
                    if(rotate)transform.rotation=Quaternion.Slerp(initialRotation,targetRotation,Mathf.Clamp01(elapsed/Mathf.Max(.05f,seconds*.3f)));
                    controller.Move((direction*speed+Vector3.down*.8f)*dt);elapsed+=dt;
                    if(entering&&elapsed>=entryTime){PlayCore(seconds,entryTime);entering=false;}
                }
                yield return null;
            }
        }
        finally{Finish();}
    }
    void Finish()
    {
        if(!IsDodging)return;IsDodging=false;safeUntil=Time.time+.08f;
        if(movement!=null){movement.ResumeAfterDodge();movement.enabled=movementWasEnabled;}
        LastExitState=Moving?"Base Layer.Esquiva saida caminhada":"Base Layer.Esquiva saida parado";
        if(animated&&animator!=null&&animator.enabled){
            if(!cancelling&&HasState(LastExitState))animator.CrossFadeInFixedTime(Animator.StringToHash(LastExitState),.035f,0);
            else if(HasState(locomotionState))animator.CrossFadeInFixedTime(Animator.StringToHash(locomotionState),.07f,0);
        }
        animated=false;
    }
    void OnDisable(){cancelling=true;StopAllCoroutines();Finish();cancelling=false;}
}

