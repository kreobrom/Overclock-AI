using UnityEngine;
using VContainer;

// Мост между мини-играми и экономикой
public class MinigameRewardLink : MonoBehaviour
{
    public MinigameHost host;

    private MoneyServices _moneyServices;
    private XPServices _XPServices;

    [Inject]
    private void Construct(MoneyServices moneyServices, XPServices xpServices)
    {
        _moneyServices = moneyServices;
        _XPServices = xpServices;
    }

    private void OnEnable()
    {
        if (host != null) host.RewardsClaimed += Apply;
    }

    private void OnDisable()
    {
        if (host != null) host.RewardsClaimed -= Apply;
    }

    private void Apply(int money, int experience)
    {
        _moneyServices.AddMoney(money);
        _XPServices.AddXP(experience);
    }
}