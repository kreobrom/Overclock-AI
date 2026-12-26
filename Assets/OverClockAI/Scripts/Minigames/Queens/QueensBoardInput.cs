using UnityEngine;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
public class QueensBoardInput : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
  public Queens game;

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
