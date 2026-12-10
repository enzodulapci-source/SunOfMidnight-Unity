using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;
using TMPro;

public class LoadingManager : MonoBehaviour
{
    public RawImage imagemLoading;
    public float tempoFade = 4f;
    public float tempoExtraNoLoading = 2f;
    public string nomeDaProximaCena = "Fase2";

    private GameObject overlayRoot;
    private VideoPlayer video;
    private RawImage videoImage;
    private RectTransform factRect;

    private CanvasGroup presentation;
    private bool presented, usingFallback;
    public bool PresentationVisible => presented;
#if UNITY_EDITOR
    public static bool ValidationHoldAll;
    public static float ValidationInitialDelay;
    public bool ValidationHoldDestination;
    public float ValidationImageDelay;
#endif
    private double startedAt;
    private bool firstFrameReady;
    private bool videoFailed;

    private void Awake()
    {
        Time.timeScale = 1f;
        startedAt=Time.realtimeSinceStartupAsDouble;
#if UNITY_EDITOR
        ValidationHoldDestination=ValidationHoldAll;ValidationImageDelay=ValidationInitialDelay;
#endif
        if (!imagemLoading) imagemLoading = FindFirstObjectByType<RawImage>();

        if (imagemLoading) imagemLoading.enabled = false;
        string saved = PlayerPrefs.GetString("ProximaCena", "");
        if (!string.IsNullOrEmpty(saved)) nomeDaProximaCena = saved;

        CreateLoadingOverlay();

        var clip = Resources.Load<VideoClip>("Loading/Identidade visual");
        if (clip)
        {
            video = gameObject.AddComponent<VideoPlayer>();
            video.source = VideoSource.VideoClip;
            video.clip = clip;
            video.renderMode = VideoRenderMode.APIOnly;
            video.audioOutputMode = VideoAudioOutputMode.None;
            video.isLooping = true;
            video.playOnAwake = false;
            video.sendFrameReadyEvents = true;
            video.frameReady += FirstFrame;
            video.prepareCompleted += PlayPreparedVideo;
            video.errorReceived += (_, message) => { videoFailed = true; Debug.LogWarning(message, this); };
            video.Prepare();
        }

        StartCoroutine(RotinaLoading());
    }

    private void PlayPreparedVideo(VideoPlayer player) => player.Play();

    private void FirstFrame(VideoPlayer player, long frame)
    {
        firstFrameReady = true;
        player.sendFrameReadyEvents = false;
    }

    private void OnDestroy() {
        if(presentation)presentation.alpha=0;
        if(video){video.frameReady-=FirstFrame;video.prepareCompleted-=PlayPreparedVideo;}
        if (overlayRoot) Destroy(overlayRoot);
    }

    private void LateUpdate()
    {
        #if UNITY_EDITOR
        if(Time.realtimeSinceStartupAsDouble-startedAt<ValidationImageDelay)return;
#endif
        if(usingFallback||!video||videoFailed||!video.texture||(!firstFrameReady&&video.frame<0))return;
        firstFrameReady = true;
        videoImage.texture = video.texture;
        videoImage.color = Color.white;
        float imageAspect = (float)video.texture.width / video.texture.height;
        float screenAspect = (float)Screen.width / Mathf.Max(1, Screen.height);
        float width = Mathf.Min(1f, screenAspect / imageAspect);
        float height = Mathf.Min(1f, imageAspect / screenAspect);
        float cropBottom = (1f - height) * .5f;
        videoImage.uvRect = new Rect((1f - width) * .5f, cropBottom, width, height);
        float factBottom = Mathf.Clamp((.224f - cropBottom) / height, .025f, .82f);
        float factTop = Mathf.Clamp((.327f - cropBottom) / height, factBottom + .10f, .99f);
        factRect.anchorMin = new Vector2(0f, factBottom);
        factRect.anchorMax = new Vector2(1f, factTop);
        PresentTogether();
    }

    private void PresentTogether()
    {
        if(!videoImage||!videoImage.texture||videoImage.texture.width<2||videoImage.texture.height<2)return;
        // Texture, crop and text have all been assigned before the group is shown.
        videoImage.color=Color.white;Canvas.ForceUpdateCanvases();
        presented=true;presentation.alpha=1;
    }

    private void CreateLoadingOverlay()
    {
        var root = overlayRoot = new GameObject("Identidade do carregamento", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        presentation=root.GetComponent<CanvasGroup>();presentation.alpha=0;presentation.blocksRaycasts=false;
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;

        var display = new GameObject("Vídeo em tela cheia", typeof(RectTransform), typeof(RawImage));
        display.transform.SetParent(root.transform, false);
        videoImage = display.GetComponent<RawImage>();
        videoImage.raycastTarget = false;
        videoImage.color = Color.black;
        var videoRect = videoImage.rectTransform;
        videoRect.anchorMin = Vector2.zero;
        videoRect.anchorMax = Vector2.one;
        videoRect.offsetMin = videoRect.offsetMax = Vector2.zero;

        var panel = new GameObject("Curiosidade", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(root.transform, false);
        var rect = panel.GetComponent<RectTransform>();
        factRect = rect;
        rect.anchorMin = new Vector2(0f, .224f);
        rect.anchorMax = new Vector2(1f, .327f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var image = panel.GetComponent<Image>();
        image.color = new Color(.009f, .010f, .018f, 1f);
        image.raycastTarget = false;

        var message = new GameObject("Texto da curiosidade", typeof(RectTransform), typeof(TextMeshProUGUI));
        message.transform.SetParent(panel.transform, false);
        var label = message.GetComponent<TextMeshProUGUI>();
        label.font = GameTypography.SubtitleSdf ?? TMP_Settings.defaultFontAsset;
        label.text = "Você sabia que\n" + FactFor(nomeDaProximaCena);
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        label.fontSize = 37;
        label.enableAutoSizing = true;
        label.fontSizeMin = 17;
        label.fontSizeMax = 37;
        label.raycastTarget = false;
        var labelRect = label.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(35f, 4f);
        labelRect.offsetMax = new Vector2(-35f, -4f);
    }

    public static string FactFor(string destination) => destination switch
    {
        "FaseVenus" or "CenaVenus" => "Vênus gira no sentido oposto ao da maioria dos planetas.",
        "Venus_Mina" => "Em Vênus, uma volta completa em torno do próprio eixo leva mais tempo que uma órbita ao redor do Sol.",
        "Venus_Fortaleza" => "A pressão na superfície de Vênus é cerca de 90 vezes a pressão ao nível do mar na Terra.",
        "Venus_Laboratorio" => "As nuvens de Vênus contêm gotículas de ácido sulfúrico.",
        "Venus_Usina" => "Vênus é o planeta mais quente do Sistema Solar. Sua atmosfera densa retém calor.",
        "Venus_TorreCentral" => "Vênus e Mercúrio são os únicos planetas do Sistema Solar sem luas naturais.",
        "FaseMarte" => "Marte tem duas luas, Fobos e Deimos.",
        "FaseJupiter" => "Júpiter é o maior planeta do Sistema Solar.",
        "FaseTerra" => "A inclinação do eixo da Terra é a principal causa das estações do ano.",
        "FaseTerra2" or "TerraCorrigida" => "A Lua leva aproximadamente o mesmo tempo para girar em torno de si e para orbitar a Terra. Por isso, vemos quase sempre a mesma face.",
        "Lobby" => "A luz do Sol leva cerca de oito minutos para chegar à Terra.",
        _ => "A luz que vemos das estrelas viajou pelo espaço antes de chegar aos nossos olhos."
    };

    private IEnumerator RotinaLoading()
    {
        if (!Application.CanStreamedLevelBeLoaded(nomeDaProximaCena))
        {
            Debug.LogError("Loading: cena de destino indisponível: " + nomeDaProximaCena);
            yield break;
        }

        yield return null;
        double videoDeadline=Time.realtimeSinceStartupAsDouble+8;
        while(!presented && video && !videoFailed && Time.realtimeSinceStartupAsDouble<videoDeadline)
            yield return null;
        if(!presented && imagemLoading && imagemLoading.texture){
            usingFallback=true;
            if(video)video.Pause();
            videoImage.texture=imagemLoading.texture;
            PresentTogether();
        }
#if UNITY_EDITOR
        while(ValidationHoldDestination)yield return null;
#endif
        var loading = SceneManager.LoadSceneAsync(nomeDaProximaCena);
        loading.allowSceneActivation = false;

        // Count reading time after the UI has been presented.
        int words = FactFor(nomeDaProximaCena).Split(' ').Length + 3;
        float readingTime = Mathf.Clamp(1.6f + words / 3.1f, 6f, 14f);
        double readUntil = Time.realtimeSinceStartupAsDouble + (presented?Mathf.Max(readingTime, tempoFade + tempoExtraNoLoading):0);
        while (Time.realtimeSinceStartupAsDouble < readUntil) yield return null;
        while (loading.progress < .9f) yield return null;
        if (VenusStructureDoor.HasPendingArrival)
            yield return VenusTunnelFade.CoverLoadingExit();
        loading.allowSceneActivation = true;
    }
}




