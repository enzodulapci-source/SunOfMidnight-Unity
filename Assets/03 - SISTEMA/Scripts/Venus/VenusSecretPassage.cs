using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
public sealed class VenusSecretPassage:MonoBehaviour{
 public Transform panel;public Vector3 slide=new Vector3(0,-6.5f,0);public float radius=1.9f;public Transform[] heatSeals;public Renderer[] marks;public int[] order={1,0,2};public GameObject[] burning;
 public static Transform TorchTarget{get;private set;}public static float TorchBlend{get;private set;}
 Vector3 closed;Quaternion closedRotation;float opening;int progress;bool busy;public bool IsOpen{get;private set;}public int Progress=>progress;Transform player;
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]static void Reset(){TorchTarget=null;TorchBlend=0;}
 void Start(){closed=panel.localPosition;closedRotation=panel.localRotation;foreach(var b in burning)if(b)b.SetActive(false);}
 bool TorchReady=>VenusJourneyState.HasTorch&&VenusJourneyState.TorchEquipped;
 int Nearby(){if(!player||!TorchReady||heatSeals==null)return -1;int best=-1;float distance=radius;for(int i=0;i<heatSeals.Length;i++){var delta=heatSeals[i].position-(player.position+Vector3.up*1.1f);if(delta.magnitude<distance&&Vector3.Dot(player.forward,delta.normalized)>.25f){distance=delta.magnitude;best=i;}}return best;}
 public bool TryHeatSeal(int index){if(IsOpen||busy||!TorchReady||Nearby()!=index)return false;StartCoroutine(Ignite(index));return true;}
 IEnumerator Ignite(int index){busy=true;var mover=player.GetComponent<StarterAssets.ThirdPersonController>();var input=player.GetComponent<UnityEngine.InputSystem.PlayerInput>();var animator=player.GetComponent<Animator>();bool me=mover&&mover.enabled,ie=input&&input.enabled;try{if(mover){mover.ResetInteractionLocomotion();mover.enabled=false;}if(input)input.enabled=false;TorchTarget=heatSeals[index];var facing=Vector3.ProjectOnPlane(TorchTarget.position-player.position,Vector3.up);var rot=Quaternion.LookRotation(facing);if(animator)animator.SetFloat("Speed",0);for(float t=0;t<1.6f;t+=Time.deltaTime){TorchBlend=Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.55f))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.15f,1.6f,t)));player.rotation=Quaternion.Slerp(player.rotation,rot,Time.deltaTime*7);yield return null;}
 if(index!=order[progress]){progress=0;foreach(var b in burning)if(b)b.SetActive(false);}else{if(burning.Length>index&&burning[index])burning[index].SetActive(true);progress++;if(progress==order.Length)TryOpen();}
 }finally{TorchBlend=0;TorchTarget=null;if(mover)mover.enabled=me;if(input)input.enabled=ie;busy=false;}}
 public bool TryOpen(){if(IsOpen||!TorchReady||progress!=order.Length)return false;IsOpen=true;return true;}
 void Update(){if(!player){var p=FindAnyObjectByType<StarterAssets.ThirdPersonController>();if(p)player=p.transform;}if(Time.timeScale<=0)return;int near=Nearby();bool press=(Keyboard.current!=null&&Keyboard.current.eKey.wasPressedThisFrame)||(Gamepad.current!=null&&Gamepad.current.buttonWest.wasPressedThisFrame);if(!busy&&press&&near>=0)TryHeatSeal(near);
 if(IsOpen){opening=Mathf.MoveTowards(opening,1,Time.deltaTime*.85f);float fall=Mathf.SmoothStep(0,1,opening);panel.localPosition=closed+slide*fall*fall;panel.localRotation=Quaternion.Slerp(closedRotation,closedRotation*Quaternion.Euler(0,0,18),fall);if(opening>.18f){var wallCollider=panel.GetComponent<Collider>();if(wallCollider)wallCollider.enabled=false;}if(opening>=1)panel.gameObject.SetActive(false);}}
 void OnDisable(){if(busy){TorchBlend=0;TorchTarget=null;}}
 void OnGUI(){if(IsOpen||Nearby()<0||Time.timeScale<=0)return;var style=new GUIStyle(GUI.skin.box){font=GameTypography.Body,fontSize=18,alignment=TextAnchor.MiddleCenter};GUI.Box(new Rect(Screen.width/2-240,Screen.height-100,480,55),busy?"Acendendo o pavio...":"[E] Encostar a tocha no pavio\nSiga os cabos: I → II → III",style);}
}
