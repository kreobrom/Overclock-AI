using UnityEngine;

public class SpawnBox : MonoBehaviour
{
    private static readonly System.Globalization.CultureInfo MoneyCulture =
    System.Globalization.CultureInfo.GetCultureInfo("de-DE");

    public int Cost;
    public int Value;

    [Header("Имя объекта")]
    public string s;
    public Resourses room;

    public TMPro.TMP_Text cost;
    public TMPro.TMP_Text value;

    public GameObject Buy;
    public GameObject NotEnough;
    public GameObject IsUnDoor;
    public GameObject panel;

    void Start()
    {
        cost.text = "Стоимость: " + Cost.ToString("N0", MoneyCulture) + " $";
        if (s[0]=='S') value.text = "Вместимость: " + Value + " пользователей";
        else value.text = "Вместимость: " + Value + " серверов";
    }
    public void Boxes()
    {
        if(room != null)
        {
            Door door = GameObject.Find("DR").GetComponent<Door>();
            CloseAll();

            if (!door.IsUnderDoor)
            {
                if (room.Money >= Cost)
                {
                    door.CreateObj(s);
                    Buy.SetActive(true);
                    room.Money -= Cost;
                }
                else NotEnough.SetActive(true);
            }
            else IsUnDoor.SetActive(true);

            panel.SetActive(true);
            Invoke("CloseAll", 5f);
        }


    }

    void CloseAll()
    {
        Buy.SetActive(false);
        NotEnough.SetActive(false);
        IsUnDoor.SetActive(false);
        panel.SetActive(false);
    }
}
