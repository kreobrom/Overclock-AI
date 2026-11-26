using UnityEngine;
using TMPro;

public class Computer : MonoBehaviour
{
    private static readonly System.Globalization.CultureInfo MoneyCulture =
    System.Globalization.CultureInfo.GetCultureInfo("de-DE");

    private Resourses res;


    private void Awake()
    {
        res = GameObject.Find("BaseRoom").GetComponent<Resourses>();
    }

    // обновление текстов рабочего стола; экономика (дни, недели, долг) живёт в Resourses
    private void Update()
    {
        res.users.text = res.Users + " / " + res.MaxUsers;
        res.servers.text = res.Server + " / " + res.MaxServers;
        //res.aiName.text = res.AIName;
        res.day.text = "День " + res.Day;
        res.week.text = "Неделя " + res.Week;
        res.debt.text = "Долг: " + res.Debt.ToString("N0", MoneyCulture) + " $\nВыплата: " + res.CurrentWeekPayment().ToString("N0", MoneyCulture) + " $";
        res.money.text = res.Money.ToString("N0", MoneyCulture) + " $";
        res.actionPoints.text = "Очки действий: " + res.ActionPoints + " / " + res.MaxActionPoints;
        res.xp.text = "Опыт: " + res.XP;
    }
}
