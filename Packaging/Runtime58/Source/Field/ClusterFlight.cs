using UnityEngine;

public sealed class ClusterFlight : MonoBehaviour
{
	private Vector3 origin;

	private Vector3 destination;

	private readonly Vector3[] impacts = new Vector3[5];

	private readonly Transform[] children = new Transform[5];

	private Transform carrier;

	private Transform vapor;

	private float age;

	private bool cloud;

	private static Material mist;

	public static void Launch(Vector3 start, Vector3 end)
	{
		GameObject gameObject = new GameObject("Cluster missile flight");
		gameObject.transform.SetParent(GameBootstrap.World, worldPositionStays: false);
		ClusterFlight clusterFlight = gameObject.AddComponent<ClusterFlight>();
		clusterFlight.origin = start + Vector3.up * 3.3f;
		clusterFlight.destination = end;
		clusterFlight.carrier = FieldGameplay.Body(gameObject.transform, Vector3.zero, 1f);
		clusterFlight.carrier.position = clusterFlight.origin;
		Effects.SmokePlume(start, 3f);
		for (int i = 0; i < 5; i++)
		{
			Vector3 vector = end + ((i == 0) ? Vector3.zero : (Quaternion.Euler(0f, (i - 1) * 90, 0f) * Vector3.forward * 17f));
			vector.y = GameBootstrap.Hill(vector.x, vector.z);
			clusterFlight.impacts[i] = vector;
		}
	}

	private void Update()
	{
		age += Time.deltaTime;
		if (age < 3f)
		{
			carrier.position = origin + Vector3.up * (145f * Mathf.Pow(age / 3f, 1.5f));
			return;
		}
		Vector3 vector = destination + Vector3.up * 145f;
		if (!cloud)
		{
			cloud = true;
			Object.Destroy(carrier.gameObject);
			for (int i = 0; i < 5; i++)
			{
				Effects.SmokePlume(Vector3.Lerp(origin + Vector3.up * 145f, vector, (float)i * 0.25f), 4f);
			}
			Effects.Shockwave(vector, 16f);
			vapor = new GameObject("High altitude condensation").transform;
			vapor.SetParent(base.transform, worldPositionStays: false);
			vapor.position = vector;
			ParticleSystem particleSystem = vapor.gameObject.AddComponent<ParticleSystem>();
			particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			ParticleSystem.MainModule main = particleSystem.main;
			main.loop = false;
			main.startLifetime = 18f;
			main.startSpeed = 0.9f;
			main.startSize = 4f;
			main.startColor = new Color(0.85f, 0.92f, 0.98f, 0.45f);
			ParticleSystem.EmissionModule emission = particleSystem.emission;
			emission.rateOverTime = 0f;
			ParticleSystem.ShapeModule shape = particleSystem.shape;
			shape.shapeType = ParticleSystemShapeType.Sphere;
			shape.radius = 5f;
			particleSystem.GetComponent<ParticleSystemRenderer>().sharedMaterial = CondensationMaterial();
			ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particleSystem.colorOverLifetime;
			colorOverLifetime.enabled = true;
			Gradient gradient = new Gradient();
			gradient.SetKeys(new GradientColorKey[2]
			{
				new GradientColorKey(Color.white, 0f),
				new GradientColorKey(Color.white, 1f)
			}, new GradientAlphaKey[3]
			{
				new GradientAlphaKey(0.1f, 0f),
				new GradientAlphaKey(0.65f, 0.16f),
				new GradientAlphaKey(0f, 1f)
			});
			colorOverLifetime.color = gradient;
			particleSystem.Play();
			particleSystem.Emit(48);
		}
		if (age < 20f)
		{
			return;
		}
		for (int j = 0; j < 5; j++)
		{
			float num = (age - 20f - (float)j * 0.13f) / 1.45f;
			if (!(num < 0f) && !float.IsPositiveInfinity(impacts[j].y))
			{
				if (!children[j])
				{
					children[j] = FieldGameplay.Body(base.transform, Vector3.zero, 0.55f);
					children[j].position=vector;
					children[j].rotation = Quaternion.FromToRotation(Vector3.up, impacts[j] - vector);
				}
				Vector3 next=Vector3.Lerp(vector,impacts[j],Mathf.Clamp01(num*num));
				Zombie contact=RocketContact.First(children[j].position,next,out next);
				children[j].position=next;
				if (contact || num >= 1f)
				{
					FieldGameplay.Strike(next);
					impacts[j].y = float.PositiveInfinity;
					Object.Destroy(children[j].gameObject);
				}
			}
		}
		if (age > 22f)
		{
			Object.Destroy(base.gameObject);
		}
	}

	private static Material CondensationMaterial()
	{
		if ((bool)mist)
		{
			return mist;
		}
		mist = new Material(Shader.Find("Sprites/Default"));
		Texture2D texture2D = new Texture2D(32, 32, TextureFormat.RGBA32, mipChain: false);
		Color[] array = new Color[1024];
		for (int i = 0; i < 32; i++)
		{
			for (int j = 0; j < 32; j++)
			{
				float sqrMagnitude = new Vector2(((float)j - 15.5f) / 15.5f, ((float)i - 15.5f) / 15.5f).sqrMagnitude;
				array[i * 32 + j] = new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - sqrMagnitude), 2f));
			}
		}
		texture2D.SetPixels(array);
		texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		mist.mainTexture = texture2D;
		return mist;
	}
}
