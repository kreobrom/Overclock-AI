using System;
using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SkillCheck : MonoBehaviour, IMinigame
{
  [Header("Колесо")]
  public SkillCheckWheel wheel;
  public RectTransform needle;
  public Image timerRing;
  public float spinSpeed = 540f;

  [Header("Интерфейс")]
  public TMP_Text checkField;
  public TMP_Text scoreField;
  public TMP_Text timerField;
  public Image tapZone;
  public GameObject resultRoot;
  public TMP_Text resultField;
  [Tooltip("Заголовок окна; во время тренировки «Заказ!» заменяется на префикс тренировки")]
  public TMP_Text header;
  [Tooltip("Чем заменяется «Заказ!» в заголовке во время тренировки")]
  public string trainingPrefix = "Тренировка";

  [Header("Звуки")]
  [Tooltip("Источник на этом префабе, 2D")]
  public AudioSource sfx;
  public AudioClip correct1;
  public AudioClip correct2;
  public AudioClip correct3;
  public AudioClip mistake;

  [Header("Сложность")]
  public float checkTime = 2.5f;
  public int checkCount = 20;
  public int targetPoints = 30;
  public float threePointAngle = 30f;
  public float twoPointAngle = 45f;
  public float onePointAngle = 60f;

  [Header("Сцена")]
  public bool autoStart;

  private int score;
  private int checksDone;
  private int combo;

  public event Action<MinigameResult> Finished;

  private float timer;
  private float needleAngle;
  private float direction;
  private bool playing;
  private bool waiting;
  private string orderHeader;

  private void OnValidate()
  {
    if (wheel == null) return;

    ApplyZones();
  }

  private void Start()
  {
    if (autoStart && !playing) StartRound();
  }

  public void ApplyPreset(SkillCheckDifficulty preset)
  {
    UpdateHeader();

    checkTime = preset.checkTime;
    checkCount = preset.checkCount;
    targetPoints = preset.targetPoints;
    threePointAngle = preset.threePointAngle;
    twoPointAngle = preset.twoPointAngle;
    onePointAngle = preset.onePointAngle;

    ApplyZones();
    StartRound();
  }

  private void UpdateHeader()
  {
    if (header == null) return;
    if (string.IsNullOrEmpty(orderHeader)) orderHeader = header.text;

    MinigameHost host = GetComponentInParent<MinigameHost>();
    bool training = host != null && host.IsTraining;

    header.text = training && orderHeader.Contains("Заказ!")
      ? orderHeader.Replace("Заказ!", trainingPrefix)
      : orderHeader;
  }

  public void StartRound()
  {
    playing = true;
    waiting = false;
    score = 0;
    checksDone = 0;
    combo = 0;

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

    int points = wheel.PointsAt(needleAngle);
    score += points;
    UpdateScore();
    waiting = true;

    if (points > 0) PlayCorrect();
    else PlayMistake();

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

  private void ApplyZones()
  {
    wheel.SetZones(threePointAngle, twoPointAngle, onePointAngle);
  }

  private void PlayCorrect()
  {
    if (sfx == null) return;

    AudioClip clip = combo <= 0 ? correct1 : (combo == 1 ? correct2 : correct3);
    combo = Mathf.Min(combo + 1, 2);

    if (clip != null) sfx.PlayOneShot(clip);
  }

  private void PlayMistake()
  {
    combo = 0;

    if (sfx != null && mistake != null) sfx.PlayOneShot(mistake);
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

    Finished?.Invoke(win ? MinigameResult.Win : MinigameResult.Lose);
  }
}
