using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ItemSpawner : MonoBehaviour
{
    [System.Serializable]
    public class SpawnPoint
    {
        public Vector3 position = new Vector3(0, 3, 2);
        public string label = "SpawnPoint";
        public bool showGizmo = true;
    }

    [System.Serializable]
    public class PhaseSpawnConfig
    {
        public float spawnInterval = 3f;
        public int maxSimultaneous = 5;
        public int totalItemLimit = 0;
        public List<ItemData> forcedItems = new List<ItemData>();
    }

    [Header("Item Pool")]
    public List<ItemData> allItems = new List<ItemData>();

    [Header("Spawn Positions")]
    public List<SpawnPoint> spawnPositions = new List<SpawnPoint>
    {
        new SpawnPoint { position = new Vector3(-1.8f, 3f, 2f), label = "Left"   },
        new SpawnPoint { position = new Vector3(  0f,  3f, 2f), label = "Centre" },
        new SpawnPoint { position = new Vector3( 1.8f, 3f, 2f), label = "Right"  }
    };
    public bool cycleSpawnPositions = false;

    [Header("Practice Phase")]
    public ItemData practiceItem1;
    public ItemData practiceItem2;
    [Range(0, 9)] public int practiceSpawn1Index = 1;
    [Range(0, 9)] public int practiceSpawn2Index = 0;
    public float practiceItemInterval = 6f;

    [Header("Phase Configs")]
    public PhaseSpawnConfig mainGameConfig = new PhaseSpawnConfig { spawnInterval = 3f, maxSimultaneous = 5 };
    public PhaseSpawnConfig difficultyConfig = new PhaseSpawnConfig { spawnInterval = 1.5f, maxSimultaneous = 8 };

    List<GameObject> _activeItems = new List<GameObject>();
    Coroutine _spawnRoutine;
    int _spawnIndex = 0;
    int _totalSpawned = 0;

    void Start()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPhaseChanged.AddListener(OnPhaseChanged);
            GameManager.Instance.OnResetLevel.AddListener(OnResetLevel);
        }
        else
            Debug.LogWarning("[ItemSpawner] GameManager not found.");
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPhaseChanged.RemoveListener(OnPhaseChanged);
            GameManager.Instance.OnResetLevel.RemoveListener(OnResetLevel);
        }
    }

    void OnDrawGizmos()
    {
        if (spawnPositions == null) return;
        for (int i = 0; i < spawnPositions.Count; i++)
        {
            var sp = spawnPositions[i];
            if (!sp.showGizmo) continue;
            Gizmos.color = Color.Lerp(Color.cyan, Color.magenta,
                (float)i / Mathf.Max(1, spawnPositions.Count - 1));
            Gizmos.DrawWireSphere(sp.position, 0.12f);
            Gizmos.DrawLine(sp.position, sp.position + Vector3.down);
        }
    }

    void OnPhaseChanged(GameManager.GamePhase phase)
    {
        StopSpawning();

        switch (phase)
        {
            case GameManager.GamePhase.Practice:
                _spawnRoutine = StartCoroutine(SpawnPractice());
                break;

            case GameManager.GamePhase.MainGame:
                ApplyOverrides(mainGameConfig,
                    GameManager.Instance.level1SpawnInterval,
                    GameManager.Instance.level1MaxSimultaneous,
                    GameManager.Instance.level1TotalItemLimit);
                _spawnRoutine = StartCoroutine(SpawnLoop(mainGameConfig, 1));
                break;

            case GameManager.GamePhase.DifficultyUp:
                ApplyOverrides(difficultyConfig,
                    GameManager.Instance.level2SpawnInterval,
                    GameManager.Instance.level2MaxSimultaneous,
                    GameManager.Instance.level2TotalItemLimit);
                _spawnRoutine = StartCoroutine(SpawnLoop(difficultyConfig, 2));
                break;

            case GameManager.GamePhase.Ending:
            case GameManager.GamePhase.LevelTransition:
                ClearUnsortedItems();
                break;

            // Intro and title-card phases: no spawning
            default:
                break;
        }
    }

    void ApplyOverrides(PhaseSpawnConfig config, float interval, int maxSim, int limit)
    {
        if (interval > 0) config.spawnInterval = interval;
        if (maxSim > 0) config.maxSimultaneous = maxSim;
        if (limit >= 0) config.totalItemLimit = limit;
    }

    void OnResetLevel()
    {
        Debug.Log("[ItemSpawner] RESET — destroying all items.");
        StopSpawning();

        foreach (var go in _activeItems)
            if (go != null) Destroy(go);
        _activeItems.Clear();

        var sorted = FindObjectsOfType<GrabbableItem>();
        foreach (var item in sorted)
            if (item != null) Destroy(item.gameObject);

        _totalSpawned = 0;
        _spawnIndex = 0;
    }

    IEnumerator SpawnPractice()
    {
        int limit = GameManager.Instance != null
            ? GameManager.Instance.practiceTotalItemLimit : 0;

        Debug.Log($"[ItemSpawner] SpawnPractice — limit:{limit}");

        yield return new WaitForSeconds(1.5f);

        if (limit <= 0 || _totalSpawned < limit)
            SpawnAt(practiceItem1, GetSpawnPosition(practiceSpawn1Index));

        yield return new WaitForSeconds(practiceItemInterval);

        if (limit <= 0 || _totalSpawned < limit)
            SpawnAt(practiceItem2, GetSpawnPosition(practiceSpawn2Index));
    }

    IEnumerator SpawnLoop(PhaseSpawnConfig config, int phaseLevel)
    {
        _totalSpawned = 0;
        Debug.Log($"[ItemSpawner] SpawnLoop — interval:{config.spawnInterval} " +
                  $"max:{config.maxSimultaneous} limit:{config.totalItemLimit}");

        while (true)
        {
            if (config.totalItemLimit > 0 && _totalSpawned >= config.totalItemLimit)
            {
                Debug.Log($"[ItemSpawner] Item limit ({config.totalItemLimit}) reached.");
                yield break;
            }

            _activeItems.RemoveAll(g => g == null);

            if (_activeItems.Count < config.maxSimultaneous)
            {
                var data = PickItem(config, phaseLevel);
                if (data != null) SpawnAt(data, GetNextSpawnPosition());
            }

            yield return new WaitForSeconds(config.spawnInterval);
        }
    }

    ItemData PickItem(PhaseSpawnConfig config, int phaseLevel)
    {
        var pool = (config.forcedItems != null && config.forcedItems.Count > 0)
            ? config.forcedItems.FindAll(d => d != null)
            : allItems.FindAll(d => d != null && d.minPhaseLevel <= phaseLevel);

        if (pool.Count == 0) { Debug.LogWarning("[ItemSpawner] No items in pool."); return null; }
        return pool[Random.Range(0, pool.Count)];
    }

    void SpawnAt(ItemData data, Vector3 worldPos)
    {
        if (data == null || data.prefab == null)
        { Debug.LogWarning($"[ItemSpawner] Missing prefab '{data?.itemName}'."); return; }

        Vector3 offset = new Vector3(Random.Range(-0.15f, 0.15f), 0, Random.Range(-0.1f, 0.1f));
        var go = Instantiate(data.prefab, worldPos + offset, Quaternion.identity);
        var item = go.GetComponent<GrabbableItem>();
        if (item != null) item.data = data;
        _activeItems.Add(go);
        _totalSpawned++;
        Debug.Log($"[ItemSpawner] Spawned '{data.itemName}'");
    }

    void ClearUnsortedItems()
    {
        foreach (var go in _activeItems)
        {
            if (go == null) continue;
            var item = go.GetComponent<GrabbableItem>();
            if (item != null && item.isSorted) continue;
            Destroy(go);
        }
        _activeItems.RemoveAll(go =>
        {
            if (go == null) return true;
            var item = go.GetComponent<GrabbableItem>();
            return item == null || !item.isSorted;
        });
    }

    void StopSpawning()
    {
        if (_spawnRoutine != null) { StopCoroutine(_spawnRoutine); _spawnRoutine = null; }
        ClearUnsortedItems();
    }

    Vector3 GetNextSpawnPosition()
    {
        if (spawnPositions == null || spawnPositions.Count == 0) return Vector3.up * 3f;
        if (cycleSpawnPositions)
            return spawnPositions[(_spawnIndex++) % spawnPositions.Count].position;
        return spawnPositions[Random.Range(0, spawnPositions.Count)].position;
    }

    Vector3 GetSpawnPosition(int index)
    {
        if (spawnPositions == null || spawnPositions.Count == 0) return Vector3.up * 3f;
        return spawnPositions[Mathf.Clamp(index, 0, spawnPositions.Count - 1)].position;
    }
}