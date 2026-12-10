using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

public static class FieldGeometry
{
	private struct BlastJob
	{
		public MeshFilter mesh;

		public Vector3 point;

		public float radius;
	}

	private static readonly Plane[] planes = new Plane[6];

	private static readonly Dictionary<Buildable, FieldBounds> buildings = new Dictionary<Buildable, FieldBounds>();

	private static readonly Dictionary<MeshFilter, Collider> surfaces = new Dictionary<MeshFilter, Collider>();

	private static readonly List<MeshFilter> registered = new List<MeshFilter>();

	private static int sweep;

	private static Matrix4x4 viewProjection;

	private static Camera currentCamera;

	private static int viewRevision;

	private static int frame = -1;

	private static readonly Queue<BlastJob> pending = new Queue<BlastJob>();

	private static readonly HashSet<MeshFilter> unique = new HashSet<MeshFilter>();

	private static Collider[] nearby = new Collider[128];

	public static int PendingBlasts => pending.Count;

	internal static Collider Surface(MeshFilter mesh)
	{
		if (!mesh || !surfaces.TryGetValue(mesh, out var value))
		{
			return null;
		}
		return value;
	}

	private static void Register(MeshFilter mesh, Collider collider)
	{
		if (!surfaces.ContainsKey(mesh))
		{
			registered.Add(mesh);
		}
		surfaces[mesh] = collider;
	}

	internal static BreakablePart Damageable(MeshFilter mesh)
	{
		Collider collider = Surface(mesh);
		if (!collider || (!UISettings.RealisticDestruction && mesh.GetComponentInParent<Buildable>()))
		{
			return null;
		}
		if (mesh.TryGetComponent<BreakablePart>(out var component))
		{
			return component;
		}
		BreakablePart breakablePart = mesh.gameObject.AddComponent<BreakablePart>();
		breakablePart.Init(mesh, collider);
		return breakablePart;
	}

	public static void VoxelizeLine(Buildable owner)
	{
		if (!UISettings.RealisticDestruction || !owner || owner.Building || !FieldElevatedLogistics.IsLine(owner.Type)) return;
		if (!buildings.TryGetValue(owner, out var bounds) || bounds.voxelLine) return;
		var raised = owner.GetComponent<FieldElevatedSupport>();
		var meshes = raised && raised.DestructionVisual
			? raised.DestructionVisual.GetComponentsInChildren<MeshFilter>()
			: bounds.structure;
		if (meshes == null) return;
		bounds.voxelLine = true;
		foreach (var mesh in meshes)
		{
			var part = Damageable(mesh);
			if (part) part.UseVoxelModel();
		}
	}

	public static void StopVoxelDamage()
	{
		pending.Clear();
		FieldFragments.Clear();
		PhysicalWreck.ClearAll();
		foreach (var bounds in buildings.Values)
		{
			if (!bounds) continue;
			bounds.voxelLine = false;
			foreach (var part in bounds.GetComponentsInChildren<BreakablePart>(true))
				part.RestoreModel();
		}
	}

	public static void Unregister(Buildable b)
	{
		buildings.Remove(b);
	}

	public static float Visible(Vector3 facing, Vector3 towards, Buildable b)
	{
		if (WorldCuller.ZamorozhenVzglyad)
		{
			return Vector3.Dot(facing, towards);
		}
		if (frame != Time.frameCount)
		{
			Camera main = Camera.main;
			if ((bool)main)
			{
				Matrix4x4 cullingMatrix = main.cullingMatrix;
				if (main != currentCamera || !cullingMatrix.Equals(viewProjection))
				{
					GeometryUtility.CalculateFrustumPlanes(cullingMatrix, planes);
					viewProjection = cullingMatrix;
					viewRevision++;
				}
			}
			currentCamera = main;
			frame = Time.frameCount;
		}
		if (!currentCamera || !b || !buildings.TryGetValue(b, out var value))
		{
			return 1f;
		}
		Matrix4x4 localToWorldMatrix = b.transform.localToWorldMatrix;
		if (value.testedView < 0 || !localToWorldMatrix.Equals(value.lastTransform))
		{
			Bounds local = value.local;
			Vector3 extents = local.extents;
			Vector3 vector = Abs(localToWorldMatrix.MultiplyVector(Vector3.right * extents.x)) + Abs(localToWorldMatrix.MultiplyVector(Vector3.up * extents.y)) + Abs(localToWorldMatrix.MultiplyVector(Vector3.forward * extents.z));
			value.world = new Bounds(localToWorldMatrix.MultiplyPoint3x4(local.center), 2f * vector + Vector3.one * 2f);
			value.lastTransform = localToWorldMatrix;
			value.testedView = -1;
		}
		if (value.testedView != viewRevision)
		{
			value.visible = GeometryUtility.TestPlanesAABB(planes, value.world);
			value.testedView = viewRevision;
		}
		return value.visible ? 1 : (-1);
	}

	private static Vector3 Abs(Vector3 v)
	{
		return new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
	}

	public static void Building(Buildable b, Transform visual)
	{
		Vector3 localScale = visual.localScale;
		if (b.Building)
		{
			visual.localScale = localScale / 0.3f;
		}
		FieldBounds fieldBounds = b.GetComponent<FieldBounds>() ?? b.gameObject.AddComponent<FieldBounds>();
		Bounds local = new Bounds(Vector3.zero, Vector3.one * 0.1f);
		Matrix4x4 worldToLocalMatrix = b.transform.worldToLocalMatrix;
		MeshFilter[] componentsInChildren = visual.GetComponentsInChildren<MeshFilter>(includeInactive: true);
		MeshFilter[] array = componentsInChildren;
		foreach (MeshFilter meshFilter in array)
		{
			if ((bool)meshFilter.sharedMesh)
			{
				Bounds bounds = meshFilter.sharedMesh.bounds;
				Matrix4x4 matrix4x = worldToLocalMatrix * meshFilter.transform.localToWorldMatrix;
				Vector3 extents = bounds.extents;
				Vector3 vector = Abs(matrix4x.MultiplyVector(Vector3.right * extents.x)) + Abs(matrix4x.MultiplyVector(Vector3.up * extents.y)) + Abs(matrix4x.MultiplyVector(Vector3.forward * extents.z));
				local.Encapsulate(new Bounds(matrix4x.MultiplyPoint3x4(bounds.center), 2f * vector));
			}
		}
		fieldBounds.structure = componentsInChildren;
		fieldBounds.voxelLine = false;
		fieldBounds.local = local;
		fieldBounds.owner = b;
		fieldBounds.testedView = -1;
		buildings[b] = fieldBounds;
		visual.localScale = localScale;
		if (componentsInChildren.Length == 0 || b is Wall || b is WallTurret)
		{
			return;
		}
		Collider[] components = b.GetComponents<Collider>();
		foreach (Collider collider in components)
		{
			if (!collider.isTrigger && !(collider is CharacterController))
			{
				collider.enabled = false;
				UnityEngine.Object.Destroy(collider);
			}
		}
		array = componentsInChildren;
		for (int i = 0; i < array.Length; i++)
		{
			AddHull(array[i]);
		}
		StructuralSupport.Register(b.gameObject, array);
	}

	private static bool CompactTree(GameObject root)
	{
		FieldForestVisualInfo component = root.GetComponent<FieldForestVisualInfo>();
		if (!component || component.TrunkRadius <= 0.06f || component.TrunkHeight <= 0.3f)
		{
			return false;
		}
		if ((bool)component.StandingCollider)
		{
			return true;
		}
		MeshFilter meshFilter = null;
		float num = float.PositiveInfinity;
		MeshFilter[] componentsInChildren = root.GetComponentsInChildren<MeshFilter>(includeInactive: true);
		foreach (MeshFilter meshFilter2 in componentsInChildren)
		{
			if ((bool)meshFilter2.sharedMesh && !(meshFilter2.sharedMesh.name == "Field canopy") && (bool)meshFilter2.GetComponent<MeshRenderer>() && !(Vector3.Dot(meshFilter2.transform.up, Vector3.up) < 0.96f))
			{
				float y = meshFilter2.GetComponent<Renderer>().bounds.min.y;
				if (y < num)
				{
					num = y;
					meshFilter = meshFilter2;
				}
			}
		}
		if (!meshFilter)
		{
			return false;
		}
		Transform transform = meshFilter.transform;
		Vector3 lossyScale = transform.lossyScale;
		float num2 = Mathf.Max(Mathf.Abs(lossyScale.x), Mathf.Abs(lossyScale.z));
		float num3 = Mathf.Abs(lossyScale.y);
		if (num2 < 0.0001f || num3 < 0.0001f)
		{
			return false;
		}
		Collider[] componentsInChildren2 = root.GetComponentsInChildren<Collider>(includeInactive: true);
		foreach (Collider collider in componentsInChildren2)
		{
			if (!collider.isTrigger)
			{
				collider.enabled = false;
				UnityEngine.Object.Destroy(collider);
			}
		}
		float trunkRadius = component.TrunkRadius;
		float num4 = Mathf.Max(component.TrunkHeight, 2f * trunkRadius);
		CapsuleCollider capsuleCollider = meshFilter.gameObject.AddComponent<CapsuleCollider>();
		capsuleCollider.direction = 1;
		capsuleCollider.center = transform.InverseTransformPoint(root.transform.position + Vector3.up * (num4 * 0.5f));
		capsuleCollider.radius = trunkRadius / num2;
		capsuleCollider.height = num4 / num3;
		Register(meshFilter, capsuleCollider);
		component.StandingCollider = capsuleCollider;
		return true;
	}

	public static void Scenery(GameObject root)
	{
		if (!CompactTree(root))
		{
			MeshFilter[] componentsInChildren = root.GetComponentsInChildren<MeshFilter>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				AddHull(componentsInChildren[i]);
			}
			StructuralSupport.Register(root, componentsInChildren);
		}
		FieldSurfaces.SurfaceRoot(root);
	}

	public static void SceneryTransform(Transform root)
	{
		if ((bool)root)
		{
			Scenery(root.gameObject);
		}
	}

	public static void ExistingSurface(MeshRenderer renderer)
	{
		if (!GameBootstrap.World || !renderer.transform.IsChildOf(GameBootstrap.World))
		{
			return;
		}
		var train = DeathTrain.Active;
		if (train && train.Consist && renderer.transform.IsChildOf(train.Consist)) return;
		MeshFilter component = renderer.GetComponent<MeshFilter>();
		Collider component2 = renderer.GetComponent<Collider>();
		if ((bool)component && (bool)component.sharedMesh && (bool)component2 && component2.enabled && !component2.isTrigger && !Surface(component) && !(component2 is CharacterController) && !component.GetComponentInParent<Buildable>() && !component.GetComponentInParent<PlayerController>() && !component.GetComponentInParent<Zombie>() && !component.GetComponentInParent<Rigidbody>() && !(renderer.bounds.size.sqrMagnitude > 32400f) && renderer.gameObject.layer != 2)
		{
			if (component2 is MeshCollider || (component2 is BoxCollider && component.sharedMesh.name == "Cube"))
			{
				Register(component, component2);
			}
			else
			{
				AddHull(component);
			}
		}
	}

	public static void Prop(Component prop)
	{
		if (!prop)
		{
			return;
		}
		Collider[] components = prop.GetComponents<Collider>();
		foreach (Collider collider in components)
		{
			if (!collider.isTrigger && !(collider is CharacterController))
			{
				collider.enabled = false;
				UnityEngine.Object.Destroy(collider);
			}
		}
		Scenery(prop.gameObject);
		FieldMapCulling.InteractiveProp(prop.gameObject);
	}

	internal static void AddHull(MeshFilter f)
	{
		Mesh sharedMesh = f.sharedMesh;
		if (!sharedMesh || sharedMesh.name == "Field canopy" || sharedMesh.name.StartsWith("Field crane visual/") || !f.GetComponent<MeshRenderer>() || (bool)f.GetComponent<TextMesh>() || (bool)Surface(f))
		{
			return;
		}
		Collider[] components = f.GetComponents<Collider>();
		foreach (Collider collider in components)
		{
			if (!collider.isTrigger)
			{
				collider.enabled = false;
				UnityEngine.Object.Destroy(collider);
			}
		}
		GameObject gameObject = f.gameObject;
		Collider collider2;
		if (sharedMesh.name == "Cube")
		{
			BoxCollider boxCollider = gameObject.AddComponent<BoxCollider>();
			boxCollider.center = sharedMesh.bounds.center;
			boxCollider.size = sharedMesh.bounds.size;
			collider2 = boxCollider;
		}
		else
		{
			MeshCollider meshCollider = gameObject.AddComponent<MeshCollider>();
			if (meshCollider.sharedMesh != sharedMesh)
			{
				meshCollider.sharedMesh = sharedMesh;
			}
			if ((bool)gameObject.GetComponentInParent<Rigidbody>())
			{
				meshCollider.convex = true;
			}
			collider2 = meshCollider;
		}
		Register(f, collider2);
	}

	public static void Hit(RaycastHit hit)
	{
		if ((bool)hit.collider)
		{
			BreakablePart breakablePart = Damageable(hit.collider.GetComponent<MeshFilter>());
			if ((bool)breakablePart)
			{
				breakablePart.Carve(hit.point, 0.42f);
			}
		}
	}

	public static void ClearBlasts()
	{
		pending.Clear();
		unique.Clear();
		surfaces.Clear();
		registered.Clear();
		sweep = 0;
	}

	public static void Blast(Vector3 point, float radius)
	{
		int num;
		while ((num = Physics.OverlapSphereNonAlloc(point, radius, nearby, -5, QueryTriggerInteraction.Ignore)) == nearby.Length)
		{
			Array.Resize(ref nearby, nearby.Length * 2);
		}
		for (int i = 0; i < num; i++)
		{
			MeshFilter component = nearby[i].GetComponent<MeshFilter>();
			nearby[i] = null;
			if ((bool)Surface(component) && unique.Add(component))
			{
				pending.Enqueue(new BlastJob
				{
					mesh = component,
					point = point,
					radius = radius
				});
			}
		}
		unique.Clear();
	}

	public static void FlushBlasts()
	{
		for (int i = 0; i < 8; i++)
		{
			if (registered.Count <= 0)
			{
				break;
			}
			if (sweep >= registered.Count)
			{
				sweep = 0;
			}
			MeshFilter meshFilter = registered[sweep];
			if ((bool)meshFilter)
			{
				sweep++;
				continue;
			}
			surfaces.Remove(meshFilter);
			registered[sweep] = registered[registered.Count - 1];
			registered.RemoveAt(registered.Count - 1);
		}
		if (pending.Count == 0)
		{
			return;
		}
		long num = Stopwatch.GetTimestamp() + Stopwatch.Frequency / 1000;
		do
		{
			BlastJob blastJob = pending.Dequeue();
			BreakablePart breakablePart = Damageable(blastJob.mesh);
			if ((bool)breakablePart)
			{
				breakablePart.Carve(blastJob.point, blastJob.radius);
			}
		}
		while (pending.Count > 0 && Stopwatch.GetTimestamp() < num);
	}
}
