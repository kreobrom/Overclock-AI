using UnityEngine;
using TMPro;
using System.Collections.Generic;

public class Resourses : MonoBehaviour
{
    // переменные меняются в инспекторе и в игре, но не сохраняются при перезаходе

    [Header("Стартовые значения")]
    [Tooltip("Если задан, при запуске сцены значения ниже берутся из конфига")]
    public PlayerStatsConfig config;

    [Header("Данные по ИИ")]
    public string AIName;

    [Header("Пользователи")]
    public int Users = 0;
    public int MaxUsers = 0;

    [Header("Деньги и опыт")]
    public int Money = 0;
    public int XP = 0;

    [Header("Данные по серверам")]
    public int Server = 0;
    public int MaxServers = 0;
    public int GenLevel = 0;

    [Header("Долг и дни")]
    public int Debt = 40000;
    [Tooltip("Сколько игровых дней длится неделя")]
    public int DaysPerWeek = 7;
    [Tooltip("Сколько списывать в конце каждой недели, по порядку; после конца списка списывается последняя сумма")]
    public List<int> WeekPayments = new List<int>();
    public int Day = 1;
    public int Week = 1;

    [Header("Очки действий")]
    public int ActionPoints = 10;
    public int MaxActionPoints = 10;

    [Header("Интерфейс")]
    public TMPro.TMP_Text users; 
    public TMPro.TMP_Text aiName; 
    public TMPro.TMP_Text money; 
    public TMPro.TMP_Text servers; 
    public TMPro.TMP_Text debt;             
    public TMPro.TMP_Text day; 
    public TMPro.TMP_Text week;
    public TMPro.TMP_Text actionPoints;
    public TMPro.TMP_Text xp;
    public TMPro.TMP_Text trainingBonus; //  текст: "Бонус сегодня: ×N" + '/n' + "Бонус завтра: ×N"


    [Header("Конец игры")]
    public GameObject Win;
    public GameObject Lose;

    private void Awake()
    {
        ApplyConfig();
    }

    public void ApplyConfig()
    {
        if (config == null) return;

        Users = config.users;
        MaxUsers = config.maxUsers;
        Money = config.money;
        XP = config.xp;
        Debt = config.debt;
        DaysPerWeek = Mathf.Max(1, config.daysPerWeek);
        WeekPayments = config.weekPayments != null ? new List<int>(config.weekPayments) : new List<int>();
        ActionPoints = config.actionPoints;
        MaxActionPoints = config.maxActionPoints;
    }

    public bool SpendActionPoints(int amount)
    {
        if (ActionPoints < amount) return false;

        ActionPoints -= amount;
        if (ActionPoints <= 0) EndDay();
        return true;
    }

    public void EndDay()
    {
        Day += 1;
        ActionPoints = Mathf.Max(0, MaxActionPoints);
        if (Day > DaysPerWeek)
        {
            Day = 1;
            PayWeek();
            Week += 1;
        }
    }

    private void PayWeek()
    {
        if (Debt <= 0) return;
        int payment = CurrentWeekPayment();
        if (Money < payment)
        {
            if (Lose != null) Lose.SetActive(true);
            return;
        }
        Money -= payment;
        Debt -= payment;
        if (Debt <= 0 && Win != null) Win.SetActive(true);
    }

    public int CurrentWeekPayment()
    {
        if (WeekPayments == null || WeekPayments.Count == 0) return 0;

        int index = Week - 1;
        if (index < 0) index = 0;
        if (index >= WeekPayments.Count) index = WeekPayments.Count - 1;

        return WeekPayments[index];
    }
}
