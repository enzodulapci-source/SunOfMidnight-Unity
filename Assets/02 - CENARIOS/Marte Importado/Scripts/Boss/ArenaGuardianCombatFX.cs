using UnityEngine;

/// <summary>Attack feedback without changing the player's camera or global time.</summary>
public sealed class ArenaGuardianCombatFX:MonoBehaviour
{
    public ArenaBossEmergence boss;
    ParticleSystem dust;
    LineRenderer wave;
    Material particleMaterial;
    Texture2D particleTexture;
    Renderer[] core;
    MaterialPropertyBlock glow;
    AudioSource sound;
    AudioClip prepareSound,sweepSound,slamSound,chargeSound,perfectSound;
    Vector3 impactPoint;
    float waveUntil,waveSize,flashUntil,coreFlashUntil;
    bool perfectFlash;
    readonly Color amber=new Color(1,.47f,.12f),cyan=new Color(.3f,1,1);
    void Awake()
    {
        glow=new MaterialPropertyBlock();
        var all=GetComponentsInChildren<Renderer>(true);var selected=new System.Collections.Generic.List<Renderer>();
        foreach(var renderer in all)if(renderer.name.Contains("Nucleo")||renderer.name.Contains("Olho"))selected.Add(renderer);core=selected.ToArray();
        particleTexture=new Texture2D(32,32,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave};
        for(int y=0;y<32;y++)for(int x=0;x<32;x++){float r=Vector2.Distance(new Vector2(x+.5f,y+.5f),new Vector2(16,16))/16;particleTexture.SetPixel(x,y,new Color(1,1,1,Mathf.Pow(Mathf.Clamp01(1-r),2)));}particleTexture.Apply();
        particleMaterial=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")){hideFlags=HideFlags.HideAndDontSave};particleMaterial.SetFloat("_Surface",1);particleMaterial.SetFloat("_ZWrite",0);particleMaterial.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);particleMaterial.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);particleMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");particleMaterial.renderQueue=3000;particleMaterial.SetTexture("_BaseMap",particleTexture);
        dust=new GameObject("Impacto - poeira marciana").AddComponent<ParticleSystem>();dust.transform.SetParent(transform,false);var main=dust.main;main.playOnAwake=false;main.loop=false;main.simulationSpace=ParticleSystemSimulationSpace.World;main.startLifetime=new ParticleSystem.MinMaxCurve(.25f,.75f);main.startSpeed=0;main.startSize=.25f;main.maxParticles=120;main.gravityModifier=.4f;var emission=dust.emission;emission.rateOverTime=0;dust.GetComponent<ParticleSystemRenderer>().sharedMaterial=particleMaterial;dust.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        wave=new GameObject("Onda visual do impacto").AddComponent<LineRenderer>();wave.transform.SetParent(transform,false);wave.useWorldSpace=true;wave.loop=true;wave.positionCount=64;wave.widthMultiplier=.09f;wave.sharedMaterial=particleMaterial;wave.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;wave.enabled=false;
        sound=gameObject.AddComponent<AudioSource>();sound.playOnAwake=false;sound.spatialBlend=.8f;sound.volume=.32f;sound.minDistance=4;sound.maxDistance=45;sound.dopplerLevel=0;
        prepareSound=Tone("Pedra em tensao",100,.22f);sweepSound=Tone("Varredura de rocha",190,.23f);slamSound=Tone("Impacto pesado",54,.42f);chargeSound=Tone("Investida de pedra",80,.32f);perfectSound=Tone("Esquiva precisa",640,.24f);
    }
    AudioClip Tone(string name,float frequency,float seconds)
    {
        int count=Mathf.CeilToInt(seconds*22050);var data=new float[count];
        for(int i=0;i<count;i++){float t=i/22050f,fade=Mathf.Exp(-t/seconds*6);float noise=(Mathf.PerlinNoise(i*.23f,frequency)-.5f)*.2f;data[i]=(Mathf.Sin(2*Mathf.PI*frequency*t)*.6f+Mathf.Sin(2*Mathf.PI*frequency*1.48f*t)*.12f+noise)*fade;}
        var clip=AudioClip.Create(name,count,1,22050,false);clip.hideFlags=HideFlags.HideAndDontSave;clip.SetData(data,0);return clip;
    }
    public void Prepare(ArenaBossEmergence.AttackKind kind)
    {
        if(sound==null)return;sound.pitch=kind==ArenaBossEmergence.AttackKind.Slam?.75f:kind==ArenaBossEmergence.AttackKind.Charge?.9f:1.15f;sound.PlayOneShot(prepareSound,.55f);
    }
    public void Impact(ArenaBossEmergence.AttackKind kind,Vector3 point,bool perfect,bool hit)
    {
        impactPoint=point+Vector3.up*.1f;waveUntil=Time.time+.6f;waveSize=kind==ArenaBossEmergence.AttackKind.Slam?5.7f:kind==ArenaBossEmergence.AttackKind.Charge?3.2f:2.5f;coreFlashUntil=Time.time+.35f;perfectFlash=perfect;
        if(perfect)flashUntil=Time.unscaledTime+.28f;
        if (hit) PlayerStatusSignals.ReportHit();
        dust.Play();int count=kind==ArenaBossEmergence.AttackKind.Slam?32:18;
        for(int i=0;i<count;i++){float angle=i*Mathf.PI*2/count;Vector3 radial=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));var emit=new ParticleSystem.EmitParams{position=point+radial*.45f+Vector3.up*.12f,velocity=radial*(kind==ArenaBossEmergence.AttackKind.Slam?3:1.8f)+Vector3.up*(.6f+(i%4)*.3f),startSize=.16f+(i%3)*.09f,startColor=new Color(.65f,.36f,.2f,.65f)};dust.Emit(emit,1);}
        sound.pitch=1;sound.PlayOneShot(kind==ArenaBossEmergence.AttackKind.Slam?slamSound:kind==ArenaBossEmergence.AttackKind.Charge?chargeSound:sweepSound);
        if(perfect)sound.PlayOneShot(perfectSound,.55f);
    }
    void Update()
    {
        if(boss==null)return;
        if(glow==null)glow=new MaterialPropertyBlock();
        if(core==null)core=System.Array.FindAll(GetComponentsInChildren<Renderer>(true),r=>r.name.Contains("Nucleo")||r.name.Contains("Olho"));
        bool cinematic=boss.cinematic!=null&&boss.cinematic.IsPlaying;
        if(wave!=null){wave.enabled=boss.HasEmerged&&!cinematic&&Time.time<waveUntil;if(wave.enabled){float u=1-(waveUntil-Time.time)/.6f,radius=Mathf.Lerp(.3f,waveSize,u);Color color=perfectFlash?cyan:amber;color.a=(1-u)*.7f;wave.startColor=wave.endColor=color;for(int i=0;i<64;i++){float a=i*Mathf.PI*2/64;wave.SetPosition(i,impactPoint+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*radius);}}}
        Color emission=boss.IsPacified?new Color(.2f,.7f,.48f):boss.IsAngry?new Color(1,.13f,.02f):amber;
        float brightness=.8f+.12f*Mathf.Sin(Time.time*2);
        if(boss.State==ArenaBossEmergence.CombatState.Windup||boss.State==ArenaBossEmergence.CombatState.Striking)brightness=1.1f+boss.AttackProgress*2.3f;
        if(Time.time<coreFlashUntil){brightness=3;if(perfectFlash)emission=cyan;}
        glow.Clear();glow.SetColor("_EmissionColor",emission*brightness);foreach(var renderer in core)if(renderer!=null)renderer.SetPropertyBlock(glow);
    }
    void OnGUI()
    {
        if(boss==null||!perfectFlash||boss.BriefingOpen||boss.cinematic!=null&&boss.cinematic.IsPlaying||Time.unscaledTime>=flashUntil)return;
        Color old=GUI.color;Color color=cyan;color.a=Mathf.Clamp01((flashUntil-Time.unscaledTime)/.28f)*.28f;GUI.color=color;float border=Mathf.Clamp(Screen.height*.014f,4,18);
        GUI.DrawTexture(new Rect(0,0,Screen.width,border),Texture2D.whiteTexture);GUI.DrawTexture(new Rect(0,Screen.height-border,Screen.width,border),Texture2D.whiteTexture);GUI.DrawTexture(new Rect(0,0,border,Screen.height),Texture2D.whiteTexture);GUI.DrawTexture(new Rect(Screen.width-border,0,border,Screen.height),Texture2D.whiteTexture);GUI.color=old;
    }
    void OnDisable(){if(wave!=null)wave.enabled=false;if(dust!=null)dust.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);waveUntil=flashUntil=0;}
    void OnDestroy(){if(particleMaterial!=null)Destroy(particleMaterial);if(particleTexture!=null)Destroy(particleTexture);foreach(var clip in new[]{prepareSound,sweepSound,slamSound,chargeSound,perfectSound})if(clip!=null)Destroy(clip);}
}



