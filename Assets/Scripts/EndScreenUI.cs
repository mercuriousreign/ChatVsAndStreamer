using TMPro;
using UnityEngine;

/// <summary>
/// Screen-space win/lose UI with anchored layout (uGUI + TextMeshPro).
/// </summary>
public class EndScreenUI : MonoBehaviour
{
	public enum ResultKind
	{
		Win,
		Lose
	}

	public ResultKind result = ResultKind.Win;
	public string mainMenuScene = "MainMenu";
	public string playAgainScene = "AudienceFullAgencyJoyStickControl";

	static readonly Color WinBg = new Color(0.06f, 0.14f, 0.12f, 1f);
	static readonly Color LoseBg = new Color(0.14f, 0.06f, 0.07f, 1f);
	static readonly Color WinAccent = new Color(0.18f, 0.68f, 0.48f, 1f);
	static readonly Color LoseAccent = new Color(0.72f, 0.28f, 0.28f, 1f);
	static readonly Color Secondary = new Color(0.20f, 0.26f, 0.32f, 1f);
	static readonly Color Title = new Color(0.95f, 0.97f, 0.98f, 1f);
	static readonly Color Subtitle = new Color(0.78f, 0.84f, 0.86f, 1f);

	void Awake()
	{
		NonVrMenuUI.EnsureEventSystem();
		Build();
	}

	void Build()
	{
		bool won = result == ResultKind.Win;
		Color bg = won ? WinBg : LoseBg;
		Color accent = won ? WinAccent : LoseAccent;
		string headline = won ? "You Win" : "You Lose";
		string blurb = won
			? "Every green cube claimed. The audience got you through."
			: "The run is over. Try another route with chat at your back.";

		var canvas = NonVrMenuUI.CreateOverlayCanvas("EndScreenCanvas");
		NonVrMenuUI.CreateFullBleedPanel(canvas.transform, bg);

		RectTransform safe = NonVrMenuUI.CreateSafeRoot(canvas.transform, 40f);
		RectTransform column = NonVrMenuUI.CreateColumn(safe, 420f, TextAnchor.MiddleCenter);

		NonVrMenuUI.AddFlexibleSpace(column, 8f);

		NonVrMenuUI.CreateLabel(
			column,
			"Headline",
			headline,
			56f,
			FontStyles.Bold,
			TextAlignmentOptions.Center,
			Title,
			72f);

		NonVrMenuUI.CreateLabel(
			column,
			"Blurb",
			blurb,
			22f,
			FontStyles.Normal,
			TextAlignmentOptions.Center,
			Subtitle,
			72f);

		NonVrMenuUI.AddFlexibleSpace(column, 8f);

		NonVrMenuUI.CreateButton(
			column,
			"PlayAgainButton",
			"Play Again",
			56f,
			accent,
			() => NonVrMenuUI.LoadScene(playAgainScene));

		NonVrMenuUI.CreateButton(
			column,
			"MainMenuButton",
			"Main Menu",
			52f,
			Secondary,
			() => NonVrMenuUI.LoadScene(mainMenuScene));

		NonVrMenuUI.AddFlexibleSpace(column, 8f);
	}
}
