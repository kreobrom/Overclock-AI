using UnityEngine;
using UnityEngine.EventSystems;

// клики и протяжку ловит одна прозрачная область на всю доску,
// иначе при быстром движении курсор теряет клетки между кадрами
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
