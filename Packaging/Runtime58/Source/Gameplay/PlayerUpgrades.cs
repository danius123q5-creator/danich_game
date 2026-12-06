using System.Collections.Generic;
using UnityEngine;

public partial class PlayerUpgrades : MonoBehaviour
{
	private class Branch
	{
		public string Id;

		public string NameRu;

		public string NameEn;

		public string DescRu;

		public string DescEn;

		public int Level;

		public int MaxLevel = 5;

		public int BaseCost;

		public float Step;

		public string Req;

		public int ReqLevel;
	}

	public static float SpeedMult = 1f;

	public static float JumpMult = 1f;

	public static float FireRateMult = 1f;

	public static float BuildSpeedMult = 1f;

	private static readonly List<Branch> Tree = new List<Branch>
	{
		new Branch
		{
			Id = "speed",
			NameRu = "Скорость бега",
			NameEn = "Move speed",
			DescRu = "Быстрее бегаешь — успеваешь чинить стены между волнами.",
			DescEn = "Run faster — repair walls between waves in time.",
			BaseCost = 250,
			Step = 0.1f
		},
		new Branch
		{
			Id = "jump",
			NameRu = "Прыжок",
			NameEn = "Jump",
			DescRu = "Выше прыжок: запрыгиваешь на платформы без лестниц.",
			DescEn = "Higher jump: reach platforms without ladders.",
			BaseCost = 300,
			Step = 0.12f,
			Req = "speed",
			ReqLevel = 2
		},
		new Branch
		{
			Id = "fire",
			NameRu = "Скорострельность",
			NameEn = "Fire rate",
			DescRu = "Реже пауза между выстрелами. Работает со всеми стволами.",
			DescEn = "Shorter pause between shots. Works with every gun.",
			BaseCost = 400,
			Step = 0.1f
		},
		new Branch
		{
			Id = "build",
			NameRu = "Скорость стройки",
			NameEn = "Build speed",
			DescRu = "Постройки встают быстрее — успеваешь достроить до подхода орды.",
			DescEn = "Buildings finish faster — beat the horde to the wall.",
			BaseCost = 350,
			Step = 0.12f,
			Req = "fire",
			ReqLevel = 1
		}
	};

	public static bool MenuOpen { get; private set; }

	private static Branch Get(string id)
	{
		return Tree.Find((Branch b) => b.Id == id);
	}

	private static int CostOf(Branch b)
	{
		return Mathf.RoundToInt((float)b.BaseCost * Mathf.Pow(1.6f, b.Level));
	}

	private static bool Unlocked(Branch b)
	{
		if (string.IsNullOrEmpty(b.Req))
		{
			return true;
		}
		Branch branch = Get(b.Req);
		if (branch != null)
		{
			return branch.Level >= b.ReqLevel;
		}
		return false;
	}

	private static void Recalc()
	{
		SpeedMult = 1f + (float)Get("speed").Level * Get("speed").Step;
		JumpMult = 1f + (float)Get("jump").Level * Get("jump").Step;
		FireRateMult = 1f + (float)Get("fire").Level * Get("fire").Step;
		BuildSpeedMult = 1f + (float)Get("build").Level * Get("build").Step;
	}

	public static void ResetAll()
	{
		foreach (Branch item in Tree)
		{
			item.Level = 0;
		}
		Recalc();
		MenuOpen = false;
	}

	private void Update()
	{
		if (!GameRoot.IsPlaying)
		{
			MenuOpen = false;
			return;
		}
		if (Input.GetKeyDown(KeyCode.K))
		{
			MenuOpen = !MenuOpen;
			Cursor.lockState = ((!MenuOpen) ? CursorLockMode.Locked : CursorLockMode.None);
			Cursor.visible = MenuOpen;
		}
		if (MenuOpen && Input.GetKeyDown(KeyCode.Escape))
		{
			MenuOpen = false;
			Cursor.lockState = CursorLockMode.Locked;
			Cursor.visible = false;
		}
	}

	private void OnGUI()
	{
		if (!MenuOpen || !GameRoot.IsPlaying)
		{
			return;
		}
		UI.Begin();
		EngineerUI.ModalBackdrop("ИНЖЕНЕРНАЯ ПАНЕЛЬ");
		PlayerController playerController = Object.FindAnyObjectByType<PlayerController>();
		int num = ((playerController != null) ? playerController.Metal : 0);
		float num2 = Mathf.Min(760f, UI.W * 0.52f);
		float num3 = 470f;
		float num4 = UI.W * 0.74f - num2 * 0.5f;
		float num5 = (UI.H - num3) * 0.5f;
		GUI.color = new Color(0f, 0f, 0f, 0.85f);
		GUI.Box(new Rect(num4, num5, num2, num3), GUIContent.none);
		GUI.color = Color.white;
		GUI.Label(new Rect(num4 + 20f, num5 + 14f, num2 - 40f, 30f), Lang.T("УЛУЧШЕНИЯ  ·  металл: " + num, "UPGRADES  ·  metal: " + num));
		GUI.Label(new Rect(num4 + 20f, num5 + num3 - 30f, num2 - 40f, 24f), Lang.T("K или Esc — закрыть", "K or Esc — close"));
		float num6 = num5 + 56f;
		foreach (Branch item in Tree)
		{
			bool flag = Unlocked(item);
			bool flag2 = item.Level >= item.MaxLevel;
			int num7 = CostOf(item);
			string text = "";
			for (int i = 0; i < item.MaxLevel; i++)
			{
				text += ((i < item.Level) ? "■" : "□");
			}
			GUI.color = (flag ? Color.white : new Color(1f, 1f, 1f, 0.45f));
			GUI.Label(new Rect(num4 + 20f, num6, 300f, 24f), Lang.T(item.NameRu, item.NameEn) + "   " + text);
			GUI.Label(new Rect(num4 + 20f, num6 + 22f, num2 - 220f, 22f), flag ? Lang.T(item.DescRu, item.DescEn) : Lang.T("Откроется: " + Lang.T(Get(item.Req).NameRu, Get(item.Req).NameEn) + " ур. " + item.ReqLevel, "Unlocks at: " + Get(item.Req).NameEn + " lvl " + item.ReqLevel));
			GUI.color = Color.white;
			Rect rect = new Rect(num4 + num2 - 190f, num6 + 2f, 170f, 40f);
			if (flag2)
			{
				GUI.Label(rect, Lang.T("  максимум", "  maxed"));
			}
			else if (!flag)
			{
				GUI.Label(rect, Lang.T("  закрыто", "  locked"));
			}
			else
			{
				bool flag3 = (GUI.enabled = num >= num7);
				if (EngineerUI.Button(rect, (flag3 ? "" : Lang.T("не хватает: ", "need: ")) + num7 + Lang.T(" мет.", " metal")))
				{
					playerController.Metal -= num7;
					item.Level++;
					Recalc();
				}
				GUI.enabled = true;
			}
			num6 += 96f;
		}
	}
}
