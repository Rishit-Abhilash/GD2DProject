using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CargoDropSpawner : MonoBehaviour
{
    [Header("Prefab & References")]
    [SerializeField] private GameObject floorPrefab;
    [SerializeField] private OrderManager orderManager;
    [SerializeField] private BuildZone buildZone;

    [Header("Left Drop Zone")]
    [SerializeField] private float dropCenterX = -7.8f;
    [SerializeField] private float dropHeightY = 4.8f;
    [SerializeField] private float dropSpreadX = 6.2f;

    [Header("Supply Wave Settings")]
    [SerializeField] private int blocksPerDrop = 4;
    [SerializeField] private float spawnStaggerSeconds = 0.9f;
    [SerializeField] private float waveCooldown = 10f;
    [SerializeField] private int maxLooseBlocks = 10;

    public bool SpawningEnabled { get; set; } = true;

    private float nextWaveTimer;
    private bool isDroppingWave;
    private readonly List<FloorBlock> trackedBlocks = new List<FloorBlock>();

    void OnEnable()
    {
        FloorBlock.OnBlockSpawned += OnBlockSpawned;
        FloorBlock.OnBlockDestroyed += OnBlockDestroyed;
    }

    void OnDisable()
    {
        FloorBlock.OnBlockSpawned -= OnBlockSpawned;
        FloorBlock.OnBlockDestroyed -= OnBlockDestroyed;
    }

    private void OnBlockSpawned(FloorBlock b) => trackedBlocks.Add(b);
    private void OnBlockDestroyed(FloorBlock b) => trackedBlocks.Remove(b);

    void Start()
    {
        nextWaveTimer = waveCooldown;
        SyncWithDropPad();
    }

    private void SyncWithDropPad()
    {
        GameObject dropPad = GameObject.Find("DropZonePad");
        if (dropPad != null)
        {
            dropCenterX = dropPad.transform.position.x;
            dropSpreadX = Mathf.Max(4.2f, dropPad.transform.localScale.x - 2.4f);
        }
    }

    void Update()
    {
        if (!SpawningEnabled || floorPrefab == null || isDroppingWave) return;

        nextWaveTimer -= Time.deltaTime;
        int looseCount = CountLooseBlocks();

        if (nextWaveTimer <= 0f && looseCount < maxLooseBlocks)
        {
            StartCoroutine(DropSupplyWave());
            nextWaveTimer = waveCooldown;
        }
        else if (looseCount == 0 && nextWaveTimer > 1.5f)
        {
            // Don't make the player wait long if they're out of blocks
            nextWaveTimer = 1.5f;
        }
    }

    public void TriggerImmediateDrop()
    {
        if (floorPrefab == null || isDroppingWave) return;
        StartCoroutine(DropSupplyWave());
        nextWaveTimer = waveCooldown;
    }

    private IEnumerator DropSupplyWave()
    {
        isDroppingWave = true;
        SyncWithDropPad();

        // Fly a cartoon cargo plane overhead across the left supply drop zone!
        Placeholder3DBuilder.SpawnCargoPlane3D(new Vector3(dropCenterX - 10f, dropHeightY + 2.4f, 1.2f), true);

        List<BlockColorType> waveColors = ChooseWaveColors();

        for (int i = 0; i < waveColors.Count; i++)
        {
            // Space evenly across the left drop zone so parachuting blocks don't collide
            float t = waveColors.Count > 1 ? (float)i / (waveColors.Count - 1) - 0.5f : 0f;
            float x = dropCenterX + t * dropSpreadX + Random.Range(-0.12f, 0.12f);
            Vector3 spawnPos = new Vector3(x, dropHeightY, 0f);

            GameObject obj = Instantiate(floorPrefab, spawnPos, Quaternion.identity);
            FloorBlock block = obj.GetComponent<FloorBlock>();
            if (block == null)
            {
                block = obj.AddComponent<FloorBlock>();
            }
            block.Initialize(waveColors[i]);

            yield return new WaitForSeconds(spawnStaggerSeconds);
        }

        isDroppingWave = false;
    }

    private List<BlockColorType> ChooseWaveColors()
    {
        List<BlockColorType> result = new List<BlockColorType>();

        if (orderManager != null && buildZone != null)
        {
            Dictionary<BlockColorType, int> missing = orderManager.GetMissingCounts(buildZone.CurrentStackedBlocks);
            foreach (var kv in missing)
            {
                for (int i = 0; i < kv.Value && result.Count < blocksPerDrop; i++)
                {
                    result.Add(kv.Key);
                }
            }
        }

        while (result.Count < blocksPerDrop)
        {
            int r = Random.Range(0, 3);
            result.Add((BlockColorType)r);
        }

        return result;
    }

    private int CountLooseBlocks()
    {
        int count = 0;
        for (int i = trackedBlocks.Count - 1; i >= 0; i--)
        {
            if (trackedBlocks[i] == null)
            {
                trackedBlocks.RemoveAt(i);
                continue;
            }
            if (!trackedBlocks[i].WasStacked)
            {
                count++;
            }
        }
        return count;
    }

    public void Configure(GameObject prefab, OrderManager orders, BuildZone zone)
    {
        floorPrefab = prefab;
        orderManager = orders;
        buildZone = zone;
    }
}
