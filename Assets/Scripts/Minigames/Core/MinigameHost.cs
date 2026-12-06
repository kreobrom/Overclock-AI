using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class MinigameHost : MonoBehaviour
{
  [Header("Данные")]
  public MinigameDatabase database;

  [Header("Награда")]
  public MinigameRewardScreen rewardScreenPrefab;
  public Resourses resourses;

  [Header("Звук")]
  public AudioSource sfx;
  public AudioClip uiClick;
  public AudioClip mistake;
  public AudioClip win;
  public AudioClip lose;

  [Header("Сцена")]
  public Transform minigameParent;
  public MinigameSelectionUI selectionUI;

  public int choiceCount = 3;
  public bool showSelectionOnStart = true;

  [Header("Доступность")]
  [Tooltip("Игры, открытые с самого начала. Пустой список = доступны все игры и все сложности")]
  public List<MinigameConfig> initialGames = new List<MinigameConfig>();
  [Tooltip("Сколько пресетов сложности доступно изначально (остальные открывают узлы дерева)")]
  public int initialDifficulties = 2;

  public event Action<MinigameResult> MinigameFinished;

  public event Action<int, int> RewardsClaimed;

  private readonly Dictionary<MinigameConfig, IMinigame> instances = new Dictionary<MinigameConfig, IMinigame>();
  private readonly HashSet<MinigameConfig> openGames = new HashSet<MinigameConfig>();
  private readonly Dictionary<MinigameConfig, int> difficultyLevels = new Dictionary<MinigameConfig, int>();
  private bool gated;
  private int bonusDifficulties;
  private IMinigame currentGame;
  private MinigameChoice currentChoice;
  private MinigameRewardScreen rewardScreen;
  private int pendingMoney;
  private int pendingExperience;

  private bool training;
  private float choiceBonus;

  // бонус тренировок к деньгам заказов: каждая победа даёт прибавку на следующий день,
  // и каждый бонус живёт ровно один день
  private float currentBonus;    // действует сегодня
  private float nextDayBonus;    // накоплен сегодня, вступит в силу завтра
  private int bonusWeek = -1;
  private int bonusDay = -1;     // игровой день, к которому приведены бонусы выше

  public IEnumerable<MinigameConfig> OpenGames
  {
    get
    {
      if (!gated) return database.configs.Where(config => config != null);
      return openGames;
    }
  }

  public bool IsTraining => training;

  // бонус к деньгам заказов: действует сегодня / вступит в силу завтра
  public float CurrentBonus
  {
    get { SyncBonusDay(); return currentBonus; }
  }

  public float NextDayBonus
  {
    get { SyncBonusDay(); return nextDayBonus; }
  }

  // при смене игрового дня «завтрашний» бонус становится сегодняшним, вчерашний сгорает
  private void SyncBonusDay()
  {
    if (resourses == null) return;
    if (bonusDay == resourses.Day && bonusWeek == resourses.Week) return;

    if (bonusDay >= 0)
    {
      currentBonus = nextDayBonus;
      nextDayBonus = 0f;
    }

    bonusDay = resourses.Day;
    bonusWeek = resourses.Week;
  }

  public bool IsPresetOpen(MinigameConfig config, int preset)
  {
    if (!gated) return true;
    return difficultyLevels.TryGetValue(config, out int level) && preset < level;
  }

  private void Awake()
  {
    gated = initialGames != null && initialGames.Count > 0;
    if (gated)
    {
      for (int i = 0; i < initialGames.Count; i++) OpenGame(initialGames[i]);
    }

    Debug.Log("[MinigameHost] gated: " + gated + " | игр открыто: " + openGames.Count + " | сложностей: " + initialDifficulties);
  }

  public void OpenGame(MinigameConfig config)
  {
    if (config == null || openGames.Contains(config)) return;

    openGames.Add(config);
    difficultyLevels[config] = Mathf.Min(initialDifficulties + bonusDifficulties, config.PresetCount);
  }

  public void AddDifficulties(int count)
  {
    if (count <= 0 || !gated) return;

    bonusDifficulties += count;

    foreach (MinigameConfig config in openGames)
    {
      difficultyLevels[config] = Mathf.Min(initialDifficulties + bonusDifficulties, config.PresetCount);
    }
  }

  private void Start()
  {
    if (showSelectionOnStart) ShowSelection();
  }

    public void ShowSelection()
    {
        CloseCurrentGame();

        selectionUI.Show(BuildPayload(), OnChoicePicked);
    }

    private SelectionPayload BuildPayload()
    {
        SelectionPayload payload = new SelectionPayload();
        payload.title = "ВЫБЕРИ ЗАДАЧУ";
        payload.cards = new List<SelectionCardData>();

        List<MinigameChoice> choices = BuildChoices();

        currentChoicesMap.Clear();

        for (int i = 0; i < choices.Count; i++)
        {
            MinigameChoice choice = choices[i];
            MinigameCard cardData = choice.config.GetCard(choice.presetIndex);
            CalcReward(choice, out int money, out int experience);

            SelectionCardData data = new SelectionCardData();
            data.id = i.ToString();
            data.title = choice.config.displayName;
            data.presetName = cardData.presetName;
            data.field = cardData.field;
            data.rules = cardData.rules;
            // та же формула, что и при выплате
            data.reward = "+" + money + " монет · +" + experience + " XP · +" + cardData.usersReward + " польз.";
            data.hint = "НАЧАТЬ";

            data.description = choice.config.description;

            payload.cards.Add(data);
            currentChoicesMap[data.id] = choice;
        }

        return payload;
    }

    private Dictionary<string, MinigameChoice> currentChoicesMap = new Dictionary<string, MinigameChoice>();

    private void OnChoicePicked(SelectionCardData data)
    {
        if (currentChoicesMap.TryGetValue(data.id, out MinigameChoice choice))
        {
            PlaySound(uiClick);
            Play(choice);
        }
    }

    public List<MinigameChoice> BuildChoices()
  {
    List<MinigameChoice> pool = CollectChoices();
    List<MinigameChoice> choices = new List<MinigameChoice>();
    int count = Mathf.Min(choiceCount, pool.Count);

    for (int i = 0; i < count; i++)
    {
      int index = UnityEngine.Random.Range(0, pool.Count);
      choices.Add(pool[index]);
      pool.RemoveAt(index);
    }

    return choices;
  }

  public void Play(MinigameChoice choice)
  {
    if (!HasActionPoint())
    {
      PlaySound(mistake);
      return;
    }

    IMinigame game = GetOrCreate(choice.config);
    if (game == null) return;

    CloseCurrentGame();
    currentGame = game;
    currentChoice = choice;

    (game as MonoBehaviour).gameObject.SetActive(true);
    choice.config.ApplyTo(game, choice.presetIndex);
    selectionUI.Hide();
  }

  // тренировка
  public void PlayTraining(MinigameChoice choice, float bonus)
  {
    if (resourses == null || resourses.ActionPoints < 1)
    {
      PlaySound(mistake);
      return;
    }

    IMinigame game = GetOrCreate(choice.config);
    if (game == null) return;

    CloseCurrentGame();
    currentGame = game;
    currentChoice = choice;
    training = true;
    choiceBonus = bonus;

    (game as MonoBehaviour).gameObject.SetActive(true);
    choice.config.ApplyTo(game, choice.presetIndex);
  }

  public void CloseCurrentGame()
  {
    if (currentGame == null) return;

    (currentGame as MonoBehaviour).gameObject.SetActive(false);
    currentGame = null;
  }

  private List<MinigameChoice> CollectChoices()
  {
    List<MinigameChoice> pool = new List<MinigameChoice>();

    for (int i = 0; i < database.configs.Count; i++)
    {
      MinigameConfig config = database.configs[i];
      if (config == null || config.prefab == null) continue;

      if (gated && !openGames.Contains(config)) continue;

      int level = gated && difficultyLevels.TryGetValue(config, out int value)
        ? Mathf.Min(value, config.PresetCount)
        : config.PresetCount;

      for (int preset = 0; preset < level; preset++) pool.Add(new MinigameChoice(config, preset));
    }

    return pool;
  }

  private IMinigame GetOrCreate(MinigameConfig config)
  {
    IMinigame cached;
    if (instances.TryGetValue(config, out cached)) return cached;

    GameObject instance = Instantiate(config.prefab, minigameParent);
    instance.name = config.prefab.name;

    IMinigame game = FindMinigame(instance);
    if (game == null)
    {
      Debug.LogError("В префабе " + config.prefab.name + " нет компонента IMinigame", config);
      Destroy(instance);
      return null;
    }

    game.Finished += OnMinigameFinished;
    instance.SetActive(false);

    instances[config] = game;
    return game;
  }

  private static IMinigame FindMinigame(GameObject root)
  {
    MonoBehaviour[] behaviours = root.GetComponentsInChildren<MonoBehaviour>(true);

    foreach (MonoBehaviour behaviour in behaviours)
    {
      IMinigame game = behaviour as IMinigame;
      if (game != null) return game;
    }

    return null;
  }

  private void OnMinigameFinished(MinigameResult result)
  {
    CloseCurrentGame();

    if (training)
    {
      if (result == MinigameResult.Win)
      {
        // прибавка идёт только в «завтра»: сегодняшняя тренировка не трогает действующий бонус
        SyncBonusDay();
        nextDayBonus += choiceBonus;
        PlaySound(win);
      }
      else if (result == MinigameResult.Lose)
      {
        PlaySound(lose);
      }

      MinigameFinished?.Invoke(result);
      training = false;
      SpendActionPoint();
      return;
    }

    MinigameFinished?.Invoke(result);

    // награда — до списания очка
        CalcPendingReward(result);
    SpendActionPoint();

    if (result == MinigameResult.Aborted)
    {
      ShowSelection();
      return;
    }

    if (rewardScreenPrefab == null)
    {
      Debug.LogWarning("MinigameHost: rewardScreenPrefab не назначен — экран награды пропущен");
      ShowSelection();
      return;
    }

    ShowReward(result);
  }

  private void ShowReward(MinigameResult result)
  {
    if (rewardScreen == null)
    {
      GameObject instance = Instantiate(rewardScreenPrefab.gameObject, transform);
      instance.name = rewardScreenPrefab.name;
      rewardScreen = instance.GetComponent<MinigameRewardScreen>();
      if (rewardScreen == null)
      {
        Debug.LogError("В префабе " + rewardScreenPrefab.name + " нет компонента MinigameRewardScreen", this);
        Destroy(instance);
        ShowSelection();
        return;
      }
    }

    if (result == MinigameResult.Win) PlaySound(win);
    else PlaySound(lose);

    rewardScreen.Show(result, pendingMoney, pendingExperience, OnRewardClaimed);
  }

  private void CalcPendingReward(MinigameResult result)
  {
    pendingMoney = 0;
    pendingExperience = 0;

    if (result != MinigameResult.Win || currentChoice.config == null) return;

    MinigameCard card = currentChoice.config.GetCard(currentChoice.presetIndex);

    int users = PredictUsersAfter(card);
    if (resourses != null && card.usersReward > 0) resourses.Users = users;

    CalcReward(card, users, out pendingMoney, out pendingExperience);
  }

  public int PredictUsersAfter(MinigameCard card)
  {
    if (resourses == null || card.usersReward <= 0) return 0;

    return Mathf.Min(resourses.Users + card.usersReward, resourses.MaxUsers);
  }

  public void CalcReward(MinigameChoice choice, out int money, out int experience)
  {
    MinigameCard card = choice.config.GetCard(choice.presetIndex);
    CalcReward(card, PredictUsersAfter(card), out money, out experience);
  }

  private void CalcReward(MinigameCard card, int users, out int money, out int experience)
  {
    float muMoney = Mathf.Pow(users / 100f, 0.7f); //Формула монет
    float muXp = Mathf.Pow(users / 100f, 0.5f); //Формула опыта
    float trainingBonus = CurrentBonus;

    money = Mathf.RoundToInt(card.moneyReward * muMoney * (1f + trainingBonus));
    experience = Mathf.RoundToInt(card.experienceReward * muXp);
  }

  private bool HasActionPoint()
  {
    return resourses == null || resourses.ActionPoints >= 1;
  }

  private void SpendActionPoint()
  {
    if (resourses != null) resourses.SpendActionPoints(1);
  }

  private void PlaySound(AudioClip clip)
  {
    if (sfx != null && clip != null) sfx.PlayOneShot(clip);
  }

  private void OnRewardClaimed()
  {
    rewardScreen.Hide();

    if (RewardsClaimed != null && (pendingMoney != 0 || pendingExperience != 0))
      RewardsClaimed.Invoke(pendingMoney, pendingExperience);

    pendingMoney = 0;
    pendingExperience = 0;

    ShowSelection();
  }
}
