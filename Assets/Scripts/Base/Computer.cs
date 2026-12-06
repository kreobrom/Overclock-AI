using UnityEngine;
using TMPro;

public class Computer : MonoBehaviour
{
    private static readonly System.Globalization.CultureInfo MoneyCulture =
    System.Globalization.CultureInfo.GetCultureInfo("de-DE");

    private Resourses res;
    private MinigameHost host;


    private void Awake()
    {
        res = GameObject.Find("BaseRoom").GetComponent<Resourses>();
        host = FindFirstObjectByType<MinigameHost>();
    }

    // обновление текстов рабочего стола
    private void Update()
    {
        res.users.text = res.Users + " / " + res.MaxUsers;
        res.servers.text = res.Server + " / " + res.MaxServers;
        res.day.text = "День " + res.Day;
        res.week.text = "Неделя " + res.Week;
        res.debt.text = "Долг: " + res.Debt.ToString("N0", MoneyCulture) + " $\nВыплата: " + res.CurrentWeekPayment().ToString("N0", MoneyCulture) + " $";
        res.money.text = res.Money.ToString("N0", MoneyCulture) + " $";
        res.actionPoints.text = "Очки действий: " + res.ActionPoints + " / " + res.MaxActionPoints;
        res.xp.text = "Опыт: " + res.XP;

        // бонус тренировок к деньгам заказов: действует сегодня / вступит в силу завтра
        if (res.trainingBonus != null)
        {
            float today = host != null ? host.CurrentBonus : 0f;
            float tomorrow = host != null ? host.NextDayBonus : 0f;
            res.trainingBonus.text = "Бонус сегодня: ×" + (1f + today).ToString("0.##") + "\nБонус завтра: ×" + (1f + tomorrow).ToString("0.##");
        }
    }
}
