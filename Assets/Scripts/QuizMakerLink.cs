using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Puts a Quiz Questions button on the main menu without resizing the world-space menu.
/// </summary>
public class QuizMakerLink : MonoBehaviour
{
	void Start()
	{
		if (FindAnyObjectByType<EventSystem>() == null)
		{
			GameObject eventSystem = new GameObject("EventSystem");
			eventSystem.AddComponent<EventSystem>();
			eventSystem.AddComponent<InputSystemUIInputModule>();
		}

		GameObject canvasGo = new GameObject("QuizMakerLink");
		Canvas canvas = canvasGo.AddComponent<Canvas>();
		canvas.renderMode = RenderMode.ScreenSpaceOverlay;
		canvas.sortingOrder = 50;
		CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
		scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		scaler.referenceResolution = new Vector2(1600f, 900f);
		canvasGo.AddComponent<GraphicRaycaster>();

		Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
		GameObject buttonGo = new GameObject("QuizQuestionsButton", typeof(RectTransform));
		buttonGo.transform.SetParent(canvasGo.transform, false);
		RectTransform rect = buttonGo.GetComponent<RectTransform>();
		rect.anchorMin = new Vector2(1f, 1f);
		rect.anchorMax = new Vector2(1f, 1f);
		rect.pivot = new Vector2(1f, 1f);
		rect.anchoredPosition = new Vector2(-24f, -24f);
		rect.sizeDelta = new Vector2(260f, 56f);

		Image image = buttonGo.AddComponent<Image>();
		image.color = new Color(0.12f, 0.38f, 0.55f, 0.95f);
		Button button = buttonGo.AddComponent<Button>();
		button.targetGraphic = image;
		button.onClick.AddListener(() => SceneManager.LoadScene("QuizMaker"));

		GameObject labelGo = new GameObject("Label", typeof(RectTransform));
		labelGo.transform.SetParent(buttonGo.transform, false);
		RectTransform labelRect = labelGo.GetComponent<RectTransform>();
		labelRect.anchorMin = Vector2.zero;
		labelRect.anchorMax = Vector2.one;
		labelRect.offsetMin = Vector2.zero;
		labelRect.offsetMax = Vector2.zero;
		Text label = labelGo.AddComponent<Text>();
		label.font = font;
		label.text = "Quiz Questions";
		label.fontSize = 22;
		label.fontStyle = FontStyle.Bold;
		label.alignment = TextAnchor.MiddleCenter;
		label.color = Color.white;
		label.raycastTarget = false;
	}
}
