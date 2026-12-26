using UnityEngine;

public class StopMusic : MonoBehaviour
{
    public AudioSource music;

    private void OnEnable()
    {
        if (music != null) music.Stop();
    }
}