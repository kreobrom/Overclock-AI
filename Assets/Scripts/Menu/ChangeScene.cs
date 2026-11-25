using UnityEngine;
using UnityEngine.SceneManagement;


public class ChangeScene : MonoBehaviour
{
    public string SceneName;


    public void Change()
    {
        SceneManager.LoadScene(SceneName);
    }
}
