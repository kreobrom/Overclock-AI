using UnityEngine;
using VContainer;
using VContainer.Unity;

public class GameLifeTimeScope: LifetimeScope
{
    [SerializeField] private Resourses _resourses;

    protected override void Configure(IContainerBuilder builder)
    {
        builder.RegisterComponent(_resourses);
        builder.Register<MoneyServices>(Lifetime.Singleton);
        builder.Register<XPServices>(Lifetime.Singleton);
    }
}
