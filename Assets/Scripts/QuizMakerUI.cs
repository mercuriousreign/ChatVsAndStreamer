using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Screen for writing quiz questions. Each question needs at least two answers
/// and one of them marked correct. The boat door picks from this list at random.
/// </summary>
public class QuizMakerUI : MonoBehaviour
{
	const int AnswerSlots = 4;

	Font font;
	InputField questionField;
	readonly InputField[] answerFields = new InputField[AnswerSlots];
	readonly Toggle[] correctToggles = new Toggle[AnswerSlots];
	RectTransform listContent;
	Text statusLabel;
	Text countLabel;

	void Start()
	{
		font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
		EnsureEventSystem();
		Build();
		RefreshList();
	}

	void Build()
	{
		GameObject canvasGo = new GameObject("QuizMakerCanvas");
		Canvas canvas = canvasGo.AddComponent<Canvas>();
		canvas.renderMode = RenderMode.ScreenSpaceOverlay;
		canvas.sortingOrder = 10;
		CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
		scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		scaler.referenceResolution = new Vector2(1600f, 900f);
		canvasGo.AddComponent<GraphicRaycaster>();

		GameObject panel = CreateUi("Panel", canvasGo.transform);
		Image panelImage = panel.AddComponent<Image>();
		panelImage.color = new Color(0.07f, 0.09f, 0.13f, 1f);
		Stretch(panel.GetComponent<RectTransform>());

		Text title = CreateLabel(panel.transform, "Quiz questions", 36, FontStyle.Bold, TextAnchor.UpperLeft, Color.white);
		Place(title.rectTransform, new Vector2(40f, -24f), new Vector2(900f, 48f), new Vector2(0f, 1f));

		Text hint = CreateLabel(panel.transform, "Write a question, fill in at least two answers, and mark the right one. The door picks a saved question at random.", 20, FontStyle.Normal, TextAnchor.UpperLeft, new Color(0.75f, 0.8f, 0.86f));
		Place(hint.rectTransform, new Vector2(40f, -76f), new Vector2(980f, 56f), new Vector2(0f, 1f));

		questionField = CreateField(panel.transform, "Question", new Vector2(40f, -150f), new Vector2(720f, 48f));

		ToggleGroup group = panel.AddComponent<ToggleGroup>();
		group.allowSwitchOff = false;
		for (int i = 0; i < AnswerSlots; i++)
		{
			float y = -214f - i * 58f;
			correctToggles[i] = CreateCorrectToggle(panel.transform, group, new Vector2(40f, y));
			answerFields[i] = CreateField(panel.transform, "Answer " + (i + 1), new Vector2(110f, y), new Vector2(650f, 46f));
		}
		correctToggles[0].isOn = true;

		Button add = CreateButton(panel.transform, "Add question", new Vector2(40f, -460f), new Vector2(220f, 48f), new Color(0.15f, 0.45f, 0.32f));
		add.onClick.AddListener(AddQuestion);

		statusLabel = CreateLabel(panel.transform, "", 20, FontStyle.Normal, TextAnchor.MiddleLeft, new Color(1f, 0.85f, 0.45f));
		Place(statusLabel.rectTransform, new Vector2(280f, -460f), new Vector2(500f, 48f), new Vector2(0f, 1f));

		countLabel = CreateLabel(panel.transform, "", 24, FontStyle.Bold, TextAnchor.UpperLeft, Color.white);
		Place(countLabel.rectTransform, new Vector2(820f, -140f), new Vector2(700f, 36f), new Vector2(0f, 1f));

		BuildList(panel.transform);

		Button back = CreateButton(panel.transform, "Back to menu", new Vector2(40f, 28f), new Vector2(220f, 48f), new Color(0.2f, 0.28f, 0.4f));
		RectTransform backRect = back.GetComponent<RectTransform>();
		backRect.anchorMin = new Vector2(0f, 0f);
		backRect.anchorMax = new Vector2(0f, 0f);
		backRect.pivot = new Vector2(0f, 0f);
		backRect.anchoredPosition = new Vector2(40f, 28f);
		back.onClick.AddListener(() => SceneManager.LoadScene("MainMenu"));
	}

	void BuildList(Transform parent)
	{
		GameObject scrollGo = CreateUi("SavedQuestions", parent);
		RectTransform scrollRect = scrollGo.GetComponent<RectTransform>();
		scrollRect.anchorMin = new Vector2(0f, 0f);
		scrollRect.anchorMax = new Vector2(1f, 1f);
		scrollRect.offsetMin = new Vector2(820f, 100f);
		scrollRect.offsetMax = new Vector2(-40f, -190f);
		Image scrollBg = scrollGo.AddComponent<Image>();
		scrollBg.color = new Color(0.12f, 0.15f, 0.2f, 1f);
		ScrollRect scroll = scrollGo.AddComponent<ScrollRect>();
		scroll.horizontal = false;
		scroll.movementType = ScrollRect.MovementType.Clamped;

		GameObject viewport = CreateUi("Viewport", scrollGo.transform);
		Stretch(viewport.GetComponent<RectTransform>());
		viewport.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f);
		viewport.AddComponent<Mask>().showMaskGraphic = false;

		GameObject content = CreateUi("Content", viewport.transform);
		listContent = content.GetComponent<RectTransform>();
		listContent.anchorMin = new Vector2(0f, 1f);
		listContent.anchorMax = new Vector2(1f, 1f);
		listContent.pivot = new Vector2(0.5f, 1f);
		listContent.anchoredPosition = Vector2.zero;
		listContent.sizeDelta = new Vector2(0f, 0f);
		VerticalLayoutGroup layout = content.AddComponent<VerticalLayoutGroup>();
		layout.padding = new RectOffset(12, 12, 12, 12);
		layout.spacing = 8f;
		layout.childControlWidth = true;
		layout.childControlHeight = true;
		layout.childForceExpandWidth = true;
		layout.childForceExpandHeight = false;
		ContentSizeFitter fitter = content.AddComponent<ContentSizeFitter>();
		fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

		scroll.viewport = viewport.GetComponent<RectTransform>();
		scroll.content = listContent;
	}

	void AddQuestion()
	{
		var options = new List<string>();
		int correct = 0;
		for (int i = 0; i < AnswerSlots; i++)
		{
			options.Add(answerFields[i].text);
			if (correctToggles[i].isOn)
				correct = i;
		}

		if (!QuizBank.TryAdd(questionField.text, options, correct, out string error))
		{
			SetStatus(error, new Color(1f, 0.55f, 0.4f));
			return;
		}

		questionField.text = "";
		for (int i = 0; i < AnswerSlots; i++)
			answerFields[i].text = "";
		correctToggles[0].isOn = true;
		SetStatus("Saved.", new Color(0.55f, 0.9f, 0.6f));
		RefreshList();
	}

	void RefreshList()
	{
		for (int i = listContent.childCount - 1; i >= 0; i--)
			Destroy(listContent.GetChild(i).gameObject);

		int count = QuizBank.Count;
		countLabel.text = count == 1 ? "1 saved question" : count + " saved questions";
		if (count == 0)
		{
			Text empty = CreateLabel(listContent, "No questions yet.", 22, FontStyle.Italic, TextAnchor.UpperLeft, new Color(0.7f, 0.74f, 0.8f));
			empty.gameObject.AddComponent<LayoutElement>().preferredHeight = 40f;
			return;
		}

		for (int i = 0; i < count; i++)
			CreateRow(i, QuizBank.Get(i));
	}

	void CreateRow(int index, QuizQuestionData entry)
	{
		GameObject row = CreateUi("QuestionRow", listContent);
		Image bg = row.AddComponent<Image>();
		bg.color = new Color(0.18f, 0.22f, 0.28f, 1f);
		LayoutElement element = row.AddComponent<LayoutElement>();
		element.preferredHeight = 92f;
		element.minHeight = 92f;

		string right = entry.options != null && entry.correctIndex >= 0 && entry.correctIndex < entry.options.Length
			? entry.options[entry.correctIndex]
			: "?";
		Text label = CreateLabel(row.transform, entry.question + "\nRight answer: " + right, 20, FontStyle.Normal, TextAnchor.UpperLeft, Color.white);
		RectTransform labelRect = label.rectTransform;
		labelRect.anchorMin = Vector2.zero;
		labelRect.anchorMax = Vector2.one;
		labelRect.offsetMin = new Vector2(12f, 8f);
		labelRect.offsetMax = new Vector2(-120f, -8f);

		Button delete = CreateButton(row.transform, "Delete", Vector2.zero, new Vector2(96f, 36f), new Color(0.45f, 0.18f, 0.18f));
		RectTransform deleteRect = delete.GetComponent<RectTransform>();
		deleteRect.anchorMin = new Vector2(1f, 0.5f);
		deleteRect.anchorMax = new Vector2(1f, 0.5f);
		deleteRect.pivot = new Vector2(1f, 0.5f);
		deleteRect.anchoredPosition = new Vector2(-12f, 0f);
		int captured = index;
		delete.onClick.AddListener(() =>
		{
			QuizBank.RemoveAt(captured);
			SetStatus("Deleted.", new Color(1f, 0.85f, 0.45f));
			RefreshList();
		});
	}

	void SetStatus(string message, Color color)
	{
		statusLabel.text = message;
		statusLabel.color = color;
	}

	InputField CreateField(Transform parent, string placeholder, Vector2 position, Vector2 size)
	{
		GameObject go = CreateUi(placeholder, parent);
		Place(go.GetComponent<RectTransform>(), position, size, new Vector2(0f, 1f));
		Image image = go.AddComponent<Image>();
		image.color = new Color(0.95f, 0.96f, 0.97f, 1f);
		InputField field = go.AddComponent<InputField>();

		Text text = CreateLabel(go.transform, "", 22, FontStyle.Normal, TextAnchor.MiddleLeft, new Color(0.1f, 0.12f, 0.16f));
		StretchInset(text.rectTransform, 10f, 6f);
		Text hint = CreateLabel(go.transform, placeholder, 22, FontStyle.Italic, TextAnchor.MiddleLeft, new Color(0.45f, 0.48f, 0.52f));
		StretchInset(hint.rectTransform, 10f, 6f);

		field.textComponent = text;
		field.placeholder = hint;
		field.lineType = InputField.LineType.SingleLine;
		field.characterLimit = placeholder == "Question" ? 180 : 80;
		return field;
	}

	Toggle CreateCorrectToggle(Transform parent, ToggleGroup group, Vector2 position)
	{
		GameObject go = CreateUi("Correct", parent);
		Place(go.GetComponent<RectTransform>(), position, new Vector2(64f, 46f), new Vector2(0f, 1f));
		Toggle toggle = go.AddComponent<Toggle>();
		toggle.group = group;
		toggle.targetGraphic = go.AddComponent<Image>();
		toggle.targetGraphic.color = new Color(0.25f, 0.3f, 0.36f, 1f);

		GameObject mark = CreateUi("Mark", go.transform);
		Image markImage = mark.AddComponent<Image>();
		markImage.color = new Color(0.3f, 0.75f, 0.45f, 1f);
		RectTransform markRect = mark.GetComponent<RectTransform>();
		markRect.anchorMin = new Vector2(0.2f, 0.2f);
		markRect.anchorMax = new Vector2(0.8f, 0.8f);
		markRect.offsetMin = Vector2.zero;
		markRect.offsetMax = Vector2.zero;
		toggle.graphic = markImage;
		return toggle;
	}

	Button CreateButton(Transform parent, string label, Vector2 position, Vector2 size, Color color)
	{
		GameObject go = CreateUi(label, parent);
		Place(go.GetComponent<RectTransform>(), position, size, new Vector2(0f, 1f));
		Image image = go.AddComponent<Image>();
		image.color = color;
		Button button = go.AddComponent<Button>();
		button.targetGraphic = image;
		Text text = CreateLabel(go.transform, label, 20, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
		Stretch(text.rectTransform);
		return button;
	}

	Text CreateLabel(Transform parent, string value, int size, FontStyle style, TextAnchor anchor, Color color)
	{
		GameObject go = CreateUi("Label", parent);
		Text text = go.AddComponent<Text>();
		text.font = font;
		text.text = value;
		text.fontSize = size;
		text.fontStyle = style;
		text.alignment = anchor;
		text.color = color;
		text.horizontalOverflow = HorizontalWrapMode.Wrap;
		text.verticalOverflow = VerticalWrapMode.Overflow;
		text.raycastTarget = false;
		return text;
	}

	static GameObject CreateUi(string name, Transform parent)
	{
		GameObject go = new GameObject(name, typeof(RectTransform));
		go.transform.SetParent(parent, false);
		return go;
	}

	static void Place(RectTransform rect, Vector2 position, Vector2 size, Vector2 anchor)
	{
		rect.anchorMin = anchor;
		rect.anchorMax = anchor;
		rect.pivot = new Vector2(0f, 1f);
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

	static void StretchInset(RectTransform rect, float x, float y)
	{
		rect.anchorMin = Vector2.zero;
		rect.anchorMax = Vector2.one;
		rect.offsetMin = new Vector2(x, y);
		rect.offsetMax = new Vector2(-x, -y);
	}

	static void EnsureEventSystem()
	{
		if (FindAnyObjectByType<EventSystem>() != null)
			return;

		GameObject eventSystem = new GameObject("EventSystem");
		eventSystem.AddComponent<EventSystem>();
		eventSystem.AddComponent<InputSystemUIInputModule>();
	}
}
