using UnityEngine;

public class Generators : MonoBehaviour
{

    public GameObject gen1;
    public int SerSize1;

    public GameObject gen2;
    public int SerSize2;

    public GameObject gen3;
    public int SerSize3;

    private Resourses res;
    void Awake()
    {
        res = GameObject.Find("BaseRoom").GetComponent<Resourses>();
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void InstallNewGen(string gen)
    {
        OffAll();
        if (gen == "G1"){ gen1.SetActive(true); res.MaxServers = SerSize1; }
        else if (gen == "G2") { gen2.SetActive(true); res.MaxServers = SerSize2; }
        if (gen == "G3") { gen3.SetActive(true); res.MaxServers = SerSize3; }
    }

    void OffAll()
    {
        gen1.SetActive(false);
        gen2.SetActive(false);
        gen3.SetActive(false);
    }
}
