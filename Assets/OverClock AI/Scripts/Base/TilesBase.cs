using UnityEngine;
using UnityEngine.InputSystem;

public class TilesBase : MonoBehaviour
{
    [Header("Имя")]
    public string obj;
    public string x;
    public string y;

    [Header("Переменные")]
    public bool IsFree = true;
    //public bool EditMode = false;

    [Header("Объекты на тайлах")]
    public GameObject comp;
    public GameObject gen;
    public GameObject door;
    public GameObject serv1;
    public GameObject serv2;
    public GameObject serv3;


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
        x = nam.Substring(3, 2);
        y = nam.Substring(6, 2);

        if(obj=="CM"){comp.SetActive(true); IsFree = false; }
        else if(obj=="GN"){ gen.SetActive(true); IsFree = false; }
        else if (obj=="DR"){ door.SetActive(true); IsFree = false; }
    }


    public void Hightlight()
    {
        
        string nam = gameObject.name;
        obj = nam.Substring(0, 2);
        x = nam.Substring(3, 2);
        y = nam.Substring(6, 2);

        if (obj == "CM") {highlightCOM.SetActive(true);}
        else if (obj == "GN") { highlightGEN.SetActive(true);}
        //else if (obj == "DR") { highlightDR.SetActive(true); }
        else if (obj[0] == 'S') { highlightSERV.SetActive(true); }
    }

    public void OffAll()
    {
        highlightCOM.SetActive(false);
        highlightGEN.SetActive(false);
        //highlightDR.SetActive(false);
        highlightSERV.SetActive(false);
        highlightFREE.SetActive(false);
    }
}
