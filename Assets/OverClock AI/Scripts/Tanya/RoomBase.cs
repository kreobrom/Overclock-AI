using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class RoomBase : MonoBehaviour
{
    public Camera Camera;
    public GameObject tile;
    public int freeTiles = 0;
    public int ServerTiles = 0;

    //public bool EditMode = false;
    private TilesBase highlightTile = null;

    public List<TilesBase> allTiles = new List<TilesBase>();

    void Start()
    {
        for (int i = 0; i < 6; i++)
        {
            for (int j = 0; j < 6; j++)
            {
                GameObject til = Instantiate(tile, transform.position, Quaternion.identity);
                //Ex: EM.00.00, S1.02.20, GN.23.14

                if (j == 4 && i == 0) til.name = "GN."; //генератор
                else if (j == 2 && i == 1) til.name = "CM."; //компуктер
                else if (j == 0 && i == 1) til.name = "DR."; //дверь_вход
                else { freeTiles++; til.name = "EM."; } //пустая клетка
                                                        //S1, S2, S3 - сервера

                if (i < 10) til.name += "0" + i.ToString();
                else til.name += i.ToString();

                if (j < 10) til.name += ".0" + j.ToString();
                else til.name += "." + j.ToString();


                transform.position = new Vector3(transform.position.x + 3f, transform.position.y, transform.position.z);

                TilesBase tb = til.GetComponent<TilesBase>();
                if (tb != null) allTiles.Add(tb);
            }

            transform.position = new Vector3(transform.position.x - 18f, transform.position.y, transform.position.z - 3f);
        }
    }

    // Update is called once per frame
    void Update()
    {
        Ray ray = Camera.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit))
        {
            TilesBase tile = hit.collider.GetComponent<TilesBase>();
            if (tile != null)
            {
                if (tile != highlightTile)
                {
                    if (highlightTile != null) highlightTile.OffAll();
                    highlightTile = tile;
                    if (highlightTile != null) highlightTile.Hightlight();
                }
            }

        }



    }


}
