using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class ShikakuSetup
{
  private const string PrefabPath = "Assets/OverClock AI/Prefabs/Eugen/Shikaku.prefab";
  private const string ScenePath = "Assets/OverClock AI/Scenes/ShikakuScene.unity";
  private const string ConfigPath = "Assets/OverClock AI/Configs/Minigames/Shikaku.asset";
  private const string DatabasePath = "Assets/OverClock AI/Configs/MinigameDatabase.asset";
  private const string SpriteFolder = "Assets/OverClock AI/Sprites/Shikaku";

  // поднимай, когда меняешь сборщик: тогда сцена и префаб пересоберутся сами
  private const int BuildVersion = 2;
  private const string BuildVersionKey = "Shikaku.BuildVersion";

  private static readonly Color Cream = new Color32(0xF3, 0xF0, 0xE7, 0xFF);
  private static readonly Color Ink = new Color32(0x2C, 0x2A, 0x26, 0xFF);
  private static readonly Color Muted = new Color32(0x8D, 0x88, 0x7C, 0xFF);
  private static readonly Color Paper = new Color32(0xFD, 0xFD, 0xFA, 0xFF);

  [MenuItem("Overclock/Собрать сцену сикаку")]
  public static void Build()
  {
    if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

    EnsureFolder("Assets/OverClock AI", "Sprites");
    EnsureFolder("Assets/OverClock AI/Sprites", "Shikaku");
    EnsureFolder("Assets/OverClock AI/Configs", "Minigames");

    Sprite tile = CreateRoundedSprite(SpriteFolder + "/Tile.png", 96, 18f, 20f);

    Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    Shikaku game = BuildView(tile);

    GameObject prefab = PrefabUtility.SaveAsPrefabAssetAndConnect(game.gameObject, PrefabPath, InteractionMode.AutomatedAction);
    // связанный объект остался бы в сцене вместе с инстансом из BuildScene
    Object.DestroyImmediate(game.gameObject);

    GameObject view = BuildScene(scene);
    CreateConfig(prefab);
    AddToDatabase();

    EditorSceneManager.SaveScene(scene, ScenePath);
    AddToBuildSettings();

    Selection.activeGameObject = view;
    EditorPrefs.SetInt(BuildVersionKey, BuildVersion);
    Debug.Log("Сикаку собрана: " + PrefabPath + ", " + ScenePath + ", " + ConfigPath);
  }

  public static bool NeedsBuild()
  {
    if (!SceneExists()) return true;
    if (!PrefabIsCurrent()) return true;
    if (AssetDatabase.LoadAssetAtPath<ShikakuConfig>(ConfigPath) == null) return true;
    if (!DatabaseHasConfig()) return true;

    return EditorPrefs.GetInt(BuildVersionKey, 0) < BuildVersion;
  }

  public static bool SceneExists()
  {
    return File.Exists(ScenePath);
  }

  public static bool PrefabIsCurrent()
  {
    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
    if (prefab == null) return false;

    Shikaku game = prefab.GetComponent<Shikaku>();
    return game != null
        && game.boardRoot != null
        && game.cellsRoot != null
        && game.regionsRoot != null
        && game.previewRoot != null
        && game.numbersRoot != null
        && game.tileSprite != null
        && game.boardRoot.GetComponent<ShikakuBoardInput>() != null;
  }

  private static bool DatabaseHasConfig()
  {
    MinigameDatabase database = AssetDatabase.LoadAssetAtPath<MinigameDatabase>(DatabasePath);
    ShikakuConfig config = AssetDatabase.LoadAssetAtPath<ShikakuConfig>(ConfigPath);

    if (database == null || config == null) return false;
    if (database.configs == null) return false;

    return database.configs.Contains(config);
  }

  private static Shikaku BuildView(Sprite tile)
  {
    GameObject root = new GameObject("Shikaku");
    Shikaku game = root.AddComponent<Shikaku>();

    GameObject canvasGo = new GameObject("Canvas", typeof(RectTransform));
    canvasGo.transform.SetParent(root.transform, false);

    Canvas canvas = canvasGo.AddComponent<Canvas>();
    canvas.renderMode = RenderMode.ScreenSpaceOverlay;

    CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
    scaler.referenceResolution = new Vector2(1920f, 1080f);
    scaler.matchWidthOrHeight = 0.5f;

    canvasGo.AddComponent<GraphicRaycaster>();

    Image background = CreateImage("Background", canvasGo.transform, Cream);
    Stretch(background.rectTransform);

    TextMeshProUGUI title = CreateText("Title", canvasGo.transform, "Сикаку", 48f, Ink);
    title.fontStyle = FontStyles.Bold;
    Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(700f, 62f));

    TextMeshProUGUI info = CreateText("Info", canvasGo.transform, "6 × 6", 24f, Muted);
    Place(info.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(700f, 34f));

    RectTransform boardArea = CreateRect("BoardArea", canvasGo.transform);
    Place(boardArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -24f), new Vector2(700f, 700f));

    RectTransform boardRoot = CreateRect("Board", boardArea);
    Place(boardRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700f, 700f));

    Image boardHit = boardRoot.gameObject.AddComponent<Image>();
    boardHit.color = new Color(1f, 1f, 1f, 0f);
    boardHit.raycastTarget = true;

    ShikakuBoardInput boardInput = boardRoot.gameObject.AddComponent<ShikakuBoardInput>();
    boardInput.game = game;

    RectTransform cellsRoot = CreateRect("Cells", boardRoot);
    Stretch(cellsRoot);

    RectTransform regionsRoot = CreateRect("Regions", boardRoot);
    Stretch(regionsRoot);

    RectTransform previewRoot = CreateRect("Preview", boardRoot);
    Stretch(previewRoot);

    RectTransform numbersRoot = CreateRect("Numbers", boardRoot);
    Stretch(numbersRoot);

    Image exitImage = CreateImage("ExitButton", canvasGo.transform, Paper, tile);
    exitImage.type = Image.Type.Sliced;
    exitImage.raycastTarget = true;
    Place(exitImage.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 46f), new Vector2(190f, 54f));

    Shadow exitShadow = exitImage.gameObject.AddComponent<Shadow>();
    exitShadow.effectColor = new Color(0f, 0f, 0f, 0.14f);
    exitShadow.effectDistance = new Vector2(0f, -3f);

    Button exitButton = exitImage.gameObject.AddComponent<Button>();
    exitButton.targetGraphic = exitImage;
    UnityEventTools.AddPersistentListener(exitButton.onClick, game.RequestAbort);

    TextMeshProUGUI exitLabel = CreateText("Label", exitImage.transform, "Выйти", 24f, Ink);
    Stretch(exitLabel.rectTransform);

    game.boardRoot = boardRoot;
    game.cellsRoot = cellsRoot;
    game.regionsRoot = regionsRoot;
    game.previewRoot = previewRoot;
    game.numbersRoot = numbersRoot;
    game.tileSprite = tile;
    game.infoField = info;
    game.exitButton = exitButton;
    game.maxBoardSize = new Vector2(700f, 700f);
    game.gap = 8f;
    game.columns = 6;
    game.rows = 6;
    game.numberFontSize = 0f;
    game.tileColor = Paper;
    game.numberColor = Ink;
    game.previewColor = new Color(0.35f, 0.32f, 0.27f, 0.25f);
    game.autoStart = true;

    return game;
  }

  private static GameObject BuildScene(Scene scene)
  {
    GameObject cameraGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
    cameraGo.tag = "MainCamera";
    cameraGo.transform.position = new Vector3(0f, 1f, -10f);

    Camera camera = cameraGo.GetComponent<Camera>();
    camera.clearFlags = CameraClearFlags.SolidColor;
    camera.backgroundColor = Cream;

    GameObject eventSystemGo = new GameObject("EventSystem", typeof(EventSystem));
    InputSystemUIInputModule module = ObjectFactory.AddComponent<InputSystemUIInputModule>(eventSystemGo);
    module.AssignDefaultActions();

    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
    GameObject view = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);

    EditorSceneManager.MarkSceneDirty(scene);
    return view;
  }

  private static void CreateConfig(GameObject prefab)
  {
    ShikakuConfig config = AssetDatabase.LoadAssetAtPath<ShikakuConfig>(ConfigPath);

    if (config == null)
    {
      config = ScriptableObject.CreateInstance<ShikakuConfig>();
      AssetDatabase.CreateAsset(config, ConfigPath);
    }

    config.id = "shikaku";
    config.displayName = "Сикаку";
    config.description = "Раздели поле на прямоугольники: в каждом ровно одно число, а площадь прямоугольника равна этому числу.";
    config.prefab = prefab;
    config.order = 3;

    config.presets = new List<ShikakuDifficulty>
    {
      new ShikakuDifficulty { id = "easy", displayName = "Легко", columns = 4, rows = 4, moneyReward = 80, experienceReward = 10 },
      new ShikakuDifficulty { id = "normal", displayName = "Средне", columns = 5, rows = 5, moneyReward = 130, experienceReward = 18 },
      new ShikakuDifficulty { id = "hard", displayName = "Сложно", columns = 6, rows = 6, moneyReward = 190, experienceReward = 28 },
      new ShikakuDifficulty { id = "extreme", displayName = "Экстрим", columns = 7, rows = 7, moneyReward = 260, experienceReward = 42 },
      new ShikakuDifficulty { id = "impossible", displayName = "Невозможно", columns = 8, rows = 8, moneyReward = 340, experienceReward = 60 },
    };

    EditorUtility.SetDirty(config);
    AssetDatabase.SaveAssets();
  }

  private static void AddToDatabase()
  {
    MinigameDatabase database = AssetDatabase.LoadAssetAtPath<MinigameDatabase>(DatabasePath);
    ShikakuConfig config = AssetDatabase.LoadAssetAtPath<ShikakuConfig>(ConfigPath);

    if (database == null)
    {
      Debug.LogWarning("Сикаку: не найден каталог мини-игр " + DatabasePath);
      return;
    }

    if (config == null) return;
    if (database.configs == null) database.configs = new List<MinigameConfig>();
    if (database.configs.Contains(config)) return;

    database.configs.Add(config);
    EditorUtility.SetDirty(database);
    AssetDatabase.SaveAssets();
  }

  private static void AddToBuildSettings()
  {
    List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
    if (scenes.Exists(scene => scene.path == ScenePath)) return;

    scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
    EditorBuildSettings.scenes = scenes.ToArray();
    AssetDatabase.SaveAssets();
  }

  #region Спрайты

  private static Sprite CreateRoundedSprite(string path, int size, float radius, float border)
  {
    Color32[] pixels = new Color32[size * size];
    float half = size * 0.5f;
    float inner = half - radius;

    for (int y = 0; y < size; y++)
    {
      for (int x = 0; x < size; x++)
      {
        float dx = Mathf.Abs(x + 0.5f - half) - inner;
        float dy = Mathf.Abs(y + 0.5f - half) - inner;
        float outside = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f));
        float distance = Mathf.Min(Mathf.Max(dx, dy), 0f) + outside - radius;

        pixels[y * size + x] = White(Mathf.Clamp01(0.5f - distance));
      }
    }

    return WriteSprite(path, size, pixels, new Vector4(border, border, border, border));
  }

  private static Sprite WriteSprite(string path, int size, Color32[] pixels, Vector4 border)
  {
    Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
    texture.SetPixels32(pixels);
    texture.Apply();

    File.WriteAllBytes(path, texture.EncodeToPNG());
    Object.DestroyImmediate(texture);

    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

    TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
    importer.textureType = TextureImporterType.Sprite;
    importer.spriteImportMode = SpriteImportMode.Single;
    importer.alphaIsTransparency = true;
    importer.mipmapEnabled = false;
    importer.textureCompression = TextureImporterCompression.Uncompressed;
    importer.filterMode = FilterMode.Bilinear;
    importer.wrapMode = TextureWrapMode.Clamp;

    TextureImporterSettings settings = new TextureImporterSettings();
    importer.ReadTextureSettings(settings);
    settings.spriteBorder = border;
    settings.spriteMeshType = SpriteMeshType.FullRect;
    importer.SetTextureSettings(settings);

    importer.SaveAndReimport();

    return AssetDatabase.LoadAssetAtPath<Sprite>(path);
  }

  private static Color32 White(float alpha)
  {
    return new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
  }

  #endregion

  #region Сцена

  private static RectTransform CreateRect(string name, Transform parent)
  {
    GameObject go = new GameObject(name, typeof(RectTransform));
    go.transform.SetParent(parent, false);

    return (RectTransform)go.transform;
  }

  private static Image CreateImage(string name, Transform parent, Color color, Sprite sprite = null)
  {
    RectTransform rect = CreateRect(name, parent);
    Image image = rect.gameObject.AddComponent<Image>();
    image.color = color;
    image.sprite = sprite;
    image.preserveAspect = true;
    image.raycastTarget = false;

    return image;
  }

  private static TextMeshProUGUI CreateText(string name, Transform parent, string text, float size, Color color)
  {
    RectTransform rect = CreateRect(name, parent);
    TextMeshProUGUI label = rect.gameObject.AddComponent<TextMeshProUGUI>();
    label.font = TMP_Settings.defaultFontAsset;
    label.fontSize = size;
    label.color = color;
    label.alignment = TextAlignmentOptions.Center;
    label.raycastTarget = false;
    label.text = text;

    return label;
  }

  private static void Stretch(RectTransform rect, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
  {
    rect.anchorMin = Vector2.zero;
    rect.anchorMax = Vector2.one;
    rect.offsetMin = new Vector2(left, bottom);
    rect.offsetMax = new Vector2(-right, -top);
  }

  private static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
  {
    rect.anchorMin = anchor;
    rect.anchorMax = anchor;
    rect.pivot = pivot;
    rect.anchoredPosition = position;
    rect.sizeDelta = size;
  }

  private static void EnsureFolder(string parent, string name)
  {
    if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
  }

  #endregion
}

// сцену собираем сами после компиляции: MCP-мост к редактору может быть недоступен
[InitializeOnLoad]
public static class ShikakuAutoSetup
{
  static ShikakuAutoSetup()
  {
    if (ShikakuSetup.NeedsBuild()) EditorApplication.update += BuildSceneOnce;
  }

  private static void BuildSceneOnce()
  {
    if (Application.isPlaying) return;
    EditorApplication.update -= BuildSceneOnce;
    if (!ShikakuSetup.NeedsBuild()) return;

    Debug.Log("Сикаку: сцена устарела, собираю автоматически");
    ShikakuSetup.Build();
  }
}
