using UnityEngine;

public class Pickup : MonoBehaviour
{
    public float rotateSpeed = 120f;

    void Update()
    {
        transform.Rotate(0f, rotateSpeed * Time.deltaTime, 0f);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            Debug.Log("¡Pez recogido!"); // Mensaje de prueba en la consola
            if (GameManager.instance != null)
            {
                GameManager.instance.AddFish();
            }

            Destroy(gameObject);
        }
    }
}
