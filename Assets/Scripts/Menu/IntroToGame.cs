using System.Xml.Serialization;
using UnityEngine;

public class IntroToGame : MonoBehaviour
{
    public ChangeScene ChangeScene;

    void Awake()
    {
        ChangeScene.Change();
    }
}
