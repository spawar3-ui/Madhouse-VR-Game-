using UnityEngine;

// Put this on every pickup object that has "Is Trigger" ticked.
public class PickupTrigger : MonoBehaviour
{
    private Crosshair crosshair;
    private bool playerInside;

    void Start()
    {
        // Unity 2023+ : use FindFirstObjectByType<Crosshair>() if you see a warning
        crosshair = FindObjectOfType<Crosshair>();
    }

    void OnTriggerEnter(Collider other)
    {
        if (crosshair != null && other.GetComponent<CharacterController>() != null && !playerInside)
        {
            playerInside = true;
            crosshair.PlayerEntered();
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (crosshair != null && other.GetComponent<CharacterController>() != null && playerInside)
        {
            playerInside = false;
            crosshair.PlayerExited();
        }
    }

    // If the pickup is destroyed while you're standing in it, reset the dot
    void OnDestroy()
    {
        if (playerInside && crosshair != null)
            crosshair.PlayerExited();
    }
}
