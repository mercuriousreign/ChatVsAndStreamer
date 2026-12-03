using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Screen-space main menu with anchored layout (uGUI + TextMeshPro).
/// </summary>
public class MainMenuUI : MonoBehaviour
{
	[Header("Scenes")]
	public string playScene = "AudienceFullAgencyJoyStickControl";
	public string physicalScene = "AudienceFullAgency";
	public string wheelScene = "AudienceFullAgencyWheelJoyStick";
	public string quizScene = "QuizMaker";

	[Header("Instructions page (shown after Play)")]
	[TextArea(4, 14)]
	public string streamerInstructions =
		"<b>Goal</b>\n" +
		"Collect 5 green cubes to win. The green diamonds (top-right) fill in as you collect them.\n\n" +
		"<b>Controls</b>\n" +
		"<b>W / S</b>   drive forward / back\n" +
		"<b>A / D</b>   turn and slide sideways\n" +
		"<b>Space</b>   engine power on / off\n" +
		"<b>Shift</b>   boost (extra gas)\n" +
		"<b>C</b>   chat control on / off (chat steers with you)\n\n" +
		"<b>Watch out</b>\n" +
		"Red spheres cost a life. Your hearts are top-left. Lose them all and the run is over. " +
		"Stay on the water; the edge of the map pushes you back.\n\n" +
		"<b>Quiz gates</b>\n" +
		"The boat holds at the gate and a quiz pops up on screen. Chat votes for 10 seconds; you can vote too with 1 - 9. " +
		"A correct answer gives back 1 life (never above 5) and opens the gate. " +
		"A wrong, tied, or empty vote costs a life and the gate stays shut.";
	[TextArea(4, 14)]
	public string chatInstructions =
		"<b>You steer too</b>\n" +
		"Your commands add to the streamer's keys. Say <b>!power on</b> to start.\n" +
		"<b>!accel</b> -1 to 1   (1 = full ahead, -1 = reverse)\n" +
		"<b>!turn</b> 0 to 1   (0.5 = straight, 0 = left, 1 = right)\n" +
		"<b>!power</b> on / off\n\n" +
		"<b>Boosts and pranks</b>\n" +
		"<b>!vote</b> fullsail, nimble, ghost, magnet, anchor, drunkwheel, enginecut, crosswind, barrelroll\n\n" +
		"<b>Quiz gates</b>\n" +
		"Vote with <b>!1</b> to <b>!4</b> within 10 seconds. Your first vote counts and the top answer wins. " +
		"The poll fills live on screen. Correct: +1 life and the gate opens. Wrong, tied, or no votes: -1 life and the gate stays shut.";

	GameObject menuRoot;
	GameObject instructionsRoot;

	static readonly Color BgDeep = new Color(0.05f, 0.11f, 0.16f, 1f);
	static readonly Color Accent = new Color(0.15f, 0.62f, 0.58f, 1f);
	static readonly Color Secondary = new Color(0.18f, 0.28f, 0.36f, 1f);
	static readonly Color Danger = new Color(0.45f, 0.18f, 0.18f, 1f);
	static readonly Color Title = new Color(0.93f, 0.96f, 0.98f, 1f);
	static readonly Color Subtitle = new Color(0.70f, 0.82f, 0.86f, 1f);

	void Awake()
	{
		NonVrMenuUI.EnsureEventSystem();
		Build();
	}

	void Build()
	{
		var canvas = NonVrMenuUI.CreateOverlayCanvas("MainMenuCanvas");
		NonVrMenuUI.CreateFullBleedPanel(canvas.transform, BgDeep);

		RectTransform safe = NonVrMenuUI.CreateSafeRoot(canvas.transform, 40f);
		menuRoot = safe.gameObject;
		BuildInstructions(canvas.transform);
		RectTransform column = NonVrMenuUI.CreateColumn(safe, 420f, TextAnchor.MiddleCenter);

		NonVrMenuUI.CreateLabel(
			column,
			"Brand",
			"ChatVsAndStreamer",
			48f,
			FontStyles.Bold,
			TextAlignmentOptions.Center,
			Title,
			64f);

		NonVrMenuUI.CreateLabel(
			column,
			"Tagline",
			"Audience-driven boat run.\nDesktop / keyboard mode.",
			22f,
			FontStyles.Normal,
			TextAlignmentOptions.Center,
			Subtitle,
			64f);

		NonVrMenuUI.AddFlexibleSpace(column, 12f);

		NonVrMenuUI.CreateButton(
			column,
			"PlayButton",
			"Play",
			60f,
			Accent,
			ShowInstructions);

		NonVrMenuUI.CreateButton(
			column,
			"QuizButton",
			"Quiz Questions",
			52f,
			Secondary,
			() => NonVrMenuUI.LoadScene(quizScene));

		NonVrMenuUI.CreateButton(
			column,
			"PhysicalButton",
			"Physical Control (VR)",
			48f,
			Secondary,
			() => NonVrMenuUI.LoadScene(physicalScene));

		NonVrMenuUI.CreateButton(
			column,
			"WheelButton",
			"Wheel + Joystick (VR)",
			48f,
			Secondary,
			() => NonVrMenuUI.LoadScene(wheelScene));

		NonVrMenuUI.CreateButton(
			column,
			"QuitButton",
			"Quit",
			48f,
			Danger,
			QuitGame);

		NonVrMenuUI.AddFlexibleSpace(column, 12f);

		NonVrMenuUI.CreateLabel(
			column,
			"Hint",
			"Play uses keyboard / joystick desktop controls.",
			16f,
			FontStyles.Italic,
			TextAlignmentOptions.Center,
			Subtitle,
			28f);
	}

	void ShowInstructions()
	{
		menuRoot.SetActive(false);
		instructionsRoot.SetActive(true);
	}

	void ShowMenu()
	{
		instructionsRoot.SetActive(false);
		menuRoot.SetActive(true);
	}

	// Two side-by-side panels (streamer, chat) with Back and Continue underneath.
	// Same colours and helpers as the main menu, so the two pages match.
	void BuildInstructions(Transform canvasRoot)
	{
		RectTransform safe = NonVrMenuUI.CreateSafeRoot(canvasRoot, 40f);
		safe.name = "InstructionsRoot";
		instructionsRoot = safe.gameObject;

		VerticalLayoutGroup page = instructionsRoot.AddComponent<VerticalLayoutGroup>();
		page.childAlignment = TextAnchor.UpperCenter;
		page.childControlWidth = true;
		page.childControlHeight = true;
		page.childForceExpandWidth = false;
		page.childForceExpandHeight = false;
		page.spacing = 18f;
		page.padding = new RectOffset(60, 60, 20, 20);

		NonVrMenuUI.CreateLabel(safe, "InstructionsTitle", "How to Play", 48f, FontStyles.Bold,
			TextAlignmentOptions.Center, Title, 64f);
		NonVrMenuUI.CreateLabel(safe, "InstructionsSubtitle",
			"Streamer and chat play as one team. Read your side, then continue.", 22f, FontStyles.Normal,
			TextAlignmentOptions.Center, Subtitle, 36f);

		GameObject row = new GameObject("Panels", typeof(RectTransform));
		row.transform.SetParent(safe, false);
		HorizontalLayoutGroup rowLayout = row.AddComponent<HorizontalLayoutGroup>();
		rowLayout.spacing = 28f;
		rowLayout.childControlWidth = true;
		rowLayout.childControlHeight = true;
		rowLayout.childForceExpandWidth = true;
		rowLayout.childForceExpandHeight = true;
		LayoutElement rowElement = row.AddComponent<LayoutElement>();
		rowElement.flexibleWidth = 1f;
		rowElement.flexibleHeight = 1f;

		CreateInstructionPanel(row.transform, "Streamer", "STREAMER: you drive (with chat)", streamerInstructions, Accent);
		CreateInstructionPanel(row.transform, "Chat", "CHAT: you steer too", chatInstructions, new Color(0.95f, 0.72f, 0.28f, 1f));

		GameObject buttons = new GameObject("Buttons", typeof(RectTransform));
		buttons.transform.SetParent(safe, false);
		HorizontalLayoutGroup buttonLayout = buttons.AddComponent<HorizontalLayoutGroup>();
		buttonLayout.spacing = 20f;
		buttonLayout.childControlWidth = true;
		buttonLayout.childControlHeight = true;
		buttonLayout.childForceExpandWidth = true;
		buttonLayout.childForceExpandHeight = true;
		LayoutElement buttonElement = buttons.AddComponent<LayoutElement>();
		buttonElement.preferredWidth = 760f;
		buttonElement.preferredHeight = 64f;
		buttonElement.minHeight = 64f;

		NonVrMenuUI.CreateButton(buttons.transform, "BackButton", "Back", 56f, Secondary, ShowMenu);
		NonVrMenuUI.CreateButton(buttons.transform, "ContinueButton", "Continue", 60f, Accent,
			() => NonVrMenuUI.LoadScene(playScene));

		instructionsRoot.SetActive(false);
	}

	static void CreateInstructionPanel(Transform parent, string name, string heading, string body, Color headingColor)
	{
		GameObject panel = new GameObject(name + "Panel", typeof(RectTransform));
		panel.transform.SetParent(parent, false);

		Image background = panel.AddComponent<Image>();
		background.color = new Color(0.09f, 0.17f, 0.23f, 1f);
		background.raycastTarget = false;

		VerticalLayoutGroup layout = panel.AddComponent<VerticalLayoutGroup>();
		layout.childAlignment = TextAnchor.UpperLeft;
		layout.childControlWidth = true;
		layout.childControlHeight = true;
		layout.childForceExpandWidth = true;
		layout.childForceExpandHeight = false;
		layout.spacing = 16f;
		layout.padding = new RectOffset(36, 36, 30, 30);

		LayoutElement element = panel.AddComponent<LayoutElement>();
		element.flexibleWidth = 1f;
		element.flexibleHeight = 1f;
		element.preferredWidth = 1f;

		NonVrMenuUI.CreateLabel(panel.transform, "Heading", heading, 34f, FontStyles.Bold,
			TextAlignmentOptions.TopLeft, headingColor, 48f);

		TextMeshProUGUI text = NonVrMenuUI.CreateLabel(panel.transform, "Body", body, 21f, FontStyles.Normal,
			TextAlignmentOptions.TopLeft, Title);
		// Let the text size itself to its content instead of the single-line height the helper sets.
		LayoutElement textElement = text.GetComponent<LayoutElement>();
		textElement.minHeight = -1f;
		textElement.preferredHeight = -1f;
		textElement.flexibleHeight = 1f;
	}

	static void QuitGame()
	{
#if UNITY_EDITOR
		UnityEditor.EditorApplication.isPlaying = false;
#else
		Application.Quit();
#endif
	}
}
