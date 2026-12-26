using UnityEngine;
using VContainer;

public class ExitView : MonoBehaviour
{
    private ExitService _exitService;

    [Inject]
    private void Construct(ExitService exitService)
    {
        _exitService = exitService;
    }
    public void Close()
    {
        _exitService.Exit();
    }
}
