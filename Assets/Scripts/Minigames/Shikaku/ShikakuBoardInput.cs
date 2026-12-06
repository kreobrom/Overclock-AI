using UnityEngine;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
public class ShikakuBoardInput : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
  public Shikaku game;

  public void OnPointerDown(PointerEventData eventData)
  {
    game.PointerDown(eventData.position);
  }

  public void OnDrag(PointerEventData eventData)
  {
    game.PointerDrag(eventData.position);
  }

  public void OnPointerUp(PointerEventData eventData)
  {
    game.PointerUp(eventData.position);
  }
}
