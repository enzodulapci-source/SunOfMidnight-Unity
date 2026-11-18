using UnityEngine;

public sealed class Terra2Enemy : MonoBehaviour
{
    public Vector3 home, patrolA, patrolB;
    public int health=3; public bool confineToArena; public Vector3 arenaCenter; public float arenaRadius=5.2f;
    public float speed=2.1f, detectionRange=14, attackRange=1.9f;
    CharacterController controller;
    Terra2Combat player;
    Vector3 target;
    float gravity, nextAttack, windupUntil;
    bool winding, towardB=true;
    Renderer[] body;
    MaterialPropertyBlock block;
    void Awake() { controller=GetComponent<CharacterController>(); body=GetComponentsInChildren<Renderer>(); block=new MaterialPropertyBlock(); }
    void Update()
    {
        if(Time.timeScale==0||health<=0) return;
        if(player==null) player=FindAnyObjectByType<Terra2Combat>();
        float distance=player!=null?Vector3.Distance(transform.position,player.transform.position):float.MaxValue;
        if(winding)
        {
            if(Time.time>=windupUntil) { winding=false; Glow(false); if(distance<attackRange+.4f) player.TakeHit(); nextAttack=Time.time+1.5f; }
        }
        else if(distance<attackRange&&Time.time>=nextAttack) { winding=true;windupUntil=Time.time+.65f;Glow(true); }
        target=distance<detectionRange&&Vector3.Distance(player.transform.position,home)<22 ? player.transform.position : (towardB?patrolB:patrolA);
        if(Vector3.Distance(transform.position,target)<1) towardB=!towardB;
        if(confineToArena) { var offset=target-arenaCenter; offset.y=0; if(offset.magnitude>arenaRadius) target=arenaCenter+offset.normalized*arenaRadius; }
        var delta=target-transform.position;delta.y=0;
        if(delta.sqrMagnitude>.2f) transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(delta),Time.deltaTime*6);
        gravity=controller.isGrounded?-2:Mathf.Max(-25,gravity-18*Time.deltaTime);
        Vector3 velocity=(!winding&&delta.magnitude>attackRange*.8f?delta.normalized*speed:Vector3.zero)+Vector3.up*gravity;
        controller.Move(velocity*Time.deltaTime);
        if(transform.position.y<-10) { controller.enabled=false; transform.position=home; controller.enabled=true; }
    }
    void Glow(bool warning) { foreach(var r in body) { block.Clear();block.SetColor("_EmissionColor",warning?new Color(1.2f,.3f,.03f):Color.black);r.SetPropertyBlock(block); } }
    public void Purify() { if(health<=0)return;health=0;controller.enabled=false;gameObject.SetActive(false); }
}
