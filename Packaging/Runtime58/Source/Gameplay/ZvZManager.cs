using UnityEngine;

public class ZvZManager : MonoBehaviour
{
	public static ZvZManager Instance;

	private const int SpawnCost = 25;

	private const float CoreZ = 60f;

	private const int IncomePerSec = 10;

	private readonly Core[] cores = new Core[2];

	private PlayerController player;

	private LanManager lan;

	private bool authority;

	private int myTeam;

	private float nextIncome;

	private float matchTime;

	private float nextEnemySpawn;

	private int winner = -1;

	private bool over;

	private void Awake()
	{
		Instance = this;
	}

	private void Start()
	{
		player = Object.FindFirstObjectByType<PlayerController>();
		lan = LanManager.Instance;
		bool flag = lan != null && lan.Active;
		authority = !flag || lan.IsHost;
		myTeam = ((flag && !lan.IsHost) ? 1 : 0);
		Vector3 vector = Ground(0f, -60f);
		Vector3 vector2 = Ground(0f, 60f);
		cores[0] = Core.Create(vector, 0);
		cores[1] = Core.Create(vector2, 1);
		Vector3 vector3 = ((myTeam == 0) ? vector : vector2);
		Vector3 vector4 = ((myTeam == 0) ? vector2 : vector);
		Vector3 vector5 = vector3 + new Vector3(5f, 1.6f, (myTeam == 0) ? 5f : (-5f));
		if (player != null)
		{
			CharacterController component = player.GetComponent<CharacterController>();
			if (component != null)
			{
				component.enabled = false;
			}
			player.transform.position = vector5;
			Vector3 forward = vector4 - vector3;
			forward.y = 0f;
			if (forward.sqrMagnitude > 0.01f)
			{
				player.transform.rotation = Quaternion.LookRotation(forward);
			}
			if (component != null)
			{
				component.enabled = true;
			}
			player.Metal = 100;
		}
		GameBootstrap.BaseSpawn = vector5;
		GameBootstrap.HasBaseSpawn = true;
		if (authority)
		{
			PlaceWalls(vector2, 1);
			PlaceWalls(vector, 0);
			nextEnemySpawn = Time.time + 8f;
		}
	}

	private static Vector3 Ground(float x, float z)
	{
		return new Vector3(x, GameBootstrap.Hill(x, z), z);
	}

	private void PlaceWalls(Vector3 core, int team)
	{
		float num = ((team == 0) ? 6f : (-6f));
		for (int i = -1; i <= 1; i++)
		{
			float x = core.x + (float)i * 3f;
			float z = core.z + num;
			GameObject gameObject = Buildable.Create(3, new Vector3(x, GameBootstrap.Hill(x, z), z), Quaternion.identity, null);
			Buildable buildable = ((gameObject != null) ? gameObject.GetComponent<Buildable>() : null);
			if (buildable != null)
			{
				buildable.Team = team;
				buildable.LoadState(1, 9999f, 0);
			}
		}
	}

	private void Update()
	{
		if (over)
		{
			return;
		}
		matchTime += Time.deltaTime;
		if (player != null && Time.time >= nextIncome)
		{
			nextIncome = Time.time + 1f;
			player.AddMetal(10);
		}
		if (player != null && Input.GetKeyDown(KeyCode.G) && player.Metal >= 25)
		{
			player.AddMetal(-25);
			if (authority)
			{
				SpawnZombie(myTeam, Zombie.Kind.Normal);
			}
			else
			{
				lan.SendZvZSpawn();
			}
		}
		if (authority)
		{
			if (lan != null && lan.Active)
			{
				int num = lan.TakeZvZSpawns();
				for (int i = 0; i < num; i++)
				{
					SpawnZombie(1, Zombie.Kind.Normal);
				}
				lan.HostZvZActive = true;
				lan.HostZvZCore0 = ((cores[0] != null) ? cores[0].Health : 0f);
				lan.HostZvZCore1 = ((cores[1] != null) ? cores[1].Health : 0f);
				lan.HostZvZWinner = winner;
			}
			else if (cores[1] != null && Time.time >= nextEnemySpawn)
			{
				float num2 = Mathf.Max(2f, 6f - matchTime / 60f);
				nextEnemySpawn = Time.time + num2;
				int num3 = 1 + (int)(matchTime / 45f);
				for (int j = 0; j < num3; j++)
				{
					SpawnZombie(1, PickEnemyKind());
				}
			}
		}
		else if (lan != null)
		{
			if (cores[0] != null)
			{
				cores[0].Health = lan.ZvZCore0;
			}
			if (cores[1] != null)
			{
				cores[1].Health = lan.ZvZCore1;
			}
			if (lan.ZvZWinner >= 0)
			{
				winner = lan.ZvZWinner;
				over = true;
				FreeCursor();
			}
		}
	}

	private void SpawnZombie(int team, Zombie.Kind kind)
	{
		Core core = cores[team];
		if (!(core == null))
		{
			float z = ((team == 0) ? 7f : (-7f));
			Vector3 pos = core.transform.position + new Vector3(Random.Range(-4f, 4f), 1f, z);
			pos.y = GameBootstrap.Hill(pos.x, pos.z) + 1f;
			Zombie zombie = Zombie.Create(pos, kind);
			if (zombie != null)
			{
				zombie.team = team;
			}
		}
	}

	private Zombie.Kind PickEnemyKind()
	{
		float value = Random.value;
		if (matchTime > 90f && value < 0.18f)
		{
			return Zombie.Kind.Tank;
		}
		if (matchTime > 45f && value < 0.35f)
		{
			return Zombie.Kind.Runner;
		}
		return Zombie.Kind.Normal;
	}

	public Core CoreOf(int team)
	{
		if (team < 0 || team >= 2)
		{
			return null;
		}
		return cores[team];
	}

	public void OnCoreDestroyed(int team)
	{
		if (!over)
		{
			over = true;
			winner = ((team != 1) ? 1 : 0);
			if (lan != null && lan.Active)
			{
				lan.HostZvZActive = true;
				lan.HostZvZWinner = winner;
			}
			Time.timeScale = 1f;
			FreeCursor();
		}
	}

	private static void FreeCursor()
	{
		Cursor.lockState = CursorLockMode.None;
		Cursor.visible = true;
	}

	private void OnGUI()
	{
		UI.Begin();
		float num = UI.W * 0.5f;
		DrawCoreBar(20f, Lang.T("ТВОЁ ЯДРО", "YOUR CORE"), cores[myTeam], new Color(0.35f, 0.65f, 1f));
		DrawCoreBar(UI.W - 360f, Lang.T("ВРАЖЕСКОЕ ЯДРО", "ENEMY CORE"), cores[1 - myTeam], new Color(1f, 0.45f, 0.35f));
		GUIStyle style = new GUIStyle(GUI.skin.label)
		{
			fontSize = 16,
			fontStyle = FontStyle.Bold,
			alignment = TextAnchor.MiddleCenter,
			wordWrap = true
		};
		Rect position = new Rect(num - 470f, UI.H - 150f, 940f, 50f);
		GUI.color = new Color(0f, 0f, 0f, 0.55f);
		GUI.DrawTexture(position, Texture2D.whiteTexture);
		GUI.color = new Color(0.75f, 1f, 0.75f);
		GUI.Label(position, Lang.T($"G — выпустить зомби ({25} мет.)    •    снеси вражеское ядро    •    Q — стройка/защита", $"G — release a zombie ({25} metal)    •    destroy the enemy core    •    Q — build/defend"), style);
		GUI.color = Color.white;
		if (over)
		{
			bool flag = winner == myTeam;
			GUI.color = new Color(0f, 0f, 0f, 0.72f);
			GUI.DrawTexture(new Rect(0f, 0f, UI.W, UI.H), Texture2D.whiteTexture);
			GUI.color = Color.white;
			GUIStyle style2 = new GUIStyle(GUI.skin.label)
			{
				fontSize = 64,
				fontStyle = FontStyle.Bold,
				alignment = TextAnchor.MiddleCenter
			};
			GUI.color = (flag ? new Color(0.5f, 1f, 0.5f) : new Color(1f, 0.5f, 0.5f));
			GUI.Label(new Rect(0f, UI.H * 0.38f, UI.W, 90f), flag ? Lang.T("ПОБЕДА!", "VICTORY!") : Lang.T("ПОРАЖЕНИЕ", "DEFEAT"), style2);
			GUI.color = Color.white;
			GUIStyle style3 = new GUIStyle(GUI.skin.button)
			{
				fontSize = 20,
				fontStyle = FontStyle.Bold
			};
			if (EngineerUI.Button(new Rect(num - 110f, UI.H * 0.38f + 110f, 220f, 44f), Lang.T("В меню", "To menu"), style3) && GameRoot.Instance != null)
			{
				GameRoot.Instance.ExitToMenu();
			}
		}
	}

	private void DrawCoreBar(float x, string label, Core c, Color col)
	{
		if (!(c == null))
		{
			GUIStyle style = new GUIStyle(GUI.skin.label)
			{
				fontSize = 15,
				fontStyle = FontStyle.Bold
			};
			GUI.color = Color.white;
			GUI.Label(new Rect(x, 16f, 340f, 20f), label, style);
			float num = Mathf.Clamp01(c.Health / c.MaxHealth);
			GUI.color = new Color(0f, 0f, 0f, 0.6f);
			GUI.DrawTexture(new Rect(x, 38f, 340f, 22f), Texture2D.whiteTexture);
			GUI.color = col;
			GUI.DrawTexture(new Rect(x, 38f, 340f * num, 22f), Texture2D.whiteTexture);
			GUI.color = Color.white;
			GUIStyle style2 = new GUIStyle(GUI.skin.label)
			{
				fontSize = 13,
				fontStyle = FontStyle.Bold,
				alignment = TextAnchor.MiddleCenter
			};
			GUI.Label(new Rect(x, 38f, 340f, 22f), $"{Mathf.CeilToInt(c.Health)} / {Mathf.CeilToInt(c.MaxHealth)}", style2);
		}
	}
}
