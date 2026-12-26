using UnityEngine;
using ArchitectApp.Infrastracture;
public class MoneyServices
{
    private readonly Resourses _resourses;

    public MoneyServices(Resourses resourses)
    {
        _resourses = resourses;
    }

    public int Money => _resourses.Money;

    public void AddMoney(int amount)
    {
        _resourses.Money += amount;
    }
    public bool TrySpendMoney(int amount)
    {
        if (_resourses.Money < amount)
        {
            return false;
        }

        _resourses.Money -= amount;
        return true;
    }
}
