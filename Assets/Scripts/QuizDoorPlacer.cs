using System.Collections;
using System.Collections.Generic;
using ADG.Utilities.DungeonGeneratorClases;
using ADG.Utilities.DungeonShapeClases;
using UnityEngine;

/// <summary>
/// Places a QuizDoor at each dungeon room exit after ADG finishes the initial load.
/// Doors can wait a delay and skip early rooms so the start stays open.
/// </summary>
public class QuizDoorPlacer : MonoBehaviour
{
	[Tooltip("QuizDoor prefab to place at each room exit.")]
	public GameObject quizDoorPrefab;

	[Tooltip("Optional. Left empty, StreamerBotListener.Instance is used at runtime.")]
	public StreamerBotListener listener;

	[Tooltip("Seconds to wait after the dungeon loads before doors appear.")]
	public float spawnDelaySeconds = 25f;

	[Tooltip("Skip this many room exits from the start (0 = door on first exit).")]
	public int skipFirstExits = 1;

	[Tooltip("Height of the door root above the floor tile.")]
	public float heightOffset = 0f;

	[Tooltip("Extra yaw if the prefab forward does not match the exit.")]
	public float yawOffset = 0f;

	[Tooltip("Uniform scale applied to each spawned door.")]
	public float doorScale = 1f;

	[Tooltip("Also place a door at each room entrance (usually redundant with the previous room exit).")]
	public bool placeAtEntrances;

	readonly List<GameObject> spawned = new List<GameObject>();
	bool subscribed;
	Coroutine pendingSpawn;

	void Awake()
	{
		TrySubscribe();
	}

	void OnEnable()
	{
		TrySubscribe();
	}

	void Start()
	{
		TrySubscribe();
	}

	void OnDisable()
	{
		if (pendingSpawn != null)
		{
			StopCoroutine(pendingSpawn);
			pendingSpawn = null;
		}

		if (!subscribed || DungeonGenerator.Instance == null)
			return;

		DungeonGenerator.Instance.OnDungeonComplete -= OnDungeonComplete;
		subscribed = false;
	}

	void TrySubscribe()
	{
		if (subscribed || DungeonGenerator.Instance == null)
			return;

		DungeonGenerator.Instance.OnDungeonComplete += OnDungeonComplete;
		subscribed = true;
	}

	void OnDungeonComplete()
	{
		if (pendingSpawn != null)
			StopCoroutine(pendingSpawn);

		pendingSpawn = StartCoroutine(PlaceDoorsAfterDelay());
	}

	IEnumerator PlaceDoorsAfterDelay()
	{
		if (spawnDelaySeconds > 0f)
			yield return new WaitForSeconds(spawnDelaySeconds);

		PlaceDoors();
		pendingSpawn = null;
	}

	void PlaceDoors()
	{
		if (quizDoorPrefab == null)
		{
			Debug.LogWarning("[QuizDoorPlacer] Assign a QuizDoor prefab.");
			return;
		}

		DungeonGenerator dg = DungeonGenerator.Instance;
		if (dg == null || dg.dungeonFragments == null)
			return;

		ClearSpawned();

		int exitsSeen = 0;
		for (int i = 0; i < dg.dungeonFragments.Count; i++)
		{
			DungeonFragment fragment = dg.dungeonFragments[i];
			if (fragment == null || fragment.mainObject == null || fragment.acInfo == null)
				continue;

			AccessInfo access = fragment.acInfo;

			if (access.hasExit)
			{
				if (exitsSeen >= skipFirstExits)
					SpawnDoor(fragment, access.exitStart, access.exitDirection, "Exit");
				exitsSeen++;
			}

			if (placeAtEntrances && access.hasEntrance)
				SpawnDoor(fragment, access.entranceEnd, access.entranceDirection, "Entrance");
		}

		Debug.Log($"[QuizDoorPlacer] Spawned {spawned.Count} quiz door(s) after {spawnDelaySeconds:0.#}s (skipped first {skipFirstExits} exit(s)).");
	}

	void SpawnDoor(DungeonFragment fragment, Vector2 tile, int direction, string label)
	{
		GameObject door = Instantiate(quizDoorPrefab);
		door.name = $"QuizDoor_Site{fragment.dungeonOrder}_{label}";
		door.transform.SetParent(fragment.mainObject.transform, false);
		// Access tiles are in pre-border map coordinates (which also carry a one-tile margin).
		float borderOffset = fragment.useBorder ? fragment.chunkSize : 0f;
		door.transform.localPosition = new Vector3(tile.x + borderOffset - 1f, heightOffset, tile.y + borderOffset - 1f);
		door.transform.localRotation = Quaternion.Euler(0f, DirectionToYaw(direction) + yawOffset, 0f);
		door.transform.localScale = Vector3.one * doorScale;

		QuizDoor quiz = door.GetComponent<QuizDoor>();
		if (quiz != null && listener != null)
			quiz.listener = listener;

		spawned.Add(door);
	}

	static float DirectionToYaw(int direction)
	{
		// ADG: 1 = Up (+Z), 2 = Right (+X), 3 = Down (-Z), 4 = Left (-X)
		switch (direction)
		{
			case 1: return 0f;
			case 2: return 90f;
			case 3: return 180f;
			case 4: return 270f;
			default: return 0f;
		}
	}

	void ClearSpawned()
	{
		for (int i = 0; i < spawned.Count; i++)
		{
			if (spawned[i] != null)
				Destroy(spawned[i]);
		}
		spawned.Clear();
	}
}
