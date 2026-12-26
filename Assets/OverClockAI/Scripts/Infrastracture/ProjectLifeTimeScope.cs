using UnityEngine;
using VContainer;
using VContainer.Unity;
using ArchitectApp.Infrastracture;
public class ProjectLifeTimeScope : LifetimeScope
{
    protected override void Configure(IContainerBuilder builder)
    {
        builder.Register<SceneService>(Lifetime.Singleton);
        builder.Register<ExitService>(Lifetime.Singleton);
    }


    protected override void Awake()
    {
        base.Awake();
        DontDestroyOnLoad(this.gameObject);
    }
}
