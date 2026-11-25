using UnityEngine;
using TMPro;
using System.Xml.XPath;



public class Computer : MonoBehaviour
{
    private static readonly System.Globalization.CultureInfo MoneyCulture =
    System.Globalization.CultureInfo.GetCultureInfo("de-DE");

    private Resourses res;


    private void Awake()
    {
        res = GameObject.Find("BaseRoom").GetComponent<Resourses>();
    }

    // Update is called once per frame
    void Update()
    {
        if (res.Day >= 8)
        {
            res.Week++;
            res.Day = 1;

            if (res.Money >= res.WeekPayment)
            {
                res.Money -= res.WeekPayment;
                res.Debt -= res.WeekPayment;
            }
            else res.Lose.SetActive(true);
        }
        if(res.Debt<=0) res.Win.SetActive(true);

        res.users.text = res.Users + " / " + res.MaxUsers;
        res.servers.text = res.Server + " / " + res.MaxServers;
        //res.aiName.text = res.AIName;
        res.day.text = "День " + res.Day;
        res.week.text = "Неделя " + res.Week;
        res.debt.text = "Долг: " + res.Debt.ToString("N0", MoneyCulture) + " $\nНедельная выплата: " + res.WeekPayment.ToString("N0", MoneyCulture) + " $";
        res.money.text = res.Money.ToString("N0", MoneyCulture) + " $";
        res.actionPoints.text = "Очки действий: " + res.ActionPoints + " / " + res.MaxActionPoints;
        res.xp.text = "Опыт: " + res.XP;
    }
}
