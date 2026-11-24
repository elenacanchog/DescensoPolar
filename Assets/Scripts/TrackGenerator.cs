using System.Collections.Generic;
using UnityEngine;

public class TrackGenerator : MonoBehaviour
{
    [Header("Configuración de Pista")]
    public GameObject[] tilePrefabs;    // Moldes de pista (TramoBase)
    public Transform playerTransform;   // Referencia a la Foca

    [Header("Moldes de Obstáculos y Peces")]
    public GameObject obstaclePrefab;   // Aquí conectaremos el Prefab Obstaculo
    public GameObject fishPrefab;       // Aquí conectaremos el Prefab Pez

    [Header("Ajustes de Generación")]
    public float tileLength = 50f;
    public int numberOfTiles = 4;
    public float safeZone = 60f;

    private float spawnZ = 0f;
    private List<GameObject> activeTiles = new List<GameObject>();

    // Las 3 posiciones X (carriles) donde pueden aparecer cosas
    private float[] lanes = new float[] { -4f, 0f, 4f };

    void Start()
    {
        for (int i = 0; i < numberOfTiles; i++)
        {
            // En el primer tramo (i == 0) pasamos 'false' para que salga vacío
            // y la foca no aparezca encima de una roca nada más empezar
            SpawnTile(i > 0);
        }
    }

    void Update()
    {
        if (playerTransform.position.z - safeZone > (spawnZ - numberOfTiles * tileLength))
        {
            SpawnTile(true);
            DeleteTile();
        }
    }

    void SpawnTile(bool spawnItems)
    {
        int randomIndex = Random.Range(0, tilePrefabs.Length);
        GameObject newTile = Instantiate(tilePrefabs[randomIndex], Vector3.forward * spawnZ, Quaternion.identity);

        // Si toca poner elementos en este tramo, los generamos encima
        if (spawnItems)
        {
            SpawnItemsOnTile(newTile);
        }

        activeTiles.Add(newTile);
        spawnZ += tileLength;
    }

    void SpawnItemsOnTile(GameObject tile)
    {
        // Repartimos 3 filas de elementos a lo largo de los 50 metros del tramo
        float[] zPositions = new float[] { -15f, 0f, 15f };

        foreach (float zPos in zPositions)
        {
            // Elegimos un carril (0, 1 o 2) que quedará LIBRE de obstáculos en esta fila
            int safeLane = Random.Range(0, lanes.Length);

            for (int lane = 0; lane < lanes.Length; lane++)
            {
                if (lane == safeLane)
                {
                    // En el carril libre, hay un 70% de probabilidad de poner una fila de 3 peces
                    if (fishPrefab != null && Random.value < 0.7f)
                    {
                        for (int i = -1; i <= 1; i++)
                        {
                            GameObject fish = Instantiate(fishPrefab, tile.transform);
                            fish.transform.localPosition = new Vector3(lanes[lane], 1f, zPos + (i * 2.5f));
                        }
                    }
                }
                else
                {
                    // En los otros dos carriles, hay un 65% de probabilidad de poner un obstáculo
                    if (obstaclePrefab != null && Random.value < 0.65f)
                    {
                        GameObject obs = Instantiate(obstaclePrefab, tile.transform);
                        obs.transform.localPosition = new Vector3(lanes[lane], 1.25f, zPos);
                    }
                }
            }
        }
    }

    void DeleteTile()
    {
        Destroy(activeTiles[0]);
        activeTiles.RemoveAt(0);
    }
}