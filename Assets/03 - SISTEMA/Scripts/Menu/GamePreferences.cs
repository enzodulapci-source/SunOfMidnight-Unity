using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System;

public sealed class GamePreferences : MonoBehaviour
{
    public static GamePreferences Instance { get; private set; }
    public float Volume { get; private set; }
    public float LookSensitivity { get; private set; } = 1f;
    public float Brightness { get; private set; }
    public int ColorMode { get; private set; }
    public float FilterStrength { get; private set; }
    public int TextSize { get; private set; }
    public static float TextMultiplier => Instance == null ? 1f : TextScales[Instance.TextSize];
    public static readonly float[] TextScales = { 1f, 1.15f, 1.3f };
    ColorAdjustments exposure;
    ColorLookup colorFilter;
    Texture2D filterLut;
    int lutMode=-1, lutSize;
    float cameraCheck;
    public event Action Changed;
    VolumeProfile profile;
    public static readonly string[] ModeNames = { "Desativado", "Protanopia", "Deuteranopia", "Tritanopia" };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatic() { Instance = null; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot() { if (Instance == null) new GameObject("Configurações do jogo").AddComponent<GamePreferences>(); }
    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        var volume = gameObject.AddComponent<UnityEngine.Rendering.Volume>();
        volume.isGlobal = true; volume.priority = 1000;
        profile = ScriptableObject.CreateInstance<VolumeProfile>();
        volume.sharedProfile = profile;
        exposure = profile.Add<ColorAdjustments>();
        colorFilter=profile.Add<ColorLookup>();
        LookSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat("Menu.LookSensitivity", 1f), .1f, 1f);
        Volume = Mathf.Clamp01(PlayerPrefs.GetFloat("Menu.Volume", 1));
        Brightness = Mathf.Clamp(PlayerPrefs.GetFloat("Menu.Brightness", 1), 0.5f, 1.5f);
        ColorMode = Mathf.Clamp(PlayerPrefs.GetInt("Menu.ColorMode", 0), 0, 3);
        FilterStrength=Mathf.Clamp01(PlayerPrefs.GetFloat("Menu.FilterStrength",.8f));
        TextSize = Mathf.Clamp(PlayerPrefs.GetInt("Menu.TextSize", 0), 0, 2);
        Apply();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }
    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ConfigureCameras();
        if (scene.name == "Lobby")
        {
            foreach (var terrain in Terrain.activeTerrains)
            {
                if (terrain.gameObject.scene != scene || terrain.terrainData == null) continue;
                terrain.detailObjectDistance = 72f;
                terrain.detailObjectDensity = .42f;
                terrain.treeDistance = 480f;
                terrain.treeBillboardDistance = 115f;
                terrain.treeCrossFadeLength = 16f;
                terrain.treeMaximumFullLODCount = 220;
            }
            var camera = Camera.main;
            if (camera != null && camera.gameObject.scene == scene)
                camera.farClipPlane = Mathf.Max(camera.farClipPlane, 1000f);
        }
        PortalAccessibility.AddMarkers(scene);
        AccessibleTextSize.Refresh();
    }
    void LateUpdate()
    {
        if(Time.unscaledTime<cameraCheck) return;
        cameraCheck=Time.unscaledTime+(SceneManager.GetActiveScene().name=="Lobby"?1.5f:.5f); ConfigureCameras(); UpdateFilter();
    }
    void ConfigureCameras()
    {
        foreach (var camera in Camera.allCameras)
        {
            var data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.volumeLayerMask |= 1 << gameObject.layer;
        }
    }
    public void SetLookSensitivity(float value) { LookSensitivity = Mathf.Clamp(value, .1f, 1f); Changed?.Invoke(); Save(); }
    public void SetVolume(float value) { Volume = Mathf.Clamp01(value); Apply(); Save(); }
    public void SetBrightness(float value) { Brightness = Mathf.Clamp(value, .5f, 1.5f); Apply(); Save(); }
    public void SetColorMode(int value) { ColorMode = Mathf.Clamp(value, 0, 3); Apply(); Save(); }
    public void SetFilterStrength(float value) { FilterStrength=Mathf.Clamp01(value); Apply(); Save(); }
    public void SetTextSize(int value) { TextSize = Mathf.Clamp(value, 0, 2); AccessibleTextSize.RefreshSizes(); Changed?.Invoke(); Save(); }
    public void RestoreDefaults() { LookSensitivity = 1f; Volume = 1; Brightness = 1; ColorMode = 0; FilterStrength=.8f; TextSize=0; AccessibleTextSize.Refresh(); Apply(); Save(); }
    void Apply()
    {
        AudioListener.volume = Volume;
        exposure.postExposure.Override((Brightness - 1) * 2);
        UpdateFilter();
        Changed?.Invoke();
    }
    void UpdateFilter()
    {
        int size=UniversalRenderPipeline.asset!=null ? UniversalRenderPipeline.asset.colorGradingLutSize : 32;
        if(lutMode!=ColorMode || lutSize!=size || filterLut==null)
        {
            if(filterLut!=null) Destroy(filterLut);
            filterLut=ColorVisionFilter.CreateLut(size,ColorMode); lutMode=ColorMode; lutSize=size;
            colorFilter.texture.Override(filterLut);
        }
        colorFilter.contribution.Override(ColorMode==0 ? 0 : FilterStrength);
    }
    public static Color UiAccent(int mode)
    {
        // High contrast UI accents complement the global post-processing filter.
        switch(mode)
        {
            case 1: return new Color(.98f,.78f,.30f);
            case 2: return new Color(.50f,.80f,1f);
            case 3: return new Color(1f,.64f,.55f);
            default: return new Color(.72f,.65f,1f);
        }
    }
    void Save()
    {
        PlayerPrefs.SetFloat("Menu.LookSensitivity", LookSensitivity);
        PlayerPrefs.SetFloat("Menu.Volume", Volume); PlayerPrefs.SetFloat("Menu.Brightness", Brightness);
        PlayerPrefs.SetInt("Menu.ColorMode", ColorMode);
        PlayerPrefs.SetFloat("Menu.FilterStrength",FilterStrength); PlayerPrefs.SetInt("Menu.TextSize",TextSize); PlayerPrefs.Save();
    }
    void OnDestroy()
    {
        if (Instance != this) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (profile != null) { foreach (var component in profile.components) Destroy(component); Destroy(profile); }
        if(filterLut!=null) Destroy(filterLut);
        Instance = null;
    }
}
