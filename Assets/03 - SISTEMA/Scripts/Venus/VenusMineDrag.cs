using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(12000)]
public sealed class VenusMineDrag : MonoBehaviour {
 public Transform movable;
 public BoxCollider solid;
 public float reach=3.2f;
 public bool IsDragging {get; private set;}
 StarterAssets.ThirdPersonController player;
 Vector3 previousPlayer;
 static VenusMineDrag active;
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetSession(){active=null;}
 bool Held()=> (Keyboard.current!=null&&Keyboard.current.eKey.isPressed)||(Gamepad.current!=null&&Gamepad.current.buttonWest.isPressed);
 bool CanReach(){
  if(!player)player=Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>();
  if(!player||!player.enabled||!solid||!movable)return false;
  Vector3 origin=player.transform.position+Vector3.up*.9f;
  Vector3 target=solid.bounds.ClosestPoint(origin),delta=target-origin;
  if(delta.magnitude>(IsDragging ? Mathf.Clamp(reach + .65f, 1.9f, 2.5f) : Mathf.Clamp(reach, 1.25f, 1.8f)))return false;
  foreach(var h in Physics.RaycastAll(origin,delta.normalized,delta.magnitude,~0,QueryTriggerInteraction.Ignore))
   if(!Own(h.collider)&&!h.transform.IsChildOf(player.transform)&&h.collider.gameObject.scene==gameObject.scene)return false;
  return true;
 }
 bool Own(Collider c)=> c==solid||c.transform.IsChildOf(movable);
 public bool BeginDrag(){if(Time.timeScale<=0||(active&&active!=this)||!CanReach())return false;active=this;IsDragging=true;previousPlayer=player.transform.position;return true;}
 public void Release(){IsDragging=false;if(active==this)active=null;}
 public Vector3 MoveWithPlayer(Vector3 delta){
  if(!IsDragging||!solid||!movable)return Vector3.zero;
  delta.y=0;if(delta.sqrMagnitude<.000001f)return Vector3.zero;
  var b=solid.bounds;
  Vector3 scale=solid.transform.lossyScale;
  Vector3 half=Vector3.Scale(solid.size*.46f,new Vector3(Mathf.Abs(scale.x),Mathf.Abs(scale.y),Mathf.Abs(scale.z)));
  float distance=delta.magnitude,allowed=distance;
  foreach(var h in Physics.BoxCastAll(b.center,half,delta.normalized,solid.transform.rotation,distance+.025f,~0,QueryTriggerInteraction.Ignore)){
   if(Own(h.collider)||h.transform.IsChildOf(player.transform)||h.collider.gameObject.scene!=gameObject.scene)continue;
   // Floors touch the bottom of the box; only obstacles extending above it block dragging.
   if(h.collider.bounds.max.y<=b.min.y+.12f)continue;
   if(h.distance<=.001f && Vector3.Dot(delta.normalized,h.normal)>=-.01f)continue;
   allowed=Mathf.Min(allowed,Mathf.Max(0,h.distance-.025f));
  }
  Vector3 moved=delta.normalized*allowed;movable.position+=moved;Physics.SyncTransforms();return moved;
 }
 void LateUpdate(){
  if(Time.timeScale<=0||!Held()||!player&&IsDragging||player&&!player.enabled){Release();return;}
  if(!IsDragging){BeginDrag();return;}
  if(!CanReach()){Release();return;}
  Vector3 now=player.transform.position;
  Vector3 delta=Vector3.ClampMagnitude(now-previousPlayer,.3f);
  var input=player.GetComponent<StarterAssets.StarterAssetsInputs>();
  if(input && input.move.sqrMagnitude>.01f && Camera.main){
   Vector3 forward=Camera.main.transform.forward,right=Camera.main.transform.right;
   forward.y=right.y=0;
   Vector3 desired=(forward.normalized*input.move.y+right.normalized*input.move.x).normalized;
   Vector3 toObject=solid.bounds.center-now;
   toObject.y=0;
   Vector3 contact=now+Vector3.up*.85f;
   float gap=Vector3.Distance(contact,solid.bounds.ClosestPoint(contact));
   if(Vector3.Dot(desired,toObject.normalized)>.25f && gap<.75f){
    float pushStep=Mathf.Min(.22f, 2.65f*Time.deltaTime);
    float actual=Vector3.Dot(delta,desired);
    if(actual<pushStep)delta+=desired*(pushStep-Mathf.Max(0f,actual));
   }
  }
  MoveWithPlayer(delta);previousPlayer=now;
 }
 void OnDisable(){Release();}
 void OnGUI(){if(Time.timeScale<=0||active&&active!=this||!CanReach())return;
  var style=new GUIStyle(GUI.skin.box){ font = GameTypography.Body,fontSize=17,alignment=TextAnchor.MiddleCenter,wordWrap=true};
  float width=Mathf.Min(510,Screen.width-30);
  GUI.Box(new Rect((Screen.width-width)*.5f,Screen.height-120,width,52),IsDragging?"Ande para empurrar ou puxar · Solte [E] para largar":"Segure [E] e ande para empurrar ou puxar",style);
 }
}


