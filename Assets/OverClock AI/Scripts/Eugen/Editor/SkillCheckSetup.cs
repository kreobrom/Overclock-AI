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

public static class SkillCheckSetup
{
  private const string PrefabPath = "Assets/OverClock AI/Prefabs/Eugen/SkillCheck.prefab";
  private const string ScenePath = "Assets/OverClock AI/Scenes/SkillCheckScene.unity";
  private const string ConfigPath = "Assets/OverClock AI/Configs/Minigames/SkillCheck.asset";
  private const string SpriteFolder = "Assets/OverClock AI/Sprites/SkillCheck";

  // поднимай, когда меняешь сборщик: тогда сцена и префаб пересоберутся сами
  private const int BuildVersion = 2;
  private const string BuildVersionKey = "SkillCheck.BuildVersion";

  [MenuItem("Overclock/Собрать сцену скилл-чека")]
  public static void Build()
  {
    if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

    EnsureFolder("Assets/OverClock AI", "Sprites");
    EnsureFolder("Assets/OverClock AI/Sprites", "SkillCheck");

    Sprite disc = CreateDiscSprite(SpriteFolder + "/Circle.png");
    Sprite ring = CreateRingSprite(SpriteFolder + "/Ring.png");

    Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    SkillCheck game = BuildView(disc, ring);

    GameObject prefab = PrefabUtility.SaveAsPrefabAssetAndConnect(game.gameObject, PrefabPath, InteractionMode.AutomatedAction);
    // SaveAsPrefabAssetAndConnect оставляет связанный объект в сцене, а BuildScene добавляет ещё один инстанс
    Object.DestroyImmediate(game.gameObject);

    GameObject view = BuildScene(scene);
    CreateConfig(prefab);

    EditorSceneManager.SaveScene(scene, ScenePath);
    AddToBuildSettings();

    Selection.activeGameObject = view;
    EditorPrefs.SetInt(BuildVersionKey, BuildVersion);
    Debug.Log("Скилл-чек собран: " + PrefabPath + ", " + ScenePath + ", " + ConfigPath);
  }

  public static bool NeedsBuild()
  {
    if (!SceneExists()) return true;
    if (!PrefabIsCurrent()) return true;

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

    SkillCheck game = prefab.GetComponent<SkillCheck>();
    return game != null && game.wheel != null && game.timerField != null;
  }

  private static SkillCheck BuildView(Sprite disc, Sprite ring)
  {
    GameObject root = new GameObject("SkillCheck");
    SkillCheck game = root.AddComponent<SkillCheck>();

    GameObject canvasGo = new GameObject("Canvas", typeof(RectTransform));
    canvasGo.transform.SetParent(root.transform, false);

    Canvas canvas = canvasGo.AddComponent<Canvas>();
    canvas.renderMode = RenderMode.ScreenSpaceOverlay;

    CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
    scaler.referenceResolution = new Vector2(1920f, 1080f);
    scaler.matchWidthOrHeight = 0.5f;

    canvasGo.AddComponent<GraphicRaycaster>();

    Image background = CreateImage("Background", canvasGo.transform, new Color(0.05f, 0.06f, 0.09f));
    Stretch(background.rectTransform);

    TextMeshProUGUI title = CreateText("Title", canvasGo.transform, "СКИЛЛ-ЧЕК", 52f, Color.white);
    title.fontStyle = FontStyles.Bold;
    title.alignment = TextAlignmentOptions.Left;
    Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(80f, -56f), new Vector2(700f, 64f));

    TextMeshProUGUI scoreField = CreateText("Score", canvasGo.transform, "ОЧКИ 0 / 30", 40f, new Color(0.36f, 0.84f, 0.9f));
    scoreField.alignment = TextAlignmentOptions.Left;
    Place(scoreField.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(82f, -124f), new Vector2(700f, 52f));

    TextMeshProUGUI checkField = CreateText("Check", canvasGo.transform, "ЧЕК 0 / 20", 34f, new Color(0.76f, 0.79f, 0.86f));
    checkField.alignment = TextAlignmentOptions.Right;
    Place(checkField.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-80f, -62f), new Vector2(500f, 52f));

    RectTransform board = CreateRect("Board", canvasGo.transform);
    Stretch(board, 120f, 100f, 120f, 190f);

    RectTransform wheelRect = CreateRect("Wheel", board);
    Place(wheelRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(440f, 440f));
    // Graphic без CanvasRenderer не рисует меш, а RequireComponent на базовом классе не сработал
    if (wheelRect.GetComponent<CanvasRenderer>() == null) wheelRect.gameObject.AddComponent<CanvasRenderer>();
    SkillCheckWheel wheel = wheelRect.gameObject.AddComponent<SkillCheckWheel>();
    wheel.raycastTarget = false;

    Image timerRing = CreateImage("TimerRing", board, new Color(0.36f, 0.84f, 0.9f), ring);
    Place(timerRing.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(476f, 476f));
    timerRing.type = Image.Type.Simple;

    Image needle = CreateImage("Needle", board, new Color(0.89f, 0.23f, 0.23f));
    needle.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
    needle.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
    needle.rectTransform.pivot = new Vector2(0.5f, 0f);
    needle.rectTransform.anchoredPosition = Vector2.zero;
    needle.rectTransform.sizeDelta = new Vector2(5f, 206f);

    Image hub = CreateImage("Hub", board, new Color(0.89f, 0.23f, 0.23f), disc);
    Place(hub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22f, 22f));

    TextMeshProUGUI timerField = CreateText("Timer", board, "2.50", 64f, new Color(0.36f, 0.84f, 0.9f));
    timerField.fontStyle = FontStyles.Bold;
    Place(timerField.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(0f, -252f), new Vector2(420f, 76f));

    TextMeshProUGUI timerCaption = CreateText("TimerCaption", board, "ОСТАЛОСЬ", 24f, new Color(0.55f, 0.58f, 0.66f));
    Place(timerCaption.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(0f, -330f), new Vector2(420f, 34f));

    Image tapZone = CreateImage("TapZone", board, new Color(0f, 0f, 0f, 0f));
    Stretch(tapZone.rectTransform);
    tapZone.raycastTarget = true;
    SkillCheckInput input = tapZone.gameObject.AddComponent<SkillCheckInput>();
    input.game = game;

    RectTransform resultRoot = CreateRect("Result", canvasGo.transform);
    Stretch(resultRoot);
    Image resultBackground = resultRoot.gameObject.AddComponent<Image>();
    resultBackground.color = new Color(0.02f, 0.02f, 0.03f, 0.88f);
    resultBackground.raycastTarget = true;

    TextMeshProUGUI resultField = CreateText("ResultText", resultRoot, "УСПЕХ", 96f, Color.white);
    Place(resultField.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(1000f, 160f));

    Image restartImage = CreateImage("RestartButton", resultRoot, new Color(0.2f, 0.6f, 0.95f));
    Place(restartImage.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -120f), new Vector2(280f, 80f));
    restartImage.raycastTarget = true;

    Button restartButton = restartImage.gameObject.AddComponent<Button>();
    restartButton.targetGraphic = restartImage;
    UnityEventTools.AddPersistentListener(restartButton.onClick, game.StartRound);

    TextMeshProUGUI restartLabel = CreateText("Label", restartImage.transform, "ЗАНОВО", 34f, Color.white);
    restartLabel.fontStyle = FontStyles.Bold;
    Stretch(restartLabel.rectTransform);

    resultRoot.gameObject.SetActive(false);

    game.wheel = wheel;
    game.needle = needle.rectTransform;
    game.timerRing = timerRing;
    game.checkField = checkField;
    game.scoreField = scoreField;
    game.timerField = timerField;
    game.tapZone = tapZone;
    game.resultRoot = resultRoot.gameObject;
    game.resultField = resultField;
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
    camera.backgroundColor = new Color(0.05f, 0.06f, 0.09f);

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
    SkillCheckConfig config = AssetDatabase.LoadAssetAtPath<SkillCheckConfig>(ConfigPath);

    if (config == null)
    {
      config = ScriptableObject.CreateInstance<SkillCheckConfig>();
      AssetDatabase.CreateAsset(config, ConfigPath);

      config.presets = new List<SkillCheckDifficulty>
      {
        new SkillCheckDifficulty { id = "easy", displayName = "Легко", checkTime = 3f, checkCount = 12, targetPoints = 20, threePointAngle = 40f, twoPointAngle = 55f, onePointAngle = 65f, moneyReward = 80, experienceReward = 10 },
        new SkillCheckDifficulty { id = "normal", displayName = "Средне", checkTime = 2.2f, checkCount = 20, targetPoints = 30, threePointAngle = 30f, twoPointAngle = 45f, onePointAngle = 60f, moneyReward = 140, experienceReward = 20 },
        new SkillCheckDifficulty { id = "hard", displayName = "Сложно", checkTime = 1.6f, checkCount = 24, targetPoints = 44, threePointAngle = 20f, twoPointAngle = 32f, onePointAngle = 45f, moneyReward = 220, experienceReward = 35 },
      };
    }

    config.id = "skillcheck";
    config.displayName = "Скилл-чек";
    config.description = "Стрелка крутится по колесу. Жми, пока она в цветной зоне: тёмно-зелёная — 3 очка, зелёная — 2, жёлтая — 1.";
    config.order = 1;
    config.prefab = prefab;

    EditorUtility.SetDirty(config);
    AssetDatabase.SaveAssets();
  }

  private static void AddToBuildSettings()
  {
    List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
    if (scenes.Exists(scene => scene.path == ScenePath)) return;

    scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
    EditorBuildSettings.scenes = scenes.ToArray();
  }

  private static Sprite CreateDiscSprite(string path)
  {
    const int size = 256;
    Color32[] pixels = new Color32[size * size];
    float center = size * 0.5f;
    float radius = center - 1f;

    for (int y = 0; y < size; y++)
    {
      for (int x = 0; x < size; x++)
      {
        float dx = x + 0.5f - center;
        float dy = y + 0.5f - center;
        float distance = Mathf.Sqrt(dx * dx + dy * dy);
        pixels[y * size + x] = White(Mathf.Clamp01(radius - distance + 0.5f));
      }
    }

    return WriteSprite(path, size, pixels);
  }

  private static Sprite CreateRingSprite(string path)
  {
    const int size = 256;
    Color32[] pixels = new Color32[size * size];
    float center = size * 0.5f;
    float outer = center - 1f;
    float inner = outer - 5f;

    for (int y = 0; y < size; y++)
    {
      for (int x = 0; x < size; x++)
      {
        float dx = x + 0.5f - center;
        float dy = y + 0.5f - center;
        float distance = Mathf.Sqrt(dx * dx + dy * dy);
        float edge = Mathf.Min(outer - distance, distance - inner);
        pixels[y * size + x] = White(Mathf.Clamp01(edge + 0.5f));
      }
    }

    return WriteSprite(path, size, pixels);
  }

  private static Sprite WriteSprite(string path, int size, Color32[] pixels)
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
    importer.SaveAndReimport();

    return AssetDatabase.LoadAssetAtPath<Sprite>(path);
  }

  private static Color32 White(float alpha)
  {
    return new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
  }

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
}

// сцену собираем сами после компиляции: MCP-мост к редактору может быть недоступен
[InitializeOnLoad]
public static class SkillCheckAutoSetup
{
  static SkillCheckAutoSetup()
  {
    if (SkillCheckSetup.NeedsBuild()) EditorApplication.update += BuildSceneOnce;
  }

  private static void BuildSceneOnce()
  {
    if (Application.isPlaying) return;
    EditorApplication.update -= BuildSceneOnce;
    if (!SkillCheckSetup.NeedsBuild()) return;

    Debug.Log("Скилл-чек: сцена устарела, собираю автоматически");
    SkillCheckSetup.Build();
  }
}
