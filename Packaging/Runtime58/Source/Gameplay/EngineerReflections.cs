using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class EngineerReflections : MonoBehaviour
{
	private ReflectionProbe probe;

	private Cubemap cube;

	private Cubemap buildingCube;

	private Camera capture;

	private RenderTexture captureTarget;

	private Texture2D readback;

	private bool busy;

	private int resolution;

	private float capturedLight = -10f;

	private float capturedNight = -10f;

	private float lastRefresh = -10f;

	private Vector3 capturedPosition;

	public bool Ready { get; set; }

	public float MeanBrightness { get; private set; }

	private void Awake()
	{
		probe = base.gameObject.AddComponent<ReflectionProbe>();
		probe.mode = ReflectionProbeMode.Custom;
		probe.size = Vector3.one * 120f;
		probe.boxProjection = true;
	}

	public void Refresh(int size)
	{
		probe.enabled = EngineerGraphics.Reflections;
		float num = ((GameBootstrap.SunLight != null) ? GameBootstrap.SunLight.intensity : 0f);
		float num2 = ((DeathTrain.Active != null) ? DeathTrain.Active.NightFactor : 0f);
		bool flag = Mathf.Abs(num - capturedLight) > 0.12f || Mathf.Abs(num2 - capturedNight) > 0.15f || (Vector3.Distance(base.transform.position, capturedPosition) > 160f && Time.unscaledTime - lastRefresh > 5f);
		if (!busy && (!Ready || resolution != size || flag))
		{
			capturedLight = num;
			capturedNight = num2;
			capturedPosition = base.transform.position;
			lastRefresh = Time.unscaledTime;
			resolution = size;
			StartCoroutine(Capture(size));
		}
	}

	private IEnumerator Capture(int size)
	{
		busy = true;
		Ready = false;
		GameObject go = new GameObject("ArtCapture reflections");
		go.transform.SetParent(base.transform, worldPositionStays: false);
		capture = go.AddComponent<Camera>();
		capture.enabled = false;
		capture.fieldOfView = 90f;
		capture.aspect = 1f;
		capture.nearClipPlane = 0.2f;
		capture.farClipPlane = 200f;
		capture.clearFlags = ((!(DeathTrain.Active != null)) ? CameraClearFlags.Skybox : CameraClearFlags.Color);
		capture.backgroundColor = ((DeathTrain.Active != null) ? RenderSettings.fogColor : RenderSettings.ambientSkyColor);
		RenderTexture target = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32);
		target.Create();
		captureTarget = target;
		capture.targetTexture = target;
		Texture2D pixels = (readback = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false));
		Cubemap next = (buildingCube = new Cubemap(size, TextureFormat.RGBA32, mipChain: true)
		{
			name = "Original six-face environment reflection"
		});
		Vector3[] forwards = new Vector3[6]
		{
			Vector3.right,
			Vector3.left,
			Vector3.up,
			Vector3.down,
			Vector3.forward,
			Vector3.back
		};
		Vector3[] ups = new Vector3[6]
		{
			Vector3.down,
			Vector3.down,
			Vector3.forward,
			Vector3.back,
			Vector3.down,
			Vector3.down
		};
		float brightness = 0f;
		for (int face = 0; face < 6; face++)
		{
			capture.transform.rotation = Quaternion.LookRotation(forwards[face], ups[face]);
			capture.Render();
			yield return FieldFrameTiming.ReadReflection(target, pixels);
			brightness += FieldFrameTiming.CopyReflectionFace(pixels, next, face);
			yield return null;
		}
		next.Apply(updateMipmaps: true, makeNoLongerReadable: false);
		if (cube != null)
		{
			Object.Destroy(cube);
		}
		cube = next;
		buildingCube = null;
		probe.customBakedTexture = cube;
		MeanBrightness = brightness / 6f;
		Ready = true;
		busy = false;
		capture.targetTexture = null;
		Object.Destroy(go);
		capture = null;
		target.Release();
		Object.Destroy(target);
		Object.Destroy(pixels);
		captureTarget = null;
		readback = null;
		Debug.Log("ENGINEER REFLECTION: six actual faces, size=" + size + ", mean=" + MeanBrightness);
	}

	private void OnDestroy()
	{
		if (capture != null)
		{
			capture.targetTexture = null;
		}
		if (captureTarget != null)
		{
			captureTarget.Release();
			Object.Destroy(captureTarget);
		}
		if (readback != null)
		{
			Object.Destroy(readback);
		}
		if (buildingCube != null)
		{
			Object.Destroy(buildingCube);
		}
		if (cube != null)
		{
			Object.Destroy(cube);
		}
	}
}
