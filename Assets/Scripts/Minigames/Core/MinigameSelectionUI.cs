using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class SelectionCardData
{
    public string id;
    public string title;
    public string presetName;
    public string field;
    public string rules;
    public string reward;
    public string hint;
    public string description;
}

[Serializable]
public class SelectionPayload
{
    public string title = "ВЫБЕРИ ЗАДАЧУ";
    public List<SelectionCardData> cards = new List<SelectionCardData>();
}

public class MinigameSelectionUI : MonoBehaviour
{
    public GameObject windowRoot;
    public RectTransform cardsRoot;
    public TMP_Text titleText;
    public GameObject cardPrefab;

    [Header("Настройки спавна")]
    [Tooltip("Расстояние между карточками по вертикали")]
    public float spacingY = 150f;

    private Action<SelectionCardData> onPicked;

    public void Show(SelectionPayload payload, Action<SelectionCardData> picked)
    {
        onPicked = picked;
        if (windowRoot != null) windowRoot.SetActive(true);

        if (titleText != null && !string.IsNullOrEmpty(payload.title))
            titleText.text = payload.title;

        Rebuild(payload.cards);
    }

    public void Hide()
    {
        onPicked = null;
        if (windowRoot != null) windowRoot.SetActive(false);
    }

    private void Rebuild(List<SelectionCardData> cards)
    {
        for (int i = cardsRoot.childCount - 1; i >= 0; i--)
        {
            GameObject old = cardsRoot.GetChild(i).gameObject;
            old.SetActive(false);
            Destroy(old);
        }

        if (cardPrefab == null) return;

        for (int i = 0; i < cards.Count; i++)
            CreateCard(cards[i], i); // Передаем индекс
    }

    private void CreateCard(SelectionCardData data, int index)
    {
        GameObject card = Instantiate(cardPrefab, cardsRoot, false);
        card.SetActive(true);

        // --- РУЧНОЕ ПОЗИЦИОНИРОВАНИЕ ---
        RectTransform rect = card.GetComponent<RectTransform>();
        if (rect != null)
        {
            // Сдвигаем вниз: 0, -150, -300 и т.д.
            rect.anchoredPosition = new Vector2(0, -index * spacingY);
        }
        // --------------------------------

        Button button = card.GetComponent<Button>();
        if (button == null) button = card.GetComponentInChildren<Button>();
        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            SelectionCardData captured = data;
            button.onClick.AddListener(() => { onPicked?.Invoke(captured); });
        }

        SetText(card.transform, "Title", data.title);
        SetText(card.transform, "Preset", data.presetName);
        SetText(card.transform, "Field", data.field);
        SetText(card.transform, "Rules", data.rules);
        SetText(card.transform, "Reward", data.reward);
        SetText(card.transform, "Hint", data.hint);
        SetText(card.transform, "Description", data.description);
    }

    private static void SetText(Transform root, string name, string value)
    {
        if (string.IsNullOrEmpty(value)) return;

        Transform t = FindDeep(root, name);
        if (t != null && t.TryGetComponent(out TMP_Text text))
            text.text = value;
    }

    private static Transform FindDeep(Transform root, string name)
    {
        if (string.IsNullOrEmpty(name)) return null;

        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);
            if (child.name == name) return child;

            Transform found = FindDeep(child, name);
            if (found != null) return found;
        }
        return null;
    }
}