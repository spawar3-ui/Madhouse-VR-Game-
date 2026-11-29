using UnityEngine;
using UnityEngine.UI;

// Put this on the Crosshair Image.
// Other scripts tell it when to turn red.
public class Crosshair : MonoBehaviour
{
    public Color normalColor = Color.white;
    public Color interactColor = Color.red;

    private Image dot;
    private int nearbyCount = 0;   // how many pickups the player is currently inside

    void Awake()
    {
        dot = GetComponent<Image>();
        dot.color = normalColor;
    }

    public void PlayerEntered()
    {
        nearbyCount++;
        dot.color = interactColor;
    }

    public void PlayerExited()
    {
        nearbyCount = Mathf.Max(0, nearbyCount - 1);
        if (nearbyCount == 0) dot.color = normalColor;
    }
}
