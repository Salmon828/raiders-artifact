using System;
using UnityEngine;

public class OpenItem : Interactable
{
    public Boolean isLocked = false;
    private string message;
    public AudioSource unlockSound;

    private void Start()
    {
        if (isLocked)
        {
            message = "This door is locked...";
        }
    }

    public void Unlock()
    {
        isLocked = false;
        transform.rotation = Quaternion.Euler(0, 90, 0);
        message = "";
        if (unlockSound != null)
            unlockSound.Play();
    }
    protected override string DefaultMessage => message;
}
