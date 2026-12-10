using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Unity.VisualScripting.Antlr3.Runtime;
using static UnityEngine.Audio.GeneratorInstance;
using static TMPro.SpriteAssetUtilities.TexturePacker_JsonArray;

using UnityEngine.Analytics;
using static Unity.Burst.Intrinsics.X86;
using Unity.VisualScripting;


using TMPro;


#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#endif

[UnityEditor.InitializeOnLoad]
public static class VenusInstall30
{
    const string B = "VenusPolishBackups/Nov30/"; static VenusInstall30() { UnityEditor.EditorApplication.delayCall += Run; }
    static string Read(string path) { var s = System.IO.File.ReadAllText(path).Replace("\r\n", "\n"); System.IO.Directory.CreateDirectory(B); string backup = B + System.IO.Path.GetFileName(path) + ".before.txt"; if (!System.IO.File.Exists(backup)) System.IO.File.WriteAllText(backup, s); return s; }
    static void Run()
    {
        if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode || System.IO.File.Exists(B + "applied.txt")) return; string p = "Assets/CampaignFlow26.cs", s = Read(p); s = s.Replace("if(target==\"LevelBossFight\"", "if(target==\"FaseVenus\")return true;if(target==\"LevelBossFight\""); s = s.Replace("d.stage=1;CampaignProgress26.Save();Load(\"FaseTerra2\");", "d.stage=1;CampaignProgress26.Save();"); System.IO.File.WriteAllText(p, s);
        p = "Assets/03 - SISTEMA/Scripts/Venus/VenusStructureDoor.cs"; s = Read(p); s = s.Replace("transitioning = true; pendingScene", "VenusPatch30.Remember(this);transitioning = true; pendingScene"); System.IO.File.WriteAllText(p, s);
        p = "Assets/03 - SISTEMA/Scripts/Venus/VenusCoreSequence19.cs"; s = Read(p); s = s.Replace("Activated = IsCinematic = false;", "Activated = VenusPatch30.Restored;IsCinematic=false;"); int a = s.IndexOf("    bool InReach()"), end = s.IndexOf("    void Update()", a); s = s.Substring(0, a) + @"    bool InReach(){if(!actor)actor=FindAnyObjectByType<StarterAssets.ThirdPersonController>();return actor&&grip&&standPoint&&Vector3.Distance(actor.transform.position,standPoint.position)<interactionRadius+1f;}" + "\n" + s.Substring(end); string needle = "            if (dome) { dome.gameObject.SetActive(true); dome.enabled = true; }\n        }\n        finally"; if (!s.Contains(needle)) throw new Exception("Final do nucleo nao localizado"); s = s.Replace(needle, @"            if (dome) { dome.gameObject.SetActive(true); dome.enabled = true; }
            VenusPatch30.CompleteRestoration();yield return SceneManager.LoadSceneAsync(""Venus_TorreCentral"");actor=FindAnyObjectByType<StarterAssets.ThirdPersonController>();if(actor){moveWas=true;actor.enabled=false;input=actor.GetComponent<PlayerInput>();inputWas=true;if(input)input.enabled=false;}follow=FindAnyObjectByType<SimpleFollowCamera>();followWas=follow;originalCamera=Camera.main;cameraWas=true;
        }
        finally"); System.IO.File.WriteAllText(p, s);
        p = "Assets/03 - SISTEMA/Scripts/Venus/VenusKeyInventoryHUD.cs"; s = Read(p); s = s.Replace(" Canvas hintCanvas;", " public bool IsOpen30=>open;int tab30;Canvas hintCanvas;"); s = s.Replace("string hint=\"Leia a carta e restaure o núcleo do reino.\\n\"+Hint();", "string hint=VenusPatch30.Restored?\"O planeta Vênus foi restaurado com sucesso, volte para seu domínio e prossiga sua jornada.\":VenusPuzzleProgress19.AllComplete?\"Todas as áreas foram estabelecidas, vá para a torre central e restaure seu núcleo\":\"Leia a carta e restaure o núcleo do reino.\\n\"+Hint();"); s = s.Replace("float left=x+30*k,top=y+108*k", @"if(WorldGoldGUI24.Button(new Rect(x+30*k,y+65*k,210*k,32*k),""Itens"",k))tab30=0;if(WorldGoldGUI24.Button(new Rect(x+260*k,y+65*k,210*k,32*k),""Artefatos"",k))tab30=1;if(tab30==1){Item(new Rect(x+30*k,y+120*k,w-60*k,220*k),""AMPULHETA DE VÊNUS"",PlayerPrefs.GetInt(VenusPatch30.ArtifactKey,0)==1?""Recolhida na segunda passagem secreta da Fortaleza."":""Ainda não encontrada."",section,body);return;}float left=x+30*k,top=y+108*k"); s = s.Replace("\"ITENS E ANOTAÇÕES\"", "\"\""); System.IO.File.WriteAllText(p, s);
        p = "Assets/03 - SISTEMA/Scripts/LobbyOpening.cs"; s = Read(p); s = s.Replace("follow.target.GetComponent<ThirdPersonController>()", "follow.target.GetComponentInParent<ThirdPersonController>()"); s = s.Replace("if (player != null && player.gameObject.scene == gameObject.scene)", "if(!player)player=FindAnyObjectByType<ThirdPersonController>();if (player != null && player.gameObject.scene == gameObject.scene)"); s = s.Replace("        captions.alpha = 0;\n        float initialFade", "        while(!skip&&Time.unscaledTime-introStart55<59.3f)yield return null;\n        captions.alpha = 0;\n        float initialFade"); System.IO.File.WriteAllText(p, s); System.IO.File.WriteAllText(B + "applied.txt", "Cursor, abertura, retorno de estruturas, artefato/inventario, conclusao de Venus, torre e alavanca atualizados."); UnityEditor.AssetDatabase.Refresh();
    }
}
