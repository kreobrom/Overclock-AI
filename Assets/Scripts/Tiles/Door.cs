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
    private bool gen;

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
                        Debug.Log("\u0432\u0437\u044F\u0442 \u043E\u0431\u044A\u0435\u043A\u0442: " + newPackage.text);
                        IsUnderDoor = false;
                        GameObject bas = GameObject.Find("BaseRoom");
                        RoomBase room = bas.GetComponent<RoomBase>();
                        room.namObj = s;
                        if (room != null)
                        {
                            if (!gen) room.EnterEdMod();
                            else room.GenMod();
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
            if (nam == "S1") { newPackage.text = "\u0421\u0435\u0440\u0432\u0435\u0440 1 \u0443\u0440\u043E\u0432\u043D\u044F"; gen = false;  }
            if (nam == "S2") { newPackage.text = "\u0421\u0435\u0440\u0432\u0435\u0440 2 \u0443\u0440\u043E\u0432\u043D\u044F"; gen = false; }
            if (nam == "S3") { newPackage.text = "\u0421\u0435\u0440\u0432\u0435\u0440 3 \u0443\u0440\u043E\u0432\u043D\u044F"; gen = false; }

            if (nam == "G1") { newPackage.text = "\u0413\u0435\u043D\u0435\u0440\u0430\u0442\u043E\u0440 1 \u0443\u0440\u043E\u0432\u043D\u044F"; gen = true;  }
            if (nam == "G2") { newPackage.text = "\u0413\u0435\u043D\u0435\u0440\u0430\u0442\u043E\u0440 2 \u0443\u0440\u043E\u0432\u043D\u044F"; gen = true; }
            if (nam == "G3") { newPackage.text = "\u0413\u0435\u043D\u0435\u0440\u0430\u0442\u043E\u0440 3 \u0443\u0440\u043E\u0432\u043D\u044F"; gen = true; }
        }
    }
}
