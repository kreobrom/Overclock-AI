using UnityEngine;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
public class WordCell : MonoBehaviour, IPointerClickHandler
{
  public Words game;
  public int column;
  public int row;

  public void OnPointerClick(PointerEventData eventData)
  {
    if (eventData.button != PointerEventData.InputButton.Left) return;

    game.OnCellClicked(column, row);
  }
}
