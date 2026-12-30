using UnityEngine;

// Låter alla barn (molnen) glida sakta med vinden och börja om på andra sidan
public class CloudDrift : MonoBehaviour
{
    public float windSpeed = 2f;
    public float startX = -900f;
    public float endX = 3500f;

    private void Update()
    {
        foreach (Transform cloud in transform)
        {
            Vector3 position = cloud.position;
            position.x = position.x + windSpeed * Time.deltaTime;

            if (position.x > endX)
            {
                position.x = startX;
            }

            cloud.position = position;
        }
    }
}
