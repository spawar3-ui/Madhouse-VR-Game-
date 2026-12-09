using UnityEngine;
using UnityEngine.EventSystems;

// Added automatically to the button by ButtonGlow. Tells the glow when the mouse is over the button.
public class ButtonGlowHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    public ButtonGlow glow;
    public void OnPointerEnter(PointerEventData e) { if (glow) glow.SetHovered(true); }
    public void OnPointerExit(PointerEventData e)  { if (glow) glow.SetHovered(false); }
    public void OnSelect(BaseEventData e)          { if (glow) glow.SetHovered(true); }
    public void OnDeselect(BaseEventData e)        { if (glow) glow.SetHovered(false); }
}
