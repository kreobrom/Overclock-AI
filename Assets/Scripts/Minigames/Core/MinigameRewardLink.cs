using UnityEngine;

// Мост между фреймворком мини-игр и экономикой базы.
// Обе ссылки назначаются в инспекторе: фреймворк про экономику ничего не знает,
// а ядро не правится. Без этого компонента (тестовые сцены игр) награда просто не начисляется.
public class MinigameRewardLink : MonoBehaviour
{
  public MinigameHost host;
  public Resourses resourses;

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
    if (resourses == null) return;

    resourses.Money += money;
    resourses.XP += experience;
  }
}
