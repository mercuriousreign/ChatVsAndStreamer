using Unity.VectorGraphics;
using System.Collections;
using System.Collections.Generic;
using ADG.Utilities.DungeonGeneratorClases;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class GenerateLevel : MonoBehaviour
{
    public GameObject[] rocks;
    public Vector2 size;
    public float air = 30f;
    public float loop = 30f;
    public int toscore =0;
    public TextMeshProUGUI scoring;
    public GameObject map;
    public StreamerBotListener listener;
    public StreamerBotMovement move;
    public List<GameObject> spawned = new List<GameObject>();
    string voteStatus = "";

    [Header("Dungeon")]
    [Tooltip("Boat hull. With an active Dungeon Generator it is held still until the floor exists, then placed in the start room.")]
    public Rigidbody boat;
    [Tooltip("Open floor tiles needed around a spawned rock or cube, so corridors and exits stay clear.")]
    public int spawnClearance = 3;
    [Tooltip("World units above the floor that rocks and cubes drop from.")]
    public float dropHeight = 2f;
    [Tooltip("World units above the floor the boat is placed at.")]
    public float boatSpawnHeight = 0.5f;
    [Tooltip("Boat is put back at its spawn point if it falls this far below the dungeon.")]
    public float fallResetDepth = 30f;

    [Header("Lives")]
    [Tooltip("Lives the boat starts with. Each rock hit costs one life. Zero lives loads You Lose.")]
    public int maxLives = 5;
    [Tooltip("Seconds after a rock hit before another hit can cost a life, so one contact does not drain several lives.")]
    public float rockHitCooldown = 1f;

    int lives;
    float nextRockHitTime;
    bool gameOver;

    DungeonGenerator dungeon;
    bool boatPlaced;
    Vector3 boatSpawnPoint;
    Quaternion boatSpawnRotation;
    readonly HashSet<GameObject> collected = new HashSet<GameObject>();
    readonly RaycastHit[] floorHits = new RaycastHit[16];

    struct FloorTile
    {
        public int fragment;
        public int x;
        public int y;
        public int clearance;
    }

    private void Awake()
    {
        if (spawned == null)
            spawned = new List<GameObject>();

        lives = maxLives;

        if (boat == null)
            boat = FindBoatRigidbody();

        // GameManager sits above Dungeon Generation in the scene, so DungeonGenerator
        // may not be active yet during Awake. Include inactive objects here so we can
        // freeze the boat before the first physics step, then verify in Start.
        dungeon = FindAnyObjectByType<DungeonGenerator>(FindObjectsInactive.Include);
        if (dungeon != null && dungeon.enabled && dungeon.generateDungeonAtStart)
        {
            if (boat != null)
            {
                // Velocity must be cleared before the body becomes kinematic; Unity ignores it afterwards.
                boat.linearVelocity = Vector3.zero;
                boat.angularVelocity = Vector3.zero;
                boat.isKinematic = true;
            }
        }
        else
        {
            dungeon = null;
        }
    }

    void Start()
    {
        if (dungeon != null && dungeon.isActiveAndEnabled && dungeon.generateDungeonAtStart)
        {
            if (boat != null)
                dungeon.loaderTarget = boat;
            dungeon.OnDungeonComplete += OnDungeonComplete;
        }
        else
        {
            dungeon = null;
            ReleaseBoat(false);
            SpawnInArena();
        }

        WriteScore();
    }

    static Rigidbody FindBoatRigidbody()
    {
        BoatControllerKB kb = FindAnyObjectByType<BoatControllerKB>(FindObjectsInactive.Include);
        if (kb != null)
            return kb.rb != null ? kb.rb : kb.GetComponent<Rigidbody>();

        BoatController vr = FindAnyObjectByType<BoatController>(FindObjectsInactive.Include);
        if (vr != null)
            return vr.rb != null ? vr.rb : vr.GetComponent<Rigidbody>();

        return null;
    }

    void OnDestroy()
    {
        if (dungeon != null)
            dungeon.OnDungeonComplete -= OnDungeonComplete;
    }

    void FixedUpdate()
    {
        if (!boatPlaced || boat == null || boat.isKinematic)
            return;

        if (boat.position.y < dungeon.transform.position.y - fallResetDepth)
        {
            boat.position = boatSpawnPoint;
            boat.rotation = boatSpawnRotation;
            boat.linearVelocity = Vector3.zero;
            boat.angularVelocity = Vector3.zero;
        }
    }

    void SpawnInArena()
    {
        for (float i = 0; i <= loop; i++) {
            int randomrock = Random.Range(0, rocks.Length);
            int randomlocationX = (int)Random.Range(0, size.x); 
            int randomlocationY = (int)Random.Range(0, size.y);
            SpawnRock(randomrock, new Vector3(randomlocationX, air, randomlocationY), null);
        }
    }

    void SpawnRock(int index, Vector3 position, Transform room)
    {
        GameObject placed = Instantiate(rocks[index], position, Random.rotation);
        if (room != null)
            placed.transform.SetParent(room, true);

        Rigidbody rb = placed.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = false;
            rb.useGravity = true;
        }
        spawned.Add(placed);
        if (rocks[index].name == "CubePoints")
        {
            toscore++;
        }
    }

    void OnDungeonComplete()
    {
        dungeon.OnDungeonComplete -= OnDungeonComplete;
        StartCoroutine(SetUpDungeon());
    }

    IEnumerator SetUpDungeon()
    {
        List<FloorTile> tiles = CollectOpenTiles();
        if (tiles.Count == 0)
        {
            Debug.LogWarning("[GenerateLevel] Dungeon has no open floor tiles. Releasing the boat where it is.");
            ReleaseBoat(false);
            yield break;
        }

        // Fresh chunk colliders only become raycastable after a transform sync.
        Vector3 boatFloor = Vector3.zero;
        FloorTile start = PickBoatTile(tiles);
        bool found = false;
        for (int attempt = 0; attempt < 30 && !found; attempt++)
        {
            Physics.SyncTransforms();
            found = TryFindFloor(start, out boatFloor);
            if (!found)
                yield return null;
        }

        if (found)
        {
            boatSpawnPoint = boatFloor + Vector3.up * boatSpawnHeight;
            boatSpawnRotation = boat != null ? Quaternion.Euler(0f, boat.rotation.eulerAngles.y, 0f) : Quaternion.identity;
            ReleaseBoat(true);
            Debug.Log($"[GenerateLevel] Boat placed at {boatSpawnPoint} on room {start.fragment} tile ({start.x}, {start.y}), {start.clearance} open tiles around it.");
        }
        else
        {
            Debug.LogWarning("[GenerateLevel] Could not find the dungeon floor under the start tile. Releasing the boat where it is.");
            ReleaseBoat(false);
        }

        ScatterRocks(tiles, start);
        WriteScore();
    }

    void ReleaseBoat(bool moveToSpawn)
    {
        if (boat == null)
            return;

        if (moveToSpawn)
        {
            boat.transform.SetPositionAndRotation(boatSpawnPoint, boatSpawnRotation);
            boat.position = boatSpawnPoint;
            boat.rotation = boatSpawnRotation;
            boatPlaced = true;
        }

        boat.isKinematic = false;
        boat.linearVelocity = Vector3.zero;
        boat.angularVelocity = Vector3.zero;
    }

    void ScatterRocks(List<FloorTile> tiles, FloorTile boatTile)
    {
        List<FloorTile> candidates = new List<FloorTile>();
        int keepAway = spawnClearance * 2;
        foreach (FloorTile tile in tiles)
        {
            if (tile.clearance < spawnClearance)
                continue;
            if (tile.fragment == boatTile.fragment &&
                Mathf.Abs(tile.x - boatTile.x) <= keepAway && Mathf.Abs(tile.y - boatTile.y) <= keepAway)
                continue;
            candidates.Add(tile);
        }

        // Dungeon cubes also score, so with none of ours the first dungeon cube would win instantly.
        int cubeIndex = System.Array.FindIndex(rocks, rock => rock != null && rock.name == "CubePoints");
        for (float i = 0; candidates.Count > 0 && (i <= loop || (toscore == 0 && cubeIndex >= 0)); i++)
        {
            int pick = Random.Range(0, candidates.Count);
            FloorTile tile = candidates[pick];
            candidates[pick] = candidates[candidates.Count - 1];
            candidates.RemoveAt(candidates.Count - 1);

            if (!TryFindFloor(tile, out Vector3 floor))
                continue;

            int index = i > loop ? cubeIndex : Random.Range(0, rocks.Length);
            Transform room = dungeon.dungeonFragments[tile.fragment].mainObject.transform;
            SpawnRock(index, floor + Vector3.up * dropHeight, room);
        }
    }

    List<FloorTile> CollectOpenTiles()
    {
        List<FloorTile> tiles = new List<FloorTile>();
        for (int i = 0; i < dungeon.dungeonFragments.Count && i < dungeon.dungeonMaps.Count; i++)
        {
            DungeonFragment fragment = dungeon.dungeonFragments[i];
            if (fragment == null || !fragment.isGenerated || fragment.mainObject == null || !fragment.mainObject.activeInHierarchy)
                continue;

            // The map has a one-tile margin that is never built, so map index (x, y) is room tile (x - 1, y - 1).
            int[,] tileMap = dungeon.dungeonMaps[i];
            int[,] clearance = Clearance(tileMap);
            for (int x = 1; x < tileMap.GetLength(0) - 1; x++)
            {
                for (int y = 1; y < tileMap.GetLength(1) - 1; y++)
                {
                    if (IsGround(tileMap[x, y]))
                        tiles.Add(new FloorTile { fragment = i, x = x - 1, y = y - 1, clearance = clearance[x, y] });
                }
            }
        }
        return tiles;
    }

    // ADG stores corridors as 0 and each open area as its own negative room id; both are walkable ground.
    static bool IsGround(int tile)
    {
        return tile <= 0;
    }

    // Steps from each ground tile to the nearest non-ground tile or map edge, counting diagonals as one step.
    static int[,] Clearance(int[,] tileMap)
    {
        int width = tileMap.GetLength(0);
        int height = tileMap.GetLength(1);

        // Padded by one tile so everything outside the map counts as wall.
        int[,] padded = new int[width + 2, height + 2];
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        for (int x = 0; x < width + 2; x++)
        {
            for (int y = 0; y < height + 2; y++)
            {
                bool outside = x == 0 || y == 0 || x == width + 1 || y == height + 1;
                if (outside || !IsGround(tileMap[x - 1, y - 1]))
                {
                    padded[x, y] = 0;
                    queue.Enqueue(new Vector2Int(x, y));
                }
                else
                {
                    padded[x, y] = -1;
                }
            }
        }

        while (queue.Count > 0)
        {
            Vector2Int tile = queue.Dequeue();
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    int nx = tile.x + dx;
                    int ny = tile.y + dy;
                    if (nx < 0 || ny < 0 || nx >= width + 2 || ny >= height + 2 || padded[nx, ny] != -1)
                        continue;
                    padded[nx, ny] = padded[tile.x, tile.y] + 1;
                    queue.Enqueue(new Vector2Int(nx, ny));
                }
            }
        }

        int[,] distance = new int[width, height];
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                distance[x, y] = padded[x + 1, y + 1];
        return distance;
    }

    static FloorTile PickBoatTile(List<FloorTile> tiles)
    {
        FloorTile best = tiles[0];
        foreach (FloorTile tile in tiles)
        {
            if (tile.fragment < best.fragment || (tile.fragment == best.fragment && tile.clearance > best.clearance))
                best = tile;
        }
        return best;
    }

    bool TryFindFloor(FloorTile tile, out Vector3 floor)
    {
        floor = Vector3.zero;
        Transform room = dungeon.dungeonFragments[tile.fragment].mainObject.transform;
        const float probe = 20f;
        Vector3 origin = room.TransformPoint(new Vector3(tile.x, probe, tile.y));
        float range = probe * 2f * room.lossyScale.y;

        int count = Physics.RaycastNonAlloc(origin, -room.up, floorHits, range, ~0, QueryTriggerInteraction.Ignore);
        float nearest = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = floorHits[i];
            if (hit.collider.attachedRigidbody != null || !hit.collider.transform.IsChildOf(room))
                continue;
            if (hit.distance < nearest)
            {
                nearest = hit.distance;
                floor = hit.point;
            }
        }
        return nearest < float.MaxValue;
    }

    public void addscore() {
        toscore--;
        WriteScore();
        if (toscore <= 0 && !gameOver) {
            gameOver = true;
            SceneManager.LoadScene("You Win");
        }

    }

    // A boat with several colliders can report the same cube more than once before Destroy lands.
    public void Collect(GameObject cube)
    {
        if (gameOver || !collected.Add(cube))
            return;

        Destroy(cube);
        addscore();
    }

    // Called by any boat that touches a rock. The cooldown stops one contact from costing several lives.
    public void RockHit()
    {
        if (gameOver || Time.time < nextRockHitTime)
            return;

        nextRockHitTime = Time.time + rockHitCooldown;
        lives--;
        WriteScore();

        if (lives <= 0)
        {
            gameOver = true;
            SceneManager.LoadScene("You Lose");
        }
    }

    public void SetVoteStatus(string label, float secondsRemaining)
    {
        if (string.IsNullOrEmpty(label))
            voteStatus = "";
        else if (secondsRemaining > 0f)
            voteStatus = label + " " + Mathf.CeilToInt(secondsRemaining) + "s";
        else
            voteStatus = label;

        WriteScore();
    }

    void WriteScore()
    {
        if (scoring == null)
            return;

        scoring.text = "Green cubes to get is " + toscore.ToString() + "\nLives: " + lives.ToString();
        if (!string.IsNullOrEmpty(voteStatus))
            scoring.text += "\n" + voteStatus;
    }
}
