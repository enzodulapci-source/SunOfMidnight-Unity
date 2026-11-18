using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(10000)]
public sealed class PortalEntryCameraLock : MonoBehaviour
{
 Vector3 fixedPosition,originalPosition;Quaternion fixedRotation,originalRotation;
 readonly List<Behaviour> followers=new List<Behaviour>();
 public bool Locked {get;private set;}
 public void Acquire(Vector3 start,Vector3 direction,Vector3 opening)
 {
  originalPosition=transform.position;originalRotation=transform.rotation;
  foreach(var component in GetComponents<Behaviour>()){
   if(component==this||component is Camera||!component.enabled)continue;
   string name=component.GetType().Name;
   if(name=="SimpleFollowCamera"||name=="SolPortableCamera"||name.Contains("CinemachineBrain")){followers.Add(component);component.enabled=false;}
  }
  fixedPosition=start-direction*4.5f+Vector3.up*2.1f;
  var target=Vector3.Lerp(start,opening,.55f)+Vector3.up*1.15f;
  fixedRotation=Quaternion.LookRotation(target-fixedPosition,Vector3.up);
  transform.SetPositionAndRotation(fixedPosition,fixedRotation);Locked=true;
 }
 void LateUpdate(){if(Locked)transform.SetPositionAndRotation(fixedPosition,fixedRotation);}
 public void Release(bool restore)
 {
  Locked=false;
  foreach(var follower in followers)if(follower)follower.enabled=true;followers.Clear();
  if(restore)transform.SetPositionAndRotation(originalPosition,originalRotation);
 }
}
