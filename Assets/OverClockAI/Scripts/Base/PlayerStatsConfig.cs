using System.Collections.Generic;
using UnityEngine;

// стартовые значения игрока: Resourses берёт их при запуске сцены.
[CreateAssetMenu(fileName = "PlayerStats", menuName = "Overclock/Стартовые статы игрока")]
public class PlayerStatsConfig : ScriptableObject
{
    [Header("Пользователи")]
    public int users = 0;
    public int maxUsers = 100;

    [Header("Деньги и опыт")]
    public int money = 0;
    public int xp = 0;

    [Header("Долг и дни")]
    public int debt = 40000;
    [Tooltip("Сколько игровых дней длится неделя")]
    public int daysPerWeek = 7;
    [Tooltip("Сколько списывать в конце каждой недели, по порядку; после конца списка берётся последняя сумма")]
    public List<int> weekPayments = new List<int>();

    [Header("Очки действий")]
    public int actionPoints = 10;
    public int maxActionPoints = 10;
}
