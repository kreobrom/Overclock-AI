using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Экранная клавиатура: каждая кнопка-клавиша под этим объектом добавляет свой символ
// в поле ввода. «Пробел» ставит пробел, «Стереть» удаляет последний символ.
// Клавиши ищутся автоматически по детям, в инспекторе назначается только поле ввода.
public class OnScreenKeyboard : MonoBehaviour
{
  public TMP_InputField input;

  private void Awake()
  {
    foreach (Button key in GetComponentsInChildren<Button>(true))
    {
      TMP_Text label = key.GetComponentInChildren<TMP_Text>();
      string caption = label != null ? label.text : key.name;
      key.onClick.AddListener(() => Press(caption));
    }
  }

  private void Press(string caption)
  {
    if (input == null) return;

    if (caption == "Стереть") input.text = input.text.Length > 0 ? input.text.Remove(input.text.Length - 1) : "";
    else if (caption == "Пробел") input.text += " ";
    else input.text += caption;
  }
}
