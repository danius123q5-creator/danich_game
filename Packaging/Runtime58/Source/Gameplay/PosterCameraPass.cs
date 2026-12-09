using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using Unity.Loading;
using Unity.Content;

[RequireComponent(typeof(Camera))]
public sealed class PosterCameraPass : MonoBehaviour
{
    static Material paint;
    static bool attempted;
    static ContentFile content;
    Camera worldCamera;
    bool originalTargetMode;
    CommandBuffer pass;
    static readonly int Copy = Shader.PropertyToID("_PosterSceneCopy");
    internal static bool ReviewBypass;
    internal static int PaintedFrames { get; private set; }

    static void Load()
    {
        if (!content.IsValid) {
            string path=Path.Combine(Application.streamingAssetsPath,"Rendering","postergrade.assets");
            content=ContentLoadInterface.LoadContentFileAsync(ContentNamespace.Default,path,default);
            return;
        }
        if (content.LoadingStatus==LoadingStatus.InProgress) return;
        attempted=true;
        if (content.LoadingStatus!=LoadingStatus.Completed) {
            Debug.LogWarning("Could not load the illustrated scene shader");
            return;
        }
        foreach (var asset in content.GetObjects()) {
            if (asset is Shader shader && shader.isSupported) {
                paint=new Material(shader) { hideFlags=HideFlags.HideAndDontSave };
                break;
            }
        }
    }

    void OnEnable()
    {
        worldCamera = GetComponent<Camera>();
        originalTargetMode = worldCamera.forceIntoRenderTexture;
        if (GameBootstrap.World) worldCamera.forceIntoRenderTexture = true;
        if (!attempted) Load();
        Camera.onPreRender += Prepare;
    }

    void Prepare(Camera camera)
    {
        if (camera != worldCamera) return;
        if (!GameBootstrap.World || GameRoot.InMenu || DayNight.Thermal || ReviewBypass) {
            RemovePass();
            return;
        }
        if (!attempted) Load();
        if (!paint) return;
        float daylight = 1f - DayNight.Night01;
        paint.SetFloat("_Daylight", daylight);
        paint.SetFloat("_Ultra", daylight + (QualitySettings.activeColorSpace == ColorSpace.Linear ? 2f : 0f));
        if (pass == null) {
            pass = new CommandBuffer { name = "Illustrated scene" };
            pass.GetTemporaryRT(Copy, -1, -1, 0, FilterMode.Bilinear, camera.allowHDR ? RenderTextureFormat.DefaultHDR : RenderTextureFormat.Default);
            pass.Blit(BuiltinRenderTextureType.CameraTarget, Copy);
            pass.Blit(Copy, BuiltinRenderTextureType.CameraTarget, paint);
            pass.ReleaseTemporaryRT(Copy);
            camera.AddCommandBuffer(CameraEvent.BeforeImageEffects, pass);
        }
        PaintedFrames++;
    }

    void RemovePass()
    {
        if (pass == null) return;
        worldCamera.RemoveCommandBuffer(CameraEvent.BeforeImageEffects, pass);
        pass.Release();
        pass = null;
    }

    void OnDisable()
    {
        Camera.onPreRender -= Prepare;
        RemovePass();
        if (worldCamera) worldCamera.forceIntoRenderTexture = originalTargetMode;
    }
}
