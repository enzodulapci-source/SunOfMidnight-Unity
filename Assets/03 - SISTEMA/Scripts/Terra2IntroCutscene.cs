using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using StarterAssets;

public sealed class Terra2IntroCutscene : MonoBehaviour
{
    static Terra2IntroCutscene instance;
    public static bool IsActive => instance != null && instance.running;
    public bool Completed { get; private set; }
    public bool WasSkipped { get; private set; }
    public int CurrentShot { get; private set; } = -1;
    public float Duration => 20f;
    bool running, captured, skip;
    Camera cam; ThirdPersonController player; StarterAssetsInputs inputs;
    Vector3 oldPosition; Quaternion oldRotation;
    float oldFov, oldTimeScale;
    bool oldPlayerEnabled, oldLook, oldLocked, oldCursorVisible;
    CursorLockMode oldCursorMode;
    readonly Dictionary<Behaviour,bool> behaviours = new Dictionary<Behaviour,bool>();
    readonly Dictionary<Canvas,bool> canvases = new Dictionary<Canvas,bool>();
    GameObject ui, cinema, objective; Image fade; Text heading, caption;
    struct Shot { public Vector3 position,target; public string title,text; public float duration; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatic(){instance=null;SceneManager.sceneLoaded-=Loaded;}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot(){SceneManager.sceneLoaded+=Loaded;}
    static void Loaded(Scene scene,LoadSceneMode mode)
    {
        if(Application.isPlaying&&mode==LoadSceneMode.Single&&scene.name=="FaseTerra2")
            new GameObject("Terra / introdução dos objetivos").AddComponent<Terra2IntroCutscene>();
    }
    void Awake(){instance=this;running=true;}
    IEnumerator Start()
    {
        yield return null;yield return new WaitForEndOfFrame();
        cam=Camera.main;player=FindFirstObjectByType<ThirdPersonController>();
        if(cam==null||player==null){running=false;Debug.LogWarning("Introdução Terra: câmera ou jogador ausente.");yield break;}
        Capture();BuildUI();var shots=BuildShots();fade.color=Color.black;
        for(int i=0;i<shots.Length&&!skip;i++)
        {
            CurrentShot=i;var shot=shots[i];
            if(i>0)yield return Fade(0,1,.18f);
            heading.text=shot.title;caption.text=shot.text;
            cam.transform.SetPositionAndRotation(shot.position,Quaternion.LookRotation(shot.target-shot.position));cam.fieldOfView=i==0?58:52;
            yield return Fade(1,0,.3f);
            float elapsed=0;
            while(elapsed<shot.duration-.48f&&!skip)
            {
                elapsed+=Time.unscaledDeltaTime;float t=Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/(shot.duration-.48f)));
                cam.transform.position=shot.position+(shot.target-shot.position).normalized*t*(i==0?3:.8f);cam.transform.LookAt(shot.target);yield return null;
            }
        }
        WasSkipped=skip;yield return Fade(fade.color.a,1,.2f);Restore();
        cinema.SetActive(false);objective.SetActive(true);Completed=true;CurrentShot=-1;
        yield return Fade(1,0,.3f);yield return new WaitForSecondsRealtime(4);
        if(ui!=null)Destroy(ui);
    }
    void Update(){if(running&&Keyboard.current!=null&&Keyboard.current.spaceKey.wasPressedThisFrame)RequestSkip();}
    public void RequestSkip(){if(running&&captured)skip=true;}
    void Capture()
    {
        oldPosition=cam.transform.position;oldRotation=cam.transform.rotation;oldFov=cam.fieldOfView;oldTimeScale=Time.timeScale;
        oldCursorMode=Cursor.lockState;oldCursorVisible=Cursor.visible;oldPlayerEnabled=player.enabled;player.enabled=false;
        inputs=player.GetComponent<StarterAssetsInputs>();
        if(inputs!=null){oldLook=inputs.cursorInputForLook;oldLocked=inputs.cursorLocked;inputs.cursorInputForLook=false;inputs.cursorLocked=false;ClearInput();}
        foreach(var b in cam.GetComponents<Behaviour>())if(b is SimpleFollowCamera||b is Terra2CameraCollision||b.GetType().Name=="CinemachineBrain"){behaviours[b]=b.enabled;b.enabled=false;}
        foreach(var b in player.GetComponentsInChildren<PlayerInput>()){behaviours[b]=b.enabled;b.enabled=false;}
        foreach(var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))if(c.gameObject.scene==gameObject.scene&&c.renderMode!=RenderMode.WorldSpace){canvases[c]=c.enabled;c.enabled=false;}
        Time.timeScale=0;Cursor.lockState=CursorLockMode.None;Cursor.visible=false;captured=true;
    }
    void ClearInput(){if(inputs!=null){inputs.MoveInput(Vector2.zero);inputs.LookInput(Vector2.zero);inputs.jump=false;}}
    void Restore()
    {
        running=false;if(!captured)return;captured=false;
        if(cam!=null){cam.transform.SetPositionAndRotation(oldPosition,oldRotation);cam.fieldOfView=oldFov;}
        foreach(var pair in behaviours)if(pair.Key!=null)pair.Key.enabled=pair.Value;
        foreach(var pair in canvases)if(pair.Key!=null)pair.Key.enabled=pair.Value;
        if(inputs!=null){inputs.cursorInputForLook=oldLook;inputs.cursorLocked=oldLocked;ClearInput();}
        if(player!=null)player.enabled=oldPlayerEnabled;
        Time.timeScale=oldTimeScale;Cursor.lockState=oldCursorMode;Cursor.visible=oldCursorVisible;
    }
    Shot[] BuildShots()
    {
        var puzzle=FindFirstObjectByType<Terra2MoleculePuzzle>();var field=FindFirstObjectByType<Terra2NeutralizationField>();var purifier=FindFirstObjectByType<Terra2Purifier>();Portal portal=null;
        foreach(var p in FindObjectsByType<Portal>(FindObjectsSortMode.None))if(p.nomeDaCena=="Lobby"&&p.exigirTeclaE){portal=p;break;}
        Vector3 start=player.transform.position;
        Vector3 a=puzzle!=null?puzzle.transform.position:start+Vector3.forward*10;
        Vector3 b=field!=null?(field.fieldCenter!=null?field.fieldCenter.position:field.transform.position):a;
        Vector3 c=purifier!=null?purifier.transform.position:b;Vector3 d=portal!=null?portal.transform.position:c;
        var bounds=new Bounds(start,Vector3.zero);bounds.Encapsulate(a);bounds.Encapsulate(b);bounds.Encapsulate(c);bounds.Encapsulate(d);
        var front=cam.transform.position-start;front.y=0;front=front.sqrMagnitude>.01f?front.normalized:Vector3.back;
        float span=Mathf.Max(bounds.size.x,bounds.size.z,25);
        return new[]{
            Make(bounds.center,front,span*1.05f,span*.7f,"TERRA / RESTAURE O EQUILÍBRIO","A Terra está contaminada. Siga o percurso e descubra como purificar este mundo.",3.5f),
            Make(a+Vector3.up*1.5f,front,9,5,"01 / PUZZLE DAS MOLÉCULAS","Analise as moléculas. Elimine as corrompidas e conecte as preservadas aos filtros.",4.5f),
            Make(b+Vector3.up,front,13,8,"02 / CAMPO DE NEUTRALIZAÇÃO","Atraia os inimigos ao campo eletrificado. Use Q para esquivar dos choques.",4),
            Make(c+Vector3.up*1.5f,front,8,4,"03 / ATIVE O PURIFICADOR","Depois de neutralizar os inimigos, aproxime-se do purificador e pressione E.",4),
            Make(d,Vector3.right,15,6,"04 / SIGA ATÉ O TEMPLO","Conclua o percurso até o templo. No portal final, pressione E para voltar ao Lobby.",4)};
    }
    static Shot Make(Vector3 target,Vector3 front,float distance,float height,string title,string text,float duration)
    {return new Shot{target=target,position=target+front*distance+Vector3.up*height,title=title,text=text,duration=duration};}
    IEnumerator Fade(float from,float to,float duration)
    {float t=0;while(t<duration){t+=Time.unscaledDeltaTime;if(fade!=null)fade.color=new Color(0,0,0,Mathf.Lerp(from,to,Mathf.Clamp01(t/duration)));yield return null;}}
    void BuildUI()
    {
        ui=new GameObject("Terra / apresentação cinematográfica",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));ui.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;ui.GetComponent<Canvas>().sortingOrder=300;
        var s=ui.GetComponent<CanvasScaler>();s.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;s.referenceResolution=new Vector2(1600,900);s.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        cinema=Container("Legendas e faixas",ui.transform);Panel("Faixa superior",cinema.transform,1,70,Color.black);Panel("Fundo das legendas",cinema.transform,0,185,new Color(0,0,0,.86f));
        heading=Label("Objetivo",cinema.transform,new Vector2(0,135),new Vector2(1400,52),28);heading.color=new Color(.65f,.9f,1);
        caption=Label("Instrução",cinema.transform,new Vector2(0,72),new Vector2(1400,100),24);
        var hint=Label("Pular",cinema.transform,Vector2.zero,new Vector2(420,50),18);hint.text="ESPAÇO / PULAR INTRODUÇÃO";hint.alignment=TextAnchor.MiddleRight;hint.rectTransform.anchorMin=hint.rectTransform.anchorMax=new Vector2(1,1);hint.rectTransform.pivot=new Vector2(1,1);hint.rectTransform.anchoredPosition=new Vector2(-40,-10);
        objective=Container("Primeiro objetivo",ui.transform);Panel("Aviso",objective.transform,0,145,new Color(.02f,.04f,.08f,.9f));
        Label("Primeiro objetivo / título",objective.transform,new Vector2(0,105),new Vector2(1350,52),26).text="PRIMEIRO OBJETIVO / PUZZLE DAS MOLÉCULAS";
        Label("Primeiro objetivo / instrução",objective.transform,new Vector2(0,48),new Vector2(1350,65),23).text="Procure o separador de moléculas e pressione E para iniciar a análise.";objective.SetActive(false);
        var fadeGO=new GameObject("Transição",typeof(RectTransform),typeof(Image));fadeGO.transform.SetParent(ui.transform,false);fade=fadeGO.GetComponent<Image>();fade.raycastTarget=false;fade.rectTransform.anchorMin=Vector2.zero;fade.rectTransform.anchorMax=Vector2.one;fade.rectTransform.offsetMin=Vector2.zero;fade.rectTransform.offsetMax=Vector2.zero;AccessibleTextSize.Refresh();
    }
    static GameObject Container(string name,Transform parent)
    {var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);var r=go.GetComponent<RectTransform>();r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.sizeDelta=Vector2.zero;return go;}
    static void Panel(string name,Transform parent,float anchor,float height,Color color)
    {var go=new GameObject(name,typeof(RectTransform),typeof(Image));go.transform.SetParent(parent,false);var r=go.GetComponent<RectTransform>();r.anchorMin=new Vector2(0,anchor);r.anchorMax=new Vector2(1,anchor);r.pivot=new Vector2(.5f,anchor);r.sizeDelta=new Vector2(0,height);go.GetComponent<Image>().color=color;go.GetComponent<Image>().raycastTarget=false;}
    static Text Label(string name,Transform parent,Vector2 position,Vector2 size,int fontSize)
    {var go=new GameObject(name,typeof(RectTransform),typeof(Text));go.transform.SetParent(parent,false);var t=go.GetComponent<Text>();t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");t.fontSize=fontSize;t.color=Color.white;t.alignment=TextAnchor.MiddleCenter;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.raycastTarget=false;t.rectTransform.anchorMin=t.rectTransform.anchorMax=new Vector2(.5f,0);t.rectTransform.anchoredPosition=position;t.rectTransform.sizeDelta=size;return t;}
    void OnDisable(){StopAllCoroutines();Restore();if(ui!=null)ui.SetActive(false);}
    void OnDestroy(){Restore();if(ui!=null)Destroy(ui);}
}
