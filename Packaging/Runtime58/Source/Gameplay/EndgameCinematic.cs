using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EndgameCinematic : MonoBehaviour
{
	private enum Phase
	{
		Vybor,
		Evac,
		Liftoff,
		Nuke,
		Credits,
		Done
	}

	public static bool Active;

	private Phase phase;

	private float t;

	private float darkness;

	private Transform cam;

	private PlayerController player;

	private Transform heli;

	private Transform rotor;

	private Transform tailRotor;

	private Vector3 landingPos;

	private Vector3 baseCenter;

	private Vector3 heliVel;

	private bool camTaken;

	private float fade;

	private float creditScroll;

	private Color ambient0;

	private readonly List<Buildable> baseBuildings = new List<Buildable>();

	private Transform bomber;

	private Transform bomb;

	private Transform mushroom;

	private Vector3 bomberDir;

	private float bomberSpeed;

	private float bombVel;

	private float detonateAt;

	private float flashAmt;

	private bool bombDropped;

	private bool detonated;

	private bool vyborSdelan;

	private bool finished;

	public static void Begin()
	{
		if (!Active && !GameRoot.IsPvp && (!(LanManager.Instance != null) || !LanManager.Instance.Active || LanManager.Instance.IsHost))
		{
			new GameObject("EndgameCinematic").AddComponent<EndgameCinematic>();
		}
	}

	private void Awake()
	{
		Active = true;
	}

	private void Start()
	{
		Time.timeScale = 1f;
		player = Object.FindFirstObjectByType<PlayerController>();
		if (player != null)
		{
			player.Disarmed = true;
		}
		cam = ((Camera.main != null) ? Camera.main.transform : null);
		ambient0 = RenderSettings.ambientLight;
		baseCenter = ComputeBaseCenter();
		Vector3 vector = ((player != null) ? Flat(player.transform.forward) : Vector3.forward);
		Vector3 vector2 = ((player != null) ? player.transform.position : baseCenter);
		landingPos = vector2 + vector * 30f;
		landingPos.y = GameBootstrap.Hill(landingPos.x, landingPos.z);
		BuildHeli();
		heli.position = landingPos + Vector3.up * 60f;
		SpawnFinalCrowd(vector2, vector);
	}

	private Vector3 ComputeBaseCenter()
	{
		List<Buildable> all = Buildable.All;
		if (all.Count == 0)
		{
			if (!(player != null))
			{
				return Vector3.zero;
			}
			return player.transform.position;
		}
		Vector3 zero = Vector3.zero;
		foreach (Buildable item in all)
		{
			zero += item.transform.position;
		}
		return zero / all.Count;
	}

	private static Vector3 Flat(Vector3 v)
	{
		v.y = 0f;
		if (!(v.sqrMagnitude > 0.001f))
		{
			return Vector3.forward;
		}
		return v.normalized;
	}

	private void SpawnFinalCrowd(Vector3 origin, Vector3 fwd)
	{
		Vector3 vector = origin + fwd * 15f;
		for (int i = 0; i < 28; i++)
		{
			Vector2 vector2 = Random.insideUnitCircle * 16f;
			Vector3 pos = vector + new Vector3(vector2.x, 0f, vector2.y);
			pos.y = GameBootstrap.Hill(pos.x, pos.z) + 1f;
			Zombie.Create(pos, (Random.value < 0.3f) ? Zombie.Kind.Tank : Zombie.Kind.Normal);
		}
	}

	private void Update()
	{
		float deltaTime = Time.deltaTime;
		t += deltaTime;
		SpinRotors(deltaTime);
		switch (phase)
		{
		case Phase.Vybor:
			VyborFazy(deltaTime);
			break;
		case Phase.Evac:
			Evac(deltaTime);
			break;
		case Phase.Liftoff:
			Liftoff(deltaTime);
			break;
		case Phase.Nuke:
			Nuke(deltaTime);
			break;
		case Phase.Credits:
			Credits(deltaTime);
			break;
		case Phase.Done:
			DonePhase(deltaTime);
			break;
		}
		if (detonated)
		{
			WipeZombies();
		}
		if (phase == Phase.Vybor || phase == Phase.Evac)
		{
			darkness = Mathf.Min(1f, darkness + deltaTime / 6f);
		}
		RenderSettings.ambientLight = Color.Lerp(ambient0, new Color(0.05f, 0.05f, 0.08f), darkness);
	}

	private void VyborFazy(float dt)
	{
		Cursor.lockState = CursorLockMode.None;
		Cursor.visible = true;
		if (heli != null)
		{
			Vector3 target = landingPos + Vector3.up * 14f;
			heli.position = Vector3.MoveTowards(heli.position, target, 6f * dt);
			heli.rotation = Quaternion.Slerp(heli.rotation, Quaternion.identity, dt);
		}
	}

	private void VyborKonec()
	{
		vyborSdelan = true;
		Cursor.lockState = CursorLockMode.Locked;
		Cursor.visible = false;
		phase = Phase.Evac;
		t = 0f;
	}

	private void VyborProdolzhit()
	{
		vyborSdelan = true;
		Cursor.lockState = CursorLockMode.Locked;
		Cursor.visible = false;
		GameRoot.Infinite = true;
		if (player != null)
		{
			player.Disarmed = false;
		}
		camTaken = false;
		RenderSettings.ambientLight = ambient0;
		if (heli != null)
		{
			StartCoroutine(HeliUletaet(heli));
		}
		Active = false;
		Object.Destroy(base.gameObject);
	}

	private static IEnumerator HeliUletaet(Transform h)
	{
		Vector3 kuda = h.forward;
		float zhil = 0f;
		while (h != null && zhil < 8f)
		{
			float deltaTime = Time.deltaTime;
			zhil += deltaTime;
			h.position += (kuda * 22f + Vector3.up * 9f) * deltaTime;
			yield return null;
		}
		if (h != null)
		{
			Object.Destroy(h.gameObject);
		}
	}

	private void Evac(float dt)
	{
		Vector3 vector = landingPos + Vector3.up * 1.6f;
		heli.position = Vector3.MoveTowards(heli.position, vector, 12f * dt);
		bool num = (heli.position - vector).sqrMagnitude < 1f;
		bool flag = player != null && Vector3.Distance(Horizon(player.transform.position), Horizon(heli.position)) < 6f;
		if ((num && flag) || t > 45f || (player != null && player.IsDead && t > 6f))
		{
			TakeCamera();
			if (player != null)
			{
				player.enabled = false;
			}
			phase = Phase.Liftoff;
			t = 0f;
		}
	}

	private static Vector3 Horizon(Vector3 v)
	{
		v.y = 0f;
		return v;
	}

	private void TakeCamera()
	{
		if (!camTaken && !(cam == null))
		{
			cam.SetParent(null, worldPositionStays: true);
			camTaken = true;
		}
	}

	private void Liftoff(float dt)
	{
		heli.position += Vector3.up * 6f * dt;
		Vector3 wantPos = baseCenter + new Vector3(0f, 55f, -42f);
		DriveCamera(wantPos, baseCenter, 1.6f * dt);
		if (t > 4f)
		{
			baseBuildings.Clear();
			baseBuildings.AddRange(Buildable.All);
			BuildBomber();
			phase = Phase.Nuke;
			t = 0f;
		}
	}

	private void Nuke(float dt)
	{
		float num = (detonated ? Mathf.Min(t - detonateAt, 7f) : 0f);
		Vector3 wantPos = baseCenter + new Vector3(Mathf.Sin(t * 0.25f) * 5f, 55f + num * 6f, -42f - num * 8f);
		Vector3 lookAt = baseCenter + Vector3.up * num * 4f;
		DriveCamera(wantPos, lookAt, 1.6f * dt);
		if (bomber != null)
		{
			bomber.position += bomberDir * bomberSpeed * dt;
		}
		if (!bombDropped && bomber != null && Vector3.Dot(bomber.position - baseCenter, bomberDir) > -6f)
		{
			bombDropped = true;
			bomb = BuildBomb(bomber.position);
			bombVel = 6f;
		}
		if (bomb != null && !detonated)
		{
			bombVel += 34f * dt;
			bomb.position += Vector3.down * bombVel * dt;
			bomb.Rotate(220f * dt, 0f, 0f, Space.Self);
			if (bomb.position.y <= baseCenter.y + 1.5f)
			{
				Detonate();
			}
		}
		flashAmt = Mathf.MoveTowards(flashAmt, 0f, dt * 1.1f);
		if (mushroom != null)
		{
			mushroom.position += Vector3.up * 7f * dt;
			mushroom.localScale = Vector3.Lerp(mushroom.localScale, Vector3.one * 3.2f, 0.7f * dt);
		}
		if (detonated && t - detonateAt > 8f)
		{
			phase = Phase.Credits;
			t = 0f;
			if (player != null && !player.IsDead)
			{
				Achievements.DefenseAward("base-victory");
			}
		}
		if (t > 16f && !detonated)
		{
			Detonate();
		}
	}

	private void Detonate()
	{
		if (detonated)
		{
			return;
		}
		detonated = true;
		detonateAt = t;
		flashAmt = 1f;
		if (bomb != null)
		{
			Object.Destroy(bomb.gameObject);
		}
		WipeZombies();
		GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
		FieldScene.Changed(obj);
		GameObject gameObject = obj;
		Object.Destroy(gameObject.GetComponent<Collider>());
		if (GameBootstrap.World != null)
		{
			gameObject.transform.SetParent(GameBootstrap.World);
		}
		gameObject.transform.position = baseCenter + Vector3.up * 3f;
		gameObject.transform.localScale = Vector3.one * 5f;
		GameBootstrap.SetColor(gameObject, new Color(1f, 0.85f, 0.45f));
		gameObject.AddComponent<NukeFx>();
		Effects.AirBlast(baseCenter + Vector3.up * 1f, 44f);
		BuildMushroom(baseCenter);
		foreach (Buildable baseBuilding in baseBuildings)
		{
			OrbitalStation orbitalStation = ((baseBuilding != null) ? baseBuilding.GetComponent<OrbitalStation>() : null);
			if (orbitalStation != null)
			{
				orbitalStation.Crash(1.8f);
			}
		}
		for (int num = baseBuildings.Count - 1; num >= 0; num--)
		{
			if (baseBuildings[num] != null)
			{
				Shred(baseBuildings[num], baseCenter, 22f);
			}
		}
	}

	private static void WipeZombies()
	{
		for (int num = Zombie.All.Count - 1; num >= 0; num--)
		{
			if (Zombie.All[num] != null)
			{
				Zombie.All[num].TakeDamage(99999f);
			}
		}
	}

	private void BuildBomber()
	{
		bomber = new GameObject("Tu22").transform;
		if (GameBootstrap.World != null)
		{
			bomber.SetParent(GameBootstrap.World);
		}
		Color c = new Color(0.55f, 0.57f, 0.6f);
		Color c2 = new Color(0.3f, 0.32f, 0.35f);
		Color c3 = new Color(0.25f, 0.35f, 0.45f);
		Prim(bomber, PrimitiveType.Capsule, new Vector3(0f, 0f, 0f), new Vector3(1.3f, 7f, 1.3f), c, new Vector3(90f, 0f, 0f));
		Prim(bomber, PrimitiveType.Cylinder, new Vector3(0f, 0f, 7.2f), new Vector3(0.55f, 1.4f, 0.55f), c, new Vector3(90f, 0f, 0f));
		Prim(bomber, PrimitiveType.Sphere, new Vector3(0f, 0.4f, 5.2f), new Vector3(0.9f, 0.7f, 1.5f), c3);
		Prim(bomber, PrimitiveType.Cube, new Vector3(4.8f, -0.1f, -1.5f), new Vector3(9f, 0.25f, 2.6f), c, new Vector3(0f, 30f, 0f));
		Prim(bomber, PrimitiveType.Cube, new Vector3(-4.8f, -0.1f, -1.5f), new Vector3(9f, 0.25f, 2.6f), c, new Vector3(0f, -30f, 0f));
		Prim(bomber, PrimitiveType.Cylinder, new Vector3(0.95f, 0.3f, -5.6f), new Vector3(0.7f, 1.7f, 0.7f), c2, new Vector3(90f, 0f, 0f));
		Prim(bomber, PrimitiveType.Cylinder, new Vector3(-0.95f, 0.3f, -5.6f), new Vector3(0.7f, 1.7f, 0.7f), c2, new Vector3(90f, 0f, 0f));
		Prim(bomber, PrimitiveType.Cube, new Vector3(0f, 1.8f, -6.4f), new Vector3(0.3f, 3.4f, 2.2f), c, new Vector3(-28f, 0f, 0f));
		Prim(bomber, PrimitiveType.Cube, new Vector3(2.2f, 0.3f, -6.4f), new Vector3(4f, 0.25f, 1.4f), c, new Vector3(0f, 24f, 0f));
		Prim(bomber, PrimitiveType.Cube, new Vector3(-2.2f, 0.3f, -6.4f), new Vector3(4f, 0.25f, 1.4f), c, new Vector3(0f, -24f, 0f));
		bomber.localScale = Vector3.one * 1.7f;
		bomberDir = new Vector3(1f, 0f, 0.18f).normalized;
		bomberSpeed = 65f;
		bomber.position = baseCenter + Vector3.up * 56f - bomberDir * 135f;
		bomber.rotation = Quaternion.LookRotation(bomberDir);
	}

	private Transform BuildBomb(Vector3 at)
	{
		Transform transform = new GameObject("Nuke").transform;
		if (GameBootstrap.World != null)
		{
			transform.SetParent(GameBootstrap.World);
		}
		transform.position = at;
		Prim(transform, PrimitiveType.Capsule, Vector3.zero, new Vector3(0.6f, 1f, 0.6f), new Color(0.2f, 0.22f, 0.24f), new Vector3(90f, 0f, 0f));
		Prim(transform, PrimitiveType.Cube, new Vector3(0f, 0f, -0.7f), new Vector3(0.5f, 0.5f, 0.4f), new Color(0.5f, 0.5f, 0.52f), new Vector3(45f, 0f, 0f));
		return transform;
	}

	private void BuildMushroom(Vector3 at)
	{
		mushroom = new GameObject("Mushroom").transform;
		if (GameBootstrap.World != null)
		{
			mushroom.SetParent(GameBootstrap.World);
		}
		mushroom.position = at + Vector3.up * 2f;
		Color color = new Color(0.26f, 0.23f, 0.21f);
		Color color2 = new Color(0.85f, 0.45f, 0.2f);
		Prim(mushroom, PrimitiveType.Cylinder, new Vector3(0f, 6f, 0f), new Vector3(3f, 6f, 3f), color);
		for (int i = 0; i < 7; i++)
		{
			Vector2 vector = Random.insideUnitCircle * 4.5f;
			Prim(mushroom, PrimitiveType.Sphere, new Vector3(vector.x, 12f + Random.Range(-1f, 1.5f), vector.y), Vector3.one * Random.Range(4f, 6.5f), (i < 2) ? color2 : color);
		}
		mushroom.localScale = Vector3.one * 0.6f;
	}

	private static void Shred(Buildable b, Vector3 blast, float speed)
	{
		b.EmitDestructionVoxels();
		Object.Destroy(b.gameObject);
	}

	private void Credits(float dt)
	{
		if (heliVel == Vector3.zero)
		{
			heliVel = Flat(heli.position - baseCenter) * 18f + Vector3.up * 7f;
		}
		heli.position += heliVel * dt;
		if (cam != null)
		{
			DriveCamera(cam.position, heli.position, 1.5f * dt);
		}
		creditScroll += dt;
		if (t > 8f)
		{
			phase = Phase.Done;
			t = 0f;
		}
	}

	private void DonePhase(float dt)
	{
		fade = Mathf.Min(1f, fade + dt / 2f);
		if (t > 4f && !finished)
		{
			finished = true;
			RenderSettings.ambientLight = ambient0;
			Active = false;
			ExperimentEpilogue.Begin();
			Object.Destroy(base.gameObject);
		}
	}

	private void DriveCamera(Vector3 wantPos, Vector3 lookAt, float k)
	{
		if (!(cam == null))
		{
			cam.position = Vector3.Lerp(cam.position, wantPos, k);
			Vector3 forward = lookAt - cam.position;
			if (forward.sqrMagnitude > 0.001f)
			{
				cam.rotation = Quaternion.Slerp(cam.rotation, Quaternion.LookRotation(forward), k);
			}
		}
	}

	private void BuildHeli()
	{
		heli = new GameObject("EvacHeli").transform;
		if (GameBootstrap.World != null)
		{
			heli.SetParent(GameBootstrap.World);
		}
		Color c = new Color(0.18f, 0.22f, 0.18f);
		Color c2 = new Color(0.12f, 0.13f, 0.12f);
		Prim(heli, PrimitiveType.Capsule, new Vector3(0f, 0f, 0.2f), new Vector3(1.6f, 1.3f, 1.6f), c, new Vector3(90f, 0f, 0f));
		Prim(heli, PrimitiveType.Sphere, new Vector3(0f, 0.1f, 1.3f), new Vector3(1.3f, 1.1f, 1.2f), new Color(0.3f, 0.5f, 0.6f));
		Prim(heli, PrimitiveType.Cube, new Vector3(0f, 0.2f, -2.4f), new Vector3(0.3f, 0.3f, 3f), c);
		Prim(heli, PrimitiveType.Cube, new Vector3(0f, 0.6f, -3.7f), new Vector3(0.2f, 0.7f, 0.4f), c);
		Prim(heli, PrimitiveType.Cube, new Vector3(-1f, -0.9f, 0.2f), new Vector3(0.12f, 0.12f, 2.4f), c2);
		Prim(heli, PrimitiveType.Cube, new Vector3(1f, -0.9f, 0.2f), new Vector3(0.12f, 0.12f, 2.4f), c2);
		rotor = new GameObject("Rotor").transform;
		rotor.SetParent(heli, worldPositionStays: false);
		rotor.localPosition = new Vector3(0f, 1f, 0.2f);
		Prim(rotor, PrimitiveType.Cube, Vector3.zero, new Vector3(0.18f, 0.1f, 7f), c2);
		Prim(rotor, PrimitiveType.Cube, Vector3.zero, new Vector3(7f, 0.1f, 0.18f), c2);
		tailRotor = new GameObject("TailRotor").transform;
		tailRotor.SetParent(heli, worldPositionStays: false);
		tailRotor.localPosition = new Vector3(0.2f, 0.6f, -3.9f);
		Prim(tailRotor, PrimitiveType.Cube, Vector3.zero, new Vector3(0.08f, 1.6f, 0.12f), c2);
	}

	private void SpinRotors(float dt)
	{
		if (rotor != null)
		{
			rotor.Rotate(0f, 1600f * dt, 0f, Space.Self);
		}
		if (tailRotor != null)
		{
			tailRotor.Rotate(1600f * dt, 0f, 0f, Space.Self);
		}
	}

	private static void Prim(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Color c, Vector3 euler = default(Vector3))
	{
		GameObject obj = GameObject.CreatePrimitive(type);
		FieldScene.Changed(obj);
		Object.Destroy(obj.GetComponent<Collider>());
		obj.transform.SetParent(parent, worldPositionStays: false);
		obj.transform.localPosition = pos;
		obj.transform.localEulerAngles = euler;
		obj.transform.localScale = scale;
		GameBootstrap.SetColor(obj, c);
	}

	private void OnGUI()
	{
		UI.Begin();
		float num = UI.W * 0.5f;
		float num2 = UI.H * 0.5f;
		if (phase == Phase.Vybor && !vyborSdelan)
		{
			GUI.color = new Color(0f, 0f, 0f, 0.55f * Mathf.Clamp01(darkness + 0.3f));
			GUI.DrawTexture(new Rect(0f, 0f, UI.W, UI.H), Texture2D.whiteTexture);
			GUI.color = Color.white;
			GUIStyle gUIStyle = new GUIStyle(GUI.skin.label)
			{
				fontSize = 40,
				fontStyle = FontStyle.Bold,
				alignment = TextAnchor.MiddleCenter
			};
			gUIStyle.normal.textColor = new Color(1f, 0.95f, 0.8f);
			GUI.Label(new Rect(0f, num2 - 150f, UI.W, 60f), Lang.T("За вами прилетели", "Your ride is here"), gUIStyle);
			GUIStyle gUIStyle2 = new GUIStyle(GUI.skin.label)
			{
				fontSize = 20,
				alignment = TextAnchor.MiddleCenter,
				wordWrap = true
			};
			gUIStyle2.normal.textColor = new Color(0.8f, 0.85f, 0.9f);
			GUI.Label(new Rect(num - 380f, num2 - 92f, 760f, 60f), Lang.T("Можно улететь и закончить — или остаться и держать базу дальше, без конца.", "Leave and end it — or stay and hold the base, endlessly."), gUIStyle2);
			GUIStyle style = new GUIStyle(GUI.skin.button)
			{
				fontSize = 24,
				fontStyle = FontStyle.Bold
			};
			float num3 = 320f;
			float num4 = 66f;
			GUI.backgroundColor = new Color(0.75f, 0.28f, 0.22f);
			if (EngineerUI.Button(new Rect(num - num3 - 14f, num2 - 10f, num3, num4), Lang.T("ЗАКОНЧИТЬ ИГРУ", "END THE GAME"), style))
			{
				VyborKonec();
			}
			GUI.backgroundColor = new Color(0.28f, 0.6f, 0.35f);
			if (EngineerUI.Button(new Rect(num + 14f, num2 - 10f, num3, num4), Lang.T("ПРОДОЛЖИТЬ ИГРАТЬ", "KEEP PLAYING"), style))
			{
				VyborProdolzhit();
			}
			GUI.backgroundColor = Color.white;
			GUIStyle gUIStyle3 = new GUIStyle(GUI.skin.label)
			{
				fontSize = 16,
				alignment = TextAnchor.MiddleCenter
			};
			gUIStyle3.normal.textColor = new Color(0.65f, 0.65f, 0.7f);
			GUI.Label(new Rect(num - num3 - 14f, num2 + num4 + 2f, num3, 46f), Lang.T("ядерный удар и финал", "nuclear strike, the end"), gUIStyle3);
			GUI.Label(new Rect(num + 14f, num2 + num4 + 2f, num3, 46f), Lang.T("вертолёт улетит, волны не кончатся", "the chopper leaves, waves never stop"), gUIStyle3);
		}
		float num5 = 0f;
		if (phase == Phase.Nuke)
		{
			num5 = 0.2f;
		}
		else if (phase == Phase.Credits)
		{
			num5 = 0.55f;
		}
		else if (phase == Phase.Done)
		{
			num5 = Mathf.Lerp(0.55f, 1f, fade);
		}
		if (num5 > 0f)
		{
			GUI.color = new Color(0f, 0f, 0f, num5);
			GUI.DrawTexture(new Rect(0f, 0f, UI.W, UI.H), Texture2D.whiteTexture);
			GUI.color = Color.white;
		}
		if (flashAmt > 0.001f)
		{
			GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(flashAmt));
			GUI.DrawTexture(new Rect(0f, 0f, UI.W, UI.H), Texture2D.whiteTexture);
			GUI.color = Color.white;
		}
		if (phase == Phase.Nuke && !detonated)
		{
			GUIStyle style2 = new GUIStyle(GUI.skin.label)
			{
				fontSize = 34,
				fontStyle = FontStyle.Bold,
				alignment = TextAnchor.MiddleCenter
			};
			GUI.color = new Color(1f, 0.3f, 0.2f);
			GUI.Label(new Rect(0f, 40f, UI.W, 56f), Lang.T("ЯДЕРНЫЙ УДАР", "NUCLEAR STRIKE"), style2);
			GUI.color = Color.white;
		}
		if (phase == Phase.Evac)
		{
			GUIStyle style3 = new GUIStyle(GUI.skin.label)
			{
				fontSize = 30,
				fontStyle = FontStyle.Bold,
				alignment = TextAnchor.MiddleCenter
			};
			GUI.color = new Color(1f, 0.4f, 0.3f);
			GUI.Label(new Rect(0f, 40f, UI.W, 50f), Lang.T("ЭВАКУАЦИЯ — добегите до вертолёта!", "EVACUATION — reach the chopper!"), style3);
			GUI.color = Color.white;
		}
		if (phase == Phase.Credits || phase == Phase.Done)
		{
			GUIStyle style4 = new GUIStyle(GUI.skin.label)
			{
				fontSize = 54,
				fontStyle = FontStyle.Bold,
				alignment = TextAnchor.MiddleCenter
			};
			GUIStyle style5 = new GUIStyle(GUI.skin.label)
			{
				fontSize = 26,
				fontStyle = FontStyle.Bold,
				alignment = TextAnchor.MiddleCenter
			};
			float num6 = num2 + 120f - creditScroll * 40f;
			GUI.Label(new Rect(0f, num6, UI.W, 70f), "ZOMBIE DEFENSE", style4);
			GUI.Label(new Rect(0f, num6 + 75f, UI.W, 40f), "made by danich", style5);
			GUI.Label(new Rect(0f, num6 + 145f, UI.W, 40f), Lang.T("спасибо за игру!", "thanks for playing!"), style5);
		}
		if (phase == Phase.Done && fade > 0.8f)
		{
			GUIStyle style6 = new GUIStyle(GUI.skin.label)
			{
				fontSize = 60,
				fontStyle = FontStyle.Bold,
				alignment = TextAnchor.MiddleCenter
			};
			GUI.Label(new Rect(0f, num2 - 40f, UI.W, 80f), "THE END", style6);
		}
	}
}
