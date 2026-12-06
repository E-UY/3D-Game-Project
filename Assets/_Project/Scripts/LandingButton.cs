using UnityEngine;
using UnityEngine.EventSystems;

// Forwards mouse hover/click on one landing page menu entry to the page.
// All visuals and keyboard handling live in LandingPage.
public class LandingButton : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
    public LandingPage page;
    public int index;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (page != null)
            page.Hover(index);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (page != null)
            page.Click(index);
    }
}
