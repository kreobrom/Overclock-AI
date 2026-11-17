using System;
using System.Collections.Generic;
using UnityEngine;

public class MinigameHost : MonoBehaviour
{
  [Header("Данные")]
  public MinigameDatabase database;

  [Header("Сцена")]
  public Transform minigameParent;
  public MinigameSelectionUI selectionUI;

  public int choiceCount = 3;
  public bool showSelectionOnStart = true;

  public event Action<MinigameResult> MinigameFinished;

  private readonly Dictionary<MinigameConfig, IMinigame> instances = new Dictionary<MinigameConfig, IMinigame>();
  private IMinigame currentGame;

  private void Start()
  {
    if (showSelectionOnStart) ShowSelection();
  }

  public void ShowSelection()
  {
    CloseCurrentGame();
    selectionUI.Show(BuildChoices(), OnChoicePicked);
  }

  // пул сложностей всех игр каталога, из него случайно добираем карточки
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
    IMinigame game = GetOrCreate(choice.config);
    if (game == null) return;

    CloseCurrentGame();
    currentGame = game;

    (game as MonoBehaviour).gameObject.SetActive(true);
    choice.config.ApplyTo(game, choice.presetIndex);
    selectionUI.Hide();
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

      for (int preset = 0; preset < config.PresetCount; preset++) pool.Add(new MinigameChoice(config, preset));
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

  private void OnChoicePicked(MinigameChoice choice)
  {
    Play(choice);
  }

  private void OnMinigameFinished(MinigameResult result)
  {
    CloseCurrentGame();
    MinigameFinished?.Invoke(result);
    ShowSelection();
  }
}
