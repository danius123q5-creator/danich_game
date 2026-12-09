using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(Camera))]
public sealed class BuiltinUltraCamera : MonoBehaviour
{
	private Camera source;

	private Camera presentation;

	private RenderTexture target;

	private Material material;

	private bool originalHdr;

	private bool originalMsaa;

	private DepthTextureMode originalDepth;

	private static bool qualityApplied;

	private static int aa;

	private static int cascades;

	private static float distance;

	private static ShadowResolution resolution;

	private static AnisotropicFiltering anisotropic;

	public bool IsRendering
	{
		get
		{
			if (target != null && target.IsCreated() && presentation != null)
			{
				return presentation.enabled;
			}
			return false;
		}
	}

	public Vector2Int RenderSize
	{
		get
		{
			if (!(target == null))
			{
				return new Vector2Int(target.width, target.height);
			}
			return Vector2Int.zero;
		}
	}

	public static void Attach(Camera camera)
	{
		if (GraphicsSettings.currentRenderPipeline == null && camera.GetComponent<BuiltinUltraCamera>() == null)
		{
			camera.gameObject.AddComponent<BuiltinUltraCamera>();
			camera.gameObject.AddComponent<PosterCameraPass>();
		}
	}

	public static void ApplyQuality(bool enabled, bool ultra)
	{
		if (enabled)
		{
			if (!qualityApplied)
			{
				aa = QualitySettings.antiAliasing;
				cascades = QualitySettings.shadowCascades;
				distance = QualitySettings.shadowDistance;
				resolution = QualitySettings.shadowResolution;
				anisotropic = QualitySettings.anisotropicFiltering;
			}
			QualitySettings.antiAliasing = 8;
			QualitySettings.shadowCascades = 4;
			QualitySettings.shadowDistance = (ultra ? 260 : 150);
			QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
			QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
		}
		else if (qualityApplied)
		{
			QualitySettings.antiAliasing = aa;
			QualitySettings.shadowCascades = cascades;
			QualitySettings.shadowDistance = distance;
			QualitySettings.shadowResolution = resolution;
			QualitySettings.anisotropicFiltering = anisotropic;
		}
		qualityApplied = enabled;
		FieldFrameTiming.ReadCameraSettings();
	}

	private void Awake()
	{
		source = GetComponent<Camera>();
		originalHdr = source.allowHDR;
		originalMsaa = source.allowMSAA;
		originalDepth = source.depthTextureMode;
	}

	private void OnPreCull()
	{
		if (FieldFrameTiming.UseNativeOutput())
		{
			if ((object)target != null)
			{
				ReleaseTarget();
			}
		}
		else if (GraphicsSettings.currentRenderPipeline != null)
		{
			ReleaseTarget();
		}
		else
		{
			if (source.targetTexture != null && source.targetTexture != target)
			{
				return;
			}
			if (material == null)
			{
				Shader shader = Resources.Load<Shader>("BuiltinUltra");
				if (shader == null || !shader.isSupported)
				{
					return;
				}
				material = new Material(shader);
			}
			if (presentation == null)
			{
				GameObject gameObject = new GameObject("Built-in Ultra presentation");
				gameObject.transform.SetParent(base.transform, worldPositionStays: false);
				presentation = gameObject.AddComponent<Camera>();
				presentation.cullingMask = 0;
				presentation.clearFlags = CameraClearFlags.Nothing;
				gameObject.AddComponent<BuiltinUltraPresenter>().owner = this;
			}
			float renderScale = EngineerGraphics.RenderScale;
			int num = Mathf.Min(SystemInfo.maxTextureSize, Mathf.RoundToInt((float)Screen.width * renderScale));
			int num2 = Mathf.Min(SystemInfo.maxTextureSize, Mathf.RoundToInt((float)Screen.height * renderScale));
			if (target == null || target.width != num || target.height != num2)
			{
				ReleaseTarget();
				RenderTextureDescriptor desc = new RenderTextureDescriptor(num, num2, SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf) ? RenderTextureFormat.ARGBHalf : RenderTextureFormat.ARGB32, 24);
				desc.msaaSamples = SystemInfo.GetRenderTextureSupportedMSAASampleCount(new RenderTextureDescriptor(num, num2, desc.colorFormat, 24)
				{
					msaaSamples = Mathf.Max(1, EngineerGraphics.AA)
				});
				target = new RenderTexture(desc)
				{
					name = "Builtin Ultra HDR supersampling"
				};
				target.Create();
			}
			source.targetTexture = target;
			source.allowHDR = true;
			source.allowMSAA = true;
			FieldFrameTiming.RequestDepth(source);
			presentation.enabled = true;
			presentation.depth = source.depth + 1f;
			presentation.nearClipPlane = source.nearClipPlane;
			presentation.farClipPlane = source.farClipPlane;
		}
	}

	public void Present(RenderTexture fallback, RenderTexture destination)
	{
		if (target == null || material == null)
		{
			Graphics.Blit(fallback, destination);
			return;
		}
		material.SetFloat("_Ultra", Krasota.Ultra ? 1 : 0);
		material.SetTexture("_SceneDepth", Shader.GetGlobalTexture("_CameraDepthTexture"));
		bool sRGBWrite = GL.sRGBWrite;
		try
		{
			GL.sRGBWrite = QualitySettings.activeColorSpace == ColorSpace.Linear;
			FieldVisualPost.Present(target, destination, material);
		}
		finally
		{
			GL.sRGBWrite = sRGBWrite;
		}
	}

	private void ReleaseTarget()
	{
		if (presentation != null)
		{
			presentation.enabled = false;
		}
		if (source != null && source.targetTexture == target)
		{
			source.targetTexture = null;
		}
		if (source != null)
		{
			source.allowHDR = originalHdr;
			source.allowMSAA = originalMsaa;
			source.depthTextureMode = originalDepth;
		}
		if (target != null)
		{
			target.Release();
			Object.Destroy(target);
			target = null;
		}
	}

	private void OnDisable()
	{
		ReleaseTarget();
	}

	private void OnDestroy()
	{
		ReleaseTarget();
		if (material != null)
		{
			Object.Destroy(material);
		}
		if (presentation != null)
		{
			Object.Destroy(presentation.gameObject);
		}
	}
}
