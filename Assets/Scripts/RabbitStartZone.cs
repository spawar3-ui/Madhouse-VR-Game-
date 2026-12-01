using UnityEngine;

// Added automatically by RabbitGuide to any "Is Trigger" collider under the Rabbit Start Trigger.
// When the player walks into it, the rabbit starts running.
public class RabbitStartZone : MonoBehaviour
{
    public RabbitGuide rabbit;

    void OnTriggerEnter(Collider other) { Check(other); }
    void OnTriggerStay(Collider other) { Check(other); }

    void Check(Collider other)
    {
        if (rabbit == null) return;
        if (other.GetComponent<PlayerController>() == null && other.GetComponentInParent<PlayerController>() == null) return;
        rabbit.TriggerStart();
    }
}
