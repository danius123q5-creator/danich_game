using System;
using System.Collections.Generic;
using UnityEngine;

public class TutorialManager : MonoBehaviour
{
	public static TutorialManager Instance;

	public static int HighlightBuild = -1;

	private const int TotalSteps = 12;

	private PlayerController player;

	private Vector3 spawnPos;

	private Refinery tutRefinery;

	private int step;

	private float stepTime;

	private float nearDispenser;

	private bool waveSpawned;

	private bool done;

	private static readonly string[] Hints = new string[13]
	{
		Lang.T("Добро пожаловать! Быстрое обучение: основы управления, базы и экономики.", "Welcome! A quick tutorial: the basics of controls, your base and the economy."),
		Lang.T("WASD — идти, мышь — крутить камеру. Пройди немного вперёд.", "WASD to move, mouse to look around. Walk forward a little."),
		Lang.T("Зажми Q — меню построек разбито на категории (СТРОЙКА, ДОБЫЧА, ЛОГИСТИКА, ТУРЕЛИ, ПВО, ЛОВУШКИ, ТЯЖЁЛОЕ). Выбери РАЗДАТЧИК (подсвечен) и поставь его ЛКМ. Это сердце базы — если его уничтожат, игра окончена. Защищай его!", "Hold Q — the build menu is split into categories (CONSTRUCTION, EXTRACTION, LOGISTICS, TURRETS, AIR DEFENSE, TRAPS, HEAVY). Pick the DISPENSER (highlighted) and place it with LMB. It's the heart of your base — if it's destroyed, the game is over. Defend it!"),
		Lang.T("Встань вплотную к раздатчику: он лечит, даёт металл и пополняет патроны.", "Stand right next to the dispenser: it heals you, gives metal and refills ammo."),
		Lang.T("Впереди стоит НПЗ. Подойди и постой рядом с ним, чтобы ЗАХВАТИТЬ (зомби рядом мешают захвату).", "There's an OIL REFINERY ahead. Walk up and stand next to it to CAPTURE it (nearby zombies block the capture)."),
		Lang.T("Захвачено! НПЗ даёт НЕФТЬ — на ней работают супер-пушки (Тесла, Орбиталка). ШАХТЫ дают металл. Точки захватывай и ОБОРОНЯЙ — или построй свои НЕФТ. ВЫШКУ / БУРОВУЮ (захват не нужен). Труба/конвейер тянутся линией (зажми ЛКМ у источника, веди к базе) — идут по осям и делают УГОЛ (не по диагонали), R выбирает сторону поворота. Дозатор/чан у базы сами выдают ресурс. Чем больше источников на сети — тем больше потока.", "Captured! A refinery yields OIL — it powers super-weapons (Tesla, Orbital Strike). MINES yield metal. Capture points and DEFEND them — or build your own OIL DERRICK / DRILL RIG (no capture needed). Pipes/conveyors run in a line (hold LMB at the source, drag to the base) — they follow the axes and turn a CORNER (not diagonally), R picks which side the corner is on. The dispenser/vat at the base output the resource. The more sources on the network — the more flow."),
		Lang.T("Построй СТЕНУ (подсвечена) — она задержит зомби. Совет: зажми ЛКМ и проведи линию — стена встанет целым РЯДОМ за раз. Клавиша R поворачивает постройку на 90°.", "Build a WALL (highlighted) — it holds the zombies back. Tip: hold LMB and drag a line to lay a whole ROW at once. Press R to rotate a piece 90°."),
		Lang.T("Построй ТУРЕЛЬ (подсвечена) — она стреляет по зомби сама. Турели, ловушки и стены тоже можно тянуть ЛКМ рядами и ставить прямо НА верх стен.", "Build a TURRET (highlighted) — it fires at zombies on its own. Turrets, traps and walls can also be dragged in rows with LMB, and placed right ON TOP of walls."),
		Lang.T("Построй ВЕРТ. ЛЕСТНИЦУ (подсвечена) и заберись наверх: встань вплотную и держи W.", "Build a VERT. LADDER (highlighted) and climb up: stand right against it and hold W."),
		Lang.T("Построй ЗИП-ЛАЙН (подсвечен), но не кликом, а ТЯНИ: зажми ЛКМ в одной точке, доведи до другой — трос натянется ровно между ними. ПКМ ставит следующую точку, и так линия идёт дальше звено за звеном. Конец нового троса сам ПРИЛИПАЕТ к чужому, если тот в 2 метрах. Чтобы прокатиться — встань у конца троса и нажми E: поедешь по ВСЕЙ линии, а на развилке свернёшь туда, КУДА СМОТРИШЬ. F/Space/E — спрыгнуть.", "Build a ZIP-LINE (highlighted) — but drag it, don't just click: hold LMB at one point, pull to another, and the cable spans exactly between them. RMB drops the next point, so the line runs on link by link. A new cable end SNAPS to an existing one within 2 metres. To ride, stand at a cable end and press E: you travel the WHOLE line, and at a fork you turn WHERE YOU LOOK. F/Space/E to drop off."),
		Lang.T("Между волнами идёт ПОДГОТОВКА. Нажми J, чтобы начать волну раньше за бонус металла.", "Between waves there's a PREP phase. Press J to start the wave early for a metal bonus."),
		Lang.T("Защити базу! Уничтожь всех зомби — турель и твоя пушка помогут.", "Defend the base! Destroy every zombie — your turret and your gun will help."),
		Lang.T("Готово! Ты освоил основы и экономику. Обучение завершено — удачи в обороне!", "Done! You've learned the basics and the economy. Tutorial complete — good luck defending!")
	};

	private static GUIStyle _head;

	private static GUIStyle _body;

	private static GUIStyle _btn;

	private void Awake()
	{
		Instance = this;
	}

	private void Start()
	{
		player = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
		if (player != null)
		{
			spawnPos = player.transform.position;
		}
		HighlightBuild = -1;
		step = 0;
		stepTime = 0f;
		Vector3 groundPos = spawnPos + new Vector3(15f, 0f, 6f);
		groundPos.y = GameBootstrap.Hill(groundPos.x, groundPos.z);
		tutRefinery = Refinery.Create(groundPos);
	}

	private void OnDestroy()
	{
		if (Instance == this)
		{
			Instance = null;
		}
		HighlightBuild = -1;
	}

	private void Update()
	{
		if (done || player == null)
		{
			return;
		}
		stepTime += Time.deltaTime;
		switch (step)
		{
		case 0:
			HighlightBuild = -1;
			if (stepTime > 6f || (stepTime > 2f && Input.anyKeyDown))
			{
				Advance();
			}
			break;
		case 1:
			HighlightBuild = -1;
			if (Flat(player.transform.position - spawnPos).magnitude > 6f)
			{
				Advance();
			}
			break;
		case 2:
			HighlightBuild = 1;
			EnsureMetal(110);
			if (HasBuilding(1))
			{
				Advance();
			}
			break;
		case 3:
		{
			HighlightBuild = -1;
			Buildable buildable = NearestBuilt(1);
			if (buildable != null && Flat(player.transform.position - buildable.transform.position).magnitude < 3.5f)
			{
				nearDispenser += Time.deltaTime;
			}
			if (nearDispenser > 3f)
			{
				Advance();
			}
			break;
		}
		case 4:
			HighlightBuild = -1;
			if (tutRefinery == null || tutRefinery.Captured)
			{
				Advance();
			}
			break;
		case 5:
			HighlightBuild = -1;
			if (stepTime > 9f || (stepTime > 3f && Input.anyKeyDown))
			{
				Advance();
			}
			break;
		case 6:
			HighlightBuild = 3;
			EnsureMetal(40);
			if (HasBuilding(3))
			{
				Advance();
			}
			break;
		case 7:
			HighlightBuild = 0;
			EnsureMetal(150);
			if (HasBuilding(0))
			{
				Advance();
			}
			break;
		case 8:
		{
			HighlightBuild = 20;
			EnsureMetal(45);
			Vector3 position = player.transform.position;
			if ((HasBuilding(20) || HasBuilding(23)) && position.y - GameBootstrap.Hill(position.x, position.z) > 2.5f)
			{
				Advance();
			}
			break;
		}
		case 9:
			HighlightBuild = 46;
			EnsureMetal(200);
			if (HasDraggedZip())
			{
				Advance();
			}
			break;
		case 10:
			HighlightBuild = -1;
			if (Input.GetKeyDown(KeyCode.J))
			{
				Advance();
			}
			break;
		case 11:
			HighlightBuild = -1;
			if (!waveSpawned)
			{
				SpawnPracticeWave();
				waveSpawned = true;
			}
			if (waveSpawned && (Zombie.All.Count == 0 || stepTime > 120f))
			{
				ClearZombies();
				Advance();
			}
			break;
		default:
			HighlightBuild = -1;
			PlayerPrefs.SetInt("tutorial_done", 1);
			PlayerPrefs.Save();
			done = true;
			break;
		}
	}

	private void Advance()
	{
		step++;
		stepTime = 0f;
	}

	private void EnsureMetal(int amount)
	{
		if (player != null && player.Metal < amount)
		{
			player.AddMetal(amount - player.Metal);
		}
	}

	private static Vector3 Flat(Vector3 v)
	{
		v.y = 0f;
		return v;
	}

	private static bool HasBuilding(int type)
	{
		foreach (Buildable item in Buildable.All)
		{
			if (item != null && item.Type == type && !item.IsPuppet)
			{
				return true;
			}
		}
		return false;
	}

	private static bool HasDraggedZip()
	{
		foreach (ZipLine item in ZipLine.All)
		{
			if (item != null && !item.IsPuppet && item.Manual)
			{
				return true;
			}
		}
		return false;
	}

	private Buildable NearestBuilt(int type)
	{
		Buildable result = null;
		float num = float.MaxValue;
		foreach (Buildable item in Buildable.All)
		{
			if (!(item == null) && item.Type == type && !item.Building && !item.IsPuppet)
			{
				float sqrMagnitude = (item.transform.position - player.transform.position).sqrMagnitude;
				if (sqrMagnitude < num)
				{
					num = sqrMagnitude;
					result = item;
				}
			}
		}
		return result;
	}

	private void SpawnPracticeWave()
	{
		for (int i = 0; i < 4; i++)
		{
			float f = (float)i * (MathF.PI / 2f) + 0.6f;
			float x = player.transform.position.x + Mathf.Cos(f) * 18f;
			float z = player.transform.position.z + Mathf.Sin(f) * 18f;
			Zombie zombie = Zombie.Create(new Vector3(x, GameBootstrap.Hill(x, z) + 1f, z));
			if (zombie != null)
			{
				zombie.TakeDamage(55f);
			}
		}
	}

	private static void ClearZombies()
	{
		foreach (Zombie item in new List<Zombie>(Zombie.All))
		{
			if (item != null)
			{
				item.TakeDamage(999999f);
			}
		}
	}

	private void OnGUI()
	{
		if (player == null)
		{
			return;
		}
		UI.Begin();
		float num = UI.W * 0.5f;
		GUI.color = new Color(0f, 0f, 0f, 0.75f);
		GUI.DrawTexture(new Rect(num - 520f, 60f, 1040f, 132f), Texture2D.whiteTexture);
		GUI.color = Color.white;
		if (_head == null)
		{
			_head = new GUIStyle(GUI.skin.label)
			{
				fontSize = 19,
				fontStyle = FontStyle.Bold,
				alignment = TextAnchor.MiddleCenter
			};
		}
		if (_body == null)
		{
			_body = new GUIStyle(GUI.skin.label)
			{
				fontSize = 21,
				fontStyle = FontStyle.Bold,
				alignment = TextAnchor.MiddleCenter,
				wordWrap = true
			};
		}
		if (_btn == null)
		{
			_btn = new GUIStyle(GUI.skin.button)
			{
				fontSize = 15,
				fontStyle = FontStyle.Bold
			};
		}
		int num2 = Mathf.Clamp(step, 0, Hints.Length - 1);
		GUI.color = new Color(0.6f, 0.95f, 0.6f);
		GUI.Label(new Rect(num - 510f, 66f, 1020f, 26f), done ? Lang.T("ОБУЧЕНИЕ ЗАВЕРШЕНО", "TUTORIAL COMPLETE") : Lang.T($"ОБУЧЕНИЕ — шаг {Mathf.Min(step + 1, 12)}/{12}", $"TUTORIAL — step {Mathf.Min(step + 1, 12)}/{12}"), _head);
		GUI.color = new Color(1f, 0.97f, 0.8f);
		GUI.Label(new Rect(num - 500f, 94f, 1000f, 92f), Hints[num2], _body);
		GUI.color = Color.white;
		if (done)
		{
			if (EngineerUI.Button(new Rect(num - 110f, 200f, 220f, 38f), Lang.T("В меню", "Menu"), _btn) && GameRoot.Instance != null)
			{
				GameRoot.Instance.ExitToMenu();
			}
		}
		else if (EngineerUI.Button(new Rect(num + 380f, 200f, 140f, 32f), Lang.T("Пропустить ▶", "Skip ▶"), _btn))
		{
			Advance();
		}
	}
}
