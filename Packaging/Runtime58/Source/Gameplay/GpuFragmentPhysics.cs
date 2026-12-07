using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class GpuFragmentPhysics : MonoBehaviour
{
	public struct Particle
	{
		public Vector4 positionExpiry;

		public Vector4 velocitySize;

		public Vector4 colorGround;

		public Vector4 rotation;
	}

	private const int Capacity = 1024;

	private static GpuFragmentPhysics instance;

	private ComputeShader compute;

	private ComputeBuffer particles;

	private ComputeBuffer visible;

	private ComputeBuffer args;

	private Material material;

	private Mesh cube;

	private int kernel;

	private int cursor;

	private readonly List<Particle> pending = new List<Particle>(1024);

	private bool Ready
	{
		get
		{
			if (compute != null && particles != null && material != null)
			{
				return material.shader.isSupported;
			}
			return false;
		}
	}

	public static bool Available
	{
		get
		{
			if (SystemInfo.supportsComputeShaders)
			{
				return Ensure();
			}
			return false;
		}
	}

	private static bool Ensure()
	{
		if (instance != null)
		{
			return instance.Ready;
		}
		if (!SystemInfo.supportsComputeShaders)
		{
			return false;
		}
		GameObject gameObject = new GameObject("GPU fragment physics (1024 max)");
		if (GameBootstrap.World != null)
		{
			gameObject.transform.SetParent(GameBootstrap.World, worldPositionStays: false);
		}
		instance = gameObject.AddComponent<GpuFragmentPhysics>();
		return instance.Ready;
	}

	public static bool TrySpawn(Vector3 position, Vector3 velocity, Quaternion rotation, float size, float expiry, float ground, Color color)
	{
		if (!UISettings.RealisticDestruction || !SimulationBackend.UsingGpu || !Available)
		{
			return false;
		}
		if (instance.pending.Count == 1024)
		{
			instance.pending[0] = instance.pending[1023];
			instance.pending.RemoveAt(1023);
		}
		instance.pending.Add(new Particle
		{
			positionExpiry = new Vector4(position.x, position.y, position.z, expiry),
			velocitySize = new Vector4(velocity.x, velocity.y, velocity.z, size),
			colorGround = new Vector4(color.r, color.g, color.b, ground),
			rotation = new Vector4(rotation.x, rotation.y, rotation.z, rotation.w)
		});
		return true;
	}

	private void Awake()
	{
		compute = Resources.Load<ComputeShader>("FragmentPhysics");
		Shader shader = Resources.Load<Shader>("GpuFragments");
		if (!(compute == null) && !(shader == null) && shader.isSupported && SystemInfo.supportsComputeShaders)
		{
			ComputeShader obj = Object.Instantiate(compute);
			FieldScene.Cloned(obj);
			compute = obj;
			kernel = compute.FindKernel("SimulateAndCull");
			particles = new ComputeBuffer(1024, 64);
			particles.SetData(new Particle[1024]);
			visible = new ComputeBuffer(1024, 4, ComputeBufferType.Append);
			visible.SetCounterValue(0u);
			args = new ComputeBuffer(1, 20, ComputeBufferType.DrawIndirect);
			GameObject obj2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
			FieldScene.Changed(obj2);
			GameObject gameObject = obj2;
			gameObject.SetActive(value: false);
			cube = gameObject.GetComponent<MeshFilter>().sharedMesh;
			Object.Destroy(gameObject);
			args.SetData(new uint[5]
			{
				cube.GetIndexCount(0),
				0u,
				cube.GetIndexStart(0),
				cube.GetBaseVertex(0),
				0u
			});
			material = new Material(shader)
			{
				enableInstancing = true
			};
			material.SetBuffer("_Particles", particles);
			material.SetBuffer("_Visible", visible);
			compute.SetBuffer(kernel, "_Particles", particles);
			compute.SetBuffer(kernel, "_Visible", visible);
			compute.SetInt("_Capacity", 1024);
		}
	}

	private void LateUpdate()
	{
		if (!Ready || !UISettings.RealisticDestruction)
		{
			return;
		}
		if (pending.Count > 0)
		{
			int num = Mathf.Min(pending.Count, 1024 - cursor);
			particles.SetData(pending, 0, cursor, num);
			if (num < pending.Count)
			{
				particles.SetData(pending, num, 0, pending.Count - num);
			}
			cursor = (cursor + pending.Count) % 1024;
			pending.Clear();
		}
		Camera camera = NearEffects.Camera;
		Vector3 vector = ((camera != null) ? camera.transform.position : (Vector3.one * 100000f));
		compute.SetInt("_CullEnabled", CullingSettings.Enabled ? 1 : 0);
		compute.SetFloat("_RadiusSquared", Mathf.Min(400f, CullingSettings.Radius * CullingSettings.Radius));
		compute.SetFloat("_ViewCos", CullingSettings.Cosine);
		compute.SetVector("_Forward", (camera != null) ? camera.transform.forward : Vector3.forward);
		compute.SetVectorArray("_Frustum", NearEffects.FrustumVectors);
		visible.SetCounterValue(0u);
		compute.SetVector("_Eye", vector);
		compute.SetFloat("_Now", Time.realtimeSinceStartup);
		compute.SetFloat("_Delta", Mathf.Min(Time.unscaledDeltaTime, 0.05f));
		compute.Dispatch(kernel, 16, 1, 1);
		ComputeBuffer.CopyCount(visible, args, 4);
		if (!(camera == null) && UISettings.RealisticDestruction)
		{
			material.SetFloat("_Now", Time.realtimeSinceStartup);
			Graphics.DrawMeshInstancedIndirect(cube, 0, material, new Bounds(vector, Vector3.one * 40f), args, 0, null, ShadowCastingMode.Off, receiveShadows: false, 0, camera, LightProbeUsage.Off);
		}
	}

	public static int CountForValidation(bool onlyVisible)
	{
		if (instance == null || !instance.Ready)
		{
			return 0;
		}
		if (onlyVisible)
		{
			uint[] array = new uint[5];
			instance.args.GetData(array);
			return (int)array[1];
		}
		Particle[] array2 = new Particle[1024];
		instance.particles.GetData(array2);
		int num = 0;
		Particle[] array3 = array2;
		for (int i = 0; i < array3.Length; i++)
		{
			if (array3[i].positionExpiry.w > Time.realtimeSinceStartup)
			{
				num++;
			}
		}
		return num + instance.pending.Count;
	}

	private void OnDestroy()
	{
		particles?.Release();
		visible?.Release();
		args?.Release();
		if (material != null)
		{
			Object.Destroy(material);
		}
		if (compute != null)
		{
			Object.Destroy(compute);
		}
		if (instance == this)
		{
			instance = null;
		}
	}
}
