using UnityEngine;
using TMPro;
using System.Collections.Generic;

public class Resourses : MonoBehaviour
{
    // переменные меняются в инспекторе и в игре, но не сохраняются при перезаходе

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

    [Header("ИИ")]
    public bool IsText = false;
    public bool IsPicture = false;
    public bool IsVideo = false;

    [Header("Интерфейс")]
    public TMPro.TMP_Text users; //  текст: users + ' / ' + MaxUsers
    public TMPro.TMP_Text aiName; // текст: AiName
    public TMPro.TMP_Text money; //текст: Money
    public TMPro.TMP_Text servers; //текст: server/maxserver
    public TMPro.TMP_Text debt; //текст: "Долг: " + Debt + "$" + '/n'
                                   //     "Выплата: " + DayPayment + "$"
    public TMPro.TMP_Text day; //текст: "День " + day;
    public TMPro.TMP_Text week;


    [Header("Конец игры")]
    public GameObject Win;
    public GameObject Lose;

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

        // неделя кончилась — платёж по долгу и следующая неделя
        if (Day > DaysPerWeek)
        {
            Day = 1;
            PayWeek();
            Week += 1;
        }
    }

    // списание долга в конце недели; платёж берётся из WeekPayments по номеру недели
    private void PayWeek()
    {
        if (Debt <= 0) return; // всё выплачено — дальше ничего не списываем

        int payment = CurrentWeekPayment();

        if (Money < payment)
        {
            if (Lose != null) Lose.SetActive(true);
            return;
        }

        Money -= payment;
        Debt -= payment;

        // долг погашен — победа в конце недели
        if (Debt <= 0 && Win != null) Win.SetActive(true);
    }

    // платёж текущей недели; после конца списка — последняя сумма
    public int CurrentWeekPayment()
    {
        if (WeekPayments == null || WeekPayments.Count == 0) return 0;

        int index = Week - 1;
        if (index < 0) index = 0;
        if (index >= WeekPayments.Count) index = WeekPayments.Count - 1;

        return WeekPayments[index];
    }

    public TMPro.TMP_Text actionPoints;

    public TMPro.TMP_Text xp;
}
