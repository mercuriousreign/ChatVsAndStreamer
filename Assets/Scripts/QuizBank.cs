using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class QuizQuestionData
{
	public string question;
	public string[] options;
	public int correctIndex;
}

[Serializable]
public class QuizBankFile
{
	public QuizQuestionData[] questions = new QuizQuestionData[0];
}

/// <summary>
/// Questions written in the Quiz Maker scene. Saved on this computer so every
/// gameplay scene can load them. The door asks for a random one.
/// </summary>
public static class QuizBank
{
	const string FileName = "quiz-bank.json";

	static QuizBankFile data;
	static int lastPick = -1;

	public static int Count
	{
		get
		{
			Load();
			return data.questions == null ? 0 : data.questions.Length;
		}
	}

	public static QuizQuestionData Get(int index)
	{
		Load();
		if (data.questions == null || index < 0 || index >= data.questions.Length)
			return null;
		return data.questions[index];
	}

	public static bool TryAdd(string question, IList<string> options, int correctIndex, out string error)
	{
		if (!TryBuild(question, options, correctIndex, out QuizQuestionData entry, out error))
			return false;

		Load();
		var next = new List<QuizQuestionData>();
		if (data.questions != null)
			next.AddRange(data.questions);
		next.Add(entry);
		data.questions = next.ToArray();
		Save();
		return true;
	}

	public static void RemoveAt(int index)
	{
		Load();
		if (data.questions == null || index < 0 || index >= data.questions.Length)
			return;

		var next = new List<QuizQuestionData>(data.questions);
		next.RemoveAt(index);
		data.questions = next.ToArray();
		if (lastPick == index)
			lastPick = -1;
		else if (lastPick > index)
			lastPick--;
		Save();
	}

	public static QuizPrompt PickRandom()
	{
		Load();
		if (data.questions == null || data.questions.Length == 0)
			return null;

		int index = UnityEngine.Random.Range(0, data.questions.Length);
		if (data.questions.Length > 1 && index == lastPick)
			index = (index + 1) % data.questions.Length;
		lastPick = index;

		QuizQuestionData entry = data.questions[index];
		return new QuizPrompt
		{
			question = entry.question,
			options = (string[])entry.options.Clone(),
			correctIndex = entry.correctIndex
		};
	}

	public static bool TryBuild(string question, IList<string> options, int correctIndex, out QuizQuestionData entry, out string error)
	{
		entry = null;
		error = null;
		question = question == null ? "" : question.Trim();
		if (question.Length == 0)
		{
			error = "Write a question first.";
			return false;
		}

		var filled = new List<string>();
		int mappedCorrect = -1;
		for (int i = 0; i < options.Count; i++)
		{
			string option = options[i] == null ? "" : options[i].Trim();
			if (option.Length == 0)
				continue;
			if (i == correctIndex)
				mappedCorrect = filled.Count;
			filled.Add(option);
		}

		if (filled.Count < 2)
		{
			error = "Add at least two answers.";
			return false;
		}

		if (mappedCorrect < 0)
		{
			error = "The right answer box is empty. Type that answer, or mark a different one.";
			return false;
		}

		entry = new QuizQuestionData
		{
			question = question,
			options = filled.ToArray(),
			correctIndex = mappedCorrect
		};
		return true;
	}

	static void Load()
	{
		if (data != null)
			return;

		data = new QuizBankFile();
		string path = Path.Combine(Application.persistentDataPath, FileName);
		if (!File.Exists(path))
			return;

		try
		{
			QuizBankFile loaded = JsonUtility.FromJson<QuizBankFile>(File.ReadAllText(path));
			if (loaded != null && loaded.questions != null)
				data = loaded;
		}
		catch (Exception e)
		{
			Debug.LogWarning("[QuizBank] Could not read " + path + ": " + e.Message);
		}
	}

	static void Save()
	{
		string path = Path.Combine(Application.persistentDataPath, FileName);
		try
		{
			File.WriteAllText(path, JsonUtility.ToJson(data, true));
		}
		catch (Exception e)
		{
			Debug.LogWarning("[QuizBank] Could not save " + path + ": " + e.Message);
		}
	}
}
