using System.Collections.Generic;
using UnityEngine;

public class TrackGenerator : MonoBehaviour
{
    [Header("Moldes (Prefabs)")]
    public GameObject trackPrefab;
    public GameObject[] obstaclePrefabs;   // Lista de obstáculos
    public GameObject[] fishPrefabs;       // Lista de peces

    [Header("Referencias y Configuración")]
    public Transform playerTransform;
    public float trackLength = 40f;
    public int initialTracks = 5;

    private float spawnZ = 0f;
    private int trackIndex = 0;
    private List<GameObject> activeTracks = new List<GameObject>();
    private float[] lanes = new float[] { -3.5f, 0f, 3.5f };

    void Start()
    {
        BuildInitialTracks();
    }

    public void ApplyGameSettings()
    {
        for (int i = 0; i < activeTracks.Count; i++)
        {
            if (activeTracks[i] != null) Destroy(activeTracks[i]);
        }
        activeTracks.Clear();
        BuildInitialTracks();
    }

    void BuildInitialTracks()
    {
        int backTracks = 4;
        trackIndex = 0;
        spawnZ = -trackLength * backTracks;
        for (int i = 0; i < initialTracks + backTracks; i++)
        {
            SpawnTrack(i >= backTracks + 1);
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
        // Alternamos 2 mm de altura entre tramos pares e impares para evitar el parpadeo en las uniones
        float antiZFightY = (trackIndex % 2 == 0) ? 0f : 0.002f;
        trackIndex++;

        GameObject newTrack = Instantiate(trackPrefab, new Vector3(0f, antiZFightY, spawnZ), Quaternion.identity);
        activeTracks.Add(newTrack);

        if (spawnObjects)
        {
            PopulateTrack(newTrack);
        }

        spawnZ += trackLength;
    }

    void PopulateTrack(GameObject track)
    {
        float obstacleProbability = GameSettings.GetActiveObstacleProbability();
        bool fishEnabled = GameSettings.GetActiveFishEnabled();
        List<GameObject> allowedObstacles = GetAllowedObstacles();

        float[] rowOffsets = new float[] { 10f, 28f };

        foreach (float offsetZ in rowOffsets)
        {
            float rowZ = spawnZ + offsetZ;
            int safeLaneIndex = Random.Range(0, lanes.Length);

            for (int i = 0; i < lanes.Length; i++)
            {
                if (i == safeLaneIndex)
                {
                    if (fishEnabled && fishPrefabs != null && fishPrefabs.Length > 0)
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
                    if (allowedObstacles.Count > 0 && Random.value < obstacleProbability)
                    {
                        GameObject chosenObstacle = allowedObstacles[Random.Range(0, allowedObstacles.Count)];
                        Vector3 obsPos = new Vector3(lanes[i], 0f, rowZ);
                        GameObject obs = Instantiate(chosenObstacle, obsPos, Quaternion.identity);
                        obs.transform.SetParent(track.transform);
                    }
                }
            }
        }
    }

    List<GameObject> GetAllowedObstacles()
    {
        List<GameObject> list = new List<GameObject>();
        if (obstaclePrefabs == null) return list;

        for (int i = 0; i < obstaclePrefabs.Length; i++)
        {
            if (GameSettings.IsObstaclePrefabAllowed(obstaclePrefabs[i]))
            {
                list.Add(obstaclePrefabs[i]);
            }
        }

        if (list.Count == 0)
        {
            for (int i = 0; i < obstaclePrefabs.Length; i++)
            {
                if (obstaclePrefabs[i] != null) list.Add(obstaclePrefabs[i]);
            }
        }
        return list;
    }

    void DeleteOldTrack()
    {
        Destroy(activeTracks[0]);
        activeTracks.RemoveAt(0);
    }
}