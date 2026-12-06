using System.Collections.Generic;
using TMPro;
using UnityEngine;

// поломки серверов и запуск мини-игры починки
public class ServerRepair : MonoBehaviour
{
    [Header("Поломка")]
    public float breakChance = 0.4f;

    [Header("Починка")]
    public Queens queensPrefab;
    public float markHeight = 2.2f;

    [Header("Звуки")]
    public AudioSource audioSource;
    public AudioSource brokeSound;
    public AudioClip repairSound;

    [Header("Сложность по уровням")]
    public int[] boardSize = { 6, 7, 8 };
    public int[] hints = { 3, 2, 2 };
    public float[] seconds = { 150f, 120f, 90f };

    private Resourses res;
    private RoomBase room;
    private Transform cam;
    private Queens game;
    private TilesBase fixingTile;

    private Dictionary<TilesBase, int> scheduled = new Dictionary<TilesBase, int>();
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

        GameObject mark = MakeMark(tile);
        mark.name = "Break";
        tile.breakMark = mark;

        brokeSound.loop = true;
        brokeSound.Play();
    }

    private GameObject MakeMark(TilesBase tile)
    {
        GameObject dr = GameObject.Find("DR");
        Door door = dr != null ? dr.GetComponentInChildren<Door>() : null;

        if (door != null && door.galochka != null)
        {
            GameObject sign = Instantiate(door.galochka, MarkPoint(tile), door.galochka.transform.rotation);
            sign.SetActive(true);

            TMP_Text[] texts = sign.GetComponentsInChildren<TMP_Text>(true);
            if (texts.Length >= 3)
            {
                texts[1].text = "Поломка!";
                texts[2].text = "Сервер " + tile.obj[1] + " уровня";
            }

            return sign;
        }
        return null;
    }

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

    public void StartFix(TilesBase tile)
    {
        int level = tile.obj[1] - '1';
        if (level < 0 || level >= boardSize.Length) level = 0;

        if (!res.SpendActionPoints(1))
            return; 

        if (game == null)
        {
            game = Instantiate(queensPrefab, transform);
            game.gameObject.SetActive(false);
            game.Finished += OnFixFinished;
        }

        fixingTile = tile;
        game.gameObject.SetActive(true);
        game.StartRepair(boardSize[level], hints[level], seconds[level]);

        room.blockInput = true;
    }

    private bool AnyBrokenServer()
    {
        foreach (TilesBase tile in room.allTiles)
        {
            if (tile != null && tile.IsBroken)
                return true;
        }
        return false;
    }
    private void OnFixFinished(MinigameResult result)
    {
        game.gameObject.SetActive(false);
        room.blockInput = false;

        if (result == MinigameResult.Win)
        {
            fixingTile.IsBroken = false;
            if (fixingTile.breakMark != null) Destroy(fixingTile.breakMark);
        }
        else
        {
            DeleteServer(fixingTile);
        }

        fixingTile = null;

        if (!AnyBrokenServer()) brokeSound.Stop();
        PlaySound(repairSound);
    }

    private void DeleteServer(TilesBase tile)
    {
        if (tile.obj == "S1") tile.serv1.SetActive(false);
        else if (tile.obj == "S2") tile.serv2.SetActive(false);
        else if (tile.obj == "S3") tile.serv3.SetActive(false);

        // ёмкость упала — пользователи сверх неё не удерживаются
        res.Users = Mathf.Min(res.Users, res.MaxUsers);

        tile.gameObject.name = "EM" + tile.gameObject.name.Substring(2);
        tile.obj = "EM";
        tile.IsFree = true;
        tile.IsBroken = false;

        if (tile.breakMark != null) Destroy(tile.breakMark);
        scheduled.Remove(tile);
    }

    private void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
    }
}
