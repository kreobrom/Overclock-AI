using UnityEngine;
using UnityEngine.EventSystems;

// платформу тянем только левой кнопкой и только если курсор попал по ней
[DisallowMultipleComponent]
public class RecyclingPlatformInput : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
  public Recycling game;

  public void OnPointerDown(PointerEventData eventData)
  {
    if (eventData.button != PointerEventData.InputButton.Left) return;

    game.PlatformPointerDown(eventData.position);
  }

  public void OnDrag(PointerEventData eventData)
  {
    if (eventData.button != PointerEventData.InputButton.Left) return;

    game.PlatformPointerDrag(eventData.position);
  }

  public void OnPointerUp(PointerEventData eventData)
  {
    game.PlatformPointerUp();
  }
}
