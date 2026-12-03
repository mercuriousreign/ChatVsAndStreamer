using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Opens a quiz when a player gets close to the door or touches it.
/// The question is a random one saved in the Quiz Maker. A live !quiz message is used only when that list is empty.
/// Chat votes on the answer (!1, !2, ...) for a fixed time. Each chatter's first vote counts and the top answer is locked in
/// when the timer ends. The streamer's keys 1-9 or a click count as one more vote.
/// The quiz is a full-screen modal with live poll bars. A correct, untied majority swings the door open and gives one life back
/// (never above the max). Wrong, tied, or no votes cost a life and the door stays shut. Both results play a banner animation.
/// </summary>
public class QuizDoor : MonoBehaviour
{
	public Transform doorPivot;
	public Collider blockingCollider;
	public Renderer doorRenderer;
	public Renderer[] frameRenderers;
	public StreamerBotListener listener;

	[Tooltip("Collider names or parent names that count as the player. Boat, Boat2, and BoatParent all match \"Boat\".")]
	public string playerNameContains = "Boat";
	public string playerTag = "";

	public float openAngle = -100f;
	public float openSpeed = 1.5f;
	public bool freezePlayerWhileOpen = true;

	[Header("Chat voting")]
	[Tooltip("Seconds chat has to vote once the quiz appears. Votes after this are ignored.")]
	public float voteSeconds = 10f;
	[Tooltip("How long the fail result stays up before the quiz closes.")]
	public float failMessageSeconds = 2.5f;
	[Tooltip("How long the correct result stays up before the quiz closes.")]
	public float successMessageSeconds = 2f;
	[Tooltip("After a failed quiz, seconds before this door can ask another question.")]
	public float retryCooldownSeconds = 3f;
	[Tooltip("Name used for the streamer's own vote (keys 1-9 or a click).")]
	public string streamerVoterName = "streamer";

	public Color doorColor = new Color(0.45f, 0.28f, 0.14f, 1f);
	public Color frameColor = new Color(0.22f, 0.18f, 0.16f, 1f);

	int insideCount;
	bool isOpen;
	public bool IsOpen => isOpen;
	bool quizVisible;
	bool solved;
	Rigidbody heldBody;
	QuizPrompt showing;

	bool voting;
	float voteEndTime;
	float nextQuizTime;
	int anonymousVotes;
	string lastStatus;
	GenerateLevel level;
	readonly Dictionary<string, int> votes = new();

	const float OptionsAreaHeight = 440f;
	const float RowSpacing = 14f;
	const float BarSpeed = 2.5f;
	const float ResultAnimSeconds = 0.45f;
	const float PopInSeconds = 0.25f;
	const float DimAlpha = 0.6f;

	static readonly Color PanelColor = new Color(0.05f, 0.08f, 0.12f, 0.97f);
	static readonly Color RowColor = new Color(0.13f, 0.27f, 0.42f, 1f);
	static readonly Color RowDim = new Color(0.1f, 0.15f, 0.2f, 1f);
	static readonly Color RowCorrect = new Color(0.13f, 0.6f, 0.3f, 1f);
	static readonly Color RowWrong = new Color(0.72f, 0.18f, 0.18f, 1f);
	static readonly Color TimerGood = new Color(0.4f, 0.85f, 0.8f, 1f);
	static readonly Color TimerWarn = new Color(1f, 0.75f, 0.2f, 1f);
	static readonly Color TimerBad = new Color(0.95f, 0.3f, 0.25f, 1f);

	GameObject modalRoot;
	Image dimImage;
	Image panelImage;
	RectTransform panel;
	RectTransform optionsColumn;
	RectTransform timerTrack;
	RectTransform timerFill;
	Image timerFillImage;
	RectTransform resultBanner;
	Image resultBannerImage;
	UiText questionLabel;
	UiText statusLabel;
	UiText timerLabel;
	UiText resultLabel;
	readonly List<OptionRow> rows = new();
	bool useTmp;
	Coroutine popInRoutine;
	Coroutine resultRoutine;

	static readonly Key[] answerKeys =
	{
		Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5,
		Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9
	};

	static readonly Key[] numpadKeys =
	{
		Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5,
		Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9
	};

	bool subscribed;

	void Awake()
	{
		if (doorPivot == null || blockingCollider == null)
			BuildGeometry();

		EnsureApproachTrigger();
		Tint(doorRenderer, doorColor);
		if (frameRenderers != null)
		{
			foreach (Renderer frame in frameRenderers)
				Tint(frame, frameColor);
		}

		if (blockingCollider != null && blockingCollider.gameObject != gameObject &&
			blockingCollider.GetComponent<QuizDoorContactRelay>() == null)
		{
			QuizDoorContactRelay relay = blockingCollider.gameObject.AddComponent<QuizDoorContactRelay>();
			relay.door = this;
		}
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
		if (listener != null)
		{
			listener.QuizReceived -= OnQuizReceived;
			listener.AnswerVoteReceived -= OnAnswerVote;
		}
		subscribed = false;
	}

	void TrySubscribe()
	{
		if (subscribed)
			return;

		StreamerBotListener source = ActiveListener();
		if (source == null)
			return;

		listener = source;
		source.QuizReceived += OnQuizReceived;
		source.AnswerVoteReceived += OnAnswerVote;
		subscribed = true;
	}

	void BuildGeometry()
	{
		frameRenderers = new Renderer[3];
		frameRenderers[0] = CreateBlock("LeftPost", new Vector3(-1.2f, 1.6f, 0f), new Vector3(0.25f, 3.2f, 0.25f));
		frameRenderers[1] = CreateBlock("RightPost", new Vector3(1.2f, 1.6f, 0f), new Vector3(0.25f, 3.2f, 0.25f));
		frameRenderers[2] = CreateBlock("Lintel", new Vector3(0f, 3.25f, 0f), new Vector3(2.65f, 0.25f, 0.25f));

		GameObject pivot = new GameObject("DoorPivot");
		pivot.transform.SetParent(transform, false);
		pivot.transform.localPosition = new Vector3(-1f, 0f, 0f);
		doorPivot = pivot.transform;

		GameObject leaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
		leaf.name = "DoorLeaf";
		leaf.transform.SetParent(pivot.transform, false);
		leaf.transform.localPosition = new Vector3(1f, 1.5f, 0f);
		leaf.transform.localScale = new Vector3(1.95f, 2.9f, 0.12f);
		doorRenderer = leaf.GetComponent<Renderer>();
		blockingCollider = leaf.GetComponent<Collider>();
	}

	Renderer CreateBlock(string blockName, Vector3 localPosition, Vector3 scale)
	{
		GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
		block.name = blockName;
		block.transform.SetParent(transform, false);
		block.transform.localPosition = localPosition;
		block.transform.localScale = scale;
		return block.GetComponent<Renderer>();
	}

	void EnsureApproachTrigger()
	{
		BoxCollider approach = GetComponent<BoxCollider>();
		if (approach != null)
			return;

		approach = gameObject.AddComponent<BoxCollider>();
		approach.isTrigger = true;
		approach.center = new Vector3(0f, 1.6f, 0f);
		approach.size = new Vector3(8f, 4f, 8f);
	}

	StreamerBotListener ActiveListener()
	{
		if (StreamerBotListener.Instance != null)
			return StreamerBotListener.Instance;
		return listener;
	}

	void Update()
	{
		if (voting)
		{
			float left = voteEndTime - Time.time;
			if (left <= 0f)
			{
				ResolveVote();
				return;
			}
			UpdateTimer(left);
		}

		if (quizVisible)
			AnimateBars();

		if (!voting || !quizVisible || solved || showing == null || Keyboard.current == null)
			return;

		int count = Mathf.Min(showing.options.Length, answerKeys.Length);
		for (int i = 0; i < count; i++)
		{
			if (Keyboard.current[answerKeys[i]].wasPressedThisFrame || Keyboard.current[numpadKeys[i]].wasPressedThisFrame)
				SelectOption(i);
		}
	}

	void LateUpdate()
	{
		// Only hold the boat while chat is voting on a real question.
		// Locked/empty doors used to zero velocity forever and felt like the boat was stuck.
		if (freezePlayerWhileOpen && voting && !solved && heldBody != null && showing != null)
		{
			heldBody.linearVelocity = Vector3.zero;
			heldBody.angularVelocity = Vector3.zero;
		}
	}

	void OnTriggerEnter(Collider other)
	{
		HandleEnter(other);
	}

	void OnTriggerExit(Collider other)
	{
		HandleExit(other);
	}

	public void HandleEnter(Collider other)
	{
		if (isOpen || !IsPlayer(other))
			return;

		insideCount++;
		if (other.attachedRigidbody != null)
			heldBody = other.attachedRigidbody;
		if (insideCount == 1 && Time.time >= nextQuizTime)
			ShowQuiz();
	}

	public void HandleExit(Collider other)
	{
		if (!IsPlayer(other))
			return;

		insideCount = Mathf.Max(0, insideCount - 1);
		if (insideCount == 0 && !isOpen)
		{
			heldBody = null;
			HideQuiz();
		}
	}

	void OnQuizReceived(QuizPrompt quiz)
	{
		if (isOpen)
			return;

		if (quizVisible)
			FillQuiz(quiz);
		else if (insideCount > 0)
			ShowQuiz();
	}

	bool IsPlayer(Collider other)
	{
		if (other == null)
			return false;

		if (string.IsNullOrEmpty(playerNameContains) && string.IsNullOrEmpty(playerTag))
			return other.attachedRigidbody != null;

		Transform current = other.transform;
		while (current != null)
		{
			if (!string.IsNullOrEmpty(playerTag) && HasTag(current.gameObject, playerTag))
				return true;
			if (!string.IsNullOrEmpty(playerNameContains) &&
				current.name.IndexOf(playerNameContains, StringComparison.OrdinalIgnoreCase) >= 0)
				return true;
			current = current.parent;
		}

		return false;
	}

	static bool HasTag(GameObject target, string tag)
	{
		try
		{
			return target.CompareTag(tag);
		}
		catch (UnityException)
		{
			return false;
		}
	}

	void ShowQuiz()
	{
		EnsureModal();
		ResetModalVisuals();
		modalRoot.SetActive(true);
		quizVisible = true;
		QuizPrompt quiz = QuizBank.PickRandom();
		if (quiz == null)
		{
			StreamerBotListener source = ActiveListener();
			if (source != null)
				quiz = source.CurrentQuiz;
		}
		FillQuiz(quiz);
		Debug.Log("[QuizDoor] Quiz opened at " + name + (quiz != null ? ": \"" + quiz.question + "\"" : " (no saved questions)."));

		// Do not pin the boat on empty/locked doors; there is nothing to answer.
		if (showing == null && freezePlayerWhileOpen)
			heldBody = null;

		StopAnimations();
		popInRoutine = StartCoroutine(PopIn());
	}

	void HideQuiz()
	{
		voting = false;
		quizVisible = false;
		StopAnimations();
		if (modalRoot != null)
			modalRoot.SetActive(false);
	}

	void StopAnimations()
	{
		if (popInRoutine != null)
			StopCoroutine(popInRoutine);
		if (resultRoutine != null)
			StopCoroutine(resultRoutine);
		popInRoutine = null;
		resultRoutine = null;
	}

	void OnDestroy()
	{
		if (modalRoot != null)
			Destroy(modalRoot);
	}

	void FillQuiz(QuizPrompt quiz)
	{
		showing = quiz;
		voting = false;
		ClearRows();
		ResetModalVisuals();

		if (quiz == null)
		{
			questionLabel.text = "The door is locked.";
			statusLabel.text = "No saved questions yet.\nOpen Quiz Questions from the main menu.";
			timerLabel.text = "";
			timerTrack.gameObject.SetActive(false);
			return;
		}

		questionLabel.text = quiz.question;
		timerTrack.gameObject.SetActive(true);

		int count = quiz.options.Length;
		float rowHeight = Mathf.Clamp((OptionsAreaHeight - RowSpacing * (count - 1)) / Mathf.Max(1, count), 44f, 96f);
		for (int i = 0; i < count; i++)
			rows.Add(CreateRow(i, (i + 1) + ".  " + quiz.options[i], rowHeight));

		votes.Clear();
		anonymousVotes = 0;
		lastStatus = null;
		voteEndTime = Time.time + voteSeconds;
		voting = true;
		UpdateTimer(voteSeconds);
	}

	// The streamer's keys and clicks are one vote, like any chatter.
	void SelectOption(int index)
	{
		CastVote(streamerVoterName, index);
	}

	void OnAnswerVote(int index, string voter)
	{
		CastVote(voter, index);
	}

	// Each voter's first vote counts; later votes from the same name are ignored.
	void CastVote(string voter, int index)
	{
		if (!voting || solved || showing == null || index < 0 || index >= showing.options.Length)
			return;

		if (string.IsNullOrWhiteSpace(voter))
			voter = "anonymous" + (anonymousVotes++);

		if (votes.ContainsKey(voter.Trim().ToLowerInvariant()))
			return;

		votes[voter.Trim().ToLowerInvariant()] = index;
		lastStatus = null;
	}

	int[] Tally()
	{
		int[] counts = new int[showing != null ? showing.options.Length : 0];
		foreach (int choice in votes.Values)
		{
			if (choice >= 0 && choice < counts.Length)
				counts[choice]++;
		}
		return counts;
	}

	// Live poll: each row's bar grows toward its share of the votes and shows its count and percent.
	void AnimateBars()
	{
		if (showing == null || rows.Count == 0)
			return;

		int[] counts = Tally();
		int total = 0;
		foreach (int c in counts)
			total += c;

		for (int i = 0; i < rows.Count && i < counts.Length; i++)
		{
			OptionRow row = rows[i];
			float target = total > 0 ? counts[i] / (float)total : 0f;
			row.shown = Mathf.MoveTowards(row.shown, target, Time.deltaTime * BarSpeed);
			row.fill.anchorMax = new Vector2(row.shown, 1f);

			string text = total > 0 ? counts[i] + "   " + Mathf.RoundToInt(100f * counts[i] / total) + "%" : "0";
			if (text != row.lastCount)
			{
				row.lastCount = text;
				row.count.text = text;
			}
		}
	}

	void UpdateTimer(float secondsLeft)
	{
		float fraction = voteSeconds > 0f ? Mathf.Clamp01(secondsLeft / voteSeconds) : 0f;
		timerFill.anchorMax = new Vector2(fraction, 1f);
		Color color = fraction > 0.5f ? TimerGood : fraction > 0.25f ? TimerWarn : TimerBad;
		timerFillImage.color = color;
		timerLabel.color = color;

		string text = Mathf.CeilToInt(secondsLeft) + "s";
		if (text != timerLabel.text)
			timerLabel.text = text;

		string status = "Chat: type !1 to !" + Mathf.Min(showing.options.Length, 9) + " to vote      " + votes.Count +
			(votes.Count == 1 ? " vote" : " votes") + "\nStreamer: press 1-" + Mathf.Min(showing.options.Length, 9) + " or click";
		if (status == lastStatus)
			return;

		lastStatus = status;
		statusLabel.text = status;
	}

	// Locks in the most-voted answer when the timer ends.
	void ResolveVote()
	{
		voting = false;
		if (showing == null)
			return;

		int[] counts = Tally();
		int best = -1;
		int bestCount = 0;
		bool tie = false;
		for (int i = 0; i < counts.Length; i++)
		{
			if (counts[i] > bestCount)
			{
				best = i;
				bestCount = counts[i];
				tie = false;
			}
			else if (counts[i] == bestCount && bestCount > 0)
			{
				tie = true;
			}
		}

		if (bestCount == 0)
			Fail("NO VOTES", "Nobody voted.", -1);
		else if (tie)
			Fail("TIED VOTE", "The vote was tied.", -1);
		else if (best == showing.correctIndex)
			Succeed();
		else
			Fail("WRONG!", "Chat picked the wrong answer.", best);
	}

	void Succeed()
	{
		solved = true;
		foreach (OptionRow row in rows)
			row.button.interactable = false;

		if (level == null)
			level = FindAnyObjectByType<GenerateLevel>();
		string detail = "The door opens.";
		if (level != null)
			detail = (level.QuizPassed() ? "+1 life.  " : "Lives are already full.  ") + detail;

		StartCoroutine(OpenDoor());
		resultRoutine = StartCoroutine(ShowResult(true, "CORRECT!", detail, -1, successMessageSeconds));
	}

	void Fail(string headline, string reason, int chosen)
	{
		foreach (OptionRow row in rows)
			row.button.interactable = false;

		// Release the boat; the door stays shut.
		heldBody = null;
		nextQuizTime = Time.time + failMessageSeconds + retryCooldownSeconds;

		if (level == null)
			level = FindAnyObjectByType<GenerateLevel>();
		if (level != null)
			level.QuizFailed();

		resultRoutine = StartCoroutine(ShowResult(false, headline, reason + "  -1 life.", chosen, failMessageSeconds));
	}

	// Reveals the correct row, colors the row chat picked when it was wrong, and plays the banner animation.
	// Correct: green banner pops and the panel pulses. Wrong: red banner pops and the panel shakes.
	IEnumerator ShowResult(bool correct, string headline, string detail, int chosen, float seconds)
	{
		timerLabel.text = "";
		timerTrack.gameObject.SetActive(false);
		statusLabel.text = detail;
		statusLabel.color = Color.white;

		for (int i = 0; i < rows.Count; i++)
		{
			bool isCorrect = showing != null && i == showing.correctIndex;
			rows[i].background.color = isCorrect ? RowCorrect : (i == chosen && !correct) ? RowWrong : RowDim;
		}

		resultBanner.gameObject.SetActive(true);
		resultBannerImage.color = correct ? RowCorrect : RowWrong;
		resultLabel.text = headline;

		Color flash = correct ? new Color(0.1f, 0.55f, 0.25f, 1f) : new Color(0.6f, 0.1f, 0.1f, 1f);
		for (float t = 0f; t < ResultAnimSeconds; t += Time.deltaTime)
		{
			float k = t / ResultAnimSeconds;
			float pop = k < 0.6f ? Mathf.Lerp(0.4f, 1.2f, 1f - Mathf.Pow(1f - k / 0.6f, 2f)) : Mathf.Lerp(1.2f, 1f, (k - 0.6f) / 0.4f);
			resultBanner.localScale = Vector3.one * pop;
			panelImage.color = Color.Lerp(flash, PanelColor, k);

			if (correct)
			{
				panel.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(k * Mathf.PI));
			}
			else
			{
				panel.anchoredPosition = new Vector2(Mathf.Sin(t * 70f) * 22f * (1f - k), 0f);
			}
			yield return null;
		}

		panel.localScale = Vector3.one;
		panel.anchoredPosition = Vector2.zero;
		resultBanner.localScale = Vector3.one;
		panelImage.color = PanelColor;

		yield return new WaitForSeconds(Mathf.Max(0f, seconds - ResultAnimSeconds));
		resultRoutine = null;
		HideQuiz();
	}

	IEnumerator PopIn()
	{
		for (float t = 0f; t < PopInSeconds; t += Time.deltaTime)
		{
			float k = t / PopInSeconds;
			float eased = 1f - Mathf.Pow(1f - k, 3f);
			panel.localScale = Vector3.one * Mathf.Lerp(0.88f, 1f, eased);
			dimImage.color = new Color(0f, 0f, 0f, DimAlpha * eased);
			yield return null;
		}
		panel.localScale = Vector3.one;
		dimImage.color = new Color(0f, 0f, 0f, DimAlpha);
		popInRoutine = null;
	}

	IEnumerator OpenDoor()
	{
		isOpen = true;
		heldBody = null;
		if (blockingCollider != null)
			blockingCollider.enabled = false;

		Quaternion start = doorPivot != null ? doorPivot.localRotation : Quaternion.identity;
		Quaternion end = start * Quaternion.Euler(0f, openAngle, 0f);
		float t = 0f;
		while (t < 1f)
		{
			t += Time.deltaTime * openSpeed;
			if (doorPivot != null)
				doorPivot.localRotation = Quaternion.Slerp(start, end, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t)));
			yield return null;
		}
		// The modal closes itself when the result banner has been shown.
	}

	// Builds a full-screen overlay: dim backdrop, centered panel, timer bar, question, poll rows, status line, result banner.
	void EnsureModal()
	{
		if (modalRoot != null)
			return;

		EnsureEventSystem();
		useTmp = TMP_Settings.defaultFontAsset != null;

		modalRoot = new GameObject("QuizModal");
		Canvas canvas = modalRoot.AddComponent<Canvas>();
		canvas.renderMode = RenderMode.ScreenSpaceOverlay;
		canvas.sortingOrder = 200;
		CanvasScaler scaler = modalRoot.AddComponent<CanvasScaler>();
		scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		scaler.referenceResolution = new Vector2(1920f, 1080f);
		scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
		scaler.matchWidthOrHeight = 0.5f;
		modalRoot.AddComponent<GraphicRaycaster>();

		GameObject dimGo = new GameObject("Dim");
		dimGo.transform.SetParent(modalRoot.transform, false);
		dimImage = dimGo.AddComponent<Image>();
		dimImage.color = new Color(0f, 0f, 0f, DimAlpha);
		Stretch(dimGo.GetComponent<RectTransform>());

		GameObject panelGo = new GameObject("Panel");
		panelGo.transform.SetParent(modalRoot.transform, false);
		panelImage = panelGo.AddComponent<Image>();
		panelImage.color = PanelColor;
		panel = panelGo.GetComponent<RectTransform>();
		panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
		panel.sizeDelta = new Vector2(1240f, 880f);
		Outline outline = panelGo.AddComponent<Outline>();
		outline.effectColor = new Color(0.4f, 0.85f, 0.8f, 0.9f);
		outline.effectDistance = new Vector2(4f, -4f);

		UiText title = MakeText("Title", panel, 34, new Color(0.4f, 0.85f, 0.8f), TextAnchor.MiddleLeft, true, false);
		title.text = "QUIZ GATE";
		SetRect(title.rect, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -22f), new Vector2(500f, 50f));

		timerLabel = MakeText("Timer", panel, 44, TimerGood, TextAnchor.MiddleRight, true, false);
		SetRect(timerLabel.rect, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -16f), new Vector2(300f, 60f));

		GameObject trackGo = new GameObject("TimerTrack");
		trackGo.transform.SetParent(panel, false);
		Image trackImage = trackGo.AddComponent<Image>();
		trackImage.color = new Color(1f, 1f, 1f, 0.12f);
		trackImage.raycastTarget = false;
		timerTrack = trackGo.GetComponent<RectTransform>();
		SetRect(timerTrack, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(-72f, 16f));

		GameObject fillGo = new GameObject("TimerFill");
		fillGo.transform.SetParent(timerTrack, false);
		timerFillImage = fillGo.AddComponent<Image>();
		timerFillImage.color = TimerGood;
		timerFillImage.raycastTarget = false;
		timerFill = fillGo.GetComponent<RectTransform>();
		Stretch(timerFill);

		questionLabel = MakeText("Question", panel, 56, Color.white, TextAnchor.MiddleCenter, true, true);
		SetRect(questionLabel.rect, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -118f), new Vector2(-96f, 180f));

		GameObject column = new GameObject("Options");
		column.transform.SetParent(panel, false);
		optionsColumn = column.AddComponent<RectTransform>();
		optionsColumn.anchorMin = Vector2.zero;
		optionsColumn.anchorMax = Vector2.one;
		optionsColumn.offsetMin = new Vector2(36f, 120f);
		optionsColumn.offsetMax = new Vector2(-36f, -320f);
		VerticalLayoutGroup layout = column.AddComponent<VerticalLayoutGroup>();
		layout.spacing = RowSpacing;
		layout.childAlignment = TextAnchor.UpperCenter;
		layout.childControlWidth = true;
		layout.childControlHeight = true;
		layout.childForceExpandWidth = true;
		layout.childForceExpandHeight = false;

		statusLabel = MakeText("Status", panel, 30, new Color(1f, 0.85f, 0.4f), TextAnchor.MiddleCenter, false, false);
		SetRect(statusLabel.rect, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(-72f, 90f));

		GameObject bannerGo = new GameObject("ResultBanner");
		bannerGo.transform.SetParent(panel, false);
		resultBannerImage = bannerGo.AddComponent<Image>();
		resultBannerImage.raycastTarget = false;
		resultBanner = bannerGo.GetComponent<RectTransform>();
		resultBanner.anchorMin = resultBanner.anchorMax = resultBanner.pivot = new Vector2(0.5f, 0.5f);
		resultBanner.sizeDelta = new Vector2(1240f, 230f);
		resultLabel = MakeText("ResultText", resultBanner, 120, Color.white, TextAnchor.MiddleCenter, true, false);
		Stretch(resultLabel.rect);
		bannerGo.SetActive(false);
	}

	// Puts the panel back to its normal look before a quiz is shown or refilled.
	void ResetModalVisuals()
	{
		if (modalRoot == null)
			return;

		panel.localScale = Vector3.one;
		panel.anchoredPosition = Vector2.zero;
		panelImage.color = PanelColor;
		resultBanner.gameObject.SetActive(false);
		resultBanner.localScale = Vector3.one;
		statusLabel.color = new Color(1f, 0.85f, 0.4f);
		timerTrack.gameObject.SetActive(true);
	}

	OptionRow CreateRow(int index, string label, float height)
	{
		OptionRow row = new OptionRow();

		GameObject go = new GameObject("Option " + (index + 1));
		go.transform.SetParent(optionsColumn, false);
		row.background = go.AddComponent<Image>();
		row.background.color = RowColor;
		row.button = go.AddComponent<Button>();
		row.button.targetGraphic = row.background;
		row.button.transition = Selectable.Transition.None;
		int captured = index;
		row.button.onClick.AddListener(() => SelectOption(captured));

		LayoutElement element = go.AddComponent<LayoutElement>();
		element.preferredHeight = height;
		element.minHeight = height;

		GameObject fillGo = new GameObject("PollFill");
		fillGo.transform.SetParent(go.transform, false);
		Image fillImage = fillGo.AddComponent<Image>();
		fillImage.color = new Color(0.3f, 0.75f, 0.95f, 0.45f);
		fillImage.raycastTarget = false;
		row.fill = fillGo.GetComponent<RectTransform>();
		row.fill.anchorMin = Vector2.zero;
		row.fill.anchorMax = new Vector2(0f, 1f);
		row.fill.offsetMin = Vector2.zero;
		row.fill.offsetMax = Vector2.zero;

		row.label = MakeText("Label", go.transform, height < 70f ? 30 : 40, Color.white, TextAnchor.MiddleLeft, false, false);
		row.label.text = label;
		row.label.rect.anchorMin = Vector2.zero;
		row.label.rect.anchorMax = Vector2.one;
		row.label.rect.offsetMin = new Vector2(28f, 0f);
		row.label.rect.offsetMax = new Vector2(-250f, 0f);

		row.count = MakeText("Count", go.transform, height < 70f ? 26 : 34, new Color(1f, 1f, 1f, 0.9f), TextAnchor.MiddleRight, true, false);
		row.count.text = "0";
		row.count.rect.anchorMin = new Vector2(1f, 0f);
		row.count.rect.anchorMax = new Vector2(1f, 1f);
		row.count.rect.pivot = new Vector2(1f, 0.5f);
		row.count.rect.sizeDelta = new Vector2(230f, 0f);
		row.count.rect.anchoredPosition = new Vector2(-24f, 0f);
		return row;
	}

	void ClearRows()
	{
		foreach (OptionRow row in rows)
		{
			if (row.button != null)
				Destroy(row.button.gameObject);
		}
		rows.Clear();
	}

	UiText MakeText(string objectName, Transform parent, float size, Color color, TextAnchor anchor, bool bold, bool autoSize)
	{
		GameObject go = new GameObject(objectName);
		go.transform.SetParent(parent, false);
		UiText result = new UiText();

		if (useTmp)
		{
			TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
			tmp.font = TMP_Settings.defaultFontAsset;
			tmp.fontSize = size;
			tmp.color = color;
			tmp.alignment = ToTmp(anchor);
			tmp.enableWordWrapping = true;
			tmp.raycastTarget = false;
			if (bold)
				tmp.fontStyle = FontStyles.Bold;
			if (autoSize)
			{
				tmp.enableAutoSizing = true;
				tmp.fontSizeMin = 28f;
				tmp.fontSizeMax = size;
			}
			result.tmp = tmp;
		}
		else
		{
			Text legacy = go.AddComponent<Text>();
			legacy.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
			legacy.fontSize = Mathf.RoundToInt(size);
			legacy.color = color;
			legacy.alignment = anchor;
			legacy.horizontalOverflow = HorizontalWrapMode.Wrap;
			legacy.verticalOverflow = VerticalWrapMode.Overflow;
			legacy.raycastTarget = false;
			if (bold)
				legacy.fontStyle = FontStyle.Bold;
			if (autoSize)
			{
				legacy.resizeTextForBestFit = true;
				legacy.resizeTextMinSize = 28;
				legacy.resizeTextMaxSize = Mathf.RoundToInt(size);
				legacy.verticalOverflow = VerticalWrapMode.Truncate;
			}
			result.legacy = legacy;
		}

		result.rect = go.GetComponent<RectTransform>();
		return result;
	}

	static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
	{
		rect.anchorMin = anchorMin;
		rect.anchorMax = anchorMax;
		rect.pivot = pivot;
		rect.anchoredPosition = position;
		rect.sizeDelta = size;
	}

	static void Stretch(RectTransform rect)
	{
		rect.anchorMin = Vector2.zero;
		rect.anchorMax = Vector2.one;
		rect.offsetMin = Vector2.zero;
		rect.offsetMax = Vector2.zero;
	}

	static TextAlignmentOptions ToTmp(TextAnchor anchor)
	{
		switch (anchor)
		{
			case TextAnchor.UpperCenter:
				return TextAlignmentOptions.Top;
			case TextAnchor.MiddleLeft:
				return TextAlignmentOptions.MidlineLeft;
			case TextAnchor.MiddleRight:
				return TextAlignmentOptions.MidlineRight;
			default:
				return TextAlignmentOptions.Center;
		}
	}

	// One text element that works with TextMeshPro or the legacy Text, whichever the project has a font for.
	class UiText
	{
		public Text legacy;
		public TextMeshProUGUI tmp;
		public RectTransform rect;

		public string text
		{
			get { return tmp != null ? tmp.text : legacy.text; }
			set
			{
				if (tmp != null)
					tmp.text = value;
				else
					legacy.text = value;
			}
		}

		public Color color
		{
			set
			{
				if (tmp != null)
					tmp.color = value;
				else
					legacy.color = value;
			}
		}
	}

	// One answer in the modal: a clickable row with a poll bar behind its text.
	class OptionRow
	{
		public Button button;
		public Image background;
		public RectTransform fill;
		public UiText label;
		public UiText count;
		public float shown;
		public string lastCount;
	}

	static void Tint(Renderer target, Color color)
	{
		if (target == null)
			return;

		Shader shader = Shader.Find("Universal Render Pipeline/Lit");
		if (shader == null)
			shader = Shader.Find("Standard");
		if (shader == null)
			return;

		Material material = new Material(shader);
		if (material.HasProperty("_BaseColor"))
			material.SetColor("_BaseColor", color);
		if (material.HasProperty("_Color"))
			material.SetColor("_Color", color);
		target.material = material;
	}

	static void EnsureEventSystem()
	{
		if (FindAnyObjectByType<EventSystem>() != null)
			return;

		GameObject eventSystem = new GameObject("EventSystem");
		eventSystem.AddComponent<EventSystem>();
		eventSystem.AddComponent<InputSystemUIInputModule>();
	}

	void OnDrawGizmosSelected()
	{
		BoxCollider box = GetComponent<BoxCollider>();
		if (box == null || !box.isTrigger)
			return;

		Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.8f);
		Gizmos.matrix = transform.localToWorldMatrix;
		Gizmos.DrawWireCube(box.center, box.size);
	}
}

public class QuizDoorContactRelay : MonoBehaviour
{
	public QuizDoor door;

	void OnCollisionEnter(Collision collision)
	{
		if (door != null)
			door.HandleEnter(collision.collider);
	}

	void OnCollisionExit(Collision collision)
	{
		if (door != null)
			door.HandleExit(collision.collider);
	}
}
