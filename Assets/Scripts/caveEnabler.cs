using UnityEngine;

public class caveEnabler : MonoBehaviour
{
    [Header("Settings")]
    public GameObject cave;
    // Check this box for Enter hitbox to enable cave when hit,
    // uncheck for Leave hitbox to disable cave when hit
    public bool enableOnEnter = true; 

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            cave.SetActive(enableOnEnter);
        }
    }
}
