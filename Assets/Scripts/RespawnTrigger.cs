using UnityEngine;

// Respawn script for rooms that need to constantly respawn the player on fail condition
// Needs to have a collider on the same object.
// Takes a respawn point transform, boss and vase initialization is optional.
public class RespawnTrigger : MonoBehaviour
{
    public Transform respawnPoint;
    public Boss boss;
    public GameObject vaseInit;

    [Header("Fade")]
    public bool useFade = true;
    public float fadeOutDuration = 0.3f;
    public float holdDuration = 0.2f;
    public float fadeInDuration = 0.5f;

    [Header("Sound")]
    public AudioSource respawnSound; // played when the player is moved back to the respawn point

    private bool _respawning = false;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("canPickUp"))
        {
            BreakableVase vase = other.GetComponent<BreakableVase>();
            if (vase != null)
            {
                vase.BreakFromTrigger();
            }
        }
        else if (other.CompareTag("Player"))
        {
            if (respawnPoint == null || _respawning) return;

            if (useFade)
            {
                // Teleport once the screen is fully black, then fade back in
                _respawning = true;
                ScreenFader.Instance.FadeOutAndIn(fadeOutDuration, holdDuration, fadeInDuration, () =>
                {
                    Respawn(other);
                    _respawning = false;
                });
            }
            else
            {
                Respawn(other);
            }
        }
    }

    private void Respawn(Collider player)
    {
        CharacterController cc = player.GetComponent<CharacterController>();
        cc.enabled = false;
        player.transform.position = respawnPoint.position;
        cc.enabled = true;
        if (respawnSound != null)
        {
            respawnSound.Play();
        }
        if (boss != null)
        {
            boss.ResetPosition();
        }
        if (vaseInit != null)
        {
            vaseInit.SetActive(true);
        }
    }
}
