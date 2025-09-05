using UnityEngine;

public class SimpleEnemyTest : MonoBehaviour
{
    private void Start()
    {
        Debug.Log(" Enemy");
    }

    private void Update()
    {
        if (Time.frameCount % 60 == 0)
        {
            Debug.Log("Update확인용");
            transform.Translate(Vector3.right * Time.deltaTime);
        }
    }
}