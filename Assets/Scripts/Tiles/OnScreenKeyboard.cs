using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class OnScreenKeyboard : MonoBehaviour
{
  public TMP_Text input;

    private void Awake()
    {
        foreach (Button key in GetComponentsInChildren<Button>(true))
        {
            string caption = key.name;
            key.onClick.AddListener(() => Press(caption));
        }
    }

    private void Press(string caption)
    {
        if (input == null) return;

        if (caption == "Del")
            input.text = input.text.Length > 0 ? input.text.Remove(input.text.Length - 1) : "";
        else if (caption == "Space")
            input.text += " ";
        else
            input.text += caption;
    }
}
