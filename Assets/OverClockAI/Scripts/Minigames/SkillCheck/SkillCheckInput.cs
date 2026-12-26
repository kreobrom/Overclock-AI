using UnityEngine;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
public class SkillCheckInput : MonoBehaviour, IPointerClickHandler
{
  public SkillCheck game;

  public void OnPointerClick(PointerEventData eventData)
  {
    if (eventData.button != PointerEventData.InputButton.Left) return;

    game.OnTap();
  }
}
