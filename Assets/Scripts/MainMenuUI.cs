using TMPro;
using UnityEngine;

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
			() => NonVrMenuUI.LoadScene(playScene));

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

	static void QuitGame()
	{
#if UNITY_EDITOR
		UnityEditor.EditorApplication.isPlaying = false;
#else
		Application.Quit();
#endif
	}
}
