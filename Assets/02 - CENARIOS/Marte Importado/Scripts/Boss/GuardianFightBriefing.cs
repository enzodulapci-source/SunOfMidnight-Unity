using UnityEngine;
using UnityEngine.InputSystem;
using StarterAssets;

/// <summary>Three illustrated encounter instructions, after the cinematic restores its camera.</summary>
[DisallowMultipleComponent]
public sealed class GuardianFightBriefing:MonoBehaviour
{
    public bool IsOpen {get;private set;}
    public bool HasShown {get;private set;}
    public bool CanComplete => IsOpen&&Time.unscaledTime-openedAt>=.8f;
    ArenaBossEmergence boss;
    ArenaEntranceCinematic cinematic;
    SolPortableController movement;
    SolPortableDodge dodge;
    SolPortablePush push;
    SolPortableCamera follow;
    SolPortableInputs input;
    bool movementEnabled,dodgeEnabled,pushEnabled,followEnabled,lookEnabled,inputLocked,cursorVisible;
    CursorLockMode cursorLock;
    float savedScale,openedAt;
    readonly Texture2D[] photos=new Texture2D[3];
    static readonly string[] PhotoNames={"ReadAttack","PerfectDodge","CalmGuardian"};
    static readonly string[] Titles={"LEIA O ATAQUE","ESQUIVE NO AZUL","ACALME O GUARDIÃO"};
    static readonly Color Peach=new Color32(254,200,151,255),Orange=new Color32(250,150,64,255),Cyan=new Color(.35f,1,1);
    public void Initialize(ArenaBossEmergence guardian)
    {
        if(cinematic!=null)cinematic.Completed-=AfterCinematic;
        boss=guardian;cinematic=boss.cinematic;
        if(cinematic!=null)cinematic.Completed+=AfterCinematic;
    }
    void AfterCinematic(){if(!HasShown)TryOpen();}
    void Update()
    {
        var keys=Keyboard.current;var pad=Gamepad.current;
        if(!IsOpen){if(keys!=null&&keys.f1Key.wasPressedThisFrame&&HasShown)TryOpen(true);return;}
        ClearInput();
        if(CanComplete&&((keys!=null&&(keys.enterKey.wasPressedThisFrame||keys.spaceKey.wasPressedThisFrame||keys.escapeKey.wasPressedThisFrame))||(pad!=null&&pad.buttonSouth.wasPressedThisFrame)))Complete();
    }
    public bool TryOpen(bool review=false)
    {
        var dialogue=boss!=null?boss.GetComponent<GuardianCalmingDialogue>():null;
        if(!isActiveAndEnabled||boss==null||boss.player==null||cinematic==null||!cinematic.HasPlayed||cinematic.IsPlaying||IsOpen||HasShown&&!review||dialogue!=null&&(dialogue.IsOpen||dialogue.IsPacified)||boss.SegmentDialoguePending)return false;
        movement=boss.player.GetComponent<SolPortableController>();dodge=boss.player.GetComponent<SolPortableDodge>();push=boss.player.GetComponent<SolPortablePush>();input=boss.player.GetComponent<SolPortableInputs>();follow=cinematic.followCamera;
        if(dodge!=null&&dodge.IsDodging||movement==null||!movement.enabled)return false;
        movementEnabled=movement.enabled;dodgeEnabled=dodge!=null&&dodge.enabled;pushEnabled=push!=null&&push.enabled;followEnabled=follow!=null&&follow.enabled;
        cursorLock=Cursor.lockState;cursorVisible=Cursor.visible;savedScale=Time.timeScale;
        if(input!=null){lookEnabled=input.cursorInputForLook;inputLocked=input.cursorLocked;input.cursorInputForLook=false;input.cursorLocked=false;}
        for(int i=0;i<3;i++)photos[i]=Resources.Load<Texture2D>("GuardianBriefing/"+PhotoNames[i]);
        IsOpen=HasShown=true;openedAt=Time.unscaledTime;
        boss.HoldForBriefing();movement.ResetInteractionLocomotion();movement.enabled=false;
        if(dodge!=null)dodge.enabled=false;if(push!=null)push.enabled=false;if(follow!=null)follow.enabled=false;
        ClearInput();Cursor.lockState=CursorLockMode.None;Cursor.visible=true;Time.timeScale=0;
        return true;
    }
    public bool Complete(){if(!CanComplete)return false;Restore();return true;}
    void ClearInput(){if(input!=null){input.move=input.look=Vector2.zero;input.jump=input.sprint=false;}}
    void Restore()
    {
        if(!IsOpen)return;IsOpen=false;Time.timeScale=savedScale;ClearInput();
        if(input!=null){input.cursorInputForLook=lookEnabled;input.cursorLocked=inputLocked;}
        if(movement!=null){movement.ResumeAfterDodge();movement.enabled=movementEnabled;}
        if(dodge!=null)dodge.enabled=dodgeEnabled;if(push!=null)push.enabled=pushEnabled;if(follow!=null)follow.enabled=followEnabled;
        Cursor.lockState=cursorLock;Cursor.visible=cursorVisible;if(boss!=null)boss.ContinueAfterBriefing();
    }
    void OnDisable(){Restore();}
    void OnDestroy(){if(cinematic!=null)cinematic.Completed-=AfterCinematic;}
    GUIStyle Label(Font font,int size,Color color,TextAnchor alignment=TextAnchor.UpperLeft)
    {
        var style=new GUIStyle(GUI.skin.label){font=font,fontSize=size,wordWrap=true,alignment=alignment,padding=new RectOffset(0,0,0,0)};style.normal.textColor=color;return style;
    }
    void Paint(Rect rect,Color color){GUI.color=color;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=Color.white;}
    void OnGUI()
    {
        if(!IsOpen)return;
        int oldDepth=GUI.depth;var oldColor=GUI.color;var oldBackground=GUI.backgroundColor;var oldMatrix=GUI.matrix;bool oldEnabled=GUI.enabled;
        GUI.depth=-1000;
        float scale=Mathf.Min(Screen.width/1280f,Screen.height/760f);
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*scale)*.5f,(Screen.height-760*scale)*.5f,0),Quaternion.identity,new Vector3(scale,scale,1));
        Paint(new Rect(-Screen.width/scale,-Screen.height/scale,Screen.width/scale*3,Screen.height/scale*3),new Color(.045f,.035f,.03f,.98f));
        GUI.Label(new Rect(64,38,1152,20),"ANTES DO CONFRONTO  /  ARENA DE MARTE",Label(GuardianUIFonts.BodyStrong,12,Peach));
        GUI.Label(new Rect(64,64,1152,72),"ACALME O GUARDIÃO",Label(GuardianUIFonts.Title,46,Color.white));
        GUI.Label(new Rect(66,139,1148,24),"Observe os sinais. Encontre o momento. Escolha suas palavras.",Label(GuardianUIFonts.Body,21,new Color(.72f,.68f,.64f)));
        const float gap=20,w=370.6667f;
        for(int i=0;i<3;i++){
            float x=64+i*(w+gap),slide=(1-Mathf.SmoothStep(0,1,Mathf.Clamp01((Time.unscaledTime-openedAt-i*.08f)/.45f)))*18;
            float y=195+slide;Paint(new Rect(x,y,w,397),new Color(.105f,.083f,.072f));
            Rect picture=new Rect(x+1,y+1,w-2,213);Paint(picture,Color.black);
            if(photos[i]!=null){GUI.color=Color.white;GUI.DrawTexture(picture,photos[i],ScaleMode.ScaleToFit);}
            Paint(new Rect(x,y+212,w,3),i==1?Cyan:Orange);
            GUI.Label(new Rect(x+20,y+229,w-40,24),"0"+(i+1)+"  /  "+Titles[i],Label(GuardianUIFonts.BodyStrong,17,i==1?Cyan:Peach));
            string copy=i==0?"O chão mostra a área do golpe. Saia do círculo ou da linha e espere o sinal azul.":i==1?"Use Q ou o botão direito no sinal azul. Evitar um golpe de verdade reduz a barra; esquivar longe do ataque não conta.":"Cada segmento vazio abre um diálogo. Acerte três respostas para acalmá-lo. Uma resposta errada recarrega toda a barra.";
            GUI.Label(new Rect(x+20,y+263,w-40,106),copy,Label(GuardianUIFonts.Body,21,new Color(.91f,.88f,.84f)));
            if(i==1){
                float bw=(w-48)/3;
                for(int j=0;j<3;j++){Rect segment=new Rect(x+20+j*(bw+4),y+373,bw,6);Paint(segment,new Color(.2f,.06f,.045f));float amount=j==2?1-Mathf.PingPong((Time.unscaledTime-openedAt)*.2f,1):1;Paint(new Rect(segment.x,segment.y,segment.width*amount,segment.height),new Color(.75f,.08f,.035f));}
            }
        }
        string pacing=boss.DodgesPerSegment+" esquivas perfeitas por segmento  ·  direita → centro → esquerda";
        GUI.Label(new Rect(64,610,1152,25),pacing,Label(GuardianUIFonts.Body,15,Peach,TextAnchor.MiddleCenter));
        GUI.Label(new Rect(64,698,650,25),"F1 · Rever as instruções durante a luta",Label(GuardianUIFonts.Body,14,new Color(.66f,.62f,.59f)));
        Rect ready=new Rect(856,677,360,49);Paint(ready,CanComplete?Orange:new Color(.3f,.24f,.2f));
        var button=Label(GuardianUIFonts.BodyStrong,17,new Color(.12f,.075f,.055f),TextAnchor.MiddleCenter);
        button.normal.background=Texture2D.whiteTexture;button.hover.background=Texture2D.whiteTexture;button.hover.textColor=button.normal.textColor;
        GUI.enabled=oldEnabled&&CanComplete;GUI.backgroundColor=Orange;
        if(GUI.Button(ready,"ESTOU PRONTO  ·  ENTER",button))Complete();
        GUI.backgroundColor=oldBackground;GUI.enabled=oldEnabled;GUI.matrix=oldMatrix;GUI.color=oldColor;GUI.depth=oldDepth;
    }
}
