using System.Collections.Generic;
using UnityEngine;
using System.Linq;

public class RoadGenerator : MonoBehaviour
{
    public Transform carTransform;
    public Biome[] biomes;
    public int maxRoadPieces = 10;
    public float spawnDistance = 50f;
    public float spawnFrequency = 0.05f;

    public float biomeSwitchChance = 0.1f;
    public int backtrackLimit = 10;

    private Dictionary<BiomeEnum, Biome> biomeDictionary;
    private List<GameObject> spawnedRoadPieces = new List<GameObject>();
    private int backtrackCount = 0;
    private bool isBacktracking = false;

    public string currentBiomeName;

    void Start()
    {
        carTransform = GameManager.Instance.SelectedCar.transform;
        InitializeBiomes();
        SpawnInitialRoad();
        InvokeRepeating("TryToGenerateNewRoad", spawnFrequency, spawnFrequency);
    }

    private void InitializeBiomes()
    {
        biomeDictionary = biomes.ToDictionary(b => b.biomeType, b => b);
    }

    public void TryToGenerateNewRoad()
    {
        if (carTransform != null && spawnedRoadPieces.Count > 0 && !isBacktracking)
        {
            GameObject lastRoadPiece = spawnedRoadPieces[spawnedRoadPieces.Count - 1];
            Transform lastRoadEndPoint = lastRoadPiece.transform.Find("EndPoint"); 
            float distanceToLast = Vector3.Distance(carTransform.position, lastRoadEndPoint.position);

            GameObject firstRoadPiece = spawnedRoadPieces[0];
            Transform firstRoadStartPoint = firstRoadPiece.transform.Find("Cube");
            float distanceToFirst = Vector3.Distance(carTransform.position, firstRoadStartPoint.position);

            if (distanceToLast < spawnDistance && spawnedRoadPieces.Count < maxRoadPieces)
            {
                SpawnRoadPiece();
            }
            else if (distanceToLast < spawnDistance && distanceToLast < distanceToFirst)
            {
                spawnedRoadPieces.RemoveAt(0);
                Destroy(firstRoadPiece);
                SpawnRoadPiece();
            }

            while (spawnedRoadPieces.Count > 0)
            {
                GameObject roadPiece = spawnedRoadPieces[0];
                Transform roadStartPoint = roadPiece.transform.Find("Cube");

                if (Vector3.Distance(carTransform.position, roadStartPoint.position) > spawnDistance)
                {
                    spawnedRoadPieces.RemoveAt(0);
                    Destroy(roadPiece);
                }
                else
                {
                    break;
                }
            }
        }
    }

    private void SpawnInitialRoad()
    {
        SpawnThisRoadPiece(biomes[0].roadPieces[0]);
        for (int i = 0; i < 2; i++) SpawnRoadPiece();
    }

    private void SpawnRoadPiece()
    {
        if (spawnedRoadPieces.Count == 0) return;

        GameObject lastRoadPiece = spawnedRoadPieces.Last();
        BiomeEnum lastBiome = lastRoadPiece.GetComponent<RoadPiece>().biome;
        currentBiomeName = lastBiome.ToString();

        if (!biomeDictionary.TryGetValue(lastBiome, out Biome biome) || biome.roadPieces.Length == 0)
        {
            Debug.LogError($"No road pieces found for biome {lastBiome}");
            return;
        }

        Transform endPoint = lastRoadPiece.transform.Find("EndPoint");
        if (endPoint == null)
        {
            Debug.LogError("EndPoint not found on " + lastRoadPiece.name);
            return;
        }

        List<GameObject> shuffledPrefabs = biome.roadPieces.ToList();
        ShuffleList(shuffledPrefabs);

        foreach (GameObject prefab in shuffledPrefabs)
        {
            if (prefab.GetComponent<RoadPiece>().biome != lastBiome)
            {
                //The piece transitions;
                if (Random.Range(0f, 1f) > biomeSwitchChance)
                {
                    Debug.Log("TransitionalPiece checked, but not chosen");
                    continue;
                }
            }
            if (CheckFit(prefab, endPoint))
            {
                //CREATE FITTING PIECE
                GameObject newRoadPiece = Instantiate(prefab, endPoint.position, endPoint.rotation, transform);
                spawnedRoadPieces.Add(newRoadPiece);
                if (backtrackCount > 0) backtrackCount--;
                return;
            }
        }

        BackTrack();
    }

    private void SpawnThisRoadPiece(GameObject roadPiece)
    {
        GameObject newRoadPiece = Instantiate(roadPiece, transform.position, Quaternion.identity, transform);
        spawnedRoadPieces.Add(newRoadPiece);
    }

    private void DestroyOldestRoadPiece()
    {
        if (spawnedRoadPieces.Count > 0)
        {
            GameObject oldestPiece = spawnedRoadPieces.First();
            spawnedRoadPieces.RemoveAt(0);
            Destroy(oldestPiece);
        }
    }

    private void BackTrack()
    {
        for (int i = 0; i < backtrackCount && spawnedRoadPieces.Count > 1; i++)
        {
            GameObject lastRoadPiece = spawnedRoadPieces.Last();
            spawnedRoadPieces.RemoveAt(spawnedRoadPieces.Count - 1);
            Destroy(lastRoadPiece);
        }

        backtrackCount = Mathf.Min(backtrackLimit, backtrackCount + 1);
        Invoke("SpawnRoadPiece", 0.01f);
    }

    private bool CheckFit(GameObject roadPiecePrefab, Transform endPoint)
    {
        GameObject roadPieceInstance = Instantiate(roadPiecePrefab, endPoint.position, endPoint.rotation, endPoint);
        RoadPiece roadPiece = roadPieceInstance.GetComponent<RoadPiece>();
        if (roadPiece == null || roadPiece.CheckOverlapping())
        {
            Destroy(roadPieceInstance);
            return false;
        }

        Destroy(roadPieceInstance);
        return true;
    }

    private void ShuffleList<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int randomIndex = Random.Range(0, i + 1);
            (list[i], list[randomIndex]) = (list[randomIndex], list[i]);
        }
    }
}

[System.Serializable]
public class Biome
{
    public BiomeEnum biomeType;
    public GameObject[] roadPieces;
}

public enum BiomeEnum
{
    City,
    Forest,
    Desert,
    Mountains,
    Plains,
    Snow
}
