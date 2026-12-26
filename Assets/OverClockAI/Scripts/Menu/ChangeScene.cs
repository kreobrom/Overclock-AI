using ArchitectApp.Infrastracture;
using UnityEngine;
using UnityEngine.SceneManagement;
using VContainer;


public class ChangeScene : MonoBehaviour
{
    [SerializeField] private SceneId _targetScene;

    private SceneService _sceneService;

    [Inject]
    private void  Construct(SceneService sceneService)
    {
        _sceneService = sceneService;
    }

    public void Change()
    {
        _sceneService.LoadAsync(_targetScene);
    }
}
