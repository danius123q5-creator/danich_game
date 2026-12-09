using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class VoxelWallDamage : MonoBehaviour
{
	private const float Cell = 0.11f;

	private Buildable wall;

	private bool[,,] alive;

	private int nx;

	private int ny;

	private int nz;

	private int level = -1;

	private float width;

	private float height;

	private float depth;

	private GameObject voxelObject;

	private MeshFilter filter;

	private MeshCollider meshCollider;

	private Material material;

	private float observedHealth;

	private readonly List<Collider> disabled = new List<Collider>();

	private Transform hiddenWallVisual;

	public static bool Supports(Buildable b)
	{
		if (b != null && UISettings.RealisticDestruction)
		{
			if (b.Type != 3 && b.Type != 16 && b.Type != 17 && b.Type != 43)
			{
				return b.Type == 44;
			}
			return true;
		}
		return false;
	}

	public static void Hit(Buildable b, Vector3 worldPoint, Vector3 shotDirection, float damage)
	{
		if (Supports(b) && !b.Building)
		{
			VoxelWallDamage voxelWallDamage = b.GetComponent<VoxelWallDamage>();
			if (voxelWallDamage == null)
			{
				voxelWallDamage = b.gameObject.AddComponent<VoxelWallDamage>();
			}
			voxelWallDamage.ApplyHit(worldPoint, shotDirection, damage);
		}
	}

	public static void Blast(Vector3 worldPoint, float radius, float damage, bool playerGrenade = false)
	{
		foreach (Buildable item in new List<Buildable>(Buildable.All))
		{
			bool voxels=Supports(item);
            bool grenadeWall=playerGrenade && item && (item.Type==3 || item.Type==16 || item.Type==17 || item.Type==43 || item.Type==44);
            if (!item || item.Building || item.Health <= 0f || (UISettings.RealisticDestruction && !voxels && !grenadeWall))
			{
				continue;
			}
			Collider componentInChildren = item.GetComponentInChildren<Collider>();
			Vector3 vector = ((componentInChildren != null) ? (componentInChildren is MeshCollider mesh && !mesh.convex ? mesh.bounds.ClosestPoint(worldPoint) : componentInChildren.ClosestPoint(worldPoint)) : item.transform.position);
			if (!((vector - worldPoint).sqrMagnitude > radius * radius))
			{
				Vector3 direction = (((vector - worldPoint).sqrMagnitude > 0.001f) ? (vector - worldPoint).normalized : Vector3.up);
				if(!voxels) item.TakeDamage(damage);
                else {
                VoxelWallDamage voxelWallDamage = item.GetComponent<VoxelWallDamage>();
				if (voxelWallDamage == null)
				{
					voxelWallDamage = item.gameObject.AddComponent<VoxelWallDamage>();
				}
				float forcedRadius = ((damage >= 100f) ? Mathf.Clamp(radius * 0.38f, 0.75f, 1.8f) : 0f);
				voxelWallDamage.ApplyHit(vector, direction, damage, forcedRadius);
				}
                if (grenadeWall && item.Health <= 0f)
				{
					Achievements.DefenseAward("base-grenade-wall");
					if(item.Team==0 && !item.IsPuppet && grenadeWall) Achievements.DefenseAward("base-own-wall");
				}
			}
		}
	}

	private void Awake()
	{
		wall = GetComponent<Buildable>();
	}

	private int[] suspendedCells;

	internal void SuspendVoxelDamage()
	{
		if (alive == null) return;
		suspendedCells = MissingCells();
		RestoreVisualAndColliders();
		alive = null;
	}

	internal int[] MissingCells()
	{
		if (alive == null)
		{
			return suspendedCells;
		}
		List<int> list = new List<int>();
		for (int i = 0; i < nx; i++)
		{
			for (int j = 0; j < ny; j++)
			{
				for (int k = 0; k < nz; k++)
				{
					if (!alive[i, j, k])
					{
						list.Add((i * ny + j) * nz + k);
					}
				}
			}
		}
		return list.ToArray();
	}

	internal void RestoreMissingCells(int[] missing)
	{
		if (!UISettings.RealisticDestruction)
		{
			suspendedCells = missing;
			return;
		}
		suspendedCells = null;
		BuildGrid();
		foreach (int num in missing)
		{
			if (num >= 0 && num < nx * ny * nz)
			{
				alive[num / (ny * nz), num / nz % ny, num % nz] = false;
			}
		}
		RebuildMesh();
	}

	private void Update()
	{
		if (!UISettings.RealisticDestruction) return;
		if (suspendedCells != null) RestoreMissingCells(suspendedCells);
		if (wall != null && alive != null && wall.Level != level)
		{
			BuildGrid();
		}
		if (wall != null && alive != null && wall.Health > observedHealth + 0.01f && wall.GetComponent<TravelerWall>() == null)
		{
			RestoreCells(wall.Health - observedHealth);
		}
		if (wall != null)
		{
			observedHealth = wall.Health;
		}
	}

	private void ApplyHit(Vector3 worldPoint, Vector3 direction, float damage, float forcedRadius = 0f)
	{
		if (suspendedCells != null) RestoreMissingCells(suspendedCells);
		if (alive == null || level != wall.Level)
		{
			BuildGrid();
		}
		Vector3 vector = base.transform.InverseTransformPoint(worldPoint);
		float num = Mathf.Max(forcedRadius, Mathf.Lerp(0.24f, 0.46f, Mathf.Clamp01(damage / 55f)));
		int num2 = 0;
		for (int i = 0; i < nx; i++)
		{
			for (int j = 0; j < ny; j++)
			{
				for (int k = 0; k < nz; k++)
				{
					if (alive[i, j, k])
					{
						Vector3 vector2 = Center(i, j, k) - vector;
						vector2.z *= 0.28f;
						float num3 = Hash(i, j, k) * 0.11f * 0.45f;
						if (vector2.sqrMagnitude <= (num + num3) * (num + num3))
						{
							alive[i, j, k] = false;
							num2++;
						}
					}
				}
			}
		}
		if (num2 != 0)
		{
			Color color = ((wall.GetComponent<TravelerWall>() != null) ? new Color(0.41f, 0.29f, 0.18f) : new Color(0.48f, 0.46f, 0.43f));
			EngineerDebris.Emit(worldPoint, direction.normalized * 3f, color, Mathf.Clamp(num2 / 12, 2, 8));
			DropUnsupportedCells(worldPoint);
			RebuildMesh();
			if (!MaybeCollapse(direction, num2))
			{
				wall.TakeDamage(damage * 0.15f + (float)num2 * 0.06f);
				observedHealth = wall.Health;
				GpuDestructionWorld.Blast(worldPoint + direction.normalized * 0.08f, Mathf.Max(0.5f, num * 1.7f), color, Mathf.Clamp(num2 * 18, 72, 650));
			}
		}
	}

	private bool MaybeCollapse(Vector3 blastDirection, int removed)
	{
		int num = 0;
		int num2 = nx * nz;
		for (int i = 0; i < nx; i++)
		{
			for (int j = 0; j < nz; j++)
			{
				if (alive[i, 0, j])
				{
					num++;
				}
			}
		}
		if (((num2 > 0) ? ((float)num / (float)num2) : 0f) > 0.42f && wall.Health > wall.MaxHealth * 0.28f)
		{
			return false;
		}
		meshCollider.enabled = false;
		if(filter.sharedMesh && filter.sharedMesh.vertexCount>0)
			PhysicalWreck.DropMesh(filter,Object.Instantiate(filter.sharedMesh),voxelObject.transform.position-blastDirection);
		GpuDestructionWorld.Blast(voxelObject.transform.position + Vector3.up * height * 0.35f, Mathf.Max(1.2f, width * 0.45f), new Color(0.48f, 0.46f, 0.43f), Mathf.Clamp(removed * 24, 256, 1600));
		voxelObject.SetActive(false);
		alive = null;
		base.enabled = false;
		wall.TakeDamage(wall.Health + 1f);
		return true;
	}

	private void BuildGrid()
	{
		RestoreVisualAndColliders();
		level = wall.Level;
		observedHealth = wall.Health;
		bool flag = wall.Type == 16 || wall.Type == 43;
		bool flag2 = wall.Type == 17;
		width = (flag ? 4.4f : 2.2f);
		height = (flag2 ? (4.2f + 0.3f * (float)level) : (1.4f + 0.12f * (float)level));
		depth = (flag2 ? 0.32f : 0.3f) + 0.12f * (float)level;
		nx = Mathf.Max(2, Mathf.CeilToInt(width / 0.11f));
		ny = Mathf.Max(2, Mathf.CeilToInt(height / 0.11f));
		nz = Mathf.Max(2, Mathf.CeilToInt(depth / 0.11f));
		alive = new bool[nx, ny, nz];
		for (int i = 0; i < nx; i++)
		{
			for (int j = 0; j < ny; j++)
			{
				for (int k = 0; k < nz; k++)
				{
					alive[i, j, k] = true;
				}
			}
		}
		string text = (flag ? "WallLongModel" : (flag2 ? "WallTallModel" : "WallModel"));
		Transform[] componentsInChildren = GetComponentsInChildren<Transform>(includeInactive: true);
		foreach (Transform transform in componentsInChildren)
		{
			if (transform != base.transform && transform.name == text)
			{
				hiddenWallVisual = transform;
				break;
			}
		}
		Renderer renderer = ((hiddenWallVisual != null) ? hiddenWallVisual.GetComponentInChildren<Renderer>(includeInactive: true) : null);
		if (hiddenWallVisual != null)
		{
			hiddenWallVisual.gameObject.SetActive(value: false);
		}
		Collider[] components = GetComponents<Collider>();
		foreach (Collider collider in components)
		{
			if (!collider.isTrigger && collider is BoxCollider boxCollider && boxCollider.size.x >= 2f && boxCollider.size.z <= 1f)
			{
				collider.enabled = false;
				disabled.Add(collider);
			}
		}
		voxelObject = new GameObject("Voxel wall — live holes");
		voxelObject.transform.SetParent(base.transform, worldPositionStays: false);
		filter = voxelObject.AddComponent<MeshFilter>();
		MeshRenderer meshRenderer = voxelObject.AddComponent<MeshRenderer>();
		FieldScene.Changed(meshRenderer);
		Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
		material = ((renderer != null && renderer.sharedMaterial != null) ? new Material(renderer.sharedMaterial) : new Material(shader)
		{
			color = ((level >= 3) ? new Color(0.45f, 0.46f, 0.5f) : new Color(0.5f, 0.5f, 0.52f))
		});
		meshRenderer.sharedMaterial = material;
		meshRenderer.shadowCastingMode = ShadowCastingMode.On;
		meshRenderer.receiveShadows = true;
		meshCollider = voxelObject.AddComponent<MeshCollider>();
		RebuildMesh();
	}

	public void OnHealthRestored(float repairedHp)
	{
		if (suspendedCells != null && wall.Health >= wall.MaxHealth - 0.01f) suspendedCells = null;
		if (!(repairedHp <= 0f) && alive != null)
		{
			RestoreCells(repairedHp);
			observedHealth = ((wall != null) ? wall.Health : observedHealth);
		}
	}

	private void RestoreCells(float repairedHp)
	{
		if (wall.Health >= wall.MaxHealth - 0.01f)
		{
			RestoreVisualAndColliders();
			alive = null;
			base.enabled = false;
			Object.Destroy(this);
			return;
		}
		int num = Mathf.Max(1, Mathf.CeilToInt(repairedHp / 1.25f));
		for (int i = 0; i < ny; i++)
		{
			if (num <= 0)
			{
				break;
			}
			for (int j = 0; j < nx; j++)
			{
				if (num <= 0)
				{
					break;
				}
				for (int k = 0; k < nz; k++)
				{
					if (num <= 0)
					{
						break;
					}
					if (!alive[j, i, k])
					{
						alive[j, i, k] = true;
						num--;
					}
				}
			}
		}
		RebuildMesh();
	}

	private void RestoreVisualAndColliders()
	{
		if (hiddenWallVisual != null)
		{
			hiddenWallVisual.gameObject.SetActive(value: true);
		}
		hiddenWallVisual = null;
		foreach (Collider item in disabled)
		{
			if (item != null)
			{
				item.enabled = true;
			}
		}
		disabled.Clear();
		if (voxelObject != null)
		{
			if (filter && filter.sharedMesh) Object.Destroy(filter.sharedMesh);
			filter = null;
			voxelObject.SetActive(value: false);
			Object.Destroy(voxelObject);
		}
		if (material != null)
		{
			Object.Destroy(material);
		}
	}

	private Vector3 Center(int x, int y, int z)
	{
		return new Vector3((0f - width) * 0.5f + ((float)x + 0.5f) * width / (float)nx, ((float)y + 0.5f) * height / (float)ny, (0f - depth) * 0.5f + ((float)z + 0.5f) * depth / (float)nz);
	}

	private static float Hash(int x, int y, int z)
	{
		int num = (x * 73856093) ^ (y * 19349663) ^ (z * 83492791);
		return (float)(uint)(((num ^ (num >>> 13)) * 1274126177) & 0x3FF) / 1023f;
	}

	private bool IsAlive(int x, int y, int z)
	{
		if (x >= 0 && y >= 0 && z >= 0 && x < nx && y < ny && z < nz)
		{
			return alive[x, y, z];
		}
		return false;
	}

	private void DropUnsupportedCells(Vector3 hit)
	{
		var flat = new bool[nx*ny*nz];
		for(int z=0;z<nz;z++)
			for(int y=0;y<ny;y++)
				for(int x=0;x<nx;x++) flat[x+nx*(y+ny*z)]=alive[x,y,z];
		var groups=VoxelIslands.Find(flat,nx,ny);
		if (!groups.Exists(g=>g.Exists(i=>i/nx%ny==0)))return;
		var original=alive;
		foreach(var group in groups) {
			if(group.Exists(i=>i/nx%ny==0))continue;
			alive=new bool[nx,ny,nz];
			foreach(int i in group) {
				int x=i%nx,y=i/nx%ny,z=i/(nx*ny);
				alive[x,y,z]=true;
				original[x,y,z]=false;
			}
			Mesh fragment;
			try {fragment=BuildWallMesh();} finally {alive=original;}
			PhysicalWreck.DropMesh(filter,fragment,hit);
		}
	}

	private Mesh BuildWallMesh()
	{
		List<Vector3> list = new List<Vector3>(8192);
		List<Vector3> list2 = new List<Vector3>(8192);
		List<int> list3 = new List<int>(12288);
		Vector3 vector = new Vector3(width / (float)nx, height / (float)ny, depth / (float)nz);
		for (int i = 0; i < nx; i++)
		{
			for (int j = 0; j < ny; j++)
			{
				for (int k = 0; k < nz; k++)
				{
					if (alive[i, j, k])
					{
						Vector3 c = Center(i, j, k);
						Vector3 h = vector * 0.5f;
						if (!IsAlive(i + 1, j, k))
						{
							Face(list, list2, list3, c, h, Vector3.right);
						}
						if (!IsAlive(i - 1, j, k))
						{
							Face(list, list2, list3, c, h, Vector3.left);
						}
						if (!IsAlive(i, j + 1, k))
						{
							Face(list, list2, list3, c, h, Vector3.up);
						}
						if (!IsAlive(i, j - 1, k))
						{
							Face(list, list2, list3, c, h, Vector3.down);
						}
						if (!IsAlive(i, j, k + 1))
						{
							Face(list, list2, list3, c, h, Vector3.forward);
						}
						if (!IsAlive(i, j, k - 1))
						{
							Face(list, list2, list3, c, h, Vector3.back);
						}
					}
				}
			}
		}
		Mesh mesh = new Mesh
		{
			name = "DamagedWallVoxels",
			indexFormat = IndexFormat.UInt32
		};
		mesh.SetVertices(list);
		mesh.SetNormals(list2);
		mesh.SetTriangles(list3, 0);
		mesh.RecalculateBounds();
		return mesh;
	}

	private void RebuildMesh()
	{
		Mesh mesh=BuildWallMesh();
		Mesh sharedMesh = filter.sharedMesh;
		filter.sharedMesh = mesh;
		meshCollider.sharedMesh = null;
		meshCollider.sharedMesh = mesh;
		if (sharedMesh != null)
		{
			Object.Destroy(sharedMesh);
		}
	}

	private static void Face(List<Vector3> v, List<Vector3> n, List<int> t, Vector3 c, Vector3 h, Vector3 normal)
	{
		Vector3 vector;
		Vector3 vector2;
		if (Mathf.Abs(normal.x) > 0.5f)
		{
			vector = Vector3.up * h.y;
			vector2 = Vector3.forward * h.z;
		}
		else if (Mathf.Abs(normal.y) > 0.5f)
		{
			vector = Vector3.forward * h.z;
			vector2 = Vector3.right * h.x;
		}
		else
		{
			vector = Vector3.right * h.x;
			vector2 = Vector3.up * h.y;
		}
		Vector3 vector3 = c + Vector3.Scale(normal, h);
		int count = v.Count;
		if (normal.x + normal.y + normal.z > 0f)
		{
			v.Add(vector3 - vector - vector2);
			v.Add(vector3 + vector - vector2);
			v.Add(vector3 + vector + vector2);
			v.Add(vector3 - vector + vector2);
		}
		else
		{
			v.Add(vector3 - vector + vector2);
			v.Add(vector3 + vector + vector2);
			v.Add(vector3 + vector - vector2);
			v.Add(vector3 - vector - vector2);
		}
		for (int i = 0; i < 4; i++)
		{
			n.Add(normal);
		}
		t.Add(count);
		t.Add(count + 1);
		t.Add(count + 2);
		t.Add(count);
		t.Add(count + 2);
		t.Add(count + 3);
	}

	private void OnDestroy()
	{
		if (filter != null && filter.sharedMesh != null)
		{
			Object.Destroy(filter.sharedMesh);
		}
		if (material != null)
		{
			Object.Destroy(material);
		}
	}
}
