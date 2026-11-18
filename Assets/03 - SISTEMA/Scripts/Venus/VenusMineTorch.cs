using UnityEngine;
using UnityEngine.InputSystem;
public sealed class VenusMineTorch : MonoBehaviour {
 public GameObject visual;public VenusMineEscape escape;Transform player;
 void FindPlayer(){if(!player){var p=Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>();if(p)player=p.transform;}}
 bool InReach(){FindPlayer();if(!player||Vector3.Distance(player.position,transform.position)>=2.4f)return false;var origin=player.position+Vector3.up*1.1f;var target=transform.position+Vector3.up*.15f;foreach(var hit in Physics.RaycastAll(origin,(target-origin).normalized,Vector3.Distance(origin,target),~0,QueryTriggerInteraction.Ignore)){if(hit.collider.gameObject.scene!=gameObject.scene)continue;if(hit.transform.IsChildOf(player)||hit.transform.IsChildOf(transform))continue;return false;}return true;}
 public bool TryCollect(){if(VenusJourneyState.HasTorch||Time.timeScale<=0||(escape&&!escape.CanTakeTorch)||!InReach())return false;VenusJourneyState.CollectTorch();if(visual)visual.SetActive(false);return true;}
 void Update(){if(visual)visual.SetActive(!VenusJourneyState.HasTorch);if(VenusJourneyState.HasTorch||Time.timeScale<=0)return;FindPlayer();if((Keyboard.current!=null&&Keyboard.current.eKey.wasPressedThisFrame)||(Gamepad.current!=null&&Gamepad.current.buttonWest.wasPressedThisFrame))TryCollect();}
 void OnGUI(){if(VenusJourneyState.HasTorch||Time.timeScale<=0||(escape&&!escape.CanTakeTorch)||!InReach())return;var style=new GUIStyle(GUI.skin.box){ font = GameTypography.Body,fontSize=18,alignment=TextAnchor.MiddleCenter};GUI.Box(new Rect((Screen.width-420)/2,Screen.height-125,420,52),"[E] Recolher tocha · próximo destino: Fortaleza",style);}
}

