using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Events;
using JetBrains.Annotations;

public class RoomBase : MonoBehaviour
{
    public Camera Camera;
    public GameObject tile;
    public int freeTiles = 0;
    public int ServerTiles = 0;

    public bool EditMode = false;
    public bool GenMode = false;
    public string namObj = "S1";

    // пока открыта мини-игра починки — ввод по тайлам отключён
    public bool blockInput = false;

    private TilesBase highlightTile = null;

    private TilesBase doorTile = null;
    private TilesBase computerTile = null;
    public TilesBase generatorTile = null;

    private ServerRepair repair;

    public List<TilesBase> allTiles = new List<TilesBase>();

    public UnityEvent comp;

    public TMPro.TMP_Text AIname;
    public Resourses resources;

    public void SetName()
    {
        resources.AIName = AIname.text;
        resources.aiName.text = AIname.text;
        Debug.Log("Новое имя!" + AIname.text);
    }

    void Start()
    {
        repair = GetComponent<ServerRepair>();

        for (int i = 0; i < 6; i++)
        {
            for (int j = 0; j < 6; j++)
            {
                GameObject til = Instantiate(tile, transform.position, Quaternion.identity);
                //Ex: EM.00.00, S1.02.20, GN.23.14

                if (j == 4 && i == 0) til.name = "GN"; //генератор
                else if (j == 2 && i == 1) til.name = "CM"; //компьютер
                else if (j == 1 && i == 0) { til.name = "DR"; } //точка_двери
                else
                {

                    freeTiles++; til.name = "EM.";           //пустая клетка
                                                             //S1, S2, S3 - серверы

                    if (i < 10) til.name += "0" + i.ToString();
                    else til.name += i.ToString();

                    if (j < 10) til.name += ".0" + j.ToString();
                    else til.name += "." + j.ToString();

                }
                transform.position = new Vector3(transform.position.x+3f, transform.position.y, transform.position.z);

                TilesBase tb = til.GetComponent<TilesBase>();
                if (tb != null)
                {
                    allTiles.Add(tb);

                    if (til.name == "GN") generatorTile = tb;
                    else if (til.name == "DR") doorTile = tb;
                    else if (til.name == "CM") computerTile = tb;
                }
            }

            transform.position = new Vector3(transform.position.x-18f, transform.position.y, transform.position.z-3f);
        }
    }

    //Update is called once per frame
    void Update()
    {
        if (blockInput)
        {
            if (highlightTile != null) { highlightTile.OffAll(); highlightTile = null; }
            return;
        }

        Ray ray = Camera.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        TilesBase tile = null;
        if (Physics.Raycast(ray, out hit))
        {
            tile = hit.collider.GetComponentInParent<TilesBase>();
        }

        if (!EditMode && !GenMode)
        {
            if (tile != null)
            {
                if (tile != highlightTile)
                {
                    if (highlightTile != null) highlightTile.OffAll();
                    highlightTile = tile;
                    highlightTile.Hightlight();
                }
            }
            else
            {
                if (highlightTile != null)
                {
                    highlightTile.OffAll();
                    highlightTile = null;
                }
            }

            if (tile != null)
            {
                if (Input.GetMouseButtonDown(0) && tile.obj == "CM")
                {
                    comp.Invoke();
                }
                else if (Input.GetMouseButtonDown(0) && repair != null && tile.obj != null && tile.obj.StartsWith("S") && tile.IsBroken)
                {
                    repair.StartFix(tile);
                }
            }
        }
        if (GenMode)
        {
            if (tile != null && tile.obj != "GN") { tile = null; }
            if (tile == doorTile) { tile = null; }

            if (tile != highlightTile)
            {
                if (highlightTile != null) highlightTile.OffAll();
                highlightTile = tile;
                if (highlightTile != null) highlightTile.Hightlight();
            }

            if (Input.GetMouseButtonDown(0) && tile != null)
            {
                if (tile.obj == "GN")
                {
                    // постановка объекта стоит 1 очко действий
                    Resourses res = GetComponent<Resourses>();
                    if (res != null && !res.SpendActionPoints(1)) return;

                    GenMode = false;

                    // obj остаётся "GN" — клетка всегда считается генератором,
                    // выбранный уровень хранится только в namObj
                    tile.IsFree = false;
                    tile.OffAll();

                    tile.Hightlight();

                    string oldName = tile.gameObject.name;
                    string tail = oldName.Substring(2);
                    //tile.gameObject.name = namObj + tail;

                    Generators gens = GameObject.Find("GN").GetComponent<Generators>();

                    if (namObj == "G1") gens.InstallNewGen("G1");
                    else if (namObj == "G2") gens.InstallNewGen("G2");
                    else if (namObj == "G3") gens.InstallNewGen("G3");


                    ExitEdMod();
                }
            }
        }

        if (EditMode)
        {
            if (tile != null && !tile.IsFree) { tile = null; }
            if (tile == doorTile) { tile = null; }

            if (tile != highlightTile)
            {

                if (highlightTile != null) highlightTile.OffAll();
                highlightTile = tile;
                if (highlightTile != null) highlightTile.Hightlight();
            }

            if (Input.GetMouseButtonDown(0) && tile != null)
            {
                if (tile.obj == "EM")
                {
                    // постановка объекта стоит 1 очко действий
                    Resourses res = GetComponent<Resourses>();
                    if (res != null && !res.SpendActionPoints(1)) return;

                    EditMode = false;

                    tile.obj = namObj;
                    tile.IsFree = false;
                    tile.OffAll();

                    tile.Hightlight();

                    string oldName = tile.gameObject.name;
                    string tail = oldName.Substring(2);
                    tile.gameObject.name = namObj + tail;

                    int serverUsers = ServerRepair.ServerUsers(namObj);
                    if (namObj == "S1") { tile.serv1.SetActive(true); res.Server++; res.MaxUsers += serverUsers; }
                    else if (namObj == "S2") { tile.serv2.SetActive(true); res.Server++; res.MaxUsers += serverUsers; }
                    else if (namObj == "S3") { tile.serv3.SetActive(true); res.MaxUsers += serverUsers; }


                    ExitEdMod();
                }
            }
        }
    }

    public void EnterEdMod()
    {
        EditMode = true;

        if (highlightTile != null){ highlightTile.OffAll(); highlightTile = null; }
        if (doorTile != null) doorTile.Hightlight();

    }

    public void GenMod()
    {
        GenMode = true;

        if (highlightTile != null) { highlightTile.OffAll(); highlightTile = null; }
        if (doorTile != null) doorTile.Hightlight();
    }

    public void ExitEdMod()
    {
        EditMode = false;
        GenMode = false;

        if (doorTile != null) doorTile.OffAll();
        if (highlightTile != null){ highlightTile.OffAll(); highlightTile = null;}

        Door door = GameObject.Find("DR").GetComponent<Door>();
        door.Box.SetActive(false);
        door.galochka.SetActive(false);
    }
}
