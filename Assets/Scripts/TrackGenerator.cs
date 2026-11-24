using System.Collections.Generic;
using UnityEngine;

public class TrackGenerator : MonoBehaviour
{
    [Header("Configuración de Pista")]
    public GameObject[] tilePrefabs;   // Lista de moldes (Prefabs) de tramos disponibles
    public Transform playerTransform;  // Referencia a la Foca para saber por dónde va

    [Header("Ajustes de Generación")]
    public float tileLength = 50f;     // Largo exacto de cada tramo (nuestro suelo mide 50 en Z)
    public int numberOfTiles = 4;      // Cuántos tramos existen a la vez en pantalla
    public float safeZone = 60f;       // Distancia de margen antes de borrar un tramo viejo

    private float spawnZ = 0f;         // Posición Z donde se colocará el siguiente tramo
    private List<GameObject> activeTiles = new List<GameObject>(); // Lista de tramos activos

    void Start()
    {
        // Al empezar la partida, creamos los primeros 4 tramos seguidos
        for (int i = 0; i < numberOfTiles; i++)
        {
            SpawnTile();
        }
    }

    void Update()
    {
        // Comprobamos si la foca ya ha avanzado lo suficiente como para necesitar un tramo nuevo
        // y borrar el más antiguo que quedó detrás de la cámara
        if (playerTransform.position.z - safeZone > (spawnZ - numberOfTiles * tileLength))
        {
            SpawnTile();
            DeleteTile();
        }
    }

    // Crea un tramo nuevo al final de la pista
    void SpawnTile()
    {
        // Elegimos un molde al azar de nuestra lista (ahora solo tenemos 1, luego pondremos varios)
        int randomIndex = Random.Range(0, tilePrefabs.Length);

        // Instantiate fabrica una copia del Prefab en la posición (0, 0, spawnZ) sin rotarlo
        GameObject newTile = Instantiate(tilePrefabs[randomIndex], Vector3.forward * spawnZ, Quaternion.identity);

        // Lo apuntamos en nuestra lista de tramos activos
        activeTiles.Add(newTile);

        // Adelantamos el punto de creación 50 metros para el próximo tramo
        spawnZ += tileLength;
    }

    // Borra el tramo más antiguo (el primero de la lista) para no gastar memoria
    void DeleteTile()
    {
        Destroy(activeTiles[0]);
        activeTiles.RemoveAt(0);
    }
}