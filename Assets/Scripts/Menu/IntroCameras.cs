using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;
using System.Collections;

public class IntroCameras : MonoBehaviour
{
    public GameObject next;

    [Header("Настройки интро")]
    public float startDelay = 5f; 
    public float moveDuration = 3f;
    public float moveDistance = -1f; 

    void Awake()
    {
        StartCoroutine(MoveSequence());
    }

    IEnumerator MoveSequence()
    {
        yield return new WaitForSeconds(startDelay);

        Vector3 startPos = transform.position;
        Vector3 endPos = startPos - new Vector3(0, 0, moveDistance);
        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime / moveDuration;
            transform.position = Vector3.Lerp(startPos, endPos, t);
            yield return null;
        }
        transform.position = endPos;


        //yield return new WaitForSeconds(1f); 
        if (next != null) next.SetActive(true);
        gameObject.SetActive(false);
    }
}
