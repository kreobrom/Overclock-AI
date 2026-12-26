using UnityEngine;

// Мост между мини-играми и экономикой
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
