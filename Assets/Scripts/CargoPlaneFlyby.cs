using UnityEngine;

public class CargoPlaneFlyby : MonoBehaviour
{
    public float speed = 10.5f;
    public float lifetime = 6.5f;

    private float elapsed;

    void Update()
    {
        elapsed += Time.deltaTime;
        float bob = Mathf.Sin(elapsed * 3.2f) * 0.12f;
        transform.position += new Vector3(speed * Time.deltaTime, bob * Time.deltaTime, 0f);

        if (elapsed >= lifetime)
        {
            Destroy(gameObject);
        }
    }
}
