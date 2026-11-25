using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Экран награды после мини-игры. Вид собирается в префабе RewardScreen,
// код вносит только тексты, цифры и цвета. Хост вызывает Show, кнопка
// «Забрать» через колбэк возвращает управление хосту.
public class MinigameRewardScreen : MonoBehaviour
{
  [Header("Ссылки (префаб)")]
  public GameObject windowRoot;
  public TMP_Text titleText;
  public TMP_Text moneyText;
  public TMP_Text xpText;
  public Button claimButton;

  [Header("Звук")]
  public AudioSource sfx;
  public AudioClip uiClick;
  public AudioClip coin;

  [Header("Настройки")]
  public string winTitle = "Заказ выполнен!";
  public string loseTitle = "Заказ не выполнен.";
  public Color winColor;
  public Color loseColor;
  public Color emptyColor;
  public Color moneyColor;
  public Color xpColor;
  public float countTime = 0.7f;

  private Action onClaimed;
  private Coroutine routine;

  public void Show(MinigameResult result, int money, int experience, Action claimed)
  {
    onClaimed = claimed;

    if (windowRoot != null) windowRoot.SetActive(true);
    transform.SetAsLastSibling();

    bool win = result == MinigameResult.Win;
    titleText.text = win ? winTitle : loseTitle;
    titleText.color = win ? winColor : loseColor;

    if (routine != null) StopCoroutine(routine);
    routine = StartCoroutine(RewardRoutine(win, money, experience));

    claimButton.onClick.RemoveAllListeners();
    claimButton.onClick.AddListener(HandleClaim);
  }

  public void Hide()
  {
    if (routine != null)
    {
      StopCoroutine(routine);
      routine = null;
    }

    if (windowRoot != null) windowRoot.SetActive(false);
  }

  private void HandleClaim()
  {
    PlaySound(uiClick);

    Action claimed = onClaimed;
    onClaimed = null;

    Hide();
    claimed?.Invoke();
  }

  private IEnumerator RewardRoutine(bool win, int money, int experience)
  {
    if (!win)
    {
      moneyText.color = emptyColor;
      xpText.color = emptyColor;
      moneyText.text = "0 $";
      xpText.text = "0 XP";
      yield break;
    }

    moneyText.color = moneyColor;
    xpText.color = xpColor;

    int shownMoney = 0;
    int shownExperience = 0;
    int coinTick = 0;

    float t = 0f;
    while (t < countTime)
    {
      t = Mathf.Min(countTime, t + Time.deltaTime);
      float k = countTime > 0f ? t / countTime : 1f;

      shownMoney = Mathf.RoundToInt(money * k);
      shownExperience = Mathf.RoundToInt(experience * k);
      moneyText.text = "+" + shownMoney + " $";
      xpText.text = "+" + shownExperience + " XP";

      // три звонка монет за время счётчика
      int step = Mathf.FloorToInt(k * 3f);
      if (step > coinTick)
      {
        coinTick = step;
        PlaySound(coin);
      }

      yield return null;
    }

    moneyText.text = "+" + money + " $";
    xpText.text = "+" + experience + " XP";
  }

  private void PlaySound(AudioClip clip)
  {
    if (sfx != null && clip != null) sfx.PlayOneShot(clip);
  }
}
