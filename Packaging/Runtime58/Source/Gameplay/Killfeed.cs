using System.Collections.Generic;
using UnityEngine;

public static class Killfeed
{
	private struct Entry
	{
		public string killer;

		public string victim;

		public float time;

		public Color col;
	}

	private const int MaxLines = 6;

	private const float Life = 5f;

	private const float Fade = 1f;

	private static readonly List<Entry> Entries = new List<Entry>();

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void Reset()
	{
		Entries.Clear();
	}

	public static string VictimName(Zombie.Kind k)
	{
		return k switch
		{
			Zombie.Kind.Pistol => Lang.T("стрелок", "gunner"), 
			Zombie.Kind.Tank => Lang.T("танк", "tank"), 
			Zombie.Kind.Grenadier => Lang.T("гранатомётчик", "grenadier"), 
			Zombie.Kind.Runner => Lang.T("бегун", "runner"), 
			Zombie.Kind.Bloater => Lang.T("вздутый", "bloater"), 
			Zombie.Kind.Screamer => Lang.T("крикун", "screamer"), 
			Zombie.Kind.Brute => Lang.T("громила", "brute"), 
			Zombie.Kind.Shade => Lang.T("тень", "shade"), 
			Zombie.Kind.Crawler => Lang.T("ползун", "crawler"), 
			Zombie.Kind.Howler => Lang.T("ревун", "howler"), 
			Zombie.Kind.Armor => Lang.T("танк зомби", "zombie tank"), 
			_ => Lang.T("зомби", "zombie"), 
		};
	}

	public static void Add(string killer, Zombie.Kind victim)
	{
		Add(killer, VictimName(victim));
	}

	public static void Add(string killer, string victim)
	{
		bool flag = !string.IsNullOrEmpty(killer) && (killer == "ВЫ" || killer == "YOU");
		Entry item = new Entry
		{
			killer = (string.IsNullOrEmpty(killer) ? Lang.T("оборона", "defense") : killer),
			victim = victim,
			time = Time.unscaledTime,
			col = (flag ? new Color(1f, 0.95f, 0.5f) : new Color(0.8f, 0.9f, 1f))
		};
		Entries.Add(item);
		if (Entries.Count > 6)
		{
			Entries.RemoveAt(0);
		}
	}

	public static void Draw()
	{
		if (Entries.Count == 0)
		{
			return;
		}
		float unscaledTime = Time.unscaledTime;
		for (int num = Entries.Count - 1; num >= 0; num--)
		{
			if (unscaledTime - Entries[num].time > 5f)
			{
				Entries.RemoveAt(num);
			}
		}
		if (Entries.Count != 0)
		{
			GUIStyle style = new GUIStyle(GUI.skin.label)
			{
				fontSize = 15,
				fontStyle = FontStyle.Bold,
				alignment = TextAnchor.MiddleRight,
				wordWrap = false
			};
			float num2 = 380f;
			float num3 = 22f;
			float x = UI.W - num2 - 12f;
			float num4 = 108f;
			for (int num5 = Entries.Count - 1; num5 >= 0; num5--)
			{
				Entry entry = Entries[num5];
				float num6 = unscaledTime - entry.time;
				float a = ((num6 > 4f) ? Mathf.Clamp01((5f - num6) / 1f) : 1f);
				GUI.color = new Color(entry.col.r, entry.col.g, entry.col.b, a);
				GUI.Label(new Rect(x, num4, num2, num3), entry.killer + "  ⚔  " + entry.victim, style);
				num4 += num3 + 2f;
			}
			GUI.color = Color.white;
		}
	}
}
