using UnityEngine;
using UnityEngine.EventSystems;

// клики и протяжку ловит одна прозрачная область на всю доску,
// иначе при перетаскивании курсор теряет клетки между кадрами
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
