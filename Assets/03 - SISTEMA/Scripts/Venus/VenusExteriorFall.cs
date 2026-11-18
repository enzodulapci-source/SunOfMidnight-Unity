using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using StarterAssets;

public sealed class VenusExteriorFall : MonoBehaviour
{
    public ThirdPersonController player;
    public float lethalHeight = .72f;
    bool restarting;

    void Update()
    {
        if (restarting || !player || !player.enabled || Time.timeScale <= 0f ||
            VenusStructureDoor.HasPendingArrival || player.transform.position.y > lethalHeight) return;
        restarting = true;
        StartCoroutine(Restart());
    }

    IEnumerator Restart()
    {
        var dodge = player.GetComponent<Terra2Dodge>();
        if (dodge) dodge.enabled = false;
        player.ResetInteractionLocomotion();
        player.enabled = false;
        var status = PlayerStatusHUD.Instance;
        if (status) status.TakeDamage(status.MaxHealth);
        yield return new WaitForSecondsRealtime(.75f);
        if (status) status.Heal(status.MaxHealth);
        Time.timeScale = 1;
        SceneManager.LoadSceneAsync(gameObject.scene.name);
    }
}
