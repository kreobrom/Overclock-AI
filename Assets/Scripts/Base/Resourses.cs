using UnityEngine;
using TMPro;

public class Resourses : MonoBehaviour
{
    // переменные меняются в инспекторе и в игре, но не сохраняются при перезаходе

    [Header("Данные по ИИ")]
    public string AIName;

    [Header("Пользователи")]
    public int Users = 100;
    public int MaxUsers = 100;

    [Header("Деньги и опыт")]
    public int Money = 0;
    public int XP = 0;

    [Header("Данные по серверам")]
    public int Server = 0;
    public int MaxServers = 0;
    public int GenLevel = 0;

    [Header("Долг и дни")]
    public int Debt = 40000;
    public int WeekPayment = 1;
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
    }

    public TMPro.TMP_Text actionPoints;

    public TMPro.TMP_Text xp;
}
