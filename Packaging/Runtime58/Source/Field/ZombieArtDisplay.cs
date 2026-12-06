using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

public class ZombieArtDisplay : MonoBehaviour
{
	private IEnumerator Start()
	{
		for (int n = 0; n < 18; n++)
		{
			yield return null;
		}
		string output = Path.Combine(Path.GetDirectoryName(Application.dataPath), "ArtQA");
		Directory.CreateDirectory(output);
		Type type = AppDomain.CurrentDomain.GetAssemblies().First((Assembly a) => a.GetName().Name == "Assembly-CSharp").GetType("Models");
		MethodInfo factory = type.GetMethod("BuildZombieVisual", BindingFlags.Static | BindingFlags.Public);
		Camera cam = new GameObject("ART ONLY CAMERA").AddComponent<Camera>();
		cam.orthographic = true;
		cam.clearFlags = CameraClearFlags.Color;
		cam.backgroundColor = new Color(0.09f, 0.12f, 0.17f);
		cam.cullingMask = 268435456;
		Light light = new GameObject("ART ONLY LIGHT").AddComponent<Light>();
		light.type = LightType.Directional;
		light.color = new Color(1f, 0.91f, 0.78f);
		light.intensity = 1.4f;
		light.cullingMask = 268435456;
		light.transform.rotation = Quaternion.Euler(40f, -40f, 0f);
		Light light2 = new GameObject("ART ONLY FILL").AddComponent<Light>();
		light2.type = LightType.Directional;
		light2.color = new Color(0.58f, 0.79f, 1f);
		light2.intensity = 0.8f;
		light2.cullingMask = 268435456;
		light2.transform.rotation = Quaternion.Euler(20f, 155f, 0f);
		RenderSettings.ambientLight = new Color(0.5f, 0.53f, 0.57f);
		for (int n = 0; n < 4; n++)
		{
			GameObject root = (GameObject)factory.Invoke(null, new object[1] { n });
			root.transform.position = new Vector3(1000 + 6 * n, 1000f, 1000f);
			Transform[] componentsInChildren = root.GetComponentsInChildren<Transform>(includeInactive: true);
			for (int num = 0; num < componentsInChildren.Length; num++)
			{
				componentsInChildren[num].gameObject.layer = 28;
			}
			yield return null;
			Renderer[] componentsInChildren2 = root.GetComponentsInChildren<Renderer>(includeInactive: true);
			if (componentsInChildren2.Length == 0)
			{
				throw new Exception("No visual renderers");
			}
			Bounds bounds = componentsInChildren2[0].bounds;
			Renderer[] array = componentsInChildren2;
			foreach (Renderer renderer in array)
			{
				bounds.Encapsulate(renderer.bounds);
			}
			bool flag = false;
			array = componentsInChildren2;
			for (int num = 0; num < array.Length; num++)
			{
				Material sharedMaterial = array[num].sharedMaterial;
				if ((bool)sharedMaterial)
				{
					Texture mainTexture = sharedMaterial.mainTexture;
					if ((bool)mainTexture && mainTexture.name.StartsWith("Zombie visual art palette"))
					{
						flag = true;
						Debug.Log("ZOMBIE ART MODEL VERIFIED " + n + " " + root.name + " " + mainTexture.name + " " + mainTexture.width + "x" + mainTexture.height);
					}
				}
			}
			if (!flag)
			{
				throw new Exception("Existing character art did not use candidate palette " + n);
			}
			cam.orthographicSize = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z) * 0.64f;
			Vector3 center = bounds.center;
			cam.transform.SetPositionAndRotation(center + new Vector3(0.6f, 0.25f, 4.5f), Quaternion.LookRotation(center - (center + new Vector3(0.6f, 0.25f, 4.5f))));
			RenderTexture renderTexture = (cam.targetTexture = new RenderTexture(900, 900, 24));
			cam.Render();
			RenderTexture active = RenderTexture.active;
			RenderTexture.active = renderTexture;
			Texture2D texture2D = new Texture2D(900, 900, TextureFormat.RGB24, mipChain: false);
			texture2D.ReadPixels(new Rect(0f, 0f, 900f, 900f), 0, 0);
			texture2D.Apply();
			File.WriteAllBytes(Path.Combine(output, "Zombie-in-game-art-" + n + ".png"), texture2D.EncodeToPNG());
			RenderTexture.active = active;
			cam.targetTexture = null;
			UnityEngine.Object.Destroy(texture2D);
			UnityEngine.Object.Destroy(renderTexture);
			UnityEngine.Object.Destroy(root);
			yield return null;
		}
		File.WriteAllText(Path.Combine(output, "PASS.txt"), "Four existing character visual objects loaded 1024 palette-compatible art. No gameplay scene started.\n");
		Debug.Log("ZOMBIE ART DISPLAY PASS");
		Application.Quit();
	}
}
