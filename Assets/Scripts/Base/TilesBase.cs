using UnityEngine;
using UnityEngine.InputSystem;

public class TilesBase : MonoBehaviour
{
    [Header("Тип")]
    public string obj;
    public string x;
    public string y;

    [Header("Занятость")]
    public bool IsFree = true;
    //public bool EditMode = false;

    [Header("Объекты на тайле")]
    public GameObject comp;
    public GameObject gen;
    public GameObject door;
    public GameObject serv1;
    public GameObject serv2;
    public GameObject serv3;

    [Header("Поломка")]
    public bool IsBroken = false;
    public GameObject breakMark;


    [Header("Edit mode")]
    public GameObject highlightFREE;
    public GameObject highlightCOM;
    public GameObject highlightSERV;
    public GameObject highlightGEN;
    public GameObject highlightDR;
   

    void Awake()
    {
        Invoke("GiveName", 0.4f);
    }

    // Update is called once per frame
    void Update()
    {

    }

    void GiveName()
    {
        string nam = gameObject.name;
        obj = nam.Substring(0, 2);

        if(obj=="CM"){comp.SetActive(true); IsFree = false; }
        else if(obj=="GN"){ gen.SetActive(true); IsFree = false; }
        else if (obj=="DR"){ door.SetActive(true); IsFree = false; }
    }


    public void Hightlight()
    {
        // имя тайла (obj) заполняется GiveName() с задержкой 0.4с — до этого подсвечивать нечего
        if (string.IsNullOrEmpty(obj)) return;
        
        string nam = gameObject.name;
        if (nam != null)
        {
            if (obj[0] == 'C') { highlightCOM.SetActive(true); }
            else if (obj[0] == 'G') { highlightGEN.SetActive(true); }
            else if (obj[0] == 'D') { highlightDR.SetActive(true); }
            else if (obj[0] == 'S') { highlightSERV.SetActive(true); }
            else if (obj[0] == 'E') { highlightFREE.SetActive(true); }
        }
    }

    public void OffAll()
    {
        highlightCOM.SetActive(false);
        highlightGEN.SetActive(false);
        highlightDR.SetActive(false);
        highlightSERV.SetActive(false);
        highlightFREE.SetActive(false);
    }
}
