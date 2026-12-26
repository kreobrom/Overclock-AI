using UnityEngine;
using UnityEngine.Video;
using UnityEngine.Events;

public class VideoOff : MonoBehaviour
{
    public VideoPlayer videoPlayer;
    public UnityEvent Event;

    private bool _invoked;

    private void OnEnable()
    {
        if (videoPlayer != null)
            videoPlayer.loopPointReached += OnVideoFinished;
    }

    private void OnDisable()
    {
        if (videoPlayer != null)
            videoPlayer.loopPointReached -= OnVideoFinished;
    }

    private void OnVideoFinished(VideoPlayer source)
    {
        if (_invoked) return;
        _invoked = true;
        Event.Invoke();
    }
}
