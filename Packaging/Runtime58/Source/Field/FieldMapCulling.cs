using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[DefaultExecutionOrder(900)]
public sealed class FieldMapCulling : MonoBehaviour
{
	private sealed class Item
	{
		public GameObject root;

		public Renderer[] parts;

		public string kind;

		public Bounds bounds;

		public Matrix4x4 matrix;

		public bool tree;

		public bool grass;

		public bool detailedOnly;

		public bool dirty = true;

		public bool hidden;

		public Transform card;
	}

	private static FieldMapCulling current;

	private readonly List<Item> items = new List<Item>();

	private readonly Dictionary<GameObject, Item> roots = new Dictionary<GameObject, Item>();

	private readonly Dictionary<string, Material> pictures = new Dictionary<string, Material>();

	private readonly Plane[] planes = new Plane[6];

	private Camera capture;

	private Mesh quad;

	private int cursor;

	private int lastCapture = -1;

	private float nextCycle;

	private bool settingsKnown;

	private bool lastEnabled;

	private bool forestRegistered;

	private float lastRadius;

	private float lastActive;

	private Vector3 lastEye;

	private Vector3 lastView;

	private Camera lastCamera;

	private static void Register(GameObject root, string kind, bool detailedOnly = false)
	{
		if (!root || !GameBootstrap.World || !root.transform.IsChildOf(GameBootstrap.World))
		{
			return;
		}
		if (!current || current.transform != GameBootstrap.World)
		{
			current = GameBootstrap.World.gameObject.AddComponent<FieldMapCulling>();
		}
		if (!current.roots.ContainsKey(root))
		{
			bool flag = kind?.StartsWith("tree/") ?? false;
			bool flag2 = kind?.StartsWith("grass/") ?? false;
			Renderer[] array;
			if (!flag)
			{
				Renderer[] componentsInChildren = root.GetComponentsInChildren<MeshRenderer>(includeInactive: true);
				array = componentsInChildren;
			}
			else
			{
				array = root.GetComponentsInChildren<Renderer>(includeInactive: true);
			}
			Renderer[] array2 = array;
			if (array2.Length != 0)
			{
				Item item = new Item
				{
					root = root,
					parts = array2,
					kind = kind,
					tree = flag,
					grass = flag2,
					detailedOnly = (detailedOnly || flag2)
				};
				current.items.Add(item);
				current.roots.Add(root, item);
			}
		}
	}

	public static void Tree(GameObject root, int seed, int style)
	{
		FieldTree.Attach(root);
		Register(root, "tree/" + style + "/" + seed % 5);
	}

	public static void Children(Transform group)
	{
		if (!group)
		{
			return;
		}
		bool flag = group.name == "Grass";
		foreach (Transform item in group)
		{
			Register(item.gameObject, flag ? "grass/legacy" : item.name, flag);
		}
	}

	public static void GroundCover(GameObject root)
	{
		Register(root, "grass/chunk", detailedOnly: true);
	}

	private void RegisterLoadedForest()
	{
		if (forestRegistered || FieldLoad.Active || !GameRoot.IsPlaying)
		{
			return;
		}
		forestRegistered = true;
		FieldForestVisualInfo[] componentsInChildren = base.transform.GetComponentsInChildren<FieldForestVisualInfo>(includeInactive: true);
		foreach (FieldForestVisualInfo fieldForestVisualInfo in componentsInChildren)
		{
			if ((bool)fieldForestVisualInfo && !roots.ContainsKey(fieldForestVisualInfo.gameObject))
			{
				Register(fieldForestVisualInfo.gameObject, "tree/recovered/" + fieldForestVisualInfo.Species);
			}
		}
		FieldTree[] componentsInChildren2 = base.transform.GetComponentsInChildren<FieldTree>(includeInactive: true);
		foreach (FieldTree fieldTree in componentsInChildren2)
		{
			if ((bool)fieldTree && !roots.ContainsKey(fieldTree.gameObject))
			{
				Register(fieldTree.gameObject, "tree/recovered/legacy", detailedOnly: true);
			}
		}
	}

	private static bool IsVisible(Item item)
	{
		if (!item.root || !item.root.activeInHierarchy)
		{
			return false;
		}
		if ((bool)item.card && item.card.gameObject.activeInHierarchy)
		{
			return true;
		}
		Renderer[] parts = item.parts;
		foreach (Renderer renderer in parts)
		{
			if ((bool)renderer && renderer.enabled && renderer.gameObject.activeInHierarchy && !renderer.forceRenderingOff)
			{
				return true;
			}
		}
		return false;
	}

	public static bool TreeRegistered(GameObject root)
	{
		if ((bool)current && (bool)root)
		{
			return current.roots.ContainsKey(root);
		}
		return false;
	}

	public static bool TreeVisible(GameObject root)
	{
		if ((bool)current && (bool)root && current.roots.TryGetValue(root, out var value) && value.tree)
		{
			return IsVisible(value);
		}
		return false;
	}

	public static void VegetationStats(out int trees, out int visibleTrees, out int grasses, out int visibleGrasses)
	{
		trees = (visibleTrees = (grasses = (visibleGrasses = 0)));
		if (!current)
		{
			return;
		}
		foreach (Item item in current.items)
		{
			if (!item.root || !item.root.activeInHierarchy)
			{
				continue;
			}
			if (item.tree)
			{
				trees++;
				if (IsVisible(item))
				{
					visibleTrees++;
				}
			}
			if (item.grass)
			{
				grasses++;
				if (IsVisible(item))
				{
					visibleGrasses++;
				}
			}
		}
	}

	public static void Decoration(GameObject root)
	{
		if ((bool)root)
		{
			MeshFilter component = root.GetComponent<MeshFilter>();
			MeshRenderer component2 = root.GetComponent<MeshRenderer>();
			string kind = (((bool)component && (bool)component.sharedMesh && (bool)component2 && (bool)component2.sharedMaterial && root.GetComponentsInChildren<MeshRenderer>(includeInactive: true).Length == 1) ? (root.name + "/" + component.sharedMesh.GetInstanceID() + "/" + component2.sharedMaterial.GetInstanceID() + "/" + root.transform.lossyScale.ToString("F3")) : (root.name + "/" + root.GetInstanceID()));
			Register(root, kind);
		}
	}

	public static void InteractiveProp(GameObject root)
	{
		if ((bool)current && current.roots.TryGetValue(root, out var value))
		{
			Item item = value;
			Renderer[] componentsInChildren = root.GetComponentsInChildren<MeshRenderer>(includeInactive: true);
			item.parts = componentsInChildren;
			value.dirty = true;
			componentsInChildren = value.parts;
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].forceRenderingOff = value.hidden;
			}
		}
		else
		{
			Register(root, null, detailedOnly: true);
		}
	}

	public static void Surface(GameObject root)
	{
		Register(root, null, detailedOnly: true);
	}

	public static void Damaged(Transform part)
	{
		if (!current)
		{
			return;
		}
		Transform transform = part;
		while ((bool)transform && transform != current.transform)
		{
			if (current.roots.TryGetValue(transform.gameObject, out var value))
			{
				value.detailedOnly = true;
				value.dirty = true;
				if ((bool)value.card)
				{
					value.card.gameObject.SetActive(value: false);
				}
				break;
			}
			transform = transform.parent;
		}
	}

	private void LateUpdate()
	{
		Camera main = Camera.main;
		if (!main || (!GameRoot.IsPlaying && !FieldLoad.Active))
		{
			return;
		}
		RegisterLoadedForest();
		if (items.Count == 0)
		{
			return;
		}
		Vector3 position = main.transform.position;
		float radius = CullingSettings.Radius;
		bool flag = CullingSettings.Enabled;
		float num = Mathf.Clamp(Mathf.Min(CullingSettings.ActiveAngle, 360f - CullingSettings.BlindAngle), 0f, 360f);
		float f = num * 0.5f * (MathF.PI / 180f);
		float cosHalf = Mathf.Cos(f);
		float sinHalf = Mathf.Sin(f);
		Vector3 forward = main.transform.forward;
		forward.y = 0f;
		if (forward.sqrMagnitude > 0.0001f)
		{
			forward.Normalize();
		}
		bool flag2 = !settingsKnown || lastEnabled != flag || Mathf.Abs(radius - lastRadius) > 0.01f || Mathf.Abs(num - lastActive) > 0.01f;
		bool flag3 = lastCamera != main || (position - lastEye).sqrMagnitude > 4f || Vector3.Dot(forward, lastView) < 0.997f;
		if (flag2)
		{
			cursor = 0;
			nextCycle = 0f;
		}
		if (cursor == 0 && Time.unscaledTime < nextCycle && !flag3)
		{
			return;
		}
		if (cursor == 0)
		{
			nextCycle = Time.unscaledTime + 0.1f;
		}
		if (flag3 || flag2)
		{
			lastCamera = main;
			lastEye = position;
			lastView = forward;
		}
		settingsKnown = true;
		lastEnabled = flag;
		lastRadius = radius;
		lastActive = num;
		GeometryUtility.CalculateFrustumPlanes(main, planes);
		int num2 = ((flag2 && !flag) ? items.Count : Mathf.Max(180, (items.Count + 3) / 4));
		while (cursor < items.Count && num2-- > 0)
		{
			Item item = items[cursor];
			if (!item.root)
			{
				if ((bool)item.card)
				{
					UnityEngine.Object.Destroy(item.card.gameObject);
				}
				roots.Remove(item.root);
				items[cursor] = items[items.Count - 1];
				items.RemoveAt(items.Count - 1);
			}
			else
			{
				cursor++;
				Evaluate(item, main, position, radius, flag, forward, cosHalf, sinHalf, num);
			}
		}
		if (cursor >= items.Count)
		{
			cursor = 0;
		}
	}

	private static bool InVegetationSector(Bounds bounds, Vector3 eye, Vector3 view, float cosHalf, float sinHalf, float active)
	{
		if (active >= 359.9f || view.sqrMagnitude < 0.001f)
		{
			return true;
		}
		Vector3 lhs = bounds.center - eye;
		lhs.y = 0f;
		float sqrMagnitude = lhs.sqrMagnitude;
		float num = bounds.extents.x * bounds.extents.x + bounds.extents.z * bounds.extents.z;
		if (sqrMagnitude <= num + 0.01f)
		{
			return true;
		}
		float num2 = 1f / Mathf.Sqrt(sqrMagnitude);
		float num3 = Vector3.Dot(lhs, view) * num2;
		if (num3 >= cosHalf)
		{
			return true;
		}
		float num4 = Mathf.Clamp01(Mathf.Sqrt(num) * num2);
		if (cosHalf < 0f && num4 >= sinHalf)
		{
			return true;
		}
		float num5 = cosHalf * Mathf.Sqrt(1f - num4 * num4) - sinHalf * num4;
		return num3 >= num5;
	}

	private void Evaluate(Item item, Camera cam, Vector3 eye, float radius, bool enabledCulling, Vector3 view, float cosHalf, float sinHalf, float active)
	{
		Matrix4x4 localToWorldMatrix = item.root.transform.localToWorldMatrix;
		if (item.dirty || !localToWorldMatrix.Equals(item.matrix))
		{
			bool flag = true;
			Renderer[] parts = item.parts;
			foreach (Renderer renderer in parts)
			{
				if ((bool)renderer && renderer.enabled && renderer.gameObject.activeInHierarchy)
				{
					Bounds bounds = WorldBounds(renderer);
					if (flag)
					{
						item.bounds = bounds;
						flag = false;
					}
					else
					{
						item.bounds.Encapsulate(bounds);
					}
				}
			}
			item.matrix = localToWorldMatrix;
			item.dirty = false;
		}
		Bounds bounds2 = item.bounds;
		bool num = item.root.activeInHierarchy && (!enabledCulling || (bounds2.SqrDistance(eye) <= radius * radius && GeometryUtility.TestPlanesAABB(planes, bounds2) && ((!item.tree && !item.grass) || InVegetationSector(bounds2, eye, view, cosHalf, sinHalf, active))));
		bool flag2 = num && enabledCulling && !item.detailedOnly && bounds2.size.y > 0.08f && bounds2.extents.magnitude < 15f && bounds2.size.y > Mathf.Max(bounds2.size.x, bounds2.size.z) * 0.1f && (eye - bounds2.center).sqrMagnitude >= 4225f;
		if (flag2 && !item.card)
		{
			if (!pictures.TryGetValue(item.kind, out var value) && lastCapture != Time.frameCount)
			{
				lastCapture = Time.frameCount;
				value = Capture(item);
				pictures[item.kind] = value;
			}
			if ((bool)value)
			{
				item.card = CreateCard(item, value);
			}
			else
			{
				flag2 = false;
			}
		}
		if ((bool)item.card)
		{
			if (item.card.gameObject.activeSelf != flag2)
			{
				item.card.gameObject.SetActive(flag2);
			}
			if (flag2)
			{
				item.card.SetPositionAndRotation(bounds2.center, cam.transform.rotation);
				float num2 = 2.16f * bounds2.extents.magnitude;
				item.card.localScale = Vector3.one * num2;
			}
		}
		bool flag3 = !num || flag2;
		if (flag3 != item.hidden || item.tree || item.grass)
		{
			Renderer[] parts = item.parts;
			foreach (Renderer renderer2 in parts)
			{
				if ((bool)renderer2 && renderer2.forceRenderingOff != flag3)
				{
					renderer2.forceRenderingOff = flag3;
				}
			}
		}
		item.hidden = flag3;
	}

	internal static Bounds WorldBounds(Renderer renderer)
	{
		Bounds localBounds = renderer.localBounds;
		Matrix4x4 localToWorldMatrix = renderer.transform.localToWorldMatrix;
		Vector3 extents = localBounds.extents;
		return new Bounds(size: new Vector3(Mathf.Abs(localToWorldMatrix.m00) * extents.x + Mathf.Abs(localToWorldMatrix.m01) * extents.y + Mathf.Abs(localToWorldMatrix.m02) * extents.z, Mathf.Abs(localToWorldMatrix.m10) * extents.x + Mathf.Abs(localToWorldMatrix.m11) * extents.y + Mathf.Abs(localToWorldMatrix.m12) * extents.z, Mathf.Abs(localToWorldMatrix.m20) * extents.x + Mathf.Abs(localToWorldMatrix.m21) * extents.y + Mathf.Abs(localToWorldMatrix.m22) * extents.z) * 2f, center: localToWorldMatrix.MultiplyPoint3x4(localBounds.center));
	}

	private Transform CreateCard(Item item, Material material)
	{
		if (!quad)
		{
			quad = new Mesh
			{
				name = "Scenery sprite quad"
			};
			quad.vertices = new Vector3[4]
			{
				new Vector3(-0.5f, -0.5f, 0f),
				new Vector3(0.5f, -0.5f, 0f),
				new Vector3(0.5f, 0.5f, 0f),
				new Vector3(-0.5f, 0.5f, 0f)
			};
			quad.uv = new Vector2[4]
			{
				Vector2.zero,
				Vector2.right,
				Vector2.one,
				Vector2.up
			};
			quad.colors32 = new Color32[4]
			{
				Color.white,
				Color.white,
				Color.white,
				Color.white
			};
			quad.triangles = new int[6] { 0, 2, 1, 0, 3, 2 };
			quad.RecalculateBounds();
		}
		GameObject obj = new GameObject("Map sprite " + item.root.name);
		obj.transform.SetParent(base.transform, worldPositionStays: false);
		obj.AddComponent<MeshFilter>().sharedMesh = quad;
		MeshRenderer meshRenderer = obj.AddComponent<MeshRenderer>();
		meshRenderer.sharedMaterial = material;
		meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
		meshRenderer.receiveShadows = false;
		return obj.transform;
	}

	private Material Capture(Item item)
	{
		Shader shader = Shader.Find("Sprites/Default");
		if (!shader)
		{
			return null;
		}
		if (!capture)
		{
			GameObject gameObject = new GameObject("ArtCapture map sprites");
			gameObject.transform.SetParent(base.transform, worldPositionStays: false);
			capture = gameObject.AddComponent<Camera>();
			capture.enabled = false;
			capture.orthographic = true;
			capture.aspect = 1f;
			capture.useOcclusionCulling = false;
			capture.allowHDR = false;
			capture.allowMSAA = false;
			capture.clearFlags = CameraClearFlags.Color;
			capture.backgroundColor = Color.clear;
			capture.cullingMask = 2097152;
		}
		float num = Mathf.Max(0.01f, item.bounds.extents.magnitude);
		Vector3 normalized = new Vector3(0.4f, 0.15f, 1f).normalized;
		capture.transform.position = item.bounds.center + normalized * (num * 3f + 1f);
		capture.transform.LookAt(item.bounds.center);
		capture.orthographicSize = num * 1.08f;
		capture.nearClipPlane = 0.01f;
		capture.farClipPlane = num * 5f + 2f;
		int num2 = ((item.kind != null && item.kind.StartsWith("tree/")) ? 256 : 96);
		RenderTexture renderTexture = new RenderTexture(num2, num2, 16, RenderTextureFormat.ARGB32)
		{
			name = "Map sprite " + item.kind,
			wrapMode = TextureWrapMode.Clamp,
			filterMode = FilterMode.Trilinear,
			useMipMap = true,
			autoGenerateMips = false
		};
		int[] array = new int[item.parts.Length];
		bool[] array2 = new bool[item.parts.Length];
		RenderTexture active = RenderTexture.active;
		try
		{
			for (int i = 0; i < item.parts.Length; i++)
			{
				Renderer renderer = item.parts[i];
				if ((bool)renderer)
				{
					array[i] = renderer.gameObject.layer;
					array2[i] = renderer.forceRenderingOff;
					renderer.gameObject.layer = 21;
					renderer.forceRenderingOff = false;
				}
			}
			capture.targetTexture = renderTexture;
			capture.Render();
			renderTexture.GenerateMips();
			return new Material(shader)
			{
				name = "Map sprite " + item.kind,
				mainTexture = renderTexture
			};
		}
		catch (Exception ex)
		{
			UnityEngine.Object.Destroy(renderTexture);
			Debug.LogWarning("Map sprite unavailable: " + ex.Message);
			return null;
		}
		finally
		{
			capture.targetTexture = null;
			RenderTexture.active = active;
			for (int num3 = item.parts.Length - 1; num3 >= 0; num3--)
			{
				if ((bool)item.parts[num3])
				{
					item.parts[num3].gameObject.layer = array[num3];
					item.parts[num3].forceRenderingOff = array2[num3];
				}
			}
		}
	}

	private void OnDestroy()
	{
		if (current == this)
		{
			current = null;
		}
		foreach (Material value in pictures.Values)
		{
			if ((bool)value)
			{
				UnityEngine.Object.Destroy(value.mainTexture);
				UnityEngine.Object.Destroy(value);
			}
		}
		if ((bool)quad)
		{
			UnityEngine.Object.Destroy(quad);
		}
	}
}
