using System.Collections.Generic;
using StarterAssets;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-100)]
public sealed class JupiterParkour : MonoBehaviour
{
    readonly HashSet<Collider> ice = new();
    readonly HashSet<Collider> lava = new();
    readonly Dictionary<Collider, MovingPlatform> moving = new();
    readonly List<MovingPlatform> platforms = new();
    Transform checkpoint;
    Vector3 iceVelocity;
    float nextDamage;
    float lavaContact;
    float fallHeight = float.NegativeInfinity;
    ThirdPersonController movement;

    sealed class MovingPlatform
    {
        public Transform transform;
        public Vector3 origin, travel, delta;
        public float speed, phase;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= SetUp;
        SceneManager.sceneLoaded += SetUp;
    }

    static void SetUp(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "Jupiter_Arena") return;
        foreach (var root in scene.GetRootGameObjects())
        {
            var player = root.GetComponentInChildren<ThirdPersonController>();
            if (!player) continue;
            if (!Camera.main)
            {
                var cameraRoot = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                SceneManager.MoveGameObjectToScene(cameraRoot, scene);
                cameraRoot.tag = "MainCamera";
                var camera = cameraRoot.GetComponent<Camera>();
                camera.farClipPlane = 2500f;
                camera.fieldOfView = 55f;
                cameraRoot.transform.SetPositionAndRotation(
                    player.transform.position - player.transform.forward * 4f + Vector3.up * 2f,
                    player.transform.rotation);
                cameraRoot.AddComponent<SimpleFollowCamera>().target = player.transform;
            }
            player.JumpHeight = 1.92f;
            player.gameObject.AddComponent<JupiterParkour>();
            player.gameObject.AddComponent<JupiterArenaBoss>();
            return;
        }
    }

    void Start()
    {
        movement = GetComponent<ThirdPersonController>();
        checkpoint = GameObject.Find("PlayerSpawn")?.transform;
        var finalStep = GameObject.Find("Etapa 14");
        if (checkpoint && finalStep)
            fallHeight = Mathf.Min(checkpoint.position.y, finalStep.transform.position.y) - 3.5f;
        Material ember = null;
        var renderers = FindObjectsByType<MeshRenderer>();
        foreach (var renderer in renderers)
        {
            if (renderer.gameObject.scene == gameObject.scene && renderer.sharedMaterial && renderer.sharedMaterial.name == "Brasa")
            {
                ember = renderer.sharedMaterial;
                break;
            }
        }
        foreach (var renderer in renderers)
        {
            if (renderer.gameObject.scene != gameObject.scene) continue;
            var material = renderer.sharedMaterial;
            string surface = material ? material.name : "";
            bool aurora = renderer.transform.parent && renderer.transform.parent.name == "Passagem da Aurora";
            bool fireStep = aurora && (renderer.name == "Etapa 12" || renderer.name == "Etapa 13");
            if (fireStep && ember) renderer.sharedMaterial = ember;
            bool slippery = !fireStep && (surface == "Gelo azul" || surface == "Neve" ||
                (aurora && (renderer.name == "Etapa 3" || renderer.name == "Etapa 6")));
            bool hot = fireStep || renderer.name == "Veio de lava" || surface == "Brasa" || surface.Contains("Lava", System.StringComparison.OrdinalIgnoreCase);
            Vector3 travel = renderer.name switch
            {
                "Etapa 3" when aurora => renderer.transform.parent.right * 1.65f,
                "Etapa 6" when aurora => Vector3.up * .9f,
                "Etapa 9" when aurora => renderer.transform.parent.right * 1.8f,
                "Etapa 12" when aurora => renderer.transform.parent.right * 1.45f + Vector3.up * .45f,
                "Salto baixo" when aurora => renderer.transform.parent.right * .85f,
                "03 - Salto" => new Vector3(2.35f, 0, 0),
                "06 - Salto" => new Vector3(0, 1.35f, 0),
                "09 - Salto" => new Vector3(0, 0, 2.4f),
                "12 - Salto" => new Vector3(2.25f, .6f, 0),
                "Salto 3" => new Vector3(0, 0, 1.6f),
                "Salto 7" => new Vector3(1.55f, .35f, 0),
                "Salto 10" => new Vector3(0, .75f, 0),
                _ => Vector3.zero
            };
            if (!slippery && !hot && travel == Vector3.zero) continue;
            if (travel != Vector3.zero && renderer.isPartOfStaticBatch)
            {
                if (!renderer.TryGetComponent<MeshFilter>(out var originalMesh) || !originalMesh.sharedMesh) continue;
                var dynamicStep = new GameObject(renderer.name + " / móvel", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
                dynamicStep.transform.SetParent(renderer.transform, false);
                dynamicStep.GetComponent<MeshFilter>().sharedMesh = originalMesh.sharedMesh;
                dynamicStep.GetComponent<MeshRenderer>().sharedMaterials = renderer.sharedMaterials;
                dynamicStep.GetComponent<MeshCollider>().sharedMesh = originalMesh.sharedMesh;
                foreach (var originalCollider in renderer.GetComponents<Collider>()) originalCollider.enabled = false;
                renderer.enabled = false;
                var movingCollider = dynamicStep.GetComponent<Collider>();
                if (hot) lava.Add(movingCollider);
                RegisterMovingPlatform(dynamicStep.transform, movingCollider, travel, slippery);
                continue;
            }
            var collider = renderer.GetComponent<Collider>();
            if (!collider && renderer.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh)
            {
                var meshCollider = renderer.gameObject.AddComponent<MeshCollider>();
                meshCollider.sharedMesh = filter.sharedMesh;
                collider = meshCollider;
            }
            if (!collider) continue;
            if (slippery) ice.Add(collider);
            if (hot) lava.Add(collider);
            if (travel == Vector3.zero) continue;
            RegisterMovingPlatform(renderer.transform, collider, travel, slippery);
        }
    }

    void RegisterMovingPlatform(Transform step, Collider collider, Vector3 travel, bool slippery)
    {
        var size = step.localScale;
        step.localScale = new Vector3(size.x * .87f, size.y, size.z * .87f);
        var platform = new MovingPlatform
        {
            transform = step,
            origin = step.position,
            travel = travel,
            speed = 1.15f + platforms.Count * .075f,
            phase = platforms.Count * .85f
        };
        if (slippery) ice.Add(collider);
        platforms.Add(platform);
        moving[collider] = platform;
    }

    void Update()
    {
        if (movement && movement.enabled && checkpoint && transform.position.y < fallHeight)
        {
            VenusDeathScreen.Respawn(movement, checkpoint, "Queda na Passagem da Aurora");
            return;
        }
        foreach (var platform in platforms)
        {
            Vector3 position = platform.origin + platform.travel * Mathf.Sin(Time.time * platform.speed + platform.phase);
            platform.delta = position - platform.transform.position;
            platform.transform.position = position;
        }
        if (platforms.Count > 0) Physics.SyncTransforms();
    }

    bool TouchingLava()
    {
        var origin = transform.position + Vector3.up * .38f;
        foreach (var hazard in lava)
        {
            if (!hazard || !hazard.enabled) continue;
            if (hazard.Raycast(new Ray(origin, Vector3.down), out var hit, .52f) && hit.normal.y > .2f)
                return true;
        }
        return false;
    }

    public Vector3 AdjustMovement(Vector3 velocity, bool grounded, CharacterController controller, bool hasInput)
    {
        var up = Vector3.up;
        RaycastHit hit = default;
        bool hasFloor = grounded && Physics.Raycast(transform.position + up * .3f, -up, out hit,
            .85f, ~0, QueryTriggerInteraction.Ignore);
        lavaContact = ((hasFloor && lava.Contains(hit.collider)) || TouchingLava()) ? lavaContact + Time.deltaTime : 0f;
        if (Time.time >= nextDamage && lavaContact >= .23f)
        {
            nextDamage = Time.time + 1.15f;
            var health = PlayerStatusHUD.Instance;
            if (health)
            {
                health.TakeDamage(9f);
                if (health.Health <= 0)
                    VenusDeathScreen.Respawn(GetComponent<ThirdPersonController>(), checkpoint, "Queimadura na lava");
            }
        }

        if (!hasFloor || !ice.Contains(hit.collider)) iceVelocity = velocity;
        else iceVelocity = Vector3.MoveTowards(iceVelocity, hasInput ? velocity : Vector3.zero,
            (hasInput ? 4.2f : 1.05f) * Time.deltaTime);
        if (hasFloor && moving.TryGetValue(hit.collider, out var platform))
            controller.Move(platform.delta);
        return iceVelocity;
    }
}
