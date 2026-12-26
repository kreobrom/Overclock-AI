using UnityEngine;

public class XPServices
{
    private readonly Resourses _resourses;

    public XPServices(Resourses resourses)
    {
        _resourses = resourses;
    }
    public int XP => _resourses.XP;

    public void AddXP(int amount)
    {
        _resourses.XP += amount;
    }

    public bool TrySpendXP(int amount)
    {
        if (_resourses.XP < amount)
        {
            return false;
        }

        _resourses.XP -= amount;
        return true;
    }

}
