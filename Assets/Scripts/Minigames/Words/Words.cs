using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[System.Serializable]
public class WordTable
{
  public int N;
  public int M;
  public WordCol[] wordCol;

  public WordTable()
  {
    wordCol = new WordCol[1];
    wordCol[0] = new WordCol();
    N = 1; M = 1;
  }
  public WordTable(int n, int m)
  {
    wordCol = new WordCol[n];
    for (int i = 0; i < n; i++)
    {
      wordCol[i] = new WordCol(m);
    }
    N = n; M = m;
  }

  public TMP_Text GetField(int i, int j)
  {
    return wordCol[i].GetField(j);
  }

  public void SetField(int i, int j, TMP_Text text)
  {
    wordCol[i].SetField(j, text);
  }
  public void SetFieldContext(int i, int j, string text)
  {
    wordCol[i].SetFieldContext(j, text);
  }

  public void SetFieldColor(int i, int j, Color color)
  {
    wordCol[i].SetFieldColor(j, color);
  }
}

[System.Serializable]
public class WordCol
{
  public TMP_Text[] col;
  public WordCol()
  {
    col = new TMP_Text[1];
  }
  public WordCol(int m)
  {
    col = new TMP_Text[m];
  }

  public TMP_Text GetField(int index)
  {
    return col[index];
  }

  public void SetField(int index, TMP_Text field)
  {
    col[index] = field;
  }

  public void SetFieldContext(int index, string context)
  {
    col[index].text = context;
  }

  public void SetFieldColor(int index, Color color)
  {
    col[index].color = color;
  }
}

public class Words : MonoBehaviour, IMinigame
{
  public enum CellState
  {
    Idle = 0,
    First = 1,
    Second = 2
  }

  [Header("Поле")]
  [Tooltip("Сколько столбцов в сетке")]
  [Min(1)] public int columns = 9;
  [Tooltip("Сколько строк в сетке")]
  [Min(1)] public int rows = 8;
  [Tooltip("Контейнер сетки")]
  public RectTransform gridRoot;

  [Header("Сложность")]
  [Tooltip("Сколько секунд длится раунд")]
  public float roundTime = 30f;
  [Tooltip("Сколько секунд снимается за неверную проверку")]
  public float wrongPenalty = 5f;
  [Tooltip("Как часто перегенерируются все клетки, кроме эталонных")]
  public float refreshInterval = 0.6f;

  [Header("Эталонные числа")]
  public TMP_Text firstWord;
  public int FI;
  public int FJ;
  public TMP_Text secondWord;
  public int SI;
  public int SJ;

  [Header("Интерфейс")]
  public TMP_Text TimerField;
  public Button checkButton;
  [Tooltip("Текущее время раунда (заполняется само)")]
  public float timer = 30f;
  [Tooltip("Заголовок окна; во время тренировки «Заказ!» заменяется на префикс тренировки")]
  public TMP_Text header;
  [Tooltip("Чем заменяется «Заказ!» в заголовке во время тренировки")]
  public string trainingPrefix = "Тренировка";

  [Header("Цвета клеток")]
  public Color idleColor;
  public Color firstColor;
  public Color secondColor;

  [Header("Звук")]
  public AudioSource sfx;
  public AudioClip correct1;
  public AudioClip correct2;
  public AudioClip correct3;
  public AudioClip mistake;

  public event Action<MinigameResult> Finished;

  public List<string> Numbers { get; set; }
  public bool endGame;
  public bool newWords;

  [HideInInspector] public WordTable textTable;

  private CellState[,] states;
  private Coroutine timerRoutine;
  private Coroutine flashRoutine;
  private Coroutine shuffleRoutine;
  private Color timerBaseColor = Color.white;
  private int combo;
  private string orderHeader;

  private void Awake()
  {
    timerBaseColor = TimerField.color;

    if (header != null) orderHeader = header.text;

    Numbers = new List<string>();
    GenerateWords();

    RebuildField();
  }

  public void ApplyPreset(DifficultyPreset preset)
  {
    UpdateHeader();

    columns = preset.columns;
    rows = preset.rows;
    roundTime = preset.roundTime;
    wrongPenalty = preset.wrongPenalty;
    refreshInterval = preset.refreshInterval;

    RebuildField();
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

  public void RequestAbort()
  {
    endGame = true;
    Finished?.Invoke(MinigameResult.Aborted);
  }

  private void StartRound()
  {
    endGame = false;
    newWords = true;
    timer = roundTime;
    combo = 0;

    ResetFieldColors();
    StartGame();
    UpdateTimerText();
    StartTimer();
    StartShuffle();
  }

  public void RebuildField()
  {
    columns = Mathf.Max(1, columns);
    rows = Mathf.Max(1, rows);
    GridLayoutGroup layout = gridRoot.GetComponent<GridLayoutGroup>();
    if (layout == null) layout = gridRoot.gameObject.AddComponent<GridLayoutGroup>();
    layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
    layout.constraintCount = columns;

    for (int k = gridRoot.childCount - 1; k >= 0; k--)
    {
      DestroyObject(gridRoot.GetChild(k).gameObject);
    }

    textTable = new WordTable(columns, rows);

    for (int j = 0; j < rows; j++)
    {
      for (int i = 0; i < columns; i++)
      {
        GameObject cellGO = new GameObject("Cell_" + i + "_" + j, typeof(RectTransform), typeof(Image), typeof(WordCell));
        cellGO.transform.SetParent(gridRoot, false);

        Image hitArea = cellGO.GetComponent<Image>();
        hitArea.color = new Color(1f, 1f, 1f, 0f);
        hitArea.raycastTarget = true;

        WordCell cell = cellGO.GetComponent<WordCell>();
        cell.game = this;
        cell.column = i;
        cell.row = j;

        GameObject textGO = new GameObject("Text", typeof(RectTransform));
        textGO.transform.SetParent(cellGO.transform, false);
        RectTransform textRT = textGO.GetComponent<RectTransform>();
        textRT.anchorMin = Vector2.zero;
        textRT.anchorMax = Vector2.one;
        textRT.offsetMin = Vector2.zero;
        textRT.offsetMax = Vector2.zero;

        TextMeshProUGUI cellText = textGO.AddComponent<TextMeshProUGUI>();
        cellText.alignment = TextAlignmentOptions.Center;
        cellText.raycastTarget = false;
        cellText.text = "0000";

        textTable.SetField(i, j, cellText);
      }
    }
    EnsureStates();
  }
  private static void DestroyObject(GameObject target)
  {
    if (target == null) return;
    if (Application.isPlaying)
    {
      target.SetActive(false);
      Destroy(target);
    }
  }

  private void EnsureStates()
  {
    if (states == null || states.GetLength(0) != columns || states.GetLength(1) != rows)
    {
      states = new CellState[columns, rows];
    }
  }

  private void GenerateWords()
  {

    int baseNum = 16;
    int length = 4;

    int maxNumber = (int)Math.Pow(baseNum, length) - 1;

    for (int i = 0; i <= maxNumber; i++)
    {
      string hexNumber = Convert.ToString(i, baseNum).ToUpper();
      hexNumber = hexNumber.PadLeft(length, '0');
      Numbers.Add(hexNumber);
    }
  }

  private void RandomizeWords()
  {
    for (int i = 0; i < columns; i++)
    {
      for (int j = 0; j < rows; j++)
      {
        if (i == FI && j == FJ) continue;
        if (i == SI && j == SJ) continue;

        textTable.SetFieldContext(i, j, Numbers[UnityEngine.Random.Range(0, Numbers.Count)]);
      }
    }
  }

  private void StartGame()
  {
    if (!newWords) return;

    FI = UnityEngine.Random.Range(0, columns);
    FJ = UnityEngine.Random.Range(0, rows);
    do
    {
      SI = UnityEngine.Random.Range(0, columns);
      SJ = UnityEngine.Random.Range(0, rows);
    } while (SI == FI && SJ == FJ);

    firstWord.text = Numbers[UnityEngine.Random.Range(0, Numbers.Count)];
    do
    {
      secondWord.text = Numbers[UnityEngine.Random.Range(0, Numbers.Count)];
    } while (firstWord.text == secondWord.text);

    textTable.SetFieldContext(FI, FJ, firstWord.text);
    textTable.SetFieldContext(SI, SJ, secondWord.text);
    newWords = false;
  }

  public void OnCellClicked(int i, int j)
  {
    if (endGame) return;
    if (!InBounds(i, j)) return;

    switch (states[i, j])
    {
      case CellState.Idle:
        if (!HasState(CellState.First))
        {
          SetState(i, j, CellState.First);
        }
        else if (!HasState(CellState.Second))
        {
          SetState(i, j, CellState.Second);
        }
        else
        {
          ClearSelection();
          SetState(i, j, CellState.First);
        }
        break;

      case CellState.First:
        ClearStates(CellState.Second);
        SetState(i, j, CellState.Second);
        break;

      case CellState.Second:
        SetState(i, j, CellState.Idle);
        break;
    }
  }

  private bool InBounds(int i, int j)
  {
    return i >= 0 && i < columns && j >= 0 && j < rows;
  }

  private bool HasState(CellState state)
  {
    return FindState(state).x >= 0;
  }

  private Vector2Int FindState(CellState state)
  {
    EnsureStates();
    for (int i = 0; i < columns; i++)
    {
      for (int j = 0; j < rows; j++)
      {
        if (states[i, j] == state) return new Vector2Int(i, j);
      }
    }
    return new Vector2Int(-1, -1);
  }

  private void SetState(int i, int j, CellState state)
  {
    if (!InBounds(i, j)) return;

    EnsureStates();
    states[i, j] = state;
    textTable.SetFieldColor(i, j, ColorOf(state));

    if (checkButton != null) checkButton.interactable = HasState(CellState.First) && HasState(CellState.Second);
  }

  private Color ColorOf(CellState state)
  {
    switch (state)
    {
      case CellState.First: return firstColor;
      case CellState.Second: return secondColor;
      default: return idleColor;
    }
  }

  private void ClearStates(CellState state)
  {
    EnsureStates();
    for (int i = 0; i < columns; i++)
    {
      for (int j = 0; j < rows; j++)
      {
        if (states[i, j] == state) SetState(i, j, CellState.Idle);
      }
    }
  }

  public void ClearSelection()
  {
    ResetFieldColors();
  }

  private void ResetFieldColors()
  {
    for (int i = 0; i < columns; i++)
    {
      for (int j = 0; j < rows; j++)
      {
        SetState(i, j, CellState.Idle);
      }
    }
  }

  public void CheckAnswer()
  {
    if (endGame) return;
    if (!HasState(CellState.First) || !HasState(CellState.Second)) return;

    Vector2Int first = FindState(CellState.First);
    Vector2Int second = FindState(CellState.Second);

    bool firstOk = firstWord.text == textTable.GetField(first.x, first.y).text;
    bool secondOk = secondWord.text == textTable.GetField(second.x, second.y).text;

    if (firstOk && secondOk)
    {
      endGame = true;
      if (checkButton != null) checkButton.interactable = false;
      Finished?.Invoke(MinigameResult.Win);
      return;
    }

    if (firstOk) PlayCorrect();
    else if (secondOk) PlayCorrect();
    else PlayMistake();

    timer -= wrongPenalty;
    if (timer < 0f) timer = 0f;
    UpdateTimerText();
    FlashTimer();
    ClearSelection();

    if (timer <= 0f)
    {
      LoseGame();
    }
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

  private void StartTimer()
  {
    if (timerRoutine != null) StopCoroutine(timerRoutine);
    timerRoutine = StartCoroutine(TimerRoutine());
  }

  private IEnumerator TimerRoutine()
  {
    while (!endGame && timer > 0f)
    {
      yield return new WaitForSeconds(1f);
      if (endGame) break;

      timer -= 1f;
      if (timer <= 0f)
      {
        timer = 0f;
        UpdateTimerText();
        LoseGame();
        break;
      }
      UpdateTimerText();
    }
    timerRoutine = null;
  }

  private void UpdateTimerText()
  {
    if (TimerField != null) TimerField.text = Mathf.CeilToInt(Mathf.Max(0f, timer)).ToString();
  }

  private void FlashTimer()
  {
    if (TimerField == null) return;
    if (flashRoutine != null) StopCoroutine(flashRoutine);
    flashRoutine = StartCoroutine(FlashTimerRoutine());
  }

  private IEnumerator FlashTimerRoutine()
  {
    TimerField.color = secondColor;
    yield return new WaitForSeconds(0.35f);
    TimerField.color = timerBaseColor;
    flashRoutine = null;
  }

  private void LoseGame()
  {
    if (endGame) return;
    endGame = true;
    if (checkButton != null) checkButton.interactable = false;
    if (timerRoutine != null)
    {
      StopCoroutine(timerRoutine);
      timerRoutine = null;
    }
    Finished?.Invoke(MinigameResult.Lose);
  }

  private void StartShuffle()
  {
    if (shuffleRoutine != null) StopCoroutine(shuffleRoutine);
    shuffleRoutine = StartCoroutine(ShuffleLoop());
  }

  private IEnumerator ShuffleLoop()
  {
    while (true)
    {
      yield return new WaitForSeconds(refreshInterval);

      if (endGame) continue;

      RandomizeWords();
    }
  }
}
