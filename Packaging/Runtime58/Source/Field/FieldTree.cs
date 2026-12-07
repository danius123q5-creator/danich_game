using UnityEngine;

public sealed class FieldTree : MonoBehaviour
{
	public MeshFilter stem;

	private float height;

	private float radius;

	private float notch;

	private bool falling;

	public static void Attach(GameObject root)
	{
		MeshFilter[] componentsInChildren = root.GetComponentsInChildren<MeshFilter>();
		MeshFilter meshFilter = null;
		float num = float.PositiveInfinity;
		MeshFilter[] array = componentsInChildren;
		foreach (MeshFilter meshFilter2 in array)
		{
			if ((bool)FieldGeometry.Surface(meshFilter2))
			{
				float y = meshFilter2.GetComponent<Renderer>().bounds.min.y;
				if (y < num)
				{
					num = y;
					meshFilter = meshFilter2;
				}
			}
		}
		if ((bool)meshFilter)
		{
			FieldTree fieldTree = root.AddComponent<FieldTree>();
			fieldTree.stem = meshFilter;
			fieldTree.height = 0.1f;
			array = componentsInChildren;
			foreach (MeshFilter meshFilter3 in array)
			{
				fieldTree.height = Mathf.Max(fieldTree.height, meshFilter3.GetComponent<Renderer>().bounds.max.y - root.transform.position.y);
			}
			FieldForestVisualInfo component = root.GetComponent<FieldForestVisualInfo>();
			if ((bool)component && component.BaselineHeight > 0.1f)
			{
				fieldTree.height = component.BaselineHeight;
			}
			fieldTree.radius = Mathf.Clamp(fieldTree.height * 0.029f, 0.1f, 0.48f);
		}
	}

	public bool Damage(MeshFilter mesh, Vector3 point, float reach)
	{
		if (falling)
		{
			return true;
		}
		if (mesh != stem)
		{
			return false;
		}
		Vector3 position = base.transform.position;
		Vector3 vector = point - position;
		float magnitude = new Vector2(vector.x, vector.z).magnitude;
		if (reach >= Vector3.Distance(point, position + Vector3.up * height * 0.5f) + height * 0.59f)
		{
			RemoveTree();
			return true;
		}
		if (magnitude > radius + reach || vector.y - reach > height * 0.7f || vector.y + reach < 0f)
		{
			return false;
		}
		notch += Mathf.Max(0.04f, reach - Mathf.Max(0f, magnitude - radius));
		if (notch >= radius * 1.8f)
		{
			Fall(point);
		}
		else
		{
			BuildingVoxelDebris.Burst(point, 0.15f, new Color(0.35f, 0.23f, 0.12f), 2);
		}
		return true;
	}

	public void RemoveTree()
	{
		FieldMapCulling.Damaged(base.transform);
		base.gameObject.SetActive(value: false);
		Object.Destroy(base.gameObject);
	}

	public void Fall(Vector3 hit)
	{
		if (!falling)
		{
			if (!UISettings.RealisticDestruction) { RemoveTree(); return; }
			falling = true;
			FieldMapCulling.Damaged(base.transform);
			Collider[] componentsInChildren = GetComponentsInChildren<Collider>();
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].enabled = false;
			}
			CapsuleCollider capsuleCollider = base.gameObject.AddComponent<CapsuleCollider>();
			float num = Mathf.Max(0.001f, Mathf.Abs(base.transform.lossyScale.y));
			capsuleCollider.height = height / num;
			capsuleCollider.radius = radius / Mathf.Max(0.001f, Mathf.Abs(base.transform.lossyScale.x));
			capsuleCollider.center = Vector3.up * capsuleCollider.height * 0.5f;
			Rigidbody rigidbody = base.gameObject.AddComponent<Rigidbody>();
			rigidbody.mass = Mathf.Max(12f, height * 7f);
			rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
			Vector3 vector = Vector3.ProjectOnPlane(base.transform.position - hit, Vector3.up);
			if (vector.sqrMagnitude < 0.001f)
			{
				vector = base.transform.right;
			}
			rigidbody.angularVelocity = Vector3.Cross(Vector3.up, vector.normalized) * 1.1f;
			rigidbody.AddForce(vector.normalized * 0.8f, ForceMode.VelocityChange);
			Invoke("RemoveTree", 2f);
		}
	}
}
