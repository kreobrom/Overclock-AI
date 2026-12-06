using UnityEngine;
using UnityEngine.Video;
using UnityEngine.Events;

public class VideoOff : MonoBehaviour
{
    public VideoPlayer videoPlayer;
    public UnityEvent Event;

    void Update()
    {
        if (videoPlayer.frame >= (long)(videoPlayer.frameCount - 1))
        {
            Event.Invoke();
        }
    }
}
