using UnityEngine;

// Put this on the potion bottle. Needs a Collider with "Is Trigger" checked.
// Walk up to it and press E to drink.
public class Potion : MonoBehaviour
{
    public float shrinkTo = 0.1f;     // 0.1 = 10% of normal size
    public KeyCode drinkKey = KeyCode.E;
    public GameObject drinkPrompt;    // optional UI text: "Press E to drink"

    private PlayerShrink player;

    void OnTriggerEnter(Collider other)
    {
        var shrink = other.GetComponent<PlayerShrink>();
        if (shrink == null) return;
        player = shrink;
        if (drinkPrompt != null) drinkPrompt.SetActive(true);
        else InteractPrompt.Show(this, "Press " + InteractPrompt.Key + " to drink the potion");
    }

    void OnTriggerExit(Collider other)
    {
        if (other.GetComponent<PlayerShrink>() == player)
        {
            player = null;
            if (drinkPrompt != null) drinkPrompt.SetActive(false);
            InteractPrompt.Hide(this);
        }
    }

    void Update()
    {
        if (player != null && Input.GetKeyDown(drinkKey))
        {
            player.ScaleTo(shrinkTo);
            if (drinkPrompt != null) drinkPrompt.SetActive(false);
            InteractPrompt.Hide(this);
            Destroy(gameObject);   // bottle is gone once drunk
        }
    }
}
