using System;
using UnityEngine;

public class FreeCam : MonoBehaviour
{
	public static bool Vklyuchena;

	private const float SkorostBaza = 14f;

	private const float SkorostShift = 4f;

	private const float DlinaLucha = 140f;

	private PlayerController pc;

	private Camera cam;

	private Transform camT;

	private Transform bylRoditel;

	private Vector3 bylaPoziciya;

	private Quaternion bylPovorot;

	private float skorost = 14f;

	private float yaw;

	private float pitch;

	private bool ccBylVklyuchen = true;

	private GameObject risunok;

	private LineRenderer[] luchi;

	private LineRenderer kolco;

	private LineRenderer[] granica;

	private void Awake()
	{
		pc = GetComponent<PlayerController>();
	}

	private void OnDisable()
	{
		if (Vklyuchena)
		{
			Vyklyuchit();
		}
	}

	private void Update()
	{
		if (DeathTrain.Active != null)
		{
			return;
		}
		if (Input.GetKeyDown(KeyCode.B))
		{
			if (Vklyuchena)
			{
				Vyklyuchit();
			}
			else
			{
				Vklyuchit();
			}
		}
		if (Vklyuchena)
		{
			Letim();
			RisuemZrenie();
		}
	}

	private void Vklyuchit()
	{
		cam = Camera.main;
		if (!(cam == null))
		{
			camT = cam.transform;
			WorldCuller.ZamerCp = camT.position;
			WorldCuller.ZamerCf = camT.forward;
			WorldCuller.ZamorozhenVzglyad = true;
			bylRoditel = camT.parent;
			bylaPoziciya = camT.localPosition;
			bylPovorot = camT.localRotation;
			camT.SetParent(null, worldPositionStays: true);
			Vector3 eulerAngles = camT.eulerAngles;
			yaw = eulerAngles.y;
			pitch = eulerAngles.x;
			if (pitch > 180f)
			{
				pitch -= 360f;
			}
			if (pc != null)
			{
				pc.enabled = false;
			}
			CharacterController component = GetComponent<CharacterController>();
			if (component != null)
			{
				ccBylVklyuchen = component.enabled;
				component.enabled = false;
			}
			Cursor.lockState = CursorLockMode.Locked;
			Cursor.visible = false;
			Vklyuchena = true;
			SozdatRisunok();
		}
	}

	private void Vyklyuchit()
	{
		Vklyuchena = false;
		WorldCuller.ZamorozhenVzglyad = false;
		if (camT != null)
		{
			camT.SetParent(bylRoditel, worldPositionStays: false);
			camT.localPosition = bylaPoziciya;
			camT.localRotation = bylPovorot;
		}
		if (pc != null)
		{
			pc.enabled = true;
		}
		CharacterController component = GetComponent<CharacterController>();
		if (component != null)
		{
			component.enabled = ccBylVklyuchen;
		}
		if (risunok != null)
		{
			UnityEngine.Object.Destroy(risunok);
		}
		risunok = null;
		luchi = null;
		kolco = null;
	}

	private void Letim()
	{
		if (camT == null)
		{
			Vyklyuchit();
			return;
		}
		float num = Input.GetAxisRaw("Mouse X") * 2.2f;
		float num2 = Input.GetAxisRaw("Mouse Y") * 2.2f;
		yaw += num;
		pitch = Mathf.Clamp(pitch - num2, -89f, 89f);
		camT.rotation = Quaternion.Euler(pitch, yaw, 0f);
		float axis = Input.GetAxis("Mouse ScrollWheel");
		if (Mathf.Abs(axis) > 0.01f)
		{
			skorost = Mathf.Clamp(skorost * (1f + axis * 3f), 2f, 200f);
		}
		Vector3 zero = Vector3.zero;
		if (Input.GetKey(KeyCode.W))
		{
			zero += camT.forward;
		}
		if (Input.GetKey(KeyCode.S))
		{
			zero -= camT.forward;
		}
		if (Input.GetKey(KeyCode.D))
		{
			zero += camT.right;
		}
		if (Input.GetKey(KeyCode.A))
		{
			zero -= camT.right;
		}
		if (Input.GetKey(KeyCode.Space))
		{
			zero += Vector3.up;
		}
		if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.LeftAlt))
		{
			zero -= Vector3.up;
		}
		float num3 = skorost * (Input.GetKey(KeyCode.LeftShift) ? 4f : 1f);
		camT.position += zero.normalized * num3 * Time.unscaledDeltaTime;
	}

	private void SozdatRisunok()
	{
		risunok = new GameObject("ЗрениеИгрока");
		Material material = new Material(Shader.Find("Sprites/Default"));
		luchi = new LineRenderer[5];
		float startWidth;
		Color startColor;
		for (int i = 0; i < luchi.Length; i++)
		{
			GameObject obj = new GameObject("луч" + i);
			obj.transform.SetParent(risunok.transform, worldPositionStays: false);
			LineRenderer lineRenderer = obj.AddComponent<LineRenderer>();
			lineRenderer.material = material;
			lineRenderer.positionCount = 2;
			lineRenderer.useWorldSpace = true;
			bool flag = i == 4;
			startWidth = (lineRenderer.endWidth = (flag ? 0.22f : 0.12f));
			lineRenderer.startWidth = startWidth;
			startColor = (lineRenderer.endColor = (flag ? Color.white : new Color(0.2f, 1f, 0.4f, 0.85f)));
			lineRenderer.startColor = startColor;
			luchi[i] = lineRenderer;
		}
		granica = new LineRenderer[2];
		for (int j = 0; j < 2; j++)
		{
			GameObject obj2 = new GameObject("granica" + j);
			obj2.transform.SetParent(risunok.transform, worldPositionStays: false);
			LineRenderer lineRenderer2 = obj2.AddComponent<LineRenderer>();
			lineRenderer2.material = material;
			lineRenderer2.positionCount = 2;
			lineRenderer2.useWorldSpace = true;
			startWidth = (lineRenderer2.endWidth = 0.16f);
			lineRenderer2.startWidth = startWidth;
			startColor = (lineRenderer2.endColor = new Color(1f, 0.25f, 0.2f, 0.9f));
			lineRenderer2.startColor = startColor;
			granica[j] = lineRenderer2;
		}
		GameObject gameObject = new GameObject("ближняя зона");
		gameObject.transform.SetParent(risunok.transform, worldPositionStays: false);
		kolco = gameObject.AddComponent<LineRenderer>();
		kolco.material = material;
		kolco.useWorldSpace = true;
		kolco.loop = true;
		kolco.positionCount = 48;
		LineRenderer lineRenderer3 = kolco;
		startWidth = (kolco.endWidth = 0.15f);
		lineRenderer3.startWidth = startWidth;
		LineRenderer lineRenderer4 = kolco;
		startColor = (kolco.endColor = new Color(1f, 0.85f, 0.2f, 0.8f));
		lineRenderer4.startColor = startColor;
	}

	private void RisuemZrenie()
	{
		if (luchi == null || cam == null)
		{
			return;
		}
		Vector3 zamerCp = WorldCuller.ZamerCp;
		Vector3 zamerCf = WorldCuller.ZamerCf;
		Vector3 vector = Vector3.Cross(Vector3.up, zamerCf).normalized;
		if (vector.sqrMagnitude < 0.0001f)
		{
			vector = Vector3.right;
		}
		Vector3 normalized = Vector3.Cross(zamerCf, vector).normalized;
		float num = Mathf.Tan(cam.fieldOfView * 0.5f * (MathF.PI / 180f));
		float num2 = num * cam.aspect;
		int num3 = 0;
		for (int i = -1; i <= 1; i += 2)
		{
			for (int j = -1; j <= 1; j += 2)
			{
				Vector3 normalized2 = (zamerCf + vector * (num2 * (float)i) + normalized * (num * (float)j)).normalized;
				luchi[num3].SetPosition(0, zamerCp);
				luchi[num3].SetPosition(1, zamerCp + normalized2 * 140f);
				num3++;
			}
		}
		luchi[4].SetPosition(0, zamerCp);
		luchi[4].SetPosition(1, zamerCp + zamerCf * 140f);
		if (granica != null)
		{
			float f = Mathf.Acos(Mathf.Clamp(WorldCuller.PorogSzadi, -1f, 1f));
			for (int k = 0; k < 2; k++)
			{
				float num4 = ((k == 0) ? 1f : (-1f));
				Vector3 normalized3 = (zamerCf * Mathf.Cos(f) + vector * num4 * Mathf.Sin(f)).normalized;
				granica[k].SetPosition(0, zamerCp);
				granica[k].SetPosition(1, zamerCp + normalized3 * 140f);
			}
		}
		if (kolco != null)
		{
			int positionCount = kolco.positionCount;
			for (int l = 0; l < positionCount; l++)
			{
				float f2 = (float)l * MathF.PI * 2f / (float)positionCount;
				kolco.SetPosition(l, zamerCp + new Vector3(Mathf.Cos(f2), 0f, Mathf.Sin(f2)) * 18f);
			}
		}
	}

	private void OnGUI()
	{
		if (Vklyuchena)
		{
			GUIStyle gUIStyle = new GUIStyle(GUI.skin.label)
			{
				fontSize = 16,
				fontStyle = FontStyle.Bold
			};
			gUIStyle.normal.textColor = new Color(0.4f, 1f, 0.5f);
			GUI.Label(new Rect(20f, 20f, 900f, 26f), Lang.T("СВОБОДНАЯ КАМЕРА · рез заморожен на точке игрока (зелёные лучи — его обзор)", "FREE CAMERA · culling frozen at the player's viewpoint (green rays = his view)"), gUIStyle);
			int schetVsego = WorldCuller.SchetVsego;
			int schetRisuem = WorldCuller.SchetRisuem;
			float num = ((schetVsego > 0) ? ((float)schetRisuem * 100f / (float)schetVsego) : 0f);
			GUIStyle gUIStyle2 = new GUIStyle(gUIStyle);
			gUIStyle2.normal.textColor = new Color(1f, 0.85f, 0.3f);
			GUI.Label(new Rect(20f, 72f, 1100f, 26f), Lang.T($"построек {schetVsego} · рисуется {schetRisuem} ({num:0.0}%) · за спиной {WorldCuller.SchetSzadi} · за стеной {WorldCuller.SchetZaslon} · сбоку {WorldCuller.SchetBok} · по дальности {WorldCuller.SchetDalyu}", $"buildings {schetVsego} · drawn {schetRisuem} ({num:0.0}%) · behind {WorldCuller.SchetSzadi} · occluded {WorldCuller.SchetZaslon} · side {WorldCuller.SchetBok} · far {WorldCuller.SchetDalyu}"), gUIStyle2);
			GUI.Label(new Rect(20f, 98f, 1100f, 26f), Lang.T("красная черта — угол, с которого постройка считается «за спиной»", "red line = the angle where a building counts as behind you"), gUIStyle2);
			GUI.Label(new Rect(20f, 46f, 900f, 26f), Lang.T($"B — выйти · WASD — лететь · мышь — вертеть · Space/Ctrl — вверх/вниз · Shift — быстрее ({skorost:0} м/с)", $"B — exit · WASD/Space/Ctrl — fly · Shift — faster · wheel — speed ({skorost:0} m/s)"), gUIStyle);
		}
	}
}
