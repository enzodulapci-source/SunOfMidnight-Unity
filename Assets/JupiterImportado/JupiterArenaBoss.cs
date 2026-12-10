using StarterAssets;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class JupiterArenaBoss : MonoBehaviour
{
    Transform boss, checkpoint;
    ThirdPersonController movement;
    LineRenderer warning;
    Material warningMaterial, floorMaterial;
    Vector3 center, impact;
    float nextAttack, impactAt, vulnerableUntil;
    float attackRadius;
    int armor = 3;
    bool started;

    void Start()
    {
        movement = GetComponent<ThirdPersonController>();
        var landing = GameObject.Find("14 - Chegada a ilha");
        var previous = GameObject.Find("13 - Salto");
        var prefab = Resources.Load<GameObject>("ModelosYann/Terra/Golem");
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var unlit = Shader.Find("Universal Render Pipeline/Unlit");
        if (!landing || !previous || !prefab || !shader || !unlit) { enabled = false; return; }

        var top = landing.GetComponent<Renderer>();
        if (!top) top = landing.GetComponentInChildren<Renderer>();
        float floorY = top ? top.bounds.max.y : landing.transform.position.y;
        Vector3 forward = Vector3.ProjectOnPlane(landing.transform.position - previous.transform.position, Vector3.up).normalized;
        center = landing.transform.position + forward * 6f;
        center.y = floorY;
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        floor.name = "Júpiter / arena do Guardião";
        floor.transform.position = center - Vector3.up * .46f;
        floor.transform.localScale = new Vector3(20f, .45f, 20f);
        // Unity's cylinder mesh needs a solid convex collider for its scaled floor.
        var existingCollider = floor.GetComponent<Collider>();
        existingCollider.enabled = false;
        var floorCollider = floor.AddComponent<MeshCollider>();
        floorCollider.sharedMesh = floor.GetComponent<MeshFilter>().sharedMesh;
        floorMaterial = new Material(shader) { color = new Color(.17f, .23f, .32f) };
        floor.GetComponent<Renderer>().sharedMaterial = floorMaterial;

        checkpoint = new GameObject("Júpiter / checkpoint do Guardião").transform;
        checkpoint.position = center - forward * 5.5f + Vector3.up * .12f;
        checkpoint.rotation = Quaternion.LookRotation(forward);
        var anchor = new GameObject("Guardião de Júpiter").transform;
        anchor.position = center + forward * 2f;
        boss = anchor;
        var model = Instantiate(prefab, anchor, false);
        var parts = model.GetComponentsInChildren<Renderer>();
        if (parts.Length > 0)
        {
            var bounds = parts[0].bounds;
            foreach (var part in parts) bounds.Encapsulate(part.bounds);
            float fit = 4.6f / Mathf.Max(.01f, bounds.size.y);
            model.transform.localScale *= fit;
            model.transform.position += (anchor.position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z)) * fit;
        }
        foreach (var collider in model.GetComponentsInChildren<Collider>()) collider.enabled = false;

        warning = new GameObject("Área de impacto").AddComponent<LineRenderer>();
        warning.transform.SetParent(anchor, true);
        warning.loop = true;
        warning.positionCount = 64;
        warning.widthMultiplier = .13f;
        warningMaterial = new Material(unlit) { color = new Color(1f, .35f, .06f) };
        warning.sharedMaterial = warningMaterial;
        warning.enabled = false;
    }

    void Update()
    {
        if (!boss || armor <= 0) return;
        var offset = transform.position - center;
        if (Mathf.Abs(offset.y) > 2.2f || Vector3.ProjectOnPlane(offset, Vector3.up).sqrMagnitude > 100f)
        {
            started = false;
            warning.enabled = false;
            impactAt = vulnerableUntil = 0f;
            return;
        }
        if (!started) { started = true; nextAttack = Time.time + 1.3f; }
        var facing = Vector3.ProjectOnPlane(transform.position - boss.position, Vector3.up);
        if (facing.sqrMagnitude > .05f) boss.rotation = Quaternion.LookRotation(facing);
        if (impactAt > 0f && Time.time >= impactAt)
        {
            impactAt = 0f;
            warning.enabled = false;
            vulnerableUntil = Time.time + 2.55f;
            nextAttack = vulnerableUntil + .55f;
            var dodge = GetComponent<Terra2Dodge>();
            var health = PlayerStatusHUD.Instance;
            if (health && (!dodge || !dodge.IsInvulnerable) &&
                Vector3.ProjectOnPlane(transform.position - impact, Vector3.up).sqrMagnitude < attackRadius * attackRadius)
            {
                health.TakeDamage(16f);
                if (health.Health <= 0)
                    VenusDeathScreen.Respawn(movement, checkpoint, "Impacto do Guardião de Júpiter");
            }
        }
        if (Time.time < vulnerableUntil && facing.sqrMagnitude <= 16f &&
            Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            armor--;
            vulnerableUntil = 0f;
            nextAttack = Time.time + .9f;
            if (armor == 0) boss.gameObject.SetActive(false);
        }
        if (armor <= 0 || impactAt > 0f || Time.time < nextAttack) return;
        impact = transform.position;
        impact.y = center.y + .08f;
        attackRadius = armor == 1 ? 4.2f : 3.5f;
        impactAt = Time.time + (armor == 1 ? 1f : 1.45f);
        for (int i = 0; i < warning.positionCount; i++)
        {
            float angle = 2 * Mathf.PI * i / warning.positionCount;
            warning.SetPosition(i, impact + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * attackRadius);
        }
        warning.enabled = true;
    }

    void OnGUI()
    {
        if (!started || Time.timeScale <= 0f) return;
        string hint = armor == 0 ? "Guardião derrotado" : impactAt > 0f ? "Saia do círculo de impacto" :
            Time.time < vulnerableUntil ? "Aproxime-se e pressione E para quebrar a armadura" : "Prepare-se para esquivar";
        GUI.Box(new Rect(Screen.width * .5f - 210f, 22f, 420f, 54f), "Guardião de Júpiter · Armadura " + armor + "/3\n" + hint);
    }

    void OnDestroy()
    {
        if (warningMaterial) Destroy(warningMaterial);
        if (floorMaterial) Destroy(floorMaterial);
    }
}
