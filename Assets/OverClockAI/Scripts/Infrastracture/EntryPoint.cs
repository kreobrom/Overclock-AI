using ArchitectApp.Infrastracture;
using UnityEngine;
using VContainer;
public class EntryPoint : MonoBehaviour
{
    private SceneService _sceneService;
    [Inject]
    private void Construct(SceneService sceneService)
    {
        _sceneService = sceneService;
    }

    private void Start()
    {
        _sceneService.LoadAsync(SceneId.Menu);
    }
}
