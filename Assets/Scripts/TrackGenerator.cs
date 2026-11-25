using System.Collections.Generic;
using UnityEngine;

public class TrackGenerator : MonoBehaviour
{
    [Header("Moldes (Prefabs)")]
    public GameObject trackPrefab;
    public GameObject[] obstaclePrefabs;   // Lista de obstáculos (Roca, Pino, Tronco)
    public GameObject[] fishPrefabs;       // Lista de peces (Pez, Pez2, Pez3)

    [Header("Referencias y Configuración")]
    public Transform playerTransform;
    public float trackLength = 40f;
    public int initialTracks = 5;

    private float spawnZ = 0f;
    private List<GameObject> activeTracks = new List<GameObject>();
    private float[] lanes = new float[] { -3.5f, 0f, 3.5f };

    void Start()
    {
        for (int i = 0; i < initialTracks; i++)
        {
            // Solo el primer tramo (40 m) sale limpio para dar margen al arrancar
            SpawnTrack(i >= 1);
        }
    }

    void Update()
    {
        if (playerTransform == null) return;

        if (playerTransform.position.z - 50f > spawnZ - (initialTracks * trackLength))
        {
            SpawnTrack(true);
            DeleteOldTrack();
        }
    }

    void SpawnTrack(bool spawnObjects)
    {
        GameObject newTrack = Instantiate(trackPrefab, Vector3.forward * spawnZ, Quaternion.identity);
        activeTracks.Add(newTrack);

        if (spawnObjects)
        {
            PopulateTrack(newTrack);
        }

        spawnZ += trackLength;
    }

    void PopulateTrack(GameObject track)
    {
        // Generamos 2 filas de elementos dentro de cada tramo de 40 metros
        float[] rowOffsets = new float[] { 10f, 28f };

        foreach (float offsetZ in rowOffsets)
        {
            float rowZ = spawnZ + offsetZ;

            // Elegimos un carril seguro donde nunca habrá obstáculos (ahí pondremos peces)
            int safeLaneIndex = Random.Range(0, lanes.Length);

            for (int i = 0; i < lanes.Length; i++)
            {
                if (i == safeLaneIndex)
                {
                    // En el carril libre colocamos una fila de 3 peces de una especie elegida al azar
                    if (fishPrefabs != null && fishPrefabs.Length > 0)
                    {
                        GameObject chosenFish = fishPrefabs[Random.Range(0, fishPrefabs.Length)];
                        for (int f = 0; f < 3; f++)
                        {
                            Vector3 fishPos = new Vector3(lanes[i], 0.8f, rowZ + (f * 2.2f));
                            GameObject fish = Instantiate(chosenFish, fishPos, Quaternion.identity);
                            fish.transform.SetParent(track.transform);
                        }
                    }
                }
                else
                {
                    // En los otros dos carriles, 70% de probabilidad de poner un obstáculo al azar
                    if (obstaclePrefabs != null && obstaclePrefabs.Length > 0 && Random.value < 0.7f)
                    {
                        GameObject chosenObstacle = obstaclePrefabs[Random.Range(0, obstaclePrefabs.Length)];
                        Vector3 obsPos = new Vector3(lanes[i], 0f, rowZ);
                        GameObject obs = Instantiate(chosenObstacle, obsPos, Quaternion.identity);
                        obs.transform.SetParent(track.transform);
                    }
                }
            }
        }
    }

    void DeleteOldTrack()
    {
        Destroy(activeTracks[0]);
        activeTracks.RemoveAt(0);
    }
}