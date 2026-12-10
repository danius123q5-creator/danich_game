using System;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class TrainVehicleBlast : MonoBehaviour
{
	private const float Lifetime = 5.6f;

	private const int MaximumActive = 8;

	private static int active;

	private static Material fireMaterial;

	private static Material smokeMaterial;

	private static Material scrapMaterial;

	private float age;

	private Light flash;

	internal static void Emit(Vector3 center, Vector3 velocity, Mesh chassis, Camera camera)
	{
		if (active < 8 && !(camera == null) && !((center - camera.transform.position).sqrMagnitude > 36100f))
		{
			GameObject obj = new GameObject("Raider vehicle explosion");
			obj.transform.SetParent(GameBootstrap.World);
			obj.transform.position = center;
			obj.AddComponent<TrainVehicleBlast>().Begin(velocity * 0.38f, chassis);
		}
	}

	private void Awake()
	{
		active++;
	}

	private void OnDestroy()
	{
		active--;
	}

	private static Material MaterialFor(bool smoke, bool scrap = false)
	{
		if (scrap && scrapMaterial != null)
		{
			return scrapMaterial;
		}
		if (!scrap && smoke && smokeMaterial != null)
		{
			return smokeMaterial;
		}
		if (!scrap && !smoke && fireMaterial != null)
		{
			return fireMaterial;
		}
		Material material = new Material(Shader.Find("Sprites/Default") ?? GameBootstrap.LineShader())
		{
			enableInstancing = true
		};
		material.mainTexture = (scrap ? Texture2D.whiteTexture : PuffTexture(smoke));
		if (scrap)
		{
			scrapMaterial = material;
		}
		else if (smoke)
		{
			smokeMaterial = material;
		}
		else
		{
			fireMaterial = material;
		}
		return material;
	}

	private static Texture2D PuffTexture(bool smoke)
	{
		Texture2D texture2D = new Texture2D(64, 64, TextureFormat.RGBA32, mipChain: false)
		{
			wrapMode = TextureWrapMode.Clamp
		};
		Color32[] array = new Color32[4096];
		for (int i = 0; i < 64; i++)
		{
			for (int j = 0; j < 64; j++)
			{
				Vector2 vector = new Vector2(j, i) / 63f;
				float magnitude = (vector * 2f - Vector2.one).magnitude;
				float num = 0.65f * Mathf.PerlinNoise(vector.x * 5f + 12f, vector.y * 5f + 3f) + 0.35f * Mathf.PerlinNoise(vector.x * 13f, vector.y * 13f + 7f);
				float num2 = Mathf.Clamp01(1f - magnitude);
				float a = Mathf.SmoothStep(0f, 1f, num2 * (1.5f + num * 1.7f));
				float num3 = (smoke ? Mathf.Lerp(0.5f, 1f, num) : Mathf.Lerp(0.58f, 1f, num));
				array[i * 64 + j] = new Color(num3, num3, num3, a);
			}
		}
		texture2D.SetPixels32(array);
		texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		return texture2D;
	}

	private void Begin(Vector3 momentum, Mesh chassis)
	{
		ParticleSystem system = Layer("White-hot core and amber fire", 28, MaterialFor(smoke: false), -0.14f, new Color(1f, 0.91f, 0.5f), new Color(1f, 0.43f, 0.065f), new Color(0.86f, 0.08f, 0.02f));
		for (int i = 0; i < 28; i++)
		{
			Puff(system, Vector3.up * UnityEngine.Random.Range(0f, 0.6f) + UnityEngine.Random.insideUnitSphere * 0.9f, Arc() * UnityEngine.Random.Range(3f, 10f) + momentum, UnityEngine.Random.Range(1.8f, 3.7f), UnityEngine.Random.Range(0.48f, 1.16f));
		}
		ParticleSystem particleSystem = Layer("Copper and gold spark streaks", 48, MaterialFor(smoke: false), 1.2f, new Color(1f, 0.98f, 0.72f), new Color(1f, 0.7f, 0.23f), new Color(1f, 0.16f, 0.045f));
		ParticleSystemRenderer component = particleSystem.GetComponent<ParticleSystemRenderer>();
		component.renderMode = ParticleSystemRenderMode.Stretch;
		component.lengthScale = 3f;
		component.velocityScale = 0.22f;
		for (int j = 0; j < 48; j++)
		{
			Puff(particleSystem, Vector3.up * 0.2f, Arc() * UnityEngine.Random.Range(9, 24) + momentum, UnityEngine.Random.Range(0.09f, 0.25f), UnityEngine.Random.Range(0.6f, 1.7f));
		}
		ParticleSystem system2 = Layer("Rolling sand shock front", 24, MaterialFor(smoke: true), -0.02f, new Color(0.91f, 0.63f, 0.34f), new Color(0.56f, 0.36f, 0.24f), new Color(0.38f, 0.31f, 0.26f));
		for (int k = 0; k < 24; k++)
		{
			float f = (float)k * (MathF.PI / 12f);
			Vector3 vector = new Vector3(Mathf.Sin(f), 0f, Mathf.Cos(f));
			Puff(system2, vector * 0.8f - Vector3.up * 0.72f, vector * UnityEngine.Random.Range(6.5f, 9f) + Vector3.up * 0.55f, UnityEngine.Random.Range(1.1f, 1.8f), UnityEngine.Random.Range(0.95f, 1.65f));
		}
		ParticleSystem system3 = Layer("Rising charcoal and copper smoke", 18, MaterialFor(smoke: true), -0.05f, new Color(0.56f, 0.31f, 0.23f), new Color(0.21f, 0.185f, 0.195f), new Color(0.1f, 0.095f, 0.12f));
		for (int l = 0; l < 18; l++)
		{
			Puff(system3, UnityEngine.Random.insideUnitSphere + Vector3.up * UnityEngine.Random.Range(0.95f, 2.6f), new Vector3(UnityEngine.Random.Range(-0.8f, 0.95f), UnityEngine.Random.Range(1.2f, 3.1f), UnityEngine.Random.Range(-0.9f, 0.9f)) + momentum * 0.21f, UnityEngine.Random.Range(1.6f, 3f), UnityEngine.Random.Range(2.7f, 5.2999997f));
		}
		if (chassis != null)
		{
			ParticleSystem particleSystem2 = Layer("Tumbling chassis fragments", 12, MaterialFor(smoke: false, scrap: true), 1.05f, new Color(0.68f, 0.32f, 0.16f), new Color(0.34f, 0.22f, 0.17f), new Color(0.18f, 0.14f, 0.13f));
			ParticleSystemRenderer component2 = particleSystem2.GetComponent<ParticleSystemRenderer>();
			component2.renderMode = ParticleSystemRenderMode.Mesh;
			component2.mesh = chassis;
			ParticleSystem.MainModule main = particleSystem2.main;
			main.startRotation3D = true;
			ParticleSystem.RotationOverLifetimeModule rotationOverLifetime = particleSystem2.rotationOverLifetime;
			rotationOverLifetime.enabled = true;
			rotationOverLifetime.separateAxes = true;
			rotationOverLifetime.x = new ParticleSystem.MinMaxCurve(-5f, 6f);
			rotationOverLifetime.y = new ParticleSystem.MinMaxCurve(-6f, 6f);
			rotationOverLifetime.z = new ParticleSystem.MinMaxCurve(-4f, 4f);
			for (int m = 0; m < 12; m++)
			{
				Puff(particleSystem2, UnityEngine.Random.insideUnitSphere * 0.7f, Arc() * UnityEngine.Random.Range(5, 14) + momentum, UnityEngine.Random.Range(0.28f, 0.68f), UnityEngine.Random.Range(0.65f, 1.5f));
			}
		}
		flash = base.gameObject.AddComponent<Light>();
		flash.type = LightType.Point;
		flash.color = new Color(1f, 0.82f, 0.42f);
		flash.intensity = 18f;
		flash.range = 37f;
		flash.shadows = LightShadows.None;
	}

	private ParticleSystem Layer(string label, int count, Material material, float gravity, Color start, Color middle, Color end)
	{
		GameObject gameObject = new GameObject(label);
		gameObject.transform.SetParent(base.transform, worldPositionStays: false);
		ParticleSystem particleSystem = gameObject.AddComponent<ParticleSystem>();
		particleSystem.Stop(withChildren: false, ParticleSystemStopBehavior.StopEmittingAndClear);
		ParticleSystem.MainModule main = particleSystem.main;
		main.loop = false;
		main.duration = 5.6f;
		main.simulationSpace = ParticleSystemSimulationSpace.World;
		main.maxParticles = count;
		main.gravityModifier = gravity;
		ParticleSystem.EmissionModule emission = particleSystem.emission;
		emission.enabled = false;
		ParticleSystem.ShapeModule shape = particleSystem.shape;
		shape.enabled = false;
		ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particleSystem.colorOverLifetime;
		colorOverLifetime.enabled = true;
		Gradient gradient = new Gradient();
		gradient.SetKeys(new GradientColorKey[3]
		{
			new GradientColorKey(start, 0f),
			new GradientColorKey(middle, 0.38f),
			new GradientColorKey(end, 1f)
		}, new GradientAlphaKey[3]
		{
			new GradientAlphaKey(1f, 0f),
			new GradientAlphaKey(0.84f, 0.38f),
			new GradientAlphaKey(0f, 1f)
		});
		colorOverLifetime.color = gradient;
		ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = particleSystem.sizeOverLifetime;
		sizeOverLifetime.enabled = true;
		sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.58f, 1f, 1.65f));
		ParticleSystemRenderer component = gameObject.GetComponent<ParticleSystemRenderer>();
		component.sharedMaterial = material;
		component.shadowCastingMode = ShadowCastingMode.Off;
		component.receiveShadows = false;
		component.sortMode = ParticleSystemSortMode.Distance;
		particleSystem.Play(withChildren: false);
		return particleSystem;
	}

	private static Vector3 Arc()
	{
		Vector3 onUnitSphere = UnityEngine.Random.onUnitSphere;
		onUnitSphere.y = Mathf.Abs(onUnitSphere.y) * 0.82f + 0.13f;
		return onUnitSphere;
	}

	private static void Puff(ParticleSystem system, Vector3 offset, Vector3 velocity, float size, float life)
	{
		system.Emit(new ParticleSystem.EmitParams
		{
			position = system.transform.position + offset,
			velocity = velocity,
			startSize = size,
			startLifetime = life,
			startColor = Color.white,
			rotation = UnityEngine.Random.Range(0, 360)
		}, 1);
	}

	private void Update()
	{
		age += Time.deltaTime;
		if (age >= 5.6f)
		{
			UnityEngine.Object.Destroy(base.gameObject);
			return;
		}
		float num = Mathf.Clamp01(1f - age / 0.48f);
		if (!(flash == null))
		{
			flash.enabled = num > 0f;
			flash.intensity = 18f * num * num;
			flash.color = Color.Lerp(new Color(1f, 0.31f, 0.08f), new Color(1f, 0.82f, 0.42f), num);
		}
	}
}
