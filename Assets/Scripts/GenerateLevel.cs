using Unity.VectorGraphics;
using System.Collections;
using System.Collections.Generic;
using ADG.Utilities.DungeonGeneratorClases;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;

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
    [Tooltip("Invisible fence: keep the boat over open floor in loaded rooms. If it drives off the map (for example through an exit into a room that has not loaded), it is pushed back to its last safe spot.")]
    public bool keepBoatOnMap = true;

    [Header("Cubes")]
    [Tooltip("Green cubes scattered in the dungeon. Collecting all of them wins. Cubes the dungeon places itself are removed and never score.")]
    public int cubesToScatter = 5;
    [Tooltip("Seconds a collected cube takes to pop (grow, then shrink away) before it is removed.")]
    public float collectPopSeconds = 0.2f;

    [Header("HUD")]
    [Tooltip("Red heart icon. One heart per life, top-left. Lost hearts are faded.")]
    public Sprite heartSprite;
    [Tooltip("Green diamond icon. One diamond per green cube, top-right. Collected diamonds are filled in.")]
    public Sprite diamondSprite;
    [Tooltip("On-screen size of each icon. Measured at 1080 pixels tall; the HUD scales with the screen height.")]
    public float iconSize = 80f;
    [Tooltip("Gap between icons, measured at 1080 pixels tall.")]
    public float iconSpacing = 12f;
    [Tooltip("Distance from the screen corner to the first icon, measured at 1080 pixels tall.")]
    public float iconMargin = 24f;
    [Tooltip("Opacity of lost hearts and not-yet-collected diamonds (0 to 1).")]
    [Range(0f, 1f)]
    public float faintIconAlpha = 0.25f;

    [Header("Enemies")]
    [Tooltip("Red sphere prefab (SphereEnemy). When set, this script places the enemies and the dungeon's own random ones are removed. Leave empty to keep the dungeon's random enemies.")]
    public GameObject enemyPrefab;
    [Tooltip("Red spheres scattered in the dungeon. Touching one costs a life.")]
    public int enemiesToScatter = 8;

    [Header("Lives")]
    [Tooltip("Lives the boat starts with. Each hit from a red sphere (SphereEnemy) costs one life. Zero lives loads You Lose.")]
    public int maxLives = 5;
    [Tooltip("Seconds after a hit before another hit can cost a life, so one contact does not drain several lives.")]
    public float enemyHitCooldown = 1f;

    [Header("Hit feedback")]
    [Tooltip("Sound played when a red sphere costs a life. Leave empty for no sound.")]
    public AudioClip enemyHitSound;
    [Tooltip("Material for the burst at the contact point. Set to Enemy (red) so the burst matches the spheres.")]
    public Material hitBurstMaterial;
    [Tooltip("Colour the boat flashes when hit.")]
    public Color hitFlashColor = new Color(1f, 0.25f, 0.25f, 1f);
    [Tooltip("Seconds the boat stays flashed after a hit.")]
    public float hitFlashSeconds = 0.3f;

    int lives;
    float nextEnemyHitTime;
    bool gameOver;
    // Cubes this script spawned. With a dungeon active, only these can score.
    readonly HashSet<GameObject> scoringCubes = new HashSet<GameObject>();

    DungeonGenerator dungeon;
    bool boatPlaced;
    Vector3 boatSpawnPoint;
    Quaternion boatSpawnRotation;
    Vector3 lastSafePosition;
    readonly HashSet<GameObject> collected = new HashSet<GameObject>();
    readonly RaycastHit[] floorHits = new RaycastHit[16];
    // Green cubes placed this round. Set once the cubes are scattered, so the diamonds can be counted.
    int cubesTotal;
    readonly List<Image> heartIcons = new List<Image>();
    readonly List<Image> diamondIcons = new List<Image>();
    Canvas hudCanvas;
    AudioSource hitAudio;
    const float HeartPopSeconds = 0.3f;
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int ColorId = Shader.PropertyToID("_Color");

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

        // 2D source for hit sounds, so the hit is heard the same wherever the boat is.
        hitAudio = gameObject.AddComponent<AudioSource>();
        hitAudio.playOnAwake = false;
        hitAudio.spatialBlend = 0f;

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
            dungeon.OnInteractableSpawned += RemoveDungeonCube;
        }
        else
        {
            dungeon = null;
            ReleaseBoat(false);
            SpawnInArena();
            cubesTotal = toscore;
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
        {
            dungeon.OnDungeonComplete -= OnDungeonComplete;
            dungeon.OnInteractableSpawned -= RemoveDungeonCube;
        }
        if (hudCanvas != null)
            Destroy(hudCanvas.gameObject);
    }

    // The dungeon places its own green cubes and red spheres at random. Green cubes are not counted
    // toward the win, so they are always removed. Red spheres are removed only when this script
    // places the enemies itself, so the count stays at enemiesToScatter.
    void RemoveDungeonCube(GameObject interactable)
    {
        if (interactable == null)
            return;

        string placed = interactable.name;
        if (placed.Contains("CubePoints") || (enemyPrefab != null && placed.Contains("SphereEnemy")))
            Destroy(interactable);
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
            lastSafePosition = boatSpawnPoint;
            return;
        }

        if (!keepBoatOnMap)
            return;

        if (IsOverOpenFloor(boat.position))
        {
            lastSafePosition = boat.position;
        }
        else
        {
            // Act like a wall: step back to the last safe spot and drop sideways speed. Height and falling are left alone.
            Vector3 velocity = boat.linearVelocity;
            boat.position = new Vector3(lastSafePosition.x, boat.position.y, lastSafePosition.z);
            boat.linearVelocity = new Vector3(0f, velocity.y, 0f);
        }
    }

    // True when the point is over a ground tile of a room that is generated and loaded.
    // Rooms that have not loaded yet, or were destroyed behind the boat, count as off the map.
    bool IsOverOpenFloor(Vector3 worldPosition)
    {
        for (int i = 0; i < dungeon.dungeonFragments.Count && i < dungeon.dungeonMaps.Count; i++)
        {
            DungeonFragment fragment = dungeon.dungeonFragments[i];
            if (fragment == null || !fragment.isGenerated || fragment.mainObject == null || !fragment.mainObject.activeInHierarchy)
                continue;

            // Same mapping as CollectOpenTiles: map index (x, y) sits at room-local (x - 1, y - 1).
            // Whether that point is a tile's corner or centre is not known here, so accept either neighbour.
            Vector3 local = fragment.mainObject.transform.InverseTransformPoint(worldPosition);
            int[,] tileMap = dungeon.dungeonMaps[i];
            if (IsGroundAt(tileMap, Mathf.RoundToInt(local.x) + 1, Mathf.RoundToInt(local.z) + 1) ||
                IsGroundAt(tileMap, Mathf.FloorToInt(local.x) + 1, Mathf.FloorToInt(local.z) + 1))
                return true;
        }
        return false;
    }

    static bool IsGroundAt(int[,] tileMap, int x, int y)
    {
        return x >= 0 && y >= 0 && x < tileMap.GetLength(0) && y < tileMap.GetLength(1) && IsGround(tileMap[x, y]);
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

    // scaleWithRoom: keep the prefab's own scale inside the room, so the item grows with the room
    // the way the dungeon's own placements and the red spheres do. Without it the world scale is kept.
    void SpawnRock(int index, Vector3 position, Transform room, bool scaleWithRoom = false)
    {
        Quaternion rotation = Random.rotation;
        GameObject placed = Instantiate(rocks[index], position, rotation);
        if (room != null)
        {
            if (scaleWithRoom)
            {
                placed.transform.SetParent(room, false);
                placed.transform.SetPositionAndRotation(position, rotation);
            }
            else
            {
                placed.transform.SetParent(room, true);
            }
        }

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
            scoringCubes.Add(placed);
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
            lastSafePosition = boatSpawnPoint;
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

        // Exactly cubesToScatter cubes are placed, so the win target is known up front.
        // Rocks are drawn from every prefab except the cube, so no extra cubes sneak in.
        int cubeIndex = System.Array.FindIndex(rocks, rock => rock != null && rock.name == "CubePoints");
        List<int> rockIndices = new List<int>();
        for (int r = 0; r < rocks.Length; r++)
        {
            if (rocks[r] != null && r != cubeIndex)
                rockIndices.Add(r);
        }

        int cubesToPlace = cubeIndex >= 0 ? cubesToScatter : 0;
        int enemiesToPlace = enemyPrefab != null ? enemiesToScatter : 0;
        int rocksToPlace = rockIndices.Count > 0 ? Mathf.FloorToInt(loop) + 1 : 0;
        int enemiesPlaced = 0;
        int rocksPlaced = 0;

        // Cubes go first, then enemies, then rocks, so the things that matter always get floor space.
        while (candidates.Count > 0 && (cubesToPlace > 0 || enemiesToPlace > 0 || rocksToPlace > 0))
        {
            int pick = Random.Range(0, candidates.Count);
            FloorTile tile = candidates[pick];
            candidates[pick] = candidates[candidates.Count - 1];
            candidates.RemoveAt(candidates.Count - 1);

            if (!TryFindFloor(tile, out Vector3 floor))
                continue;

            Transform room = dungeon.dungeonFragments[tile.fragment].mainObject.transform;
            if (cubesToPlace > 0)
            {
                SpawnRock(cubeIndex, floor + Vector3.up * dropHeight, room, scaleWithRoom: true);
                cubesToPlace--;
            }
            else if (enemiesToPlace > 0)
            {
                SpawnEnemy(floor, room);
                enemiesToPlace--;
                enemiesPlaced++;
            }
            else
            {
                SpawnRock(rockIndices[Random.Range(0, rockIndices.Count)], floor + Vector3.up * dropHeight, room);
                rocksToPlace--;
                rocksPlaced++;
            }
        }

        cubesTotal = toscore;
        if (cubesToPlace > 0)
            Debug.LogWarning("[GenerateLevel] Only " + toscore + " of " + cubesToScatter + " cubes fit on the open floor.");
        if (enemiesToPlace > 0)
            Debug.LogWarning("[GenerateLevel] Only " + enemiesPlaced + " of " + enemiesToScatter + " red spheres fit on the open floor.");
        Debug.Log("[GenerateLevel] Scattered " + toscore + " cubes, " + enemiesPlaced + " red spheres, " + rocksPlaced + " rocks.");
    }

    // Red spheres are kinematic and float, so they are not run through SpawnRock (which turns gravity on).
    // The sphere rests on the floor and is scaled by its room, like the dungeon's own placements.
    void SpawnEnemy(Vector3 floor, Transform room)
    {
        GameObject placed = Instantiate(enemyPrefab);
        placed.transform.SetParent(room, false);

        float radius = 0.5f * placed.transform.lossyScale.y;
        Renderer visual = placed.GetComponentInChildren<Renderer>();
        if (visual != null)
            radius = visual.bounds.extents.y;

        placed.transform.position = floor + Vector3.up * radius;
        spawned.Add(placed);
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
            // Let the last cube finish its pop before the win screen loads.
            StartCoroutine(LoadSceneAfter("You Win", collectPopSeconds));
        }

    }

    // A boat with several colliders can report the same cube more than once before Destroy lands.
    public void Collect(GameObject cube)
    {
        // An inactive GenerateLevel never set up its counts, so a hit here would count as an instant win.
        if (gameOver || !isActiveAndEnabled)
            return;

        // With a dungeon active, only the cubes this script spawned count toward the win.
        if (dungeon != null && !scoringCubes.Contains(cube))
            return;

        if (!collected.Add(cube))
            return;

        StartCoroutine(PopAndDestroy(cube));
        addscore();
    }

    // Collected cube grows to 140%, then shrinks to nothing, then is removed.
    // Colliders go off first so the boat cannot bump or re-collect it mid-pop.
    IEnumerator PopAndDestroy(GameObject cube)
    {
        foreach (Collider c in cube.GetComponentsInChildren<Collider>())
            c.enabled = false;
        Rigidbody body = cube.GetComponent<Rigidbody>();
        if (body != null)
            body.isKinematic = true;

        Transform shape = cube.transform;
        Vector3 startScale = shape.localScale;
        for (float elapsed = 0f; elapsed < collectPopSeconds; elapsed += Time.deltaTime)
        {
            if (shape == null)
                yield break;

            float k = elapsed / collectPopSeconds;
            float size = k < 0.4f ? Mathf.Lerp(1f, 1.4f, k / 0.4f) : Mathf.Lerp(1.4f, 0f, (k - 0.4f) / 0.6f);
            shape.localScale = startScale * size;
            yield return null;
        }

        if (cube != null)
            Destroy(cube);
    }

    IEnumerator LoadSceneAfter(string sceneName, float seconds)
    {
        if (seconds > 0f)
            yield return new WaitForSeconds(seconds);
        SceneManager.LoadScene(sceneName);
    }

    // Called by any boat that touches a red sphere (SphereEnemy). The cooldown stops one contact
    // from costing several lives. The collision is used to place the burst where the boat touched.
    public void EnemyHit(Collision collision)
    {
        if (gameOver || !isActiveAndEnabled || Time.time < nextEnemyHitTime)
            return;

        nextEnemyHitTime = Time.time + enemyHitCooldown;
        lives--;

        Vector3 contact = collision.contactCount > 0 ? collision.GetContact(0).point : collision.transform.position;
        PlayHitFeedback(contact);

        WriteScore();
        // The heart that was just lost is the one at index `lives`.
        if (lives >= 0 && lives < heartIcons.Count)
            StartCoroutine(PopIcon(heartIcons[lives]));

        if (lives <= 0)
        {
            gameOver = true;
            SceneManager.LoadScene("You Lose");
        }
    }

    void PlayHitFeedback(Vector3 contact)
    {
        if (enemyHitSound != null && hitAudio != null)
            hitAudio.PlayOneShot(enemyHitSound);

        SpawnHitBurst(contact);

        if (boat != null)
            StartCoroutine(FlashBoat());
    }

    // A short red burst at the contact point. It removes itself after it finishes.
    void SpawnHitBurst(Vector3 at)
    {
        GameObject burst = new GameObject("HitBurst");
        burst.transform.position = at;

        ParticleSystem ps = burst.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.duration = 0.4f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.45f);
        main.maxParticles = 40;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)18) });

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.2f;

        if (hitBurstMaterial != null)
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = hitBurstMaterial;

        ps.Play();
        Destroy(burst, 1f);
    }

    // Tints every renderer on the boat for a moment. The property block leaves the shared material alone.
    IEnumerator FlashBoat()
    {
        Renderer[] renderers = boat.GetComponentsInChildren<Renderer>();
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        block.SetColor(BaseColorId, hitFlashColor);
        block.SetColor(ColorId, hitFlashColor);
        foreach (Renderer r in renderers)
            if (r != null) r.SetPropertyBlock(block);

        yield return new WaitForSeconds(hitFlashSeconds);

        foreach (Renderer r in renderers)
            if (r != null) r.SetPropertyBlock(null);
    }

    // Briefly scales an icon up and back down.
    IEnumerator PopIcon(Image icon)
    {
        RectTransform rt = icon.rectTransform;
        for (float t = 0f; t < HeartPopSeconds; t += Time.deltaTime)
        {
            if (icon == null)
                yield break;
            float k = t / HeartPopSeconds;
            rt.localScale = Vector3.one * (1f + 0.35f * Mathf.Sin(k * Mathf.PI));
            yield return null;
        }
        if (icon != null)
            rt.localScale = Vector3.one;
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
        UpdateIcons();

        if (scoring == null)
            return;

        scoring.text = "Green cubes to get is " + toscore.ToString() + "\nLives: " + lives.ToString();
        if (!string.IsNullOrEmpty(voteStatus))
            scoring.text += "\n" + voteStatus;
    }

    // Hearts (top-left) show lives. Diamonds (top-right) fill in as green cubes are collected.
    // Icons are made the first time they are needed, so the HUD works without any setup in the scene.
    void UpdateIcons()
    {
        RectTransform hudParent = EnsureHudCanvas();

        if (heartSprite != null)
        {
            while (heartIcons.Count < maxLives)
                heartIcons.Add(MakeIcon("Heart " + heartIcons.Count, heartSprite, hudParent, true, heartIcons.Count));
            for (int i = 0; i < heartIcons.Count; i++)
                heartIcons[i].color = i < lives ? Color.white : new Color(1f, 1f, 1f, faintIconAlpha);
        }

        if (diamondSprite != null)
        {
            while (diamondIcons.Count < cubesTotal)
                diamondIcons.Add(MakeIcon("Diamond " + diamondIcons.Count, diamondSprite, hudParent, false, diamondIcons.Count));
            int collected = Mathf.Max(0, cubesTotal - toscore);
            for (int i = 0; i < diamondIcons.Count; i++)
                diamondIcons[i].color = i < collected ? Color.white : new Color(1f, 1f, 1f, faintIconAlpha);
        }
    }

    // The HUD gets its own screen-space canvas so it sits in the real screen corners. The score text
    // lives on a world-space canvas, whose corners are not the screen corners.
    // CanvasScaler keeps the icons the same fraction of the screen height at any resolution.
    RectTransform EnsureHudCanvas()
    {
        if (hudCanvas == null)
        {
            GameObject go = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler));
            hudCanvas = go.GetComponent<Canvas>();
            hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            hudCanvas.sortingOrder = 50;

            CanvasScaler scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;
        }
        return hudCanvas.transform as RectTransform;
    }

    Image MakeIcon(string name, Sprite sprite, RectTransform parent, bool onLeft, int index)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);

        Image image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;

        RectTransform rt = (RectTransform)go.transform;
        float step = iconSize + iconSpacing;
        // Left side: anchored to the top-left corner. Right side: anchored to the top-right corner.
        float anchorX = onLeft ? 0f : 1f;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(anchorX, 1f);
        rt.sizeDelta = new Vector2(iconSize, iconSize);
        float x = iconMargin + index * step;
        rt.anchoredPosition = new Vector2(onLeft ? x : -x, -iconMargin);
        return image;
    }
}
