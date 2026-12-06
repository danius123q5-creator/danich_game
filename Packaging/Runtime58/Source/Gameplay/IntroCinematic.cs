using UnityEngine;

public class IntroCinematic : MonoBehaviour
{
	private enum Phase
	{
		Approach,
		Drop,
		Depart,
		Handover
	}

	public static bool Active;

	private Phase phase;

	private float t;

	private PlayerController player;

	private CharacterController cc;

	private Transform cam;

	private Transform heli;

	private Transform rotor;

	private Transform tailRotor;

	private Transform playerParent0;

	private Vector3 camLocal0;

	private Quaternion camRot0;

	private Vector3 ground;

	private Vector3 hover;

	private Vector3 departVel;

	public static void Begin()
	{
		if (!Active && (!(LanManager.Instance != null) || !LanManager.Instance.Active || LanManager.Instance.IsHost))
		{
			new GameObject("IntroCinematic").AddComponent<IntroCinematic>();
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
		cam = ((Camera.main != null) ? Camera.main.transform : null);
		ground = ((player != null) ? player.transform.position : GameBootstrap.RandomSpawnPoint());
		ground.y = GameBootstrap.Hill(ground.x, ground.z) + 1.1f;
		hover = ground + Vector3.up * 4.5f;
		Vector3 vector = new Vector3(0.7f, 0f, -0.7f);
		Vector3 vector2 = hover + vector * 120f + Vector3.up * 45f;
		BuildHeli();
		heli.position = vector2;
		heli.rotation = Quaternion.LookRotation(Flat(hover - vector2));
		if (player != null)
		{
			player.enabled = false;
			cc = player.GetComponent<CharacterController>();
			if (cc != null)
			{
				cc.enabled = false;
			}
			playerParent0 = player.transform.parent;
			player.transform.SetParent(heli, worldPositionStays: true);
			player.transform.position = heli.position + Vector3.down * 1f;
		}
		if (cam != null)
		{
			camLocal0 = cam.localPosition;
			camRot0 = cam.localRotation;
			cam.SetParent(null, worldPositionStays: true);
			Vector3 vector3 = heli.position + heli.rotation * new Vector3(6f, 4f, -12f);
			cam.position = vector3;
			cam.rotation = Quaternion.LookRotation(heli.position + heli.forward * 8f - vector3);
		}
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

	private void Update()
	{
		if (heli == null)
		{
			Active = false;
			Object.Destroy(base.gameObject);
			return;
		}
		float deltaTime = Time.deltaTime;
		t += deltaTime;
		SpinRotors(deltaTime);
		switch (phase)
		{
		case Phase.Approach:
			Approach(deltaTime);
			break;
		case Phase.Drop:
			Drop(deltaTime);
			break;
		case Phase.Depart:
			Depart(deltaTime);
			break;
		case Phase.Handover:
			Handover();
			break;
		}
	}

	private void Approach(float dt)
	{
		heli.position = Vector3.MoveTowards(heli.position, hover, 28f * dt);
		Vector3 forward = Flat(hover - heli.position);
		if (forward.sqrMagnitude > 0.001f)
		{
			heli.rotation = Quaternion.Slerp(heli.rotation, Quaternion.LookRotation(forward), 2f * dt);
		}
		Vector3 wantPos = heli.position + heli.rotation * new Vector3(6f, 4f, -12f);
		DriveCamera(wantPos, heli.position + heli.forward * 8f, 3f * dt);
		if ((heli.position - hover).sqrMagnitude < 1.5f || t > 8f)
		{
			phase = Phase.Drop;
			t = 0f;
		}
	}

	private void Drop(float dt)
	{
		heli.position = Vector3.MoveTowards(heli.position, hover, 6f * dt);
		if (player != null && player.transform.parent == heli)
		{
			player.transform.SetParent(playerParent0, worldPositionStays: true);
			player.transform.position = ground;
		}
		Vector3 wantPos = ground + new Vector3(-4f, 1.8f, -4f);
		DriveCamera(wantPos, hover, 3f * dt);
		if (t > 2.5f)
		{
			phase = Phase.Depart;
			t = 0f;
		}
	}

	private void Depart(float dt)
	{
		if (departVel == Vector3.zero)
		{
			departVel = Flat(heli.position - ground) * 22f + Vector3.up * 9f;
		}
		heli.position += departVel * dt;
		Vector3 forward = Flat(departVel);
		if (forward.sqrMagnitude > 0.001f)
		{
			heli.rotation = Quaternion.Slerp(heli.rotation, Quaternion.LookRotation(forward), 2f * dt);
		}
		Vector3 wantPos = ground + new Vector3(-2f, 2f, -3f);
		DriveCamera(wantPos, heli.position, 2.5f * dt);
		if (t > 4.5f)
		{
			phase = Phase.Handover;
		}
	}

	private void Handover()
	{
		if (player != null)
		{
			if (cc != null)
			{
				cc.enabled = true;
			}
			player.enabled = true;
		}
		if (cam != null && player != null)
		{
			cam.SetParent(player.transform, worldPositionStays: false);
			cam.localPosition = camLocal0;
			cam.localRotation = camRot0;
		}
		if (heli != null)
		{
			Object.Destroy(heli.gameObject);
		}
		Active = false;
		Object.Destroy(base.gameObject);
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
		heli = new GameObject("InsertionHeli").transform;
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
		if (phase != Phase.Handover)
		{
			UI.Begin();
			GUIStyle style = new GUIStyle(GUI.skin.label)
			{
				fontSize = 26,
				fontStyle = FontStyle.Bold,
				alignment = TextAnchor.MiddleCenter
			};
			GUI.color = new Color(0.85f, 0.95f, 0.85f);
			GUI.Label(new Rect(0f, UI.H - 92f, UI.W, 40f), Lang.T("Высадка в зону карантина…", "Deploying into the quarantine zone…"), style);
			GUI.color = Color.white;
		}
	}
}
