using System.Collections;using UnityEngine;using UnityEngine.SceneManagement;
public sealed class VenusMineSpikes:MonoBehaviour{
 public BoxCollider deathZone;public bool IsDying{get;private set;}StarterAssets.ThirdPersonController player;
 public bool IsLethalPosition(Vector3 feet)=>deathZone&&deathZone.bounds.Contains(feet+Vector3.up*.1f);
 void Update(){if(IsDying||Time.timeScale<=0)return;if(!player)player=Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>();if(player&&IsLethalPosition(player.transform.position))Kill(player);}
 void OnTriggerEnter(Collider other){var p=other.GetComponentInParent<StarterAssets.ThirdPersonController>();if(p)Kill(p);}
 void Kill(StarterAssets.ThirdPersonController p){if(IsDying||!Application.isPlaying)return;IsDying=true;p.enabled=false;var inputs=p.GetComponent<StarterAssets.StarterAssetsInputs>();if(inputs){inputs.MoveInput(Vector2.zero);inputs.JumpInput(false);}if(PlayerStatusHUD.Instance)PlayerStatusHUD.Instance.TakeDamage(PlayerStatusHUD.Instance.MaxHealth);StartCoroutine(Restart());}
 IEnumerator Restart(){yield return new WaitForSecondsRealtime(.9f);Time.timeScale=1;if(PlayerStatusHUD.Instance)PlayerStatusHUD.Instance.Heal(PlayerStatusHUD.Instance.MaxHealth);SceneManager.LoadSceneAsync(gameObject.scene.name);}
 void OnGUI(){if(!IsDying)return;var style=new GUIStyle(GUI.skin.box){ font = GameTypography.Body,fontSize=27,alignment=TextAnchor.MiddleCenter};GUI.Box(new Rect((Screen.width-540)/2,(Screen.height-90)/2,540,90),"Você caiu nos espinhos.\nRecomeçando a Mina…",style);}
}
