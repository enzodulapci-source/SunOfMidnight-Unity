using UnityEngine;
using UnityEngine.InputSystem;
using StarterAssets;

/// <summary>Three successful conversations calm the guardian. Mistakes retry the current stage.</summary>
public sealed class GuardianCalmingDialogue : MonoBehaviour
{
    [System.Serializable]
    public class Stage
    {
        [TextArea] public string line;
        public string[] choices;
        [Range(0,2)] public int correctChoice;
        [TextArea] public string success;
    }
    public Stage[] stages = new Stage[] {
        new Stage {line="Vocês sempre chegam para tomar o que eu protejo! Por que eu deveria ouvir você?",choices=new[]{"Saia da frente. Eu não tenho tempo para isso.","Não vim tomar nada. Quero entender o que você protege.","Você nem consegue me acertar."},correctChoice=1,success="Você... quer ouvir? Há muito tempo ninguém me pergunta isso."},
        new Stage {line="Eu falhei uma vez. Se eu baixar a guarda, tudo pode acontecer de novo.",choices=new[]{"Você não precisa carregar esse medo sozinho. Podemos proteger este lugar juntos.","Então continue atacando até cansar.","O passado não importa. Esqueça isso."},correctChoice=0,success="Talvez proteger não signifique enfrentar todos sozinho..."},
        new Stage {line="E se eu confiar em você... como sei que não vai me trair?",choices=new[]{"Porque você não tem outra escolha.","Se me atacar outra vez, vai se arrepender.","Não precisa confiar de uma vez. Deixe que minhas ações mostrem quem eu sou."},correctChoice=2,success="Eu vou tentar. A arena não precisa de mais violência. Você pode passar."}
    };
    public int CalmedStages { get; private set; }
    public bool IsOpen { get; private set; }
    public bool IsPacified { get; private set; }
    public bool IsAngry { get; private set; }
    public bool AwaitingChoice => IsOpen&&!showingResponse;
    ArenaBossEmergence boss;
    SolPortableController movement;
    SolPortableDodge dodge;
    SolPortablePush push;
    SolPortableCamera cameraControl;
    SolPortableInputs input;
    bool movementEnabled,dodgeEnabled,pushEnabled,cameraEnabled,cursorVisible,ownsControls;
    CursorLockMode cursorLock;
    bool inputCursorLocked,inputLookEnabled;
    bool showingResponse;
    string response;
    float responseUntil;
    void Awake(){boss=GetComponent<ArenaBossEmergence>();}
    void Update()
    {
        if(boss==null||!boss.HasEmerged||boss.BriefingOpen)return;
        if(!IsOpen&&!IsPacified&&boss.IsSegmentReadyForDialogue&&
            (boss.cinematic==null||!boss.cinematic.IsPlaying)){
            var currentDodge=boss.player!=null?boss.player.GetComponent<SolPortableDodge>():null;
            if(currentDodge==null||!currentDodge.IsDodging)Open();
        }
        if(!IsOpen)return;
        if(showingResponse){if(Time.unscaledTime>=responseUntil)Close();return;}
        var keys=Keyboard.current;
        if(keys!=null){if(keys.digit1Key.wasPressedThisFrame||keys.numpad1Key.wasPressedThisFrame)Choose(0);
            else if(keys.digit2Key.wasPressedThisFrame||keys.numpad2Key.wasPressedThisFrame)Choose(1);
            else if(keys.digit3Key.wasPressedThisFrame||keys.numpad3Key.wasPressedThisFrame)Choose(2);}
    }
    void Open()
    {
        if(boss.player==null||stages==null||stages.Length<3)return;
        IsOpen=true;showingResponse=false;
        movement=boss.player.GetComponent<SolPortableController>();dodge=boss.player.GetComponent<SolPortableDodge>();push=boss.player.GetComponent<SolPortablePush>();input=boss.player.GetComponent<SolPortableInputs>();
        cameraControl=boss.cinematic!=null?boss.cinematic.followCamera:(Camera.main!=null?Camera.main.GetComponent<SolPortableCamera>():null);
        movementEnabled=movement!=null&&movement.enabled;dodgeEnabled=dodge!=null&&dodge.enabled;pushEnabled=push!=null&&push.enabled;cameraEnabled=cameraControl!=null&&cameraControl.enabled;
        cursorLock=Cursor.lockState;cursorVisible=Cursor.visible;ownsControls=true;
        if(dodge!=null)dodge.enabled=false;
        if(movement!=null){movement.ResetInteractionLocomotion();movement.enabled=false;}
        if(push!=null)push.enabled=false;
        if(cameraControl!=null)cameraControl.enabled=false;
        if(input!=null){inputCursorLocked=input.cursorLocked;inputLookEnabled=input.cursorInputForLook;input.cursorLocked=false;input.cursorInputForLook=false;}
        ClearInput();Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
    }
    /// <summary>Returns false for invalid/repeated input; only one choice resolves a conversation.</summary>
    public bool Choose(int choice)
    {
        if(!AwaitingChoice||choice<0||choice>=stages[CalmedStages].choices.Length)return false;
        Stage stage=stages[CalmedStages];showingResponse=true;
        if(choice==stage.correctChoice){CalmedStages++;IsAngry=false;IsPacified=CalmedStages>=3;response=stage.success;}
        else {IsAngry=true;CalmedStages=0;response="Você também não me entende! Não se aproxime!";boss.ResetDodgeBar();}
        if(!IsPacified)boss.ContinueAfterDialogue();
        responseUntil=Time.unscaledTime+2.2f;
        return true;
    }
    void ClearInput(){if(input!=null){input.move=input.look=Vector2.zero;input.jump=input.sprint=false;}}
    void Close(){IsOpen=false;showingResponse=false;RestoreControls();}
    void RestoreControls()
    {
        if(!ownsControls)return;ownsControls=false;ClearInput();
        if(movement!=null){movement.ResumeAfterDodge();movement.enabled=movementEnabled;}
        if(dodge!=null)dodge.enabled=dodgeEnabled;
        if(push!=null)push.enabled=pushEnabled;
        if(cameraControl!=null)cameraControl.enabled=cameraEnabled;
        if(input!=null){input.cursorLocked=inputCursorLocked;input.cursorInputForLook=inputLookEnabled;}
        Cursor.lockState=cursorLock;Cursor.visible=cursorVisible;
    }
    void OnDisable(){Close();}
    void OnGUI()
    {
        if(!IsOpen)return;
        float scale=Mathf.Clamp(Mathf.Min(Screen.width/1000f,Screen.height/700f),.45f,2f);
        float w=Mathf.Min(Screen.width-24,850*scale),h=320*scale,x=(Screen.width-w)*.5f,y=Screen.height-h-24*scale;
        Color old=GUI.color;GUI.color=new Color(.045f,.03f,.02f,.97f);GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
        GUI.color=IsAngry?new Color(1,.32f,.15f):new Color(1,.65f,.28f);GUI.DrawTexture(new Rect(x,y,w,3*scale),Texture2D.whiteTexture);GUI.color=Color.white;
        var title=new GUIStyle(GUI.skin.label){font=GuardianUIFonts.Title,fontSize=Mathf.RoundToInt(23*scale),fontStyle=FontStyle.Normal};title.normal.textColor=new Color(1,.7f,.36f);
        var text=new GUIStyle(GUI.skin.label){font=GuardianUIFonts.Body,fontSize=Mathf.RoundToInt(21*scale),wordWrap=true};text.normal.textColor=new Color(.96f,.91f,.83f);
        GUI.Label(new Rect(x+22*scale,y+15*scale,w-160*scale,34*scale),"GUARDIÃO DA ARENA",title);
        var progress=new GUIStyle(text){font=GuardianUIFonts.BodyStrong,fontSize=Mathf.RoundToInt(13*scale),alignment=TextAnchor.MiddleRight};
        GUI.Label(new Rect(x+w-126*scale,y+15*scale,104*scale,34*scale),CalmedStages+" / 3 etapas",progress);
        GUI.Label(new Rect(x+22*scale,y+55*scale,w-44*scale,85*scale),showingResponse?response:stages[CalmedStages].line,text);
        if(!showingResponse){var button=new GUIStyle(GUI.skin.button){font=GuardianUIFonts.Body,fontSize=Mathf.RoundToInt(19*scale),wordWrap=true,alignment=TextAnchor.MiddleLeft,padding=new RectOffset(12,12,5,5)};
            for(int i=0;i<stages[CalmedStages].choices.Length;i++)if(GUI.Button(new Rect(x+22*scale,y+(145+i*51)*scale,w-44*scale,45*scale),(i+1)+". "+stages[CalmedStages].choices[i],button)){Choose(i);break;}}
        GUI.color=old;
    }
}
