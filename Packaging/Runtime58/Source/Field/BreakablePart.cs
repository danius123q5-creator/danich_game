using System.Collections.Generic;
using UnityEngine;

public sealed class BreakablePart : MonoBehaviour
{
	private MeshFilter filter;

	private Collider intact;

	private Mesh original;

	private Mesh damaged;

	private MeshCollider collision;

	private Vector3 cell;

	private Vector3 min;

	private int nx;

	private int ny;

	private int nz;

	private int remaining;

	private bool[] cells;
	private List<List<int>> islands;

	private static readonly Vector3Int[] directions = new Vector3Int[6]
	{
		Vector3Int.right,
		Vector3Int.left,
		Vector3Int.up,
		Vector3Int.down,
		Vector3Int.forward,
		Vector3Int.back
	};

	private static readonly int[,] corners = new int[6, 4]
	{
		{ 1, 3, 7, 5 },
		{ 4, 6, 2, 0 },
		{ 2, 6, 7, 3 },
		{ 4, 0, 1, 5 },
		{ 5, 7, 6, 4 },
		{ 0, 2, 3, 1 }
	};

	private Material[] civilOriginalMaterials;

	private bool civilOriginalColliderEnabled;

	public void Init(MeshFilter f, Collider col)
	{
		filter = f;
		original = f.sharedMesh;
		intact = col;
		civilOriginalColliderEnabled = col.enabled;
		if (FieldCivilRepair.Eligible(GetComponentInParent<Buildable>()))
		{
			Renderer component = f.GetComponent<Renderer>();
			if ((bool)component)
			{
				civilOriginalMaterials = component.sharedMaterials;
			}
		}
	}

	internal bool RestoreCivilModel(Buildable owner)
	{
		if (!FieldCivilRepair.Eligible(owner) || owner.Health < owner.MaxHealth - 0.01f || GetComponentInParent<Buildable>() != owner || !filter || !original || !intact)
		{
			return false;
		}
		return RestoreModel();
	}

	internal bool RestoreModel()
	{
		if (!filter || !original || !intact) return false;
		if (filter.sharedMesh == original && !damaged && !collision)
		{
			return false;
		}
		filter.sharedMesh = original;
		Renderer component = filter.GetComponent<Renderer>();
		if ((bool)component && civilOriginalMaterials != null)
		{
			component.sharedMaterials = civilOriginalMaterials;
		}
		if ((bool)collision)
		{
			collision.enabled = false;
			collision.sharedMesh = null;
			Object.Destroy(collision);
			collision = null;
		}
		intact.enabled = civilOriginalColliderEnabled;
		if ((bool)damaged)
		{
			Object.Destroy(damaged);
			damaged = null;
		}
		cells = null;
		islands = null;
		remaining = 0;
		return true;
	}

	private int Index(int x, int y, int z)
	{
		return x + nx * (y + ny * z);
	}

	private bool Inside(int x, int y, int z)
	{
		if (x >= 0 && y >= 0 && z >= 0 && x < nx && y < ny && z < nz)
		{
			return cells[Index(x, y, z)];
		}
		return false;
	}

	internal void UseVoxelModel()
	{
		if (cells != null || !filter || !filter.sharedMesh || !intact) return;
		Rasterize();
		if (remaining == 0) return;
		intact.enabled = false;
		Rebuild();
	}

	private void Rasterize()
	{
		Bounds bounds = original.bounds;
		Vector3 vector = Vector3.Scale(bounds.size, base.transform.lossyScale);
		var size = new Vector3(Mathf.Abs(vector.x),Mathf.Abs(vector.y),Mathf.Abs(vector.z));
		// Give long, narrow parts enough cross sections to cut at the actual impact.
		nx = Resolution(size.x,Mathf.Max(size.y,size.z));
		ny = Resolution(size.y,Mathf.Max(size.x,size.z));
		nz = Resolution(size.z,Mathf.Max(size.x,size.y));
		cell = new Vector3(bounds.size.x / (float)nx, bounds.size.y / (float)ny, bounds.size.z / (float)nz);
		min = bounds.min;
		cells = new bool[nx * ny * nz];
		bool flag = original.name == "Cube";
		Vector3[] array = ((!flag && original.isReadable) ? original.vertices : null);
		int[] array2 = ((array != null) ? original.triangles : null);
		List<float> list = new List<float>();
		for (int i = 0; i < nz; i++)
		{
			for (int j = 0; j < ny; j++)
			{
				list.Clear();
				float num = min.y + ((float)j + 0.501f) * cell.y;
				float num2 = min.z + ((float)i + 0.503f) * cell.z;
				if (array2 != null)
				{
					for (int k = 0; k < array2.Length; k += 3)
					{
						Vector3 vector2 = array[array2[k]];
						Vector3 vector3 = array[array2[k + 1]] - vector2;
						Vector3 vector4 = array[array2[k + 2]] - vector2;
						float num3 = vector3.y * vector4.z - vector3.z * vector4.y;
						if (!(Mathf.Abs(num3) < 1E-07f))
						{
							float num4 = ((num - vector2.y) * vector4.z - (num2 - vector2.z) * vector4.y) / num3;
							float num5 = (vector3.y * (num2 - vector2.z) - vector3.z * (num - vector2.y)) / num3;
							if (num4 >= 0f && num5 >= 0f && num4 + num5 <= 1f)
							{
								list.Add(vector2.x + num4 * vector3.x + num5 * vector4.x);
							}
						}
					}
				}
				list.Sort();
				for (int l = 0; l < nx; l++)
				{
					float num6 = min.x + ((float)l + 0.5f) * cell.x;
					int num7 = 0;
					using (List<float>.Enumerator enumerator = list.GetEnumerator())
					{
						while (enumerator.MoveNext() && !(enumerator.Current > num6))
						{
							num7++;
						}
					}
					bool flag2 = flag || num7 % 2 == 1;
					if (array2 == null && !flag)
					{
						Vector3 vector5 = base.transform.TransformPoint(new Vector3(bounds.min.x - bounds.size.x - 1f, num, num2));
						Vector3 vector6 = base.transform.TransformPoint(new Vector3(num6, num, num2));
						Vector3 vector7 = base.transform.TransformPoint(new Vector3(bounds.max.x + bounds.size.x + 1f, num, num2));
						flag2 = intact.Raycast(new Ray(vector5, vector6 - vector5), out var hitInfo, (vector6 - vector5).magnitude) && intact.Raycast(new Ray(vector7, vector6 - vector7), out hitInfo, (vector6 - vector7).magnitude);
					}
					if (flag2)
					{
						cells[Index(l, j, i)] = true;
						remaining++;
					}
				}
			}
		}
	}

	private void RemoveMesh()
	{
		filter.sharedMesh = null;
		FieldBounds componentInParent = GetComponentInParent<FieldBounds>();
		if (!componentInParent || !componentInParent.owner || componentInParent.owner.IsPuppet || componentInParent.owner.Health <= 0f || componentInParent.structure == null)
		{
			return;
		}
		bool flag = false;
		var raised = componentInParent.owner.GetComponent<FieldElevatedSupport>();
		MeshFilter[] structure = raised && raised.DestructionVisual
			? raised.DestructionVisual.GetComponentsInChildren<MeshFilter>() : componentInParent.structure;
		foreach (MeshFilter meshFilter in structure)
		{
			if (meshFilter == filter)
			{
				flag = true;
			}
			if ((bool)meshFilter && (bool)meshFilter.sharedMesh && (bool)FieldGeometry.Surface(meshFilter))
			{
				return;
			}
		}
		if (flag)
		{
			componentInParent.owner.TakeDamage(componentInParent.owner.Health + 1f);
		}
	}

	static int Resolution(float length,float cross)
	{
		return Mathf.Clamp(Mathf.CeilToInt(length/.24f),1,length>3*cross?128:16);
	}

	internal bool AppendIslands(List<StructuralSupport.Region> output)
	{
		if (cells==null) return false;
		if (islands==null) islands=VoxelIslands.Find(cells,nx,ny);
		foreach (var group in islands) {
			Bounds local=new Bounds();
			for(int n=0;n<group.Count;n++) {
				int i=group[n];
				var corner=min+Vector3.Scale(cell,new Vector3(i%nx,i/nx%ny,i/(nx*ny)));
				if(n==0)local=new Bounds(corner+cell*.5f,cell);
				else {local.Encapsulate(corner);local.Encapsulate(corner+cell);}
			}
			output.Add(new StructuralSupport.Region {mesh=filter,cells=group,
				bounds=StructuralSupport.WorldBounds(transform,local)});
		}
		return true;
	}

	internal Mesh Extract(List<int> region)
	{
		Mesh snapshot;
		if(region==null || region.Count==remaining) {
			snapshot=Instantiate(filter.sharedMesh);
			remaining=0;cells=null;
			intact.enabled=false;
			if(collision)collision.enabled=false;
			RemoveMesh();
		} else {
			var source=cells;
			cells=new bool[source.Length];
			foreach(int i in region)cells[i]=true;
			snapshot=new Mesh();
			try {WriteMesh(snapshot);} finally {cells=source;}
			foreach(int i in region)cells[i]=false;
			remaining-=region.Count;
			Rebuild();
		}
		islands=null;
		return snapshot;
	}

	public void Carve(Vector3 point, float radius)
	{
		if (!intact || !filter || !filter.sharedMesh)
		{
			return;
		}
		var owner = GetComponentInParent<Buildable>();
		if (owner && !UISettings.RealisticDestruction) return;
		if (owner && FieldElevatedLogistics.IsLine(owner.Type)) FieldGeometry.VoxelizeLine(owner);
		FieldTree componentInParent = GetComponentInParent<FieldTree>();
		if ((bool)componentInParent && componentInParent.Damage(filter, point, radius))
		{
			return;
		}
		var support = componentInParent ? null : StructuralSupport.BeforeHit(filter);
		Bounds bounds = GetComponent<Renderer>().bounds;
		if ((bounds.center - point).magnitude + bounds.extents.magnitude <= radius)
		{
			intact.enabled = false;
			if ((bool)collision)
			{
				collision.enabled = false;
			}
			RemoveMesh();
			if(support)support.Resolve(point);
			if ((bool)componentInParent && componentInParent.stem == filter)
			{
				componentInParent.RemoveTree();
				return;
			}
			FieldMapCulling.Damaged(base.transform);
			Material sharedMaterial = GetComponent<Renderer>().sharedMaterial;
			Color color = (((bool)sharedMaterial && sharedMaterial.HasProperty("_Color")) ? sharedMaterial.color : Color.gray);
			BuildingVoxelDebris.Burst(bounds.center, 0.5f, color, 3);
			return;
		}
		if (!UISettings.RealisticDestruction) return;
		if (cells == null)
		{
			Rasterize();
		}
		int num = 0;
		Vector3 zero = Vector3.zero;
		float num2 = radius + Vector3.Scale(cell, base.transform.lossyScale).magnitude * 0.25f;
		Matrix4x4 localToWorldMatrix = base.transform.localToWorldMatrix;
		float num3 = num2 * num2;
		for (int i = 0; i < nz; i++)
		{
			for (int j = 0; j < ny; j++)
			{
				for (int k = 0; k < nx; k++)
				{
					int num4 = Index(k, j, i);
					if (cells[num4])
					{
						Vector3 vector = localToWorldMatrix.MultiplyPoint3x4(min + Vector3.Scale(new Vector3((float)k + 0.5f, (float)j + 0.5f, (float)i + 0.5f), cell));
						if (!((vector - point).sqrMagnitude > num3))
						{
							cells[num4] = false;
							num++;
							zero += vector;
						}
					}
				}
			}
		}
		if (num == 0)
		{
			return;
		}
		FieldMapCulling.Damaged(base.transform);
		remaining -= num;
		islands = null;
		Material sharedMaterial2 = GetComponent<Renderer>().sharedMaterial;
		Color color2 = (((bool)sharedMaterial2 && sharedMaterial2.HasProperty("_Color")) ? sharedMaterial2.color : Color.gray);
		Vector3 vector2 = zero / num;
		BuildingVoxelDebris.Burst(vector2, 0.6f, color2, Mathf.Clamp(num, 2, 20));
		FieldFragments.Spawn("Voxel", vector2, base.transform.rotation, Vector3.one * 0.18f, color2, (vector2 - point).normalized * 3f + Vector3.up * 2f);
		intact.enabled = false;
		if (remaining == 0)
		{
			if ((bool)collision)
			{
				collision.enabled = false;
			}
			RemoveMesh();
			if ((bool)componentInParent && componentInParent.stem == filter)
			{
				componentInParent.RemoveTree();
			}
		}
		else
		{
			Rebuild();
		}
		if(support)support.Resolve(point);
	}

	private void Rebuild()
	{
		if (!damaged) damaged=new Mesh {name="Damaged surface"};
		WriteMesh(damaged);
		filter.sharedMesh=damaged;
		if (!collision) {
			collision=intact.gameObject.AddComponent<MeshCollider>();
			if(GetComponentInParent<Rigidbody>())collision.convex=true;
		}
		collision.sharedMesh=null;
		collision.sharedMesh=damaged;
	}

	private void WriteMesh(Mesh target)
	{
		List<Vector3> list = new List<Vector3>();
		List<int> list2 = new List<int>();
		List<Vector2> list3 = new List<Vector2>();
		for (int i = 0; i < nz; i++)
		{
			for (int j = 0; j < ny; j++)
			{
				for (int k = 0; k < nx; k++)
				{
					if (!Inside(k, j, i))
					{
						continue;
					}
					for (int l = 0; l < 6; l++)
					{
						Vector3Int vector3Int = directions[l];
						if (!Inside(k + vector3Int.x, j + vector3Int.y, i + vector3Int.z))
						{
							int count = list.Count;
							for (int m = 0; m < 4; m++)
							{
								int num = corners[l, m];
								list.Add(min + Vector3.Scale(new Vector3(k + (num & 1), j + ((num >> 1) & 1), i + ((num >> 2) & 1)), cell));
								list3.Add(new Vector2((m >= 2) ? 1 : 0, (m == 1 || m == 2) ? 1 : 0));
							}
							list2.Add(count);
							list2.Add(count + 1);
							list2.Add(count + 2);
							list2.Add(count);
							list2.Add(count + 2);
							list2.Add(count + 3);
						}
					}
				}
			}
		}
		target.Clear();
		if(list.Count>65535)target.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
		target.SetVertices(list);
		target.SetUVs(0, list3);
		target.SetTriangles(list2, 0);
		target.RecalculateNormals();
		target.RecalculateBounds();
	}

	private void OnDestroy()
	{
		if ((bool)damaged)
		{
			Object.Destroy(damaged);
		}
	}
}
