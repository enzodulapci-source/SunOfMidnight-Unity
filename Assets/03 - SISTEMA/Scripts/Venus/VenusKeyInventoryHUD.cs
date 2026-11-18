using TMPro;
using UnityEngine.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
public sealed class VenusKeyInventoryHUD : MonoBehaviour {
 Canvas hintCanvas; RectTransform hintPanel; TextMeshProUGUI hintLabel;
 string lastHint; float nextHint;
 bool open,moveWas,followWas,cursorWas;CursorLockMode lockWas;StarterAssets.ThirdPersonController movement;SimpleFollowCamera follow;string openedScene;
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Create(){var g=new GameObject("Inventario de Venus");DontDestroyOnLoad(g);g.AddComponent<VenusKeyInventoryHUD>();}
 bool InVenus()=>SceneManager.GetActiveScene().name.Contains("Venus");
 void Update(){UpdateHint();if(open&&(!InVenus()||SceneManager.GetActiveScene().name!=openedScene||Time.timeScale<=0)){Close();return;}if(!InVenus()||Time.timeScale<=0)return;if((Keyboard.current!=null&&(Keyboard.current.bKey.wasPressedThisFrame||(open&&Keyboard.current.escapeKey.wasPressedThisFrame)))||(Gamepad.current!=null&&Gamepad.current.selectButton.wasPressedThisFrame)){if(open)Close();else if(CanOpen())Open();}}
 bool CanOpen(){var current=Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>();return current&&current.enabled&&!VenusLabRiddle.ModalOpen;}
 void Open(){open=true;openedScene=SceneManager.GetActiveScene().name;movement=Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>();if(movement){moveWas=movement.enabled;movement.ResetInteractionLocomotion();movement.enabled=false;}follow=Object.FindAnyObjectByType<SimpleFollowCamera>();if(follow){followWas=follow.enabled;follow.enabled=false;}lockWas=Cursor.lockState;cursorWas=Cursor.visible;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
 void Close(){open=false;if(movement){movement.ResetInteractionLocomotion();movement.enabled=moveWas;}if(follow)follow.enabled=followWas;Cursor.lockState=lockWas;Cursor.visible=cursorWas;}
 void OnDisable(){if(open)Close();if(hintCanvas)hintCanvas.enabled=false;}

 void UpdateHint()
 {
     bool visible=InVenus()&&!open&&Time.timeScale>0;
     if(!visible){if(hintCanvas)hintCanvas.enabled=false;return;}
     if(!hintCanvas) BuildHint();
     hintCanvas.enabled=true;
     if(Time.unscaledTime<nextHint) return;
     nextHint=Time.unscaledTime+.2f;
     string hint=Hint();
     float size=22*GamePreferences.TextMultiplier;
     if(lastHint==hint&&Mathf.Approximately(hintLabel.fontSize,size))return;
     lastHint=hint;
     hintLabel.text=hint;
     hintLabel.fontSize=size;
     hintPanel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Ceil(hintLabel.GetPreferredValues(hint, 412, Mathf.Infinity).y)+24);
 }

 void BuildHint()
 {
     var root=new GameObject("Instruções de Vênus",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
     root.transform.SetParent(transform,false);
     hintCanvas=root.GetComponent<Canvas>();
     hintCanvas.renderMode=RenderMode.ScreenSpaceOverlay;
     hintCanvas.sortingOrder=89;
     var scaler=root.GetComponent<CanvasScaler>();
     scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
     scaler.referenceResolution=new Vector2(1600,900);
     var background=new GameObject("Cartão",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
     background.transform.SetParent(root.transform,false);
     background.raycastTarget=false;
     background.color=new Color(.025f,.055f,.07f,.88f);
     hintPanel=background.rectTransform;
     hintPanel.anchorMin=hintPanel.anchorMax=hintPanel.pivot=Vector2.one;
     hintPanel.anchoredPosition=new Vector2(-24,-76);
     hintPanel.sizeDelta=new Vector2(440,72);
     hintLabel=new GameObject("Subtítulo do objetivo",typeof(RectTransform),typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
     hintLabel.transform.SetParent(hintPanel,false);
     hintLabel.rectTransform.anchorMin=Vector2.zero;
     hintLabel.rectTransform.anchorMax=Vector2.one;
     hintLabel.rectTransform.offsetMin=new Vector2(14,12);
     hintLabel.rectTransform.offsetMax=new Vector2(-14,-12);
     hintLabel.font=GameTypography.SubtitleSdf;
     hintLabel.color=Color.white;
     hintLabel.raycastTarget=false;
     hintLabel.textWrappingMode=TextWrappingModes.Normal;
     hintLabel.alignment=TextAlignmentOptions.TopLeft;
 }
 string Hint(){string scene=SceneManager.GetActiveScene().name;if(scene=="Venus_Usina"){var puzzle=Object.FindAnyObjectByType<VenusUsinaGearPuzzle>();if(puzzle)return puzzle.Objective;}if(scene=="Venus_Mina"&&!VenusJourneyState.HasTorch&&Object.FindAnyObjectByType<VenusMineEscape>()&&Object.FindAnyObjectByType<VenusMineEscape>().exitOpened)return "Saída aberta. Pegue a tocha no suporte e pressione E na saída para voltar a Vênus.";if(scene=="Venus_Mina"&&!VenusJourneyState.HasTorch)return "Encontre a saída da Mina. Explore as galerias e procure a alavanca que abre a passagem final.";if(scene=="Venus_Fortaleza"&&!VenusJourneyState.HasTorch)return "Está escuro. Encontre uma tocha na Mina antes de explorar a Fortaleza.";return new[]{"Próximo destino: Mina. Encontre a saída para conseguir a tocha.","Próximo destino: Fortaleza. Equipe a tocha e procure a chave do baú.","Próximo destino: Laboratório. Resolva as pistas e insira a chave branca.","Próximo destino: Usina. O laboratório já foi concluído."}[VenusJourneyState.Stage];}
 static void Fill(Rect r,Color c){var old=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
 static void Frame(Rect r,float t){Color gold=new Color(.94f,.73f,.24f);Fill(new Rect(r.x,r.y,r.width,t),gold);Fill(new Rect(r.x,r.yMax-t,r.width,t),gold);Fill(new Rect(r.x,r.y,t,r.height),gold);Fill(new Rect(r.xMax-t,r.y,t,r.height),gold);}
 static GUIStyle Style(float size,Color color,Font font=null){var s=new GUIStyle(GUI.skin.label){font=font??GameTypography.Body,fontSize=Mathf.RoundToInt(size),wordWrap=true};s.normal.textColor=color;return s;}
 void Item(Rect r,string name,string description,GUIStyle nameStyle,GUIStyle descriptionStyle){Fill(r,new Color(.09f,.065f,.035f,.55f));Frame(r,2);GUI.Label(new Rect(r.x+18,r.y+10,r.width-36,28),name,nameStyle);GUI.Label(new Rect(r.x+18,r.y+40,r.width-36,r.height-48),description,descriptionStyle);}
 void OnGUI(){if(!InVenus()||Time.timeScale<=0)return;float k=Mathf.Clamp(Mathf.Min(Screen.width/1100f,Screen.height/760f),.65f,1.15f);var text=Style(18*k*GamePreferences.TextMultiplier,new Color(.88f,.84f,.72f));if(!open){GUI.Label(new Rect(18,Screen.height-38*k,550*k,32*k),"[B] Inventário"+(VenusJourneyState.TorchEquipped?" · Tocha equipada":""),text);return;}
 float w=Mathf.Min(820*k,Screen.width-28),h=Mathf.Min(610*k,Screen.height-28),x=(Screen.width-w)/2,y=(Screen.height-h)/2;Fill(new Rect(0,0,Screen.width,Screen.height),new Color(0,0,0,.42f));Fill(new Rect(x,y,w,h),new Color(.035f,.025f,.014f,.98f));Frame(new Rect(x,y,w,h),4);var title=Style(31*k,new Color(.94f,.73f,.24f),GameTypography.Title);var section=Style(20*k,new Color(.94f,.73f,.24f),GameTypography.Subtitle);var body=Style(16*k*GamePreferences.TextMultiplier,new Color(.93f,.9f,.79f));GUI.Label(new Rect(x+30*k,y+22*k,w-110*k,44*k),"INVENTÁRIO",title);GUI.Label(new Rect(x+32*k,y+65*k,w-64*k,24*k),"ITENS E ANOTAÇÕES",Style(14*k,new Color(.7f,.62f,.42f),GameTypography.Subtitle));if(GUI.Button(new Rect(x+w-66*k,y+20*k,36*k,34*k),"X",GameTypography.ButtonStyle)){Close();return;}
 float left=x+30*k,top=y+108*k,col=(w-78*k)/2,card=106*k;var torch=VenusJourneyState.HasTorch?(VenusJourneyState.TorchEquipped?"Equipada na mão esquerda.":"Guardada · ilumina a Fortaleza."):"Não encontrada · procure na Mina.";Item(new Rect(left,top,col,card),"TOCHA",torch,section,body);if(VenusJourneyState.HasTorch&&GUI.Button(new Rect(left+18*k,top+card-38*k,190*k,28*k),VenusJourneyState.TorchEquipped?"Guardar tocha":"Equipar tocha",GameTypography.ButtonStyle))VenusJourneyState.EquipTorch(!VenusJourneyState.TorchEquipped);
 Item(new Rect(left+col+18*k,top,col,card),"CHAVE BRANCA",VenusFortressChest.LaboratoryKeyInserted?"Usada · permanece na fechadura do Laboratório.":VenusFortressChest.HasLaboratoryKey?"No inventário · use no Laboratório.":"Não encontrada · está no baú da Fortaleza.",section,body);
 Item(new Rect(left,top+card+16*k,col,card),"CHAVE DO BAÚ",VenusFortressChest.ChestOpened?"Baú da Fortaleza aberto.":VenusFortressChest.HasKey?"No inventário · abre o baú da Fortaleza.":"Não encontrada · procure na Fortaleza.",section,body);
 string note=VenusLabRiddle.LaboratoryNoteStored?"Guardada · diário da pesquisadora. Pista: o instrumento que revela o mundo escondido.":"Ainda não guardada · leia o diário no Laboratório.";Item(new Rect(left+col+18*k,top+card+16*k,col,card),"ANOTAÇÃO DO LABORATÓRIO",note,section,body);GUI.Label(new Rect(x+30*k,y+h-45*k,w-60*k,28*k),"[B] ou [Esc] para voltar ao jogo",Style(15*k,new Color(.7f,.62f,.42f),GameTypography.Subtitle));}
}


