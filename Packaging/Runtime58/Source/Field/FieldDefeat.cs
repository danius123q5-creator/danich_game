using UnityEngine;

public static class FieldDefeat
{
	public static void Remove(GameObject root)
	{
		Collider[] componentsInChildren = root.GetComponentsInChildren<Collider>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].enabled = false;
		}
		Object.Destroy(root);
	}

	public static bool Active()
	{
		if (GameRoot.BaseLost && !GameRoot.InMenu && !GameRoot.Sandbox && !GameRoot.Infinite && !GameRoot.IsZvZ && !GameRoot.IsPvp && !DeathTrain.Active)
		{
			return !EndgameCinematic.Active;
		}
		return false;
	}

	public static void Freeze()
	{
		Time.timeScale = 0f;
		Cursor.lockState = CursorLockMode.None;
		Cursor.visible = true;
		if (Input.GetKeyDown(KeyCode.Escape))
		{
			Leave();
		}
	}

	public static void Leave()
	{
		Time.timeScale = 1f;
		GameRoot.Instance.ExitToMenu();
	}

	public static void Draw()
	{
		int depth = GUI.depth;
		GUI.depth = -3000;
		try
		{
			Color color = GUI.color;
			GUI.color = new Color(0.04f, 0.055f, 0.065f, 0.92f);
			GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
			GUI.color = color;
			float num = Mathf.Min(Screen.width - 24, 450);
			float num2 = ((float)Screen.width - num) / 2f;
			float num3 = (float)Screen.height * 0.41f;
			GUI.Label(style: new GUIStyle(GUI.skin.label)
			{
				fontSize = 30,
				alignment = TextAnchor.MiddleCenter,
				fontStyle = FontStyle.Bold
			}, position: new Rect(num2, num3, num, 50f), text: Lang.T("База потеряна", "Base lost"));
			GUI.Label(style: new GUIStyle(GUI.skin.label)
			{
				fontSize = 17,
				alignment = TextAnchor.MiddleCenter
			}, position: new Rect(num2, num3 + 50f, num, 36f), text: Lang.T("Основной раздатчик уничтожен", "The base dispenser was destroyed"));
			if (GUI.Button(new Rect(num2 + num * 0.2f, num3 + 104f, num * 0.6f, 44f), Lang.T("В главное меню", "Main menu")))
			{
				Leave();
			}
		}
		finally
		{
			GUI.depth = depth;
		}
	}
}
