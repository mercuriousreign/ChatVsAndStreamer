using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Shared helpers for screen-space menus using uGUI + TextMeshPro
/// (what this project already uses). Layout uses anchors / layout groups
/// so content stays inside the screen.
/// </summary>
public static class NonVrMenuUI
{
	public static void EnsureEventSystem()
	{
		EventSystem existing = Object.FindAnyObjectByType<EventSystem>();
		if (existing != null)
		{
			if (existing.GetComponent<InputSystemUIInputModule>() == null &&
				existing.GetComponent<StandaloneInputModule>() == null)
			{
				existing.gameObject.AddComponent<InputSystemUIInputModule>();
			}

			Object xrModule = existing.GetComponent("XRUIInputModule");
			if (xrModule != null)
				Object.Destroy(xrModule);
			return;
		}

		GameObject eventSystem = new GameObject("EventSystem");
		eventSystem.AddComponent<EventSystem>();
		eventSystem.AddComponent<InputSystemUIInputModule>();
	}

	public static Canvas CreateOverlayCanvas(string name, int sortingOrder = 0)
	{
		GameObject canvasGo = new GameObject(name);
		Canvas canvas = canvasGo.AddComponent<Canvas>();
		canvas.renderMode = RenderMode.ScreenSpaceOverlay;
		canvas.sortingOrder = sortingOrder;

		CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
		scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		scaler.referenceResolution = new Vector2(1920f, 1080f);
		scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
		scaler.matchWidthOrHeight = 0.5f;

		canvasGo.AddComponent<GraphicRaycaster>();
		return canvas;
	}

	public static RectTransform CreateSafeRoot(Transform parent, float pad = 48f)
	{
		GameObject go = new GameObject("SafeRoot", typeof(RectTransform));
		go.transform.SetParent(parent, false);
		RectTransform rect = go.GetComponent<RectTransform>();
		rect.anchorMin = Vector2.zero;
		rect.anchorMax = Vector2.one;
		rect.offsetMin = new Vector2(pad, pad);
		rect.offsetMax = new Vector2(-pad, -pad);
		return rect;
	}

	public static Image CreateFullBleedPanel(Transform parent, Color color)
	{
		GameObject go = new GameObject("Background", typeof(RectTransform));
		go.transform.SetParent(parent, false);
		RectTransform rect = go.GetComponent<RectTransform>();
		Stretch(rect);
		Image image = go.AddComponent<Image>();
		image.color = color;
		image.raycastTarget = false;
		return image;
	}

	public static RectTransform CreateColumn(Transform parent, float width, TextAnchor childAlignment = TextAnchor.MiddleCenter)
	{
		GameObject go = new GameObject("Column", typeof(RectTransform));
		go.transform.SetParent(parent, false);
		RectTransform rect = go.GetComponent<RectTransform>();
		// Full safe-area height, fixed width, centered — spacers can expand and keep content on-screen.
		rect.anchorMin = new Vector2(0.5f, 0f);
		rect.anchorMax = new Vector2(0.5f, 1f);
		rect.pivot = new Vector2(0.5f, 0.5f);
		rect.sizeDelta = new Vector2(width, 0f);
		rect.anchoredPosition = Vector2.zero;

		VerticalLayoutGroup layout = go.AddComponent<VerticalLayoutGroup>();
		layout.childAlignment = childAlignment;
		layout.childControlWidth = true;
		layout.childControlHeight = true;
		layout.childForceExpandWidth = true;
		layout.childForceExpandHeight = false;
		layout.spacing = 14f;
		layout.padding = new RectOffset(0, 0, 16, 16);

		return rect;
	}

	public static TextMeshProUGUI CreateLabel(
		Transform parent,
		string name,
		string content,
		float fontSize,
		FontStyles style,
		TextAlignmentOptions alignment,
		Color color,
		float preferredHeight = -1f)
	{
		GameObject go = new GameObject(name, typeof(RectTransform));
		go.transform.SetParent(parent, false);

		TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
		text.text = content;
		text.fontSize = fontSize;
		text.fontStyle = style;
		text.alignment = alignment;
		text.color = color;
		text.enableWordWrapping = true;
		text.overflowMode = TextOverflowModes.Overflow;
		text.raycastTarget = false;

		LayoutElement layout = go.AddComponent<LayoutElement>();
		layout.minHeight = preferredHeight > 0f ? preferredHeight : fontSize * 1.35f;
		layout.preferredHeight = preferredHeight > 0f ? preferredHeight : fontSize * 1.35f;
		layout.flexibleWidth = 1f;

		return text;
	}

	public static Button CreateButton(
		Transform parent,
		string name,
		string label,
		float height,
		Color background,
		UnityEngine.Events.UnityAction onClick)
	{
		GameObject go = new GameObject(name, typeof(RectTransform));
		go.transform.SetParent(parent, false);

		LayoutElement layout = go.AddComponent<LayoutElement>();
		layout.minHeight = height;
		layout.preferredHeight = height;
		layout.flexibleWidth = 1f;

		Image image = go.AddComponent<Image>();
		image.color = background;

		Button button = go.AddComponent<Button>();
		button.targetGraphic = image;
		ColorBlock colors = button.colors;
		colors.highlightedColor = new Color(
			Mathf.Min(1f, background.r + 0.12f),
			Mathf.Min(1f, background.g + 0.12f),
			Mathf.Min(1f, background.b + 0.12f),
			1f);
		colors.pressedColor = new Color(background.r * 0.85f, background.g * 0.85f, background.b * 0.85f, 1f);
		colors.selectedColor = colors.highlightedColor;
		button.colors = colors;
		if (onClick != null)
			button.onClick.AddListener(onClick);

		GameObject labelGo = new GameObject("Label", typeof(RectTransform));
		labelGo.transform.SetParent(go.transform, false);
		Stretch(labelGo.GetComponent<RectTransform>());

		TextMeshProUGUI text = labelGo.AddComponent<TextMeshProUGUI>();
		text.text = label;
		text.fontSize = Mathf.Clamp(height * 0.42f, 18f, 28f);
		text.fontStyle = FontStyles.Bold;
		text.alignment = TextAlignmentOptions.Center;
		text.color = Color.white;
		text.raycastTarget = false;

		return button;
	}

	public static void AddFlexibleSpace(Transform parent, float minHeight = 8f)
	{
		GameObject go = new GameObject("Spacer", typeof(RectTransform));
		go.transform.SetParent(parent, false);
		LayoutElement layout = go.AddComponent<LayoutElement>();
		layout.minHeight = minHeight;
		layout.flexibleHeight = 1f;
	}

	public static void LoadScene(string sceneName)
	{
		SceneManager.LoadScene(sceneName);
	}

	static void Stretch(RectTransform rect)
	{
		rect.anchorMin = Vector2.zero;
		rect.anchorMax = Vector2.one;
		rect.offsetMin = Vector2.zero;
		rect.offsetMax = Vector2.zero;
	}
}
