using System;
using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class SkillCheck : MonoBehaviour, IMinigame
{
  [Header("Колесо")]
  public SkillCheckWheel wheel;
  public RectTransform needle;
  public Image timerRing;
  [Tooltip("Радиус колеса в пикселях: меняет только размер картинки, зоны попадания задаются углами")]
  public float radius = 220f;
  public float spinSpeed = 540f;

  [Header("Интерфейс")]
  public TMP_Text checkField;
  public TMP_Text scoreField;
  public TMP_Text timerField;
  public Image tapZone;
  public GameObject resultRoot;
  public TMP_Text resultField;

  [Header("Сложность")]
  public float checkTime = 2.5f;
  public int checkCount = 20;
  public int targetPoints = 30;
  public float threePointAngle = 30f;
  public float twoPointAngle = 45f;
  public float onePointAngle = 60f;

  [Header("Сцена")]
  public bool autoStart;

  public int score;
  public int checksDone;

  public UnityEvent WinStuffs = new UnityEvent();
  public UnityEvent LoseStuffs = new UnityEvent();

  public event Action<MinigameResult> Finished;

  private float timer;
  private float needleAngle;
  private float direction;
  private bool playing;
  private bool waiting;

  private void Awake()
  {
    ApplyRadius();
    ApplyZones();
  }

  private void OnValidate()
  {
    if (wheel == null || needle == null || timerRing == null) return;

    ApplyRadius();
    ApplyZones();
  }

  private void Start()
  {
    // хост запускает игру через ApplyPreset до Start, повторно стартовать не нужно
    if (autoStart && !playing) StartRound();
  }

  public void ApplyPreset(SkillCheckDifficulty preset)
  {
    checkTime = preset.checkTime;
    checkCount = preset.checkCount;
    targetPoints = preset.targetPoints;
    threePointAngle = preset.threePointAngle;
    twoPointAngle = preset.twoPointAngle;
    onePointAngle = preset.onePointAngle;

    ApplyZones();
    StartRound();
  }

  public void StartRound()
  {
    playing = true;
    waiting = false;
    score = 0;
    checksDone = 0;

    if (resultRoot != null) resultRoot.SetActive(false);
    tapZone.raycastTarget = true;
    NextCheck();
  }

  private void Update()
  {
    if (!playing || waiting) return;

    timer -= Time.deltaTime;
    UpdateTimer();
    SpinNeedle();

    if (timer > 0f) return;
    NextCheck();
  }

  public void OnTap()
  {
    if (!playing || waiting) return;

    score += wheel.PointsAt(needleAngle);
    UpdateScore();
    waiting = true;
    StartCoroutine(AdvanceRoutine());
  }

  private IEnumerator AdvanceRoutine()
  {
    yield return new WaitForSeconds(0.12f);

    waiting = false;
    if (score >= targetPoints) Finish();
    else NextCheck();
  }

  private void SpinNeedle()
  {
    needleAngle = Mathf.Repeat(needleAngle + direction * spinSpeed * Time.deltaTime, 360f);
    needle.localRotation = Quaternion.Euler(0f, 0f, -needleAngle);
  }

  private void NextCheck()
  {
    if (checksDone >= checkCount)
    {
      Finish();
      return;
    }

    checksDone++;
    timer = checkTime;
    UpdateTimer();
    needleAngle = UnityEngine.Random.Range(0f, 360f);
    direction = UnityEngine.Random.value < 0.5f ? 1f : -1f;
    wheel.Rotate(UnityEngine.Random.Range(0f, 360f));
    SpinNeedle();
    UpdateScore();
  }

  private void UpdateTimer()
  {
    timerField.text = Mathf.Max(0f, timer).ToString("0.00", CultureInfo.InvariantCulture);
  }

  private void UpdateScore()
  {
    checkField.text = "ЧЕК " + checksDone + " / " + checkCount;
    scoreField.text = "ОЧКИ " + score + " / " + targetPoints;
  }

  private void ApplyRadius()
  {
    wheel.rectTransform.sizeDelta = Vector2.one * radius * 2f;
    timerRing.rectTransform.sizeDelta = Vector2.one * (radius + 18f) * 2f;
    needle.sizeDelta = new Vector2(needle.sizeDelta.x, radius - 14f);
  }

  private void ApplyZones()
  {
    wheel.SetZones(threePointAngle, twoPointAngle, onePointAngle);
  }

  private void Finish()
  {
    playing = false;
    waiting = false;
    tapZone.raycastTarget = false;
    timerField.text = "0.00";

    bool win = score >= targetPoints;
    if (resultRoot != null) resultRoot.SetActive(true);
    if (resultField != null) resultField.text = win ? "УСПЕХ" : "ПРОВАЛ";

    if (win) WinStuffs.Invoke();
    else LoseStuffs.Invoke();

    Finished?.Invoke(win ? MinigameResult.Win : MinigameResult.Lose);
  }
}
