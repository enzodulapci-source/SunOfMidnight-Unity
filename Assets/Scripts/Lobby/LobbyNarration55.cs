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

public sealed class LobbyNarration55 : MonoBehaviour
{
    public static readonly float[] Starts = { 0, 1.2f, 6.2f, 10.4f, 15.4f, 20.5f, 27, 29, 34, 39, 45, 49, 55.6f };
    public static readonly string[] Lines = { "INTRODUÇÃO.", "Em Lactarys, o maior reino do universo, governa o grande rei Sol,", "responsável por fornecer calor, energia e vida aos seus oito pequenos reinados.", "Sob leis rigorosas, a principal regra determina que nenhum astro, nem mesmo o rei,", "pode abandonar sua órbita ou suas funções, pois isso colocaria todo o reino em perigo.", "Durante a tão aguardada Noite do Eclipse, quando os astros se alinham para celebrar o amor entre o Sol e a Lua,", "algo inesperado acontece: a Lua desaparece.", "Desesperado e temendo que sua amada tenha partido,", "o Sol abandona seu posto para procurá-la, quebrando a lei mais importante de Lactarys.", "Sua ausência provoca um grande desequilíbrio, colocando os reinos e seus habitantes em risco.", "Diante do caos, o Sol precisa reconquistar a confiança dos outros reinos,", "ajudar os mais afetados, encontrar a Lua e descobrir os verdadeiros motivos de seu desaparecimento", "para, enfim, recuperar seu lugar e restaurar Lactarys." };
    LobbyOpening owner; UnityEngine.UI.Text label; CanvasGroup alpha;
    public static void Begin(LobbyOpening opening) { var g = new GameObject("Narracao - legendas de 60 segundos", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(CanvasGroup)); g.transform.SetParent(opening.transform, false); var canvas = g.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 30001; var scaler = g.GetComponent<UnityEngine.UI.CanvasScaler>(); scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1600, 900); scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.Expand; var bg = new GameObject("Faixa de leitura", typeof(RectTransform), typeof(UnityEngine.UI.Image)); bg.transform.SetParent(g.transform, false); var r = (RectTransform)bg.transform; r.anchorMin = r.anchorMax = new Vector2(.5f, 0); r.anchoredPosition = new Vector2(0, 136); r.sizeDelta = new Vector2(1400, 112); bg.GetComponent<UnityEngine.UI.Image>().color = new Color(.01f, .015f, .02f, .78f); bg.GetComponent<UnityEngine.UI.Image>().raycastTarget = false; var text = new GameObject("Fala do narrador", typeof(RectTransform), typeof(UnityEngine.UI.Text)); text.transform.SetParent(bg.transform, false); var tr = (RectTransform)text.transform; tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = new Vector2(30, 12); tr.offsetMax = new Vector2(-30, -12); var l = text.GetComponent<UnityEngine.UI.Text>(); l.font = GameTypography.Subtitle; l.fontSize = 29; l.alignment = TextAnchor.MiddleCenter; l.color = Color.white; l.raycastTarget = false; var runner = g.AddComponent<LobbyNarration55>(); runner.owner = opening; runner.label = l; runner.alpha = g.GetComponent<CanvasGroup>(); }
    void Update() { if (!owner) return; float t = (Time.unscaledTime - (float)typeof(LobbyOpening).GetField("introStart55", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(owner)); int index = 0; for (int i = 0; i < Starts.Length; i++) if (t >= Starts[i]) index = i; label.text = Lines[index]; alpha.alpha = t > 59.3f ? Mathf.Clamp01((60 - t) / .7f) : 1; }
}
