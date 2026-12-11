using System.Collections;
using StarterAssets;
using UnityEngine;
using System.Collections.Generic;

public sealed class JupiterArenaBoss : MonoBehaviour
{
    Transform boss, bossVisual, checkpoint;
    ThirdPersonController movement;
    LineRenderer warning;
    Material warningMaterial, impactMaterial;
    GameObject guardianPrefab;
    readonly Dictionary<Material, Material> guardianMaterials = new();
    MaterialPropertyBlock energyProperties;
    static readonly int EnergyTint = Shader.PropertyToID("_Tint");
    static readonly int EnergyEffect = Shader.PropertyToID("_Effect");
    Vector3 center, impact;
    float strikeMotionAt = -10f;
    float nextAttack, impactAt;
    float attackRadius, bossWindupDuration, bossImpactRadius;
    MeshRenderer bossImpactWave;
    static readonly AnimationCurve SlamPitch = new(
        new Keyframe(0f, 0f), new Keyframe(.62f, -23f), new Keyframe(.82f, -28f), new Keyframe(1f, 38f));
    static readonly AnimationCurve SlamHeight = new(
        new Keyframe(0f, 0f), new Keyframe(.59f, .68f), new Keyframe(.80f, .81f), new Keyframe(1f, -.12f));
    const int DodgesBeforeTruce = 6;
    int successfulDodges;
    GUIStyle guardianHudLabel;
    bool truce;
    bool started, introduced, briefing;
    bool revealing, movementWasEnabled, followWasEnabled;
    Camera revealCamera;
    SimpleFollowCamera followCamera;
    Vector3 cameraStart, landingPoint, arenaForward;
    Quaternion cameraRotation;
    float cameraFov, landingHeight;
    Transform arenaOrb;
    Vector3 orbFocus, orbCenter;
    readonly List<(Transform link, Vector3 rest, Quaternion rotation, float weight, float phase)> chainLinks = new();
    Quaternion orbRotation;

    void Awake()
    {
        energyProperties = new MaterialPropertyBlock();
    }

    void Start()
    {
        movement = GetComponent<ThirdPersonController>();
        var landing = GameObject.Find("Etapa 14");
        var previous = GameObject.Find("Etapa 13");
        guardianPrefab = Resources.Load<GameObject>("ModelosYann/Jupiter/Jupiter_Personagem");
        var unlit = Shader.Find("Universal Render Pipeline/Unlit");
        if (!landing || !previous || !guardianPrefab || !unlit) { enabled = false; return; }

        var top = landing.GetComponent<Renderer>();
        if (!top) top = landing.GetComponentInChildren<Renderer>();
        float floorY = top ? top.bounds.max.y : landing.transform.position.y;
        Vector3 forward = Vector3.ProjectOnPlane(landing.transform.position - previous.transform.position, Vector3.up).normalized;
        landingPoint = landing.transform.position;
        landingHeight = floorY;
        arenaForward = forward;
        ConfigureOrb();
        center = landingPoint + forward * 12f;
        center.y = floorY;
        FindArenaSurface();

        checkpoint = new GameObject("Júpiter / checkpoint do Guardião").transform;
        checkpoint.position = new Vector3(landingPoint.x, floorY + .12f, landingPoint.z);
        checkpoint.rotation = Quaternion.LookRotation(forward);
        warningMaterial = new Material(unlit) { color = new Color(1f, .35f, .06f) };
    }

    void FindArenaSurface()
    {
        // Give the existing arena meshes a physical surface without creating a floor.
        var scenery = GameObject.Find("planeta jupiter");
        if (scenery)
        {
            ExpandArena(scenery.transform);
            Bounds arenaBounds = default;
            bool hasArenaBounds = false;
            foreach (var mesh in scenery.GetComponentsInChildren<MeshFilter>())
            {
                if (mesh.name != "pCylinder1" && mesh.name != "circulo_gelo" && mesh.name != "circulo_fogo")
                    continue;
                if (mesh.sharedMesh && !mesh.GetComponent<Collider>())
                    mesh.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh.sharedMesh;
                if (mesh.name != "pCylinder1" && mesh.TryGetComponent<Renderer>(out var surface))
                {
                    if (hasArenaBounds) arenaBounds.Encapsulate(surface.bounds);
                    else arenaBounds = surface.bounds;
                    hasArenaBounds = true;
                }
            }
            if (hasArenaBounds)
                center = new Vector3(arenaBounds.center.x, arenaBounds.max.y, arenaBounds.center.z);
            Physics.SyncTransforms();
        }
        float highest = float.NegativeInfinity;
        foreach (var hit in Physics.RaycastAll(center + Vector3.up * 2.5f, Vector3.down, 6f,
                     ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.normal.y < .65f || hit.transform.IsChildOf(transform)) continue;
            highest = Mathf.Max(highest, hit.point.y);
        }
        if (!float.IsNegativeInfinity(highest)) center.y = highest;
    }

    void ExpandArena(Transform scenery)
    {
        // Scale the arena footprint around the parkour landing, with height unchanged.
        var floorGroup = new GameObject("Arena ampliada de Júpiter").transform;
        floorGroup.position = landingPoint;
        floorGroup.SetParent(scenery, true);
        for (int i = scenery.childCount - 1; i >= 0; i--)
        {
            var part = scenery.GetChild(i);
            if (part.name == "pCylinder1" || part.name == "pCylinder2" ||
                part.name == "circulo_gelo" || part.name == "circulo_fogo" ||
                part.name == "ruinas_do_meio" || part.name == "ruinas_fogo" ||
                part.name == "ponte" || part.name == "ponte_2" || part.name == "pasted__ponte" ||
                part.name.StartsWith("passagem_baixo_ponte", System.StringComparison.Ordinal))
                part.SetParent(floorGroup, true);
        }
        floorGroup.localScale = Vector3.Scale(floorGroup.localScale, new Vector3(1.30f, 1f, 1.30f));
    }

    void ConfigureOrb()
    {
        var inner = GameObject.Find("bola_central1");
        var other = GameObject.Find("bola_central");
        var innerRenderer = inner ? inner.GetComponentInChildren<Renderer>() : null;
        var otherRenderer = other ? other.GetComponentInChildren<Renderer>() : null;
        if (innerRenderer && otherRenderer &&
            otherRenderer.bounds.extents.sqrMagnitude < innerRenderer.bounds.extents.sqrMagnitude)
            innerRenderer = otherRenderer;
        var surface = innerRenderer ? innerRenderer : otherRenderer;
        if (surface)
        {
            arenaOrb = surface.transform;
            orbRotation = arenaOrb.localRotation;
            orbCenter = surface.bounds.center;
            orbFocus = arenaOrb.InverseTransformPoint(orbCenter);
        }

        for (int index = 0; index < 2; index++)
        {
            var chain = GameObject.Find(index == 0 ? "corrente" : "corrente1");
            if (!chain) continue;
            for (int linkIndex = 0; linkIndex < chain.transform.childCount; linkIndex++)
            {
                var link = chain.transform.GetChild(linkIndex);
                float along = linkIndex / Mathf.Max(1f, chain.transform.childCount - 1f);
                chainLinks.Add((link, link.localPosition, link.localRotation,
                    Mathf.Sin(along * Mathf.PI), 2f * along + index * .9f));
            }
        }
    }

    void SpawnGuardian()
    {
        if (boss) return;
        boss = new GameObject("Júpiter / chefe final").transform;
        boss.position = center;
        bossVisual = BuildCharacter(guardianPrefab, boss, 4.9f);
        ApplyGuardianMaterials();
        warning = new GameObject("Área de impacto").AddComponent<LineRenderer>();
        warning.transform.SetParent(boss, true);
        warning.loop = true;
        warning.positionCount = 64;
        warning.widthMultiplier = .13f;
        warning.sharedMaterial = warningMaterial;
        warning.enabled = false;
    }

    void ApplyGuardianMaterials()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader) return;
        foreach (var renderer in bossVisual.GetComponentsInChildren<Renderer>())
        {
            var slots = renderer.sharedMaterials;
            for (int slot = 0; slot < slots.Length; slot++)
            {
                Material source = slots[slot];
                if (!source || !source.shader) continue;
                bool skin = source.name.Equals("lambert1", System.StringComparison.OrdinalIgnoreCase) ||
                    source.name.Equals("lambert3", System.StringComparison.OrdinalIgnoreCase);
                if (!skin && source.shader.name.StartsWith("Universal Render Pipeline/")) continue;
                if (!guardianMaterials.TryGetValue(source, out var converted))
                {
                    Color tint = source.color;
                    if (skin)
                    {
                        tint = source.name.Equals("lambert1", System.StringComparison.OrdinalIgnoreCase)
                            ? new Color(.62f, .47f, .36f) : new Color(.46f, .31f, .22f);
                    }
                    converted = new Material(shader) { name = source.name, color = tint };
                    converted.mainTexture = source.mainTexture;
                    if (skin)
                    {
                        converted.SetColor("_EmissionColor", tint.linear * .14f);
                        converted.EnableKeyword("_EMISSION");
                    }
                    if (source.mainTexture)
                    {
                        converted.mainTextureScale = source.mainTextureScale;
                        converted.mainTextureOffset = source.mainTextureOffset;
                    }
                    bool metal = source.name.StartsWith("blinn", System.StringComparison.OrdinalIgnoreCase);
                    converted.SetFloat("_Metallic", metal ? .40f : 0f);
                    converted.SetFloat("_Smoothness", metal ? .32f : .22f);
                    guardianMaterials.Add(source, converted);
                }
                slots[slot] = converted;
            }
            renderer.sharedMaterials = slots;
        }
    }

    static Transform BuildCharacter(GameObject prefab, Transform anchor, float height)
    {
        var visual = new GameObject("Animação").transform;
        visual.SetParent(anchor, false);
        var model = Instantiate(prefab, visual, false);
        foreach (var camera in model.GetComponentsInChildren<Camera>(true)) camera.enabled = false;
        foreach (var light in model.GetComponentsInChildren<Light>(true)) light.enabled = false;
        foreach (var collider in model.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
        var parts = model.GetComponentsInChildren<Renderer>();
        if (parts.Length == 0) return visual;
        var bounds = parts[0].bounds;
        foreach (var part in parts) bounds.Encapsulate(part.bounds);
        float fit = height / Mathf.Max(.01f, bounds.size.y);
        model.transform.localScale *= fit;
        model.transform.position += (anchor.position -
            new Vector3(bounds.center.x, bounds.min.y, bounds.center.z)) * fit;
        return visual;
    }

    void LateUpdate()
    {
        float time = Time.time;
        if (arenaOrb)
        {
            arenaOrb.localRotation = orbRotation * Quaternion.AngleAxis(time * 49f % 360f, Vector3.up);
            arenaOrb.position += orbCenter - arenaOrb.TransformPoint(orbFocus);
        }
        foreach (var joint in chainLinks)
        {
            float sway = Mathf.Sin(time * 1.9f + joint.phase) * joint.weight;
            Vector3 wind = (Vector3.up * .095f + arenaForward * .19f) * sway;
            joint.link.localPosition = joint.rest + joint.link.parent.InverseTransformVector(wind);
            joint.link.localRotation = joint.rotation * Quaternion.Euler(0f, sway * 3f, sway * 7f);
        }
        UpdateBossImpact(time - strikeMotionAt);
        if (!bossVisual) return;
        float sinceImpact = Time.time - strikeMotionAt;
        float windup = impactAt > 0f ? 1f - Mathf.Clamp01((impactAt - Time.time) / bossWindupDuration) : 0f;
        float recovery = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(sinceImpact / .58f));
        float pitch = impactAt > 0f ? SlamPitch.Evaluate(windup) : 38f * recovery;
        float height = impactAt > 0f ? SlamHeight.Evaluate(windup) : -.12f * recovery;
        float advance = impactAt > 0f ? Mathf.SmoothStep(0f, .76f, Mathf.InverseLerp(.80f, 1f, windup)) :
            .76f * recovery;
        bossVisual.localPosition = new Vector3(0f, height, advance);
        bossVisual.localRotation = Quaternion.Euler(pitch, 0f, (successfulDodges >= 3 ? -11f : 5f) * Mathf.Sin(windup * Mathf.PI));
    }

    void Update()
    {
        if (revealing || !guardianPrefab || truce || briefing || CampaignFlow26.ModalOpen || Time.timeScale <= 0) return;
        if (!introduced)
        {
            Vector3 arrival = transform.position - landingPoint;
            if (movement.enabled && movement.Grounded &&
                Mathf.Abs(transform.position.y - landingHeight) <= 2.2f &&
                Vector3.ProjectOnPlane(arrival, Vector3.up).sqrMagnitude <= 36f &&
                Vector3.Dot(arrival, arenaForward) >= -.8f)
                StartCoroutine(RevealArena());
            return;
        }
        if (!boss) return;
        var offset = transform.position - center;
        Vector3 horizontal = Vector3.ProjectOnPlane(offset, Vector3.up);
        Vector3 approach = Vector3.ProjectOnPlane(transform.position - landingPoint, Vector3.up);
        if ((Mathf.Abs(offset.y) > 3f || horizontal.sqrMagnitude > 324f) && approach.sqrMagnitude > 36f)
        {
            started = false;
            warning.enabled = false;
            impactAt = 0f;
            return;
        }
        if (!started) { started = true; nextAttack = Time.time + 1.3f; }
        var facing = Vector3.ProjectOnPlane(transform.position - boss.position, Vector3.up);
        if (facing.sqrMagnitude > .05f) boss.rotation = Quaternion.LookRotation(facing);
        if (impactAt > 0f && Time.time >= impactAt)
        {
            impactAt = 0f;
            strikeMotionAt = Time.time;
            ShowBossImpact();
            warning.enabled = false;
            nextAttack = Time.time + 1.55f;
            var dodge = GetComponent<Terra2Dodge>();
            var health = PlayerStatusHUD.Instance;
            bool escapedImpact = (dodge && dodge.IsInvulnerable) ||
                Vector3.ProjectOnPlane(transform.position - impact, Vector3.up).sqrMagnitude >= attackRadius * attackRadius;
            if (!escapedImpact)
            {
                if (!health) return;
                health.TakeDamage(16f);
                if (health.Health <= 0)
                {
                    successfulDodges = 0;
                    VenusDeathScreen.Respawn(movement, checkpoint, "Impacto do Guardião de Júpiter");
                    return;
                }
            }
            if (escapedImpact && ++successfulDodges >= DodgesBeforeTruce)
            {
                EndCombat();
                return;
            }
        }
        if (impactAt > 0f || Time.time < nextAttack) return;
        impact = transform.position;
        impact.y = center.y + .08f;
        attackRadius = successfulDodges >= 3 ? 4.2f : 3.5f;
        bossWindupDuration = successfulDodges >= 3 ? 1.35f : 1.85f;
        impactAt = Time.time + bossWindupDuration;
        for (int i = 0; i < warning.positionCount; i++)
        {
            float angle = 2 * Mathf.PI * i / warning.positionCount;
            warning.SetPosition(i, impact + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * attackRadius);
        }
        warning.enabled = true;
    }

    void ShowBossImpact()
    {
        if (!impactMaterial)
            impactMaterial = Resources.Load<Material>("ModelosYann/Jupiter/LunarEnergy");
        if (bossImpactWave) Destroy(bossImpactWave.gameObject);
        if (!impactMaterial) return;
        bossImpactRadius = attackRadius;
        bossImpactWave = CreateEnergyPlane("Guardião / onda no chão", boss);
        bossImpactWave.transform.SetParent(null, true);
        bossImpactWave.transform.SetPositionAndRotation(impact + Vector3.up * .025f, Quaternion.Euler(90f, 0f, 0f));
        UpdateBossImpact(0f);
    }

    void UpdateBossImpact(float elapsed)
    {
        if (!bossImpactWave) return;
        float phase = Mathf.Clamp01(elapsed / .58f);
        if (phase >= 1f)
        {
            Destroy(bossImpactWave.gameObject);
            bossImpactWave = null;
            return;
        }
        float travel = Mathf.SmoothStep(.25f, bossImpactRadius * 2.55f, phase);
        bossImpactWave.transform.localScale = new Vector3(travel, travel, 1f);
        PaintEnergy(bossImpactWave, new Color(1f, .34f, .09f), 3, 0, elapsed, 1.15f * (1f - phase));
    }

    IEnumerator RevealArena()
    {
        revealCamera = Camera.main;
        if (revealCamera)
        {
            revealing = true;
            cameraStart = revealCamera.transform.position;
            cameraRotation = revealCamera.transform.rotation;
            cameraFov = revealCamera.fieldOfView;
            followCamera = revealCamera.GetComponent<SimpleFollowCamera>();
            followWasEnabled = followCamera && followCamera.enabled;
            if (followCamera) followCamera.enabled = false;
            movementWasEnabled = movement.enabled;
            movement.ResetInteractionLocomotion();
            movement.enabled = false;

            Vector3 side = Vector3.Cross(Vector3.up, arenaForward);
            Vector3 overview = center + Vector3.up * 1.8f;
            yield return RevealShot(overview, center - arenaForward * 11f + side * 10f + Vector3.up * 8f, 55f, 2.3f);
            if (arenaOrb)
            {
                Vector3 orb = arenaOrb.TransformPoint(orbFocus);
                var surface = arenaOrb.GetComponentInChildren<Renderer>();
                float distance = surface ? Mathf.Clamp(surface.bounds.extents.magnitude * 4f, 4f, 24f) : 6f;
                yield return RevealShot(orb, orb - arenaForward * distance + side * (distance * .46f) +
                    Vector3.up * (distance * .24f), 42f, 2.4f, true);
            }
            SpawnGuardian();
            yield return RevealShot(boss.position + Vector3.up * 2.3f,
                center - arenaForward * 5.5f + side * 3.7f + Vector3.up * 2.6f, 46f, 1.6f);
            yield return RevealShot(cameraStart + cameraRotation * Vector3.forward * 6f,
                cameraStart, cameraFov, .85f);
            RestoreReveal();
        }
        SpawnGuardian();
        IntroduceGuardian();
    }

    IEnumerator RevealShot(Vector3 focus, Vector3 destination, float fov, float duration, bool trackOrb = false)
    {
        var eye = revealCamera.transform;
        Vector3 from = eye.position;
        Quaternion heading = eye.rotation;
        float fovFrom = revealCamera.fieldOfView;
        for (float elapsed = 0f; elapsed < duration;)
        {
            elapsed += Time.unscaledDeltaTime;
            float blend = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / (duration * .72f)));
            Vector3 target = trackOrb && arenaOrb ? arenaOrb.TransformPoint(orbFocus) : focus;
            Vector3 position = Vector3.Lerp(from, destination, blend);
            Quaternion rotation = Quaternion.LookRotation(target - position, Vector3.up);
            eye.SetPositionAndRotation(position, Quaternion.Slerp(heading, rotation, blend));
            revealCamera.fieldOfView = Mathf.Lerp(fovFrom, fov, blend);
            yield return null;
        }
    }

    void RestoreReveal()
    {
        if (!revealing) return;
        revealing = false;
        if (revealCamera)
        {
            revealCamera.transform.SetPositionAndRotation(cameraStart, cameraRotation);
            revealCamera.fieldOfView = cameraFov;
        }
        if (followCamera) followCamera.enabled = followWasEnabled;
        if (movement) movement.enabled = movementWasEnabled;
    }

    void IntroduceGuardian()
    {
        introduced = true;
        started = true;
        nextAttack = Time.time + 1.3f;
        var campaign = CampaignFlow26.Instance;
        if (!campaign) return;
        briefing = true;
        campaign.Dialogue("JÚPITER", new[]
        {
            "Sol, agora enfrente o Guardião de Júpiter.",
            "Quero ver quanto tempo você consegue desviar dos meus golpes."
        }, () =>
        {
            briefing = false;
            nextAttack = Time.time + 1.3f;
        }, boss);
    }

    void EndCombat()
    {
        truce = true;
        warning.enabled = false;
        var campaign = CampaignFlow26.Instance;
        if (campaign)
            campaign.Dialogue("JÚPITER", new[]
            {
                "Você só se esquivou. Podia ter revidado, mas escolheu não lutar.",
                "Entendi, Sol. Vou parar. Pode seguir em paz."
            }, () => { }, boss);
    }

    MeshRenderer CreateEnergyPlane(string objectName, Transform parent)
    {
        var plane = GameObject.CreatePrimitive(PrimitiveType.Quad);
        plane.name = objectName;
        plane.GetComponent<Collider>().enabled = false;
        var renderer = plane.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = impactMaterial;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        plane.transform.SetParent(parent, false);
        return renderer;
    }

    void PaintEnergy(Renderer renderer, Color tint, int shape, int texture, float phase, float intensity)
    {
        if (!renderer) return;
        energyProperties.SetColor(EnergyTint, tint);
        energyProperties.SetVector(EnergyEffect, new Vector4(shape, texture, phase, intensity));
        renderer.SetPropertyBlock(energyProperties);
    }

    void OnDisable()
    {
        StopAllCoroutines();
        RestoreReveal();
        if (bossImpactWave) Destroy(bossImpactWave.gameObject);
    }

    void OnGUI()
    {
        if (!started || briefing || CampaignFlow26.ModalOpen || Time.timeScale <= 0f) return;
        string hint = truce ? "O Guardião baixou a guarda" : impactAt > 0f
            ? "Esquive do círculo de impacto" : "Prepare-se para o próximo golpe";
        float scale = Mathf.Clamp(Screen.height / 720f, .65f, 1.65f);
        float width = Mathf.Min(Screen.width * .76f, 475f * scale);
        float left = (Screen.width - width) * .5f;
        if (guardianHudLabel == null)
            guardianHudLabel = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
        guardianHudLabel.fontSize = Mathf.RoundToInt(16f * scale);
        guardianHudLabel.normal.textColor = Color.white;
        GUI.Label(new Rect(left, 14f * scale, width, 22f * scale), "GUARDIÃO DE JÚPITER", guardianHudLabel);
        var bar = new Rect(left, 38f * scale, width, 16f * scale);
        Color original = GUI.color;
        GUI.color = new Color(.14f, .09f, .08f, .95f);
        GUI.DrawTexture(bar, Texture2D.whiteTexture);
        float life = 1f - successfulDodges / (float)DodgesBeforeTruce;
        GUI.color = new Color(.93f, .37f, .19f);
        if (life > 0f)
            GUI.DrawTexture(new Rect(bar.x + 2f, bar.y + 2f, (bar.width - 4f) * life, bar.height - 4f), Texture2D.whiteTexture);
        GUI.color = original;
        GUI.Label(new Rect(left, 58f * scale, width, 25f * scale), hint, guardianHudLabel);
    }

    void OnDestroy()
    {
        if (warningMaterial) Destroy(warningMaterial);
        foreach (var material in guardianMaterials.Values) Destroy(material);
    }
}
