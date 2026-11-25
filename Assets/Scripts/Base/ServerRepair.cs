using System.Collections.Generic;
using TMPro;
using UnityEngine;

// поломки серверов и запуск мини-игры починки; висит на BaseRoom рядом с RoomBase
public class ServerRepair : MonoBehaviour
{
    [Header("Поломка")]
    public float breakChance = 0.4f;

    [Header("Починка")]
    public Queens queensPrefab;
    public Sprite markSprite;
    public float markHeight = 2.2f;

    [Header("Сложность по уровням")]
    public int[] boardSize = { 6, 7, 8 };

    [Header("Звук")]
    public AudioSource sfx;
    public AudioClip mistakeSound;
    public AudioClip winSound;
    public AudioClip loseSound;

    private Resourses res;
    private RoomBase room;
    private Transform cam;
    private Queens game;
    private TilesBase fixingTile;

    // сервер -> номер очка действий, на котором он сломается сегодня
    private readonly Dictionary<TilesBase, int> scheduled = new Dictionary<TilesBase, int>();
    private int lastDay;
    private int lastPoints;

    private void Awake()
    {
        res = GetComponent<Resourses>();
        room = GetComponent<RoomBase>();
        cam = Camera.main.transform;
        lastDay = res.Day;
        lastPoints = res.ActionPoints;
    }

    private void Update()
    {
        if (res.Day != lastDay) OnNewDay();

        if (res.ActionPoints < lastPoints) CheckBreaks();

        lastDay = res.Day;
        lastPoints = res.ActionPoints;
    }

    // в начале нового дня каждый рабочий сервер бросает кубик на поломку
    private void OnNewDay()
    {
        scheduled.Clear();

        foreach (TilesBase tile in room.allTiles)
        {
            if (string.IsNullOrEmpty(tile.obj) || tile.obj[0] != 'S' || tile.IsBroken) continue;

            if (Random.value <= breakChance)
                scheduled[tile] = Random.Range(1, Mathf.Max(2, res.MaxActionPoints));
        }
    }

    private void CheckBreaks()
    {
        List<TilesBase> breaking = new List<TilesBase>();

        foreach (KeyValuePair<TilesBase, int> roll in scheduled)
            if (res.ActionPoints <= roll.Value && res.ActionPoints > 0) breaking.Add(roll.Key);

        foreach (TilesBase tile in breaking) Break(tile);
    }

    private void Break(TilesBase tile)
    {
        scheduled.Remove(tile);
        tile.IsBroken = true;

        // сломанный сервер перестаёт давать пользователей
        res.MaxUsers = Mathf.Max(0, res.MaxUsers - ServerUsers(tile.obj));
        res.Users = Mathf.Min(res.Users, res.MaxUsers);

        GameObject mark = MakeMark(tile);
        mark.name = "BreakMark";
        tile.breakMark = mark;
        Debug.Log("Сервер сломался: " + tile.gameObject.name);
    }

    // знак делаем такой же, как у посылки на двери — клонируем её табличку с "!"
    private GameObject MakeMark(TilesBase tile)
    {
        GameObject dr = GameObject.Find("DR");
        Door door = dr != null ? dr.GetComponentInChildren<Door>() : null;

        if (door != null && door.galochka != null)
        {
            GameObject sign = Instantiate(door.galochka);
            sign.transform.position = MarkPoint(tile);
            sign.SetActive(true);

            // порядок текстов в табличке известен: "!", "Новая посылка!", имя посылки
            TMP_Text[] texts = sign.GetComponentsInChildren<TMP_Text>(true);
            if (texts.Length >= 3)
            {
                texts[1].text = "Поломка!";
                texts[2].text = "Сервер " + tile.obj[1] + " уровня";
            }

            return sign;
        }

        // запасной вариант, если таблички на двери нет — простой знак из markSprite
        GameObject mark = new GameObject("BreakMark");
        mark.transform.SetParent(tile.transform, false);
        mark.transform.localScale = Vector3.one * 1.4f;
        mark.transform.position = MarkPoint(tile);
        mark.transform.LookAt(cam);

        SpriteRenderer renderer = mark.AddComponent<SpriteRenderer>();
        renderer.sprite = markSprite;
        if (markSprite == null) Debug.LogError("ServerRepair: не назначен markSprite — знак поломки без картинки");

        return mark;
    }

    // знак ставим над верхней точкой модели сервера, иначе он прячется внутри меша
    private Vector3 MarkPoint(TilesBase tile)
    {
        GameObject serv = tile.obj == "S1" ? tile.serv1 : tile.obj == "S2" ? tile.serv2 : tile.serv3;
        Vector3 point = tile.transform.position + Vector3.up * markHeight;

        if (serv != null)
        {
            foreach (Renderer rend in serv.GetComponentsInChildren<Renderer>())
                if (rend.bounds.max.y + 0.4f > point.y) point.y = rend.bounds.max.y + 0.4f;
        }

        return point;
    }

    // клик по сломанному серверу
    public void StartFix(TilesBase tile)
    {
        int level = tile.obj[1] - '1';
        if (level < 0 || level >= boardSize.Length) level = 0;

        // починка стоит 1 очко действий, как заказы
        if (!res.SpendActionPoints(1))
        {
            PlaySound(mistakeSound);
            return;
        }

        if (game == null)
        {
            game = Instantiate(queensPrefab, transform);
            game.gameObject.SetActive(false);
            game.Finished += OnFixFinished;
        }

        fixingTile = tile;
        game.gameObject.SetActive(true);
        game.StartRepair(boardSize[level]);

        // ввод по миру блокируем только когда игра реально открылась,
        // иначе ошибка выше оставит комнату замороженной
        room.blockInput = true;
    }

    private void OnFixFinished(MinigameResult result)
    {
        game.gameObject.SetActive(false);
        room.blockInput = false;

        if (result == MinigameResult.Win)
        {
            fixingTile.IsBroken = false;
            res.MaxUsers += ServerUsers(fixingTile.obj); // починенный сервер снова даёт пользователей
            if (fixingTile.breakMark != null) Destroy(fixingTile.breakMark);
            PlaySound(winSound);
        }
        else
        {
            DeleteServer(fixingTile);
            PlaySound(loseSound);
        }

        fixingTile = null;
    }

    private void PlaySound(AudioClip clip)
    {
        if (sfx != null && clip != null) sfx.PlayOneShot(clip);
    }

    private void DeleteServer(TilesBase tile)
    {
        if (tile.obj == "S1") tile.serv1.SetActive(false);
        else if (tile.obj == "S2") tile.serv2.SetActive(false);
        else if (tile.obj == "S3") tile.serv3.SetActive(false);

        tile.gameObject.name = "EM" + tile.gameObject.name.Substring(2);
        tile.obj = "EM";
        tile.IsFree = true;
        tile.IsBroken = false;

        if (tile.breakMark != null) Destroy(tile.breakMark);
        scheduled.Remove(tile);

        Debug.Log("Сервер удалён: " + tile.gameObject.name);
    }

    // сколько пользователей даёт сервер уровня S1/S2/S3
    public static int ServerUsers(string obj)
    {
        int level = obj != null && obj.Length > 1 && obj[0] == 'S' ? obj[1] - '1' : -1;
        return level < 0 ? 0 : 200 + 100 * level;
    }
}
