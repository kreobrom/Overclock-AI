using UnityEngine;
using TMPro;

public class Door : MonoBehaviour
{
    public GameObject Box;
    public AudioSource NewPackage;

    public bool IsUnderDoor = false;

    public TMPro.TMP_Text newPackage;
    public GameObject galochka;

    private string s;

 

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (IsUnderDoor)
        {
            GameObject cam = GameObject.Find("Main Camera");
            Camera Camera = cam.GetComponent<Camera>();

            Ray ray = Camera.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;

            if (Input.GetMouseButtonDown(0))
            {
                if (Physics.Raycast(ray, out hit))
                {
                    TilesBase tb = hit.collider.GetComponentInParent<TilesBase>();
                    if (tb != null && tb.obj == "DR")
                    {
                        Debug.Log("взят объект: " + newPackage.text);
                        IsUnderDoor = false;
                        GameObject bas = GameObject.Find("BaseRoom");
                        RoomBase room = bas.GetComponent<RoomBase>();
                        room.namObj = s;
                        if (room != null)
                        {
                            if (s[0] == 'S') room.EnterEdMod();
                            else room.GenMod();

                            // при выборе коробки с генератором подсвечиваем клетку GN (HightlightGEN)
                            if (room.generatorTile != null) room.generatorTile.Hightlight();
                        }
                    }
                }
            }
        }
    }

    public void CreateObj(string nam) //S1, S2, S3, G1, G2, G3
    {
        s = nam;
        galochka.SetActive(true);
        Box.SetActive(true);
        IsUnderDoor = true;

        if (newPackage != null)
        {
            if (nam == "S1") { newPackage.text = "Сервер 1 уровня"; }
            if (nam == "S2") { newPackage.text = "Сервер 2 уровня"; }
            if (nam == "S3") { newPackage.text = "Сервер 3 уровня"; }

            if (nam == "G1") { newPackage.text = "Генератор 1 уровня"; }
            if (nam == "G2") { newPackage.text = "Генератор 2 уровня"; }
            if (nam == "G3") { newPackage.text = "Генератор 3 уровня"; }
        }
    }
}
