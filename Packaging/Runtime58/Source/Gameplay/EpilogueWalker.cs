using UnityEngine;
using UnityEngine.Rendering;

public class EpilogueWalker : MonoBehaviour
{
	public bool CanMove;

	public Camera Cam;

	private CharacterController cc;

	private Transform cam;

	private float pitch;

	private float vSpeed;

	private const float Speed = 3.2f;

	private const float Sens = 2.2f;

	private const float Gravity = 20f;

	private void Awake()
	{
		cc = base.gameObject.AddComponent<CharacterController>();
		cc.height = 1.7f;
		cc.radius = 0.34f;
		cc.center = new Vector3(0f, 0.85f, 0f);
		GameObject gameObject = new GameObject("EpilogueCamera");
		gameObject.tag = "MainCamera";
		cam = gameObject.transform;
		cam.SetParent(base.transform, worldPositionStays: false);
		cam.localPosition = new Vector3(0f, 1.55f, 0f);
		Cam = gameObject.AddComponent<Camera>();
		Cam.clearFlags = CameraClearFlags.Skybox;
		Cam.backgroundColor = new Color(0.02f, 0.03f, 0.07f);
		Shader shader = Shader.Find("Skybox/Procedural");
		if (shader != null)
		{
			Material material = new Material(shader);
			if (material.HasProperty("_SkyTint"))
			{
				material.SetColor("_SkyTint", new Color(0.02f, 0.03f, 0.06f));
			}
			if (material.HasProperty("_GroundColor"))
			{
				material.SetColor("_GroundColor", new Color(0.01f, 0.01f, 0.03f));
			}
			if (material.HasProperty("_AtmosphereThickness"))
			{
				material.SetFloat("_AtmosphereThickness", 0.35f);
			}
			if (material.HasProperty("_Exposure"))
			{
				material.SetFloat("_Exposure", 0.55f);
			}
			RenderSettings.skybox = material;
		}
		GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
		FieldScene.Changed(obj);
		Object.Destroy(obj.GetComponent<Collider>());
		obj.name = "StarDome";
		obj.transform.SetParent(cam, worldPositionStays: false);
		obj.transform.localPosition = Vector3.zero;
		obj.transform.localScale = new Vector3(-600f, 600f, 600f);
		Material material2 = new Material(GameBootstrap.LineShader());
		Texture2D texture2D = SimEscape.MakeStarfield();
		if (material2.HasProperty("_BaseMap"))
		{
			material2.SetTexture("_BaseMap", texture2D);
		}
		if (material2.HasProperty("_MainTex"))
		{
			material2.SetTexture("_MainTex", texture2D);
		}
		material2.mainTexture = texture2D;
		if (material2.HasProperty("_Cull"))
		{
			material2.SetFloat("_Cull", 0f);
		}
		material2.EnableKeyword("_EMISSION");
		if (material2.HasProperty("_EmissionColor"))
		{
			material2.SetColor("_EmissionColor", Color.white);
		}
		if (material2.HasProperty("_EmissionMap"))
		{
			material2.SetTexture("_EmissionMap", texture2D);
		}
		obj.GetComponent<Renderer>().material = material2;
		obj.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
		Cam.nearClipPlane = 0.04f;
		Cam.farClipPlane = 900f;
		gameObject.AddComponent<AudioListener>();
	}

	private void Update()
	{
		if (CanMove)
		{
			float yAngle = Input.GetAxis("Mouse X") * 2.2f;
			float num = Input.GetAxis("Mouse Y") * 2.2f;
			base.transform.Rotate(0f, yAngle, 0f, Space.Self);
			pitch = Mathf.Clamp(pitch - num, -85f, 85f);
			cam.localRotation = Quaternion.Euler(pitch, 0f, 0f);
			float axisRaw = Input.GetAxisRaw("Horizontal");
			float axisRaw2 = Input.GetAxisRaw("Vertical");
			Vector3 vector = base.transform.right * axisRaw + base.transform.forward * axisRaw2;
			if (vector.sqrMagnitude > 1f)
			{
				vector.Normalize();
			}
			if (cc.isGrounded && vSpeed < 0f)
			{
				vSpeed = -2f;
			}
			vSpeed -= 20f * Time.deltaTime;
			cc.Move((vector * 3.2f + Vector3.up * vSpeed) * Time.deltaTime);
		}
	}
}
