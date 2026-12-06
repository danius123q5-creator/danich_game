using System;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class FieldSamTrail : MonoBehaviour
{
	private static Material softRibbon;

	private static Material softCloud;

	private Transform visualSource;

	private TrailRenderer ribbon;

	private ParticleSystem clouds;

	private ParticleSystem.EmissionModule cloudEmission;

	private float appear;

	private static Material MakeTextureMaterial(string name, bool radial)
	{
		Material material = new Material(Shader.Find("Sprites/Default") ?? GameBootstrap.LineShader())
		{
			name = name
		};
		Texture2D texture2D = new Texture2D(64, 64, TextureFormat.RGBA32, mipChain: true)
		{
			name = name + " texture",
			wrapMode = TextureWrapMode.Clamp,
			filterMode = FilterMode.Bilinear
		};
		Color32[] array = new Color32[4096];
		for (int i = 0; i < 64; i++)
		{
			for (int j = 0; j < 64; j++)
			{
				float num = (float)j / 63f;
				float num2 = (float)i / 63f;
				float num3 = 2f * num - 1f;
				float num4 = 2f * num2 - 1f;
				float value = (radial ? Mathf.Sqrt(num3 * num3 + num4 * num4) : Mathf.Abs(num4));
				float num5 = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.26f, 1f, value));
				float num6 = 0.74f + 0.26f * Mathf.PerlinNoise(num * 7.3f + 31f, num2 * 8.7f + 19f);
				float num7 = 0.88f + 0.12f * Mathf.PerlinNoise(num * 4.4f + 12f, num2 * 4.6f + 9f);
				array[i * 64 + j] = new Color(num7, num7, num7, num5 * num6);
			}
		}
		texture2D.SetPixels32(array);
		texture2D.Apply(updateMipmaps: true, makeNoLongerReadable: true);
		material.mainTexture = texture2D;
		return material;
	}

	private static Gradient ColourRamp(Color lit, Color mid, Color tail)
	{
		Gradient gradient = new Gradient();
		gradient.SetKeys(new GradientColorKey[3]
		{
			new GradientColorKey(lit, 0f),
			new GradientColorKey(mid, 0.27f),
			new GradientColorKey(tail, 1f)
		}, new GradientAlphaKey[4]
		{
			new GradientAlphaKey(0.12f, 0f),
			new GradientAlphaKey(0.84f, 0.16f),
			new GradientAlphaKey(0.4f, 0.66f),
			new GradientAlphaKey(0f, 1f)
		});
		return gradient;
	}

	public static void Attach(GameObject source)
	{
		if ((bool)source)
		{
			GameObject gameObject = new GameObject("Field decorative wisp trail");
			gameObject.transform.SetParent(source.transform.parent, worldPositionStays: true);
			gameObject.transform.position = source.transform.TransformPoint(Vector3.back * 0.65f);
			FieldSamTrail fieldSamTrail = gameObject.AddComponent<FieldSamTrail>();
			fieldSamTrail.visualSource = source.transform;
			TrailRenderer trailRenderer = (fieldSamTrail.ribbon = gameObject.AddComponent<TrailRenderer>());
			if (!softRibbon)
			{
				softRibbon = MakeTextureMaterial("Field soft ribbon", radial: false);
			}
			trailRenderer.sharedMaterial = softRibbon;
			trailRenderer.time = 2.4f;
			trailRenderer.minVertexDistance = 0.24f;
			trailRenderer.numCornerVertices = 5;
			trailRenderer.numCapVertices = 4;
			trailRenderer.textureMode = LineTextureMode.Stretch;
			trailRenderer.widthCurve = AnimationCurve.EaseInOut(0f, 0.28f, 1f, 1.15f);
			trailRenderer.widthMultiplier = 0.13f;
			trailRenderer.colorGradient = ColourRamp(new Color(1f, 0.82f, 0.61f), new Color(0.91f, 0.93f, 0.97f), new Color(0.61f, 0.65f, 0.72f));
			trailRenderer.shadowCastingMode = ShadowCastingMode.Off;
			trailRenderer.receiveShadows = false;
			trailRenderer.AddPosition(gameObject.transform.position);
			fieldSamTrail.MakeClouds();
		}
	}

	private void MakeClouds()
	{
		if (!softCloud)
		{
			softCloud = MakeTextureMaterial("Field soft wisp cloud", radial: true);
		}
		GameObject gameObject = new GameObject("Decorative floating wisps");
		gameObject.transform.SetParent(base.transform, worldPositionStays: false);
		clouds = gameObject.AddComponent<ParticleSystem>();
		clouds.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		ParticleSystem.MainModule main = clouds.main;
		main.loop = true;
		main.playOnAwake = false;
		main.simulationSpace = ParticleSystemSimulationSpace.World;
		main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.1f);
		main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.58f);
		main.startSpeed = 0f;
		main.gravityModifier = 0f;
		main.startRotation = new ParticleSystem.MinMaxCurve(0f, MathF.PI * 2f);
		main.startColor = new Color(0.96f, 0.97f, 1f, 0.72f);
		main.maxParticles = 48;
		ParticleSystem.ShapeModule shape = clouds.shape;
		shape.enabled = false;
		cloudEmission = clouds.emission;
		cloudEmission.rateOverTime = 0f;
		ParticleSystem.ColorOverLifetimeModule colorOverLifetime = clouds.colorOverLifetime;
		colorOverLifetime.enabled = true;
		colorOverLifetime.color = new ParticleSystem.MinMaxGradient(ColourRamp(Color.white, new Color(0.89f, 0.92f, 0.96f), new Color(0.7f, 0.73f, 0.8f)));
		ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = clouds.sizeOverLifetime;
		sizeOverLifetime.enabled = true;
		sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.7f, 1f, 1.9f));
		ParticleSystemRenderer component = gameObject.GetComponent<ParticleSystemRenderer>();
		component.sharedMaterial = softCloud;
		component.renderMode = ParticleSystemRenderMode.Billboard;
		component.shadowCastingMode = ShadowCastingMode.Off;
		component.receiveShadows = false;
		component.lightProbeUsage = LightProbeUsage.Off;
		component.reflectionProbeUsage = ReflectionProbeUsage.Off;
		clouds.Play();
	}

	private void LateUpdate()
	{
		if ((bool)visualSource)
		{
			base.transform.position = visualSource.TransformPoint(Vector3.back * 0.65f);
			appear = Mathf.Clamp01(appear + Time.deltaTime * 2.5f);
			float num = Mathf.SmoothStep(0f, 1f, appear);
			ribbon.widthMultiplier = Mathf.Lerp(0.13f, 1f, num);
			if ((bool)clouds)
			{
				cloudEmission.rateOverTime = 18f * num;
			}
		}
		else
		{
			ribbon.emitting = false;
			if ((bool)clouds)
			{
				clouds.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmitting);
			}
			base.enabled = false;
			UnityEngine.Object.Destroy(base.gameObject, ribbon.time);
		}
	}
}
