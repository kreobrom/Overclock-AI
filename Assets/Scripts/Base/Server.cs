using UnityEngine;

public class Server : MonoBehaviour
{

    public int users = 200;

    private void Awake()
    {
        Resourses res = GameObject.Find("BaseRoom").GetComponent<Resourses>();
        res.MaxUsers += users;
        res.Server++;
    }
}
