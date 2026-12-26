using UnityEngine;
using UnityEngine.UI;
using VContainer;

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

    private Button button;

    private MoneyServices _moneyServices;

    [Inject]
    private void Construct(MoneyServices moneyServices)
    {
        _moneyServices = moneyServices;
    }

    private void OnEnable()
    {
        RefreshAvailability();
    }

    private void Update()
    {
        RefreshAvailability();
    }

    public void RefreshAvailability()
    {
        if (button == null) button = GetComponent<Button>();
        if (button == null || room == null || string.IsNullOrEmpty(s) || s[0] != 'S') return;

        button.interactable = room.Server < room.MaxServers;
    }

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
            if (!string.IsNullOrEmpty(s) && s[0] == 'S' && room.Server >= room.MaxServers) return;

            Door door = GameObject.Find("DR").GetComponent<Door>();
            CloseAll();

            if (!door.IsUnderDoor)
            {
                if (_moneyServices.TrySpendMoney(Cost))
                {
                    door.CreateObj(s);
                    Buy.SetActive(true);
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
