using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Luminous silhouettes along the dodge; never clones gameplay components.</summary>
[DisallowMultipleComponent]
public sealed class SolAnimeDash : MonoBehaviour
{
    [Min(.02f)] public float interval=.08f;
    [Min(.05f)] public float lifetime=.22f;
    [Range(0,1)] public float opacity=.65f;
    [Range(.3f,1)] public float silhouetteScale=.78f;
    [Min(1)] public int maxAfterimages=3;
    [Min(0)] public float minSpacing=.55f;
    [Header("Entrada e saida visiveis")]
    [Min(0)] public float entrySeconds=.09f, exitSeconds=.08f;
    public bool IsPlaying {get;private set;}
    public int GhostCount => ghosts.Count;
    Renderer[] sources;
    Transform visualRoot;
    bool[] visibleBeforeDash;
    bool bodyHidden;

    Material material;
    float nextGhost, startedAt, hideAt, revealAt;
    int emitted;
    Vector3 lastGhostPosition;
    readonly List<Ghost> ghosts=new List<Ghost>();
    sealed class Ghost {public GameObject root;public float born,scale;public Mesh mesh;public MeshRenderer renderer;}
    MaterialPropertyBlock properties;
    static readonly int ColorId=Shader.PropertyToID("_Color");
    public void Begin(float seconds=.32f)
    {
        if(!isActiveAndEnabled||IsPlaying)return;
        if(material==null){
            var shader=Resources.Load<Shader>("AnimeDashSilhouette");
            if(shader==null){Debug.LogWarning("Dash: shader AnimeDashSilhouette ausente.",this);return;}
            material=new Material(shader){name="Rastro solar da esquiva"};
            properties=new MaterialPropertyBlock();
        }
        foreach (var ghost in ghosts) Remove(ghost);
        ghosts.Clear();
        visualRoot = transform.Find("Sol_Modelagem");
        sources = GetComponentsInChildren<Renderer>(false);
        visibleBeforeDash = new bool[sources.Length];
        for (int i = 0; i < sources.Length; i++)
            visibleBeforeDash[i] = sources[i].enabled && !sources[i].forceRenderingOff;

        // Let the anticipation and recovery poses show instead of hiding the full animation.
        startedAt=Time.time;hideAt=startedAt+Mathf.Min(entrySeconds,seconds*.3f);
        revealAt=startedAt+Mathf.Max(seconds*.6f,seconds-exitSeconds);
        emitted=0;IsPlaying=true;
    }
    public void End()
    {
        IsPlaying = false;
        if (!bodyHidden) return;
        for (int i = 0; i < sources.Length; i++)
            if (sources[i] && visibleBeforeDash[i]) sources[i].forceRenderingOff = false;
        bodyHidden = false;
    }
    void LateUpdate()
    {
        if(IsPlaying){
            if(Time.time>=revealAt && bodyHidden)End();
            else if(Time.time>=hideAt){
                if(emitted==0){
                    Spawn();emitted++;lastGhostPosition=transform.position;
                    for (int i = 0; i < sources.Length; i++)
                        if (sources[i] && visibleBeforeDash[i]) sources[i].forceRenderingOff = true;
                    bodyHidden = true;
                    nextGhost=Time.time+Mathf.Max(.02f,interval);
                }else if(emitted<Mathf.Max(1,maxAfterimages)&&Time.time>=nextGhost&&
                         Vector3.Distance(lastGhostPosition,transform.position)>=minSpacing){
                    Spawn();emitted++;lastGhostPosition=transform.position;nextGhost=Time.time+Mathf.Max(.02f,interval);
                }
            }
        }
        for(int i=ghosts.Count-1;i>=0;i--){
            var ghost=ghosts[i];float age=(Time.time-ghost.born)/Mathf.Max(.05f,lifetime);
            if(age>=1 || (ghost.root.transform.position-transform.position).sqrMagnitude>9f){Remove(ghost);ghosts.RemoveAt(i);continue;}
            properties.SetColor(ColorId,Color.Lerp(new Color(1f,.97f,.67f,opacity),new Color(1f,.64f,.12f,0f),age*age));
            ghost.root.transform.localScale=Vector3.one*(ghost.scale*Mathf.Lerp(1,.9f,Mathf.SmoothStep(0,1,age)));
            if(ghost.renderer)ghost.renderer.SetPropertyBlock(properties);
        }
    }
    void Spawn()
    {
        var ghost=new Ghost{root=new GameObject("Vulto do dash"),born=Time.time,scale=Mathf.Max(.94f,silhouetteScale)};
        ghost.root.hideFlags=HideFlags.DontSave;
        ghost.root.transform.position = transform.position;
        var toGhost = ghost.root.transform.worldToLocalMatrix;
        var pieces = new List<CombineInstance>();
        var temporary = new List<Mesh>();
        for (int i = 0; i < sources.Length; i++)
        {
            var source = sources[i];
            if (!source || !source.gameObject.activeInHierarchy || !visibleBeforeDash[i] ||
                (visualRoot && !source.transform.IsChildOf(visualRoot))) continue;
            Mesh mesh;
            if (source is SkinnedMeshRenderer skin && skin.sharedMesh && skin.sharedMesh.vertexCount > 0)
            {
                mesh = new Mesh();
                skin.BakeMesh(mesh);
                temporary.Add(mesh);
            }
            else if (source is MeshRenderer && source.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh && filter.sharedMesh.isReadable)
                mesh = filter.sharedMesh;
            else continue;

            if (mesh.vertexCount == 0 ||
                (source.transform.TransformPoint(mesh.bounds.center)-transform.position).sqrMagnitude>6.25f) continue;
            for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
                if (mesh.GetIndexCount(submesh) > 0)
                    pieces.Add(new CombineInstance { mesh = mesh, subMeshIndex = submesh, transform = toGhost * source.localToWorldMatrix });
        }

        if (pieces.Count > 0)
        {
            ghost.mesh = new Mesh { name = "Rastro solar", indexFormat = IndexFormat.UInt32 };
            ghost.mesh.CombineMeshes(pieces.ToArray(), true, true);
            ghost.root.AddComponent<MeshFilter>().sharedMesh = ghost.mesh;
            ghost.renderer = ghost.root.AddComponent<MeshRenderer>();
            ghost.renderer.sharedMaterial = material;
            ghost.renderer.shadowCastingMode = ShadowCastingMode.Off;
            ghost.renderer.receiveShadows = false;
            properties.SetColor(ColorId, new Color(1f, .94f, .49f, opacity));
            ghost.renderer.SetPropertyBlock(properties);
            ghost.root.transform.position += Vector3.up * .38f;
            ghost.root.transform.localScale = Vector3.one * ghost.scale;
            ghosts.Add(ghost);
        }
        else Destroy(ghost.root);

        foreach (var mesh in temporary) Destroy(mesh);
    }

    static void Remove(Ghost ghost)
    {
        if (ghost.root) Destroy(ghost.root);
        if (ghost.mesh) Destroy(ghost.mesh);
    }
    void OnDisable(){End();foreach(var ghost in ghosts)Remove(ghost);ghosts.Clear();}
    void OnDestroy(){if(material!=null)Destroy(material);}
}

