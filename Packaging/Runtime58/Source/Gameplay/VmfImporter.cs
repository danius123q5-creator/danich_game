using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

public static class VmfImporter
{
	public class Node
	{
		public string name;

		public readonly Dictionary<string, string> kv = new Dictionary<string, string>();

		public readonly List<Node> children = new List<Node>();

		public string Get(string key, string def = "")
		{
			if (!kv.TryGetValue(key, out var value))
			{
				return def;
			}
			return value;
		}

		public IEnumerable<Node> Where(string n)
		{
			foreach (Node child in children)
			{
				if (child.name == n)
				{
					yield return child;
				}
			}
		}
	}

	public struct Result
	{
		public Vector3 spawn;

		public bool hasSpawn;

		public float spawnYaw;

		public int brushes;

		public int tris;

		public int entities;
	}

	private struct Pl
	{
		public Vector3 n;

		public float d;

		public Color32 col;

		public Node side;
	}

	private class MeshBuild
	{
		public readonly List<Vector3> v = new List<Vector3>();

		public readonly List<Vector3> nrm = new List<Vector3>();

		public readonly List<Vector2> uv = new List<Vector2>();

		public readonly List<int> tri = new List<int>();

		public void AddTri(Vector3 a, Vector3 b, Vector3 c, Vector3 sourceNormal)
		{
			Vector3 normalized = new Vector3(sourceNormal.x, sourceNormal.z, sourceNormal.y).normalized;
			if (Vector3.Dot(Vector3.Cross(b - a, c - a), normalized) < 0f)
			{
				Vector3 vector = b;
				b = c;
				c = vector;
			}
			int count = v.Count;
			v.Add(a);
			v.Add(b);
			v.Add(c);
			nrm.Add(normalized);
			nrm.Add(normalized);
			nrm.Add(normalized);
			Vector3 rhs = ((Mathf.Abs(normalized.y) > 0.9f) ? Vector3.right : Vector3.up);
			Vector3 rhs2 = Vector3.Normalize(Vector3.Cross(normalized, rhs));
			Vector3 rhs3 = Vector3.Normalize(Vector3.Cross(normalized, rhs2));
			uv.Add(new Vector2(Vector3.Dot(a, rhs2), Vector3.Dot(a, rhs3)) * 0.7f);
			uv.Add(new Vector2(Vector3.Dot(b, rhs2), Vector3.Dot(b, rhs3)) * 0.7f);
			uv.Add(new Vector2(Vector3.Dot(c, rhs2), Vector3.Dot(c, rhs3)) * 0.7f);
			tri.Add(count);
			tri.Add(count + 1);
			tri.Add(count + 2);
		}

		public Mesh ToMesh()
		{
			Mesh mesh = new Mesh();
			mesh.indexFormat = ((v.Count > 65000) ? IndexFormat.UInt32 : IndexFormat.UInt16);
			mesh.SetVertices(v);
			mesh.SetNormals(nrm);
			mesh.SetUVs(0, uv);
			mesh.SetTriangles(tri, 0);
			mesh.RecalculateBounds();
			return mesh;
		}
	}

	private static readonly CultureInfo CI = CultureInfo.InvariantCulture;

	public const float Scale = 0.025400052f;

	private static Texture2D _grateTex;

	public static Node Parse(string text)
	{
		List<string> list = Tokenize(text);
		int i = 0;
		Node node = new Node
		{
			name = "root"
		};
		while (i < list.Count)
		{
			ParseMember(node, list, ref i);
		}
		return node;
	}

	private static void ParseMember(Node parent, List<string> toks, ref int i)
	{
		if (i >= toks.Count)
		{
			return;
		}
		string text = toks[i];
		if (text == "{" || text == "}")
		{
			i++;
		}
		else if (i + 1 < toks.Count && toks[i + 1] == "{")
		{
			Node node = new Node
			{
				name = text
			};
			i += 2;
			while (i < toks.Count && toks[i] != "}")
			{
				ParseMember(node, toks, ref i);
			}
			if (i < toks.Count)
			{
				i++;
			}
			parent.children.Add(node);
		}
		else if (i + 1 < toks.Count && toks[i + 1] != "{" && toks[i + 1] != "}")
		{
			parent.kv[text] = toks[i + 1];
			i += 2;
		}
		else
		{
			i++;
		}
	}

	private static List<string> Tokenize(string s)
	{
		List<string> list = new List<string>();
		int i = 0;
		int length = s.Length;
		while (i < length)
		{
			char c = s[i];
			if (char.IsWhiteSpace(c))
			{
				i++;
				continue;
			}
			if (c == '/' && i + 1 < length && s[i + 1] == '/')
			{
				for (; i < length && s[i] != '\n'; i++)
				{
				}
				continue;
			}
			switch (c)
			{
			case '{':
			case '}':
				list.Add(c.ToString());
				i++;
				break;
			case '"':
			{
				int k = i + 1;
				StringBuilder stringBuilder = new StringBuilder();
				for (; k < length && s[k] != '"'; k++)
				{
					stringBuilder.Append(s[k]);
				}
				list.Add(stringBuilder.ToString());
				i = k + 1;
				break;
			}
			default:
			{
				int j;
				for (j = i; j < length && !char.IsWhiteSpace(s[j]) && s[j] != '{' && s[j] != '}' && s[j] != '"'; j++)
				{
				}
				list.Add(s.Substring(i, j - i));
				i = j;
				break;
			}
			}
		}
		return list;
	}

	public static Result Import(string vmfText, Transform parent)
	{
		Node node = Parse(vmfText);
		Result res = default(Result);
		Dictionary<Color32, MeshBuild> dictionary = new Dictionary<Color32, MeshBuild>();
		foreach (Node item in node.Where("world"))
		{
			foreach (Node item2 in item.Where("solid"))
			{
				res.brushes += BuildSolid(item2, dictionary, ref res);
			}
		}
		foreach (Node item3 in node.Where("entity"))
		{
			string text = item3.Get("classname");
			bool flag = IsMovableEntity(text);
			Dictionary<Color32, MeshBuild> dictionary2 = (flag ? new Dictionary<Color32, MeshBuild>() : dictionary);
			if (!IsNonRenderEntity(text))
			{
				foreach (Node item4 in item3.Where("solid"))
				{
					res.brushes += BuildSolid(item4, dictionary2, ref res);
				}
			}
			Vector3 v;
			Vector3 vector = (TryVec(item3.Get("origin"), out v) ? ToUnity(v) : ToUnity(EntityCentroid(item3)));
			GameObject gameObject = new GameObject("ent:" + text);
			if (parent != null)
			{
				gameObject.transform.SetParent(parent, worldPositionStays: false);
			}
			gameObject.transform.position = vector;
			VmfEntity vmfEntity = gameObject.AddComponent<VmfEntity>();
			vmfEntity.classname = text;
			foreach (KeyValuePair<string, string> item5 in item3.kv)
			{
				vmfEntity.kv[item5.Key] = item5.Value;
			}
			foreach (Node item6 in item3.Where("connections"))
			{
				foreach (KeyValuePair<string, string> item7 in item6.kv)
				{
					AddConnection(vmfEntity, item7.Key, item7.Value);
				}
			}
			if (EntityAABBUnity(item3, out var center, out var half))
			{
				vmfEntity.boundsCenter = center;
				vmfEntity.boundsHalf = half;
				vmfEntity.boundsRadius = half.magnitude;
			}
			res.entities++;
			if (flag && dictionary2.Count > 0)
			{
				foreach (KeyValuePair<Color32, MeshBuild> item8 in dictionary2)
				{
					GameObject gameObject2 = new GameObject("brush");
					gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: true);
					Mesh mesh = item8.Value.ToMesh();
					gameObject2.AddComponent<MeshFilter>().sharedMesh = mesh;
					MeshRenderer meshRenderer = gameObject2.AddComponent<MeshRenderer>();
					FieldScene.Changed(meshRenderer);
					Material material = new Material(GameBootstrap.StdShader());
					Color color = item8.Key;
					if (material.HasProperty("_BaseColor"))
					{
						material.SetColor("_BaseColor", color);
					}
					material.color = color;
					meshRenderer.material = material;
					gameObject2.AddComponent<MeshCollider>().sharedMesh = mesh;
					res.tris += mesh.triangles.Length / 3;
				}
				vmfEntity.moveRoot = gameObject.transform;
			}
			switch (text)
			{
			case "info_player_start":
			case "info_player_deathmatch":
			{
				res.spawn = vector + Vector3.up * 0.1f;
				res.hasSpawn = true;
				string[] array = (item3.Get("angles") ?? "").Split(' ');
				if (array.Length >= 2 && float.TryParse(array[1], NumberStyles.Float, CI, out var result))
				{
					res.spawnYaw = 90f - result;
				}
				break;
			}
			case "light":
			case "light_spot":
			case "light_environment":
				SpawnLight(vector, item3.Get("_light"), gameObject.transform);
				break;
			}
		}
		foreach (KeyValuePair<Color32, MeshBuild> item9 in dictionary)
		{
			GameObject gameObject3 = new GameObject("VmfBrushes");
			if (parent != null)
			{
				gameObject3.transform.SetParent(parent, worldPositionStays: false);
			}
			MeshFilter meshFilter = gameObject3.AddComponent<MeshFilter>();
			MeshRenderer meshRenderer2 = gameObject3.AddComponent<MeshRenderer>();
			FieldScene.Changed(meshRenderer2);
			Mesh mesh2 = (meshFilter.sharedMesh = item9.Value.ToMesh());
			Material material2 = new Material(GameBootstrap.StdShader());
			Color value = item9.Key;
			if (material2.HasProperty("_BaseColor"))
			{
				material2.SetColor("_BaseColor", value);
			}
			if (material2.HasProperty("_Color"))
			{
				material2.SetColor("_Color", value);
			}
			if (item9.Key.r == 88 && item9.Key.g == 92 && item9.Key.b == 98)
			{
				Texture2D texture2D = GrateTex();
				if (material2.HasProperty("_BaseMap"))
				{
					material2.SetTexture("_BaseMap", texture2D);
				}
				if (material2.HasProperty("_MainTex"))
				{
					material2.SetTexture("_MainTex", texture2D);
				}
				material2.mainTexture = texture2D;
				if (material2.HasProperty("_BaseColor"))
				{
					material2.SetColor("_BaseColor", Color.white);
				}
				if (material2.HasProperty("_Color"))
				{
					material2.SetColor("_Color", Color.white);
				}
				if (material2.HasProperty("_AlphaClip"))
				{
					material2.SetFloat("_AlphaClip", 1f);
				}
				if (material2.HasProperty("_Cutoff"))
				{
					material2.SetFloat("_Cutoff", 0.5f);
				}
				material2.EnableKeyword("_ALPHATEST_ON");
				if (material2.HasProperty("_Cull"))
				{
					material2.SetFloat("_Cull", 0f);
				}
				material2.renderQueue = 2450;
			}
			meshRenderer2.sharedMaterial = material2;
			gameObject3.AddComponent<MeshCollider>().sharedMesh = mesh2;
			res.tris += mesh2.triangles.Length / 3;
		}
		return res;
	}

	private static int BuildSolid(Node solid, Dictionary<Color32, MeshBuild> batches, ref Result res)
	{
		List<Pl> list = new List<Pl>();
		Vector3 zero = Vector3.zero;
		int num = 0;
		bool flag = false;
		foreach (Node item in solid.Where("side"))
		{
			if (!TryPlane(item.Get("plane"), out var a, out var b, out var c))
			{
				continue;
			}
			Vector3 vector = Vector3.Cross(c - a, b - a);
			if (!(vector.sqrMagnitude < 1E-09f))
			{
				vector.Normalize();
				if (Disp(item) != null)
				{
					flag = true;
				}
				list.Add(new Pl
				{
					n = vector,
					d = Vector3.Dot(vector, a),
					col = MatColor(item.Get("material")),
					side = item
				});
				zero += a + b + c;
				num += 3;
			}
		}
		if (list.Count < 4)
		{
			return 0;
		}
		zero /= (float)num;
		for (int i = 0; i < list.Count; i++)
		{
			Pl value = list[i];
			if (Vector3.Dot(value.n, zero) > value.d)
			{
				value.n = -value.n;
				value.d = 0f - value.d;
				list[i] = value;
			}
		}
		List<Vector3> list2 = new List<Vector3>();
		int count = list.Count;
		for (int j = 0; j < count; j++)
		{
			for (int k = j + 1; k < count; k++)
			{
				for (int l = k + 1; l < count; l++)
				{
					if (Intersect3(list[j], list[k], list[l], out var p) && InsideAll(p, list))
					{
						list2.Add(p);
					}
				}
			}
		}
		if (list2.Count < 4)
		{
			return 0;
		}
		foreach (Pl item2 in list)
		{
			List<Vector3> list3 = new List<Vector3>();
			foreach (Vector3 item3 in list2)
			{
				if (Mathf.Abs(Vector3.Dot(item2.n, item3) - item2.d) < 0.05f && !ContainsApprox(list3, item3))
				{
					list3.Add(item3);
				}
			}
			if (list3.Count < 3)
			{
				continue;
			}
			SortFace(list3, item2.n);
			if (flag)
			{
				Node node = Disp(item2.side);
				if (node != null && list3.Count == 4)
				{
					BuildDisplacement(node, item2, list3, batches);
				}
			}
			else
			{
				if (SkipMaterial(item2.side.Get("material")))
				{
					continue;
				}
				if (IsGrateMat(item2.side.Get("material")))
				{
					BuildGrateFace(list3, item2.n, batches);
					continue;
				}
				if (!batches.TryGetValue(item2.col, out var value2))
				{
					value2 = new MeshBuild();
					batches[item2.col] = value2;
				}
				Vector3 a2 = ToUnity(list3[0]);
				for (int m = 1; m < list3.Count - 1; m++)
				{
					value2.AddTri(a2, ToUnity(list3[m]), ToUnity(list3[m + 1]), item2.n);
				}
			}
		}
		return 1;
	}

	private static bool IsGrateMat(string mat)
	{
		string text = (mat ?? "").ToUpperInvariant();
		if (!text.Contains("GRATE"))
		{
			return text.Contains("GRID");
		}
		return true;
	}

	private static void BuildGrateFace(List<Vector3> face, Vector3 srcN, Dictionary<Color32, MeshBuild> batches)
	{
		Color32 key = new Color32(120, 126, 134, byte.MaxValue);
		if (!batches.TryGetValue(key, out var value))
		{
			value = (batches[key] = new MeshBuild());
		}
		if (face.Count != 4)
		{
			Vector3 a = ToUnity(face[0]);
			for (int i = 1; i < face.Count - 1; i++)
			{
				value.AddTri(a, ToUnity(face[i]), ToUnity(face[i + 1]), srcN);
			}
			return;
		}
		Vector3 P0 = face[0];
		Vector3 P1 = face[1];
		Vector3 P2 = face[2];
		Vector3 P3 = face[3];
		Func<float, float, Vector3> func = (float u, float v) => Vector3.Lerp(Vector3.Lerp(P0, P1, u), Vector3.Lerp(P3, P2, u), v);
		int num = 4;
		float num2 = 0.06f;
		for (int num3 = 0; num3 <= num; num3++)
		{
			float num4 = (float)num3 / (float)num;
			float arg = Mathf.Clamp01(num4 - num2);
			float arg2 = Mathf.Clamp01(num4 + num2);
			GrateQuad(value, func(arg, 0f), func(arg2, 0f), func(arg2, 1f), func(arg, 1f), srcN);
		}
		for (int num5 = 0; num5 <= num; num5++)
		{
			float num6 = (float)num5 / (float)num;
			float arg3 = Mathf.Clamp01(num6 - num2);
			float arg4 = Mathf.Clamp01(num6 + num2);
			GrateQuad(value, func(0f, arg3), func(1f, arg3), func(1f, arg4), func(0f, arg4), srcN);
		}
	}

	private static void GrateQuad(MeshBuild mb, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 srcN)
	{
		mb.AddTri(ToUnity(a), ToUnity(b), ToUnity(c), srcN);
		mb.AddTri(ToUnity(a), ToUnity(c), ToUnity(d), srcN);
	}

	private static Node Disp(Node side)
	{
		if (side == null)
		{
			return null;
		}
		foreach (Node child in side.children)
		{
			if (child.name == "dispinfo")
			{
				return child;
			}
		}
		return null;
	}

	private static void BuildDisplacement(Node disp, Pl pl, List<Vector3> face4, Dictionary<Color32, MeshBuild> batches)
	{
		if (!int.TryParse(disp.Get("power"), out var result))
		{
			return;
		}
		result = Mathf.Clamp(result, 1, 4);
		int num = (1 << result) + 1;
		if (!TryVec(disp.Get("startposition"), out var v))
		{
			v = face4[0];
		}
		int num2 = 0;
		float num3 = float.MaxValue;
		for (int i = 0; i < 4; i++)
		{
			float sqrMagnitude = (face4[i] - v).sqrMagnitude;
			if (sqrMagnitude < num3)
			{
				num3 = sqrMagnitude;
				num2 = i;
			}
		}
		Vector3 a = face4[num2];
		Vector3 a2 = face4[(num2 + 1) % 4];
		Vector3 b = face4[(num2 + 2) % 4];
		Vector3 b2 = face4[(num2 + 3) % 4];
		IEnumerator<Node> enumerator = disp.Where("normals").GetEnumerator();
		enumerator.MoveNext();
		IEnumerator<Node> enumerator2 = disp.Where("distances").GetEnumerator();
		enumerator2.MoveNext();
		IEnumerator<Node> enumerator3 = disp.Where("offsets").GetEnumerator();
		bool num4 = enumerator3.MoveNext();
		Node current = enumerator.Current;
		Node current2 = enumerator2.Current;
		Node node = (num4 ? enumerator3.Current : null);
		if (current == null || current2 == null)
		{
			return;
		}
		Vector3[,] array = new Vector3[num, num];
		for (int j = 0; j < num; j++)
		{
			float[] array2 = ParseFloats(current.Get("row" + j));
			float[] array3 = ParseFloats(current2.Get("row" + j));
			float[] array4 = ((node != null) ? ParseFloats(node.Get("row" + j)) : null);
			float t = (float)j / (float)(num - 1);
			Vector3 a3 = Vector3.Lerp(a, b2, t);
			Vector3 b3 = Vector3.Lerp(a2, b, t);
			for (int k = 0; k < num; k++)
			{
				float t2 = (float)k / (float)(num - 1);
				Vector3 vector = Vector3.Lerp(a3, b3, t2);
				Vector3 vector2 = ((array2 != null && k * 3 + 2 < array2.Length) ? new Vector3(array2[k * 3], array2[k * 3 + 1], array2[k * 3 + 2]) : Vector3.zero);
				float num5 = ((array3 != null && k < array3.Length) ? array3[k] : 0f);
				Vector3 vector3 = ((array4 != null && k * 3 + 2 < array4.Length) ? new Vector3(array4[k * 3], array4[k * 3 + 1], array4[k * 3 + 2]) : Vector3.zero);
				array[j, k] = vector + vector2 * num5 + vector3;
			}
		}
		if (!batches.TryGetValue(pl.col, out var value))
		{
			value = new MeshBuild();
			batches[pl.col] = value;
		}
		for (int l = 0; l < num - 1; l++)
		{
			for (int m = 0; m < num - 1; m++)
			{
				Vector3 a4 = ToUnity(array[l, m]);
				Vector3 b4 = ToUnity(array[l + 1, m]);
				Vector3 vector4 = ToUnity(array[l + 1, m + 1]);
				Vector3 c = ToUnity(array[l, m + 1]);
				value.AddTri(a4, b4, vector4, pl.n);
				value.AddTri(a4, vector4, c, pl.n);
			}
		}
	}

	private static float[] ParseFloats(string s)
	{
		if (string.IsNullOrEmpty(s))
		{
			return null;
		}
		string[] array = s.Split(new char[4] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
		float[] array2 = new float[array.Length];
		for (int i = 0; i < array.Length; i++)
		{
			float.TryParse(array[i], NumberStyles.Float, CI, out array2[i]);
		}
		return array2;
	}

	private static bool EntityAABBUnity(Node ent, out Vector3 center, out Vector3 half)
	{
		Vector3 vector = Vector3.one * 1E+09f;
		Vector3 vector2 = Vector3.one * -1E+09f;
		bool flag = false;
		foreach (Node item in ent.Where("solid"))
		{
			foreach (Node item2 in item.Where("side"))
			{
				if (TryPlane(item2.Get("plane"), out var a, out var b, out var c))
				{
					Vector3 lhs = ToUnity(a);
					Vector3 lhs2 = ToUnity(b);
					Vector3 rhs = ToUnity(c);
					vector = Vector3.Min(vector, Vector3.Min(lhs, Vector3.Min(lhs2, rhs)));
					vector2 = Vector3.Max(vector2, Vector3.Max(lhs, Vector3.Max(lhs2, rhs)));
					flag = true;
				}
			}
		}
		center = (flag ? ((vector + vector2) * 0.5f) : Vector3.zero);
		half = (flag ? ((vector2 - vector) * 0.5f) : Vector3.zero);
		return flag;
	}

	private static Vector3 EntityCentroid(Node ent)
	{
		Vector3 zero = Vector3.zero;
		int num = 0;
		foreach (Node item in ent.Where("solid"))
		{
			foreach (Node item2 in item.Where("side"))
			{
				if (TryPlane(item2.Get("plane"), out var a, out var b, out var c))
				{
					zero += a + b + c;
					num += 3;
				}
			}
		}
		if (num <= 0)
		{
			return Vector3.zero;
		}
		return zero / num;
	}

	private static void AddConnection(VmfEntity ve, string outputName, string value)
	{
		if (!string.IsNullOrEmpty(value))
		{
			string[] array = value.Split(',', '\u001b');
			VmfEntity.Connection item = new VmfEntity.Connection
			{
				outputName = outputName,
				times = -1
			};
			item.target = ((array.Length != 0) ? array[0] : "");
			item.input = ((array.Length > 1) ? array[1] : "");
			item.param = ((array.Length > 2) ? array[2] : "");
			if (array.Length > 3)
			{
				float.TryParse(array[3], NumberStyles.Float, CI, out item.delay);
			}
			if (array.Length > 4)
			{
				int.TryParse(array[4], NumberStyles.Integer, CI, out item.times);
			}
			ve.outputs.Add(item);
		}
	}

	private static bool InsideAll(Vector3 p, List<Pl> planes)
	{
		foreach (Pl plane in planes)
		{
			if (Vector3.Dot(plane.n, p) - plane.d > 0.05f)
			{
				return false;
			}
		}
		return true;
	}

	private static bool Intersect3(Pl a, Pl b, Pl c, out Vector3 p)
	{
		Vector3 vector = Vector3.Cross(b.n, c.n);
		float num = Vector3.Dot(a.n, vector);
		if (Mathf.Abs(num) < 1E-06f)
		{
			p = default(Vector3);
			return false;
		}
		p = (a.d * vector + b.d * Vector3.Cross(c.n, a.n) + c.d * Vector3.Cross(a.n, b.n)) / num;
		return true;
	}

	private static void SortFace(List<Vector3> face, Vector3 n)
	{
		Vector3 centre = Vector3.zero;
		foreach (Vector3 item in face)
		{
			centre += item;
		}
		centre /= (float)face.Count;
		Vector3 refDir = (face[0] - centre).normalized;
		Vector3 tangent = Vector3.Cross(n, refDir);
		face.Sort(delegate(Vector3 x, Vector3 y)
		{
			Vector3 lhs = x - centre;
			Vector3 lhs2 = y - centre;
			float num = Mathf.Atan2(Vector3.Dot(lhs, tangent), Vector3.Dot(lhs, refDir));
			float value = Mathf.Atan2(Vector3.Dot(lhs2, tangent), Vector3.Dot(lhs2, refDir));
			return num.CompareTo(value);
		});
	}

	public static Vector3 ToUnity(Vector3 v)
	{
		return new Vector3(v.x, v.z, v.y) * 0.025400052f;
	}

	private static bool TryVec(string s, out Vector3 v)
	{
		v = default(Vector3);
		if (string.IsNullOrEmpty(s))
		{
			return false;
		}
		string[] array = s.Replace("[", " ").Replace("]", " ").Split(new char[1] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
		if (array.Length < 3)
		{
			return false;
		}
		if (float.TryParse(array[0], NumberStyles.Float, CI, out v.x) && float.TryParse(array[1], NumberStyles.Float, CI, out v.y))
		{
			return float.TryParse(array[2], NumberStyles.Float, CI, out v.z);
		}
		return false;
	}

	private static bool TryPlane(string s, out Vector3 a, out Vector3 b, out Vector3 c)
	{
		a = (b = (c = default(Vector3)));
		if (string.IsNullOrEmpty(s))
		{
			return false;
		}
		string[] array = s.Replace("(", " ").Replace(")", " ").Split(new char[1] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
		if (array.Length < 9)
		{
			return false;
		}
		float[] array2 = new float[9];
		for (int i = 0; i < 9; i++)
		{
			if (!float.TryParse(array[i], NumberStyles.Float, CI, out array2[i]))
			{
				return false;
			}
		}
		a = new Vector3(array2[0], array2[1], array2[2]);
		b = new Vector3(array2[3], array2[4], array2[5]);
		c = new Vector3(array2[6], array2[7], array2[8]);
		return true;
	}

	private static bool SkipMaterial(string mat)
	{
		string text = (mat ?? "").ToUpperInvariant();
		if (text.Length == 0)
		{
			return false;
		}
		if (text.StartsWith("TOOLS/") || text.StartsWith("TOOLS\\"))
		{
			return true;
		}
		if (text.StartsWith("SKY/") || text.StartsWith("SKYBOX"))
		{
			return true;
		}
		if (!text.Contains("NODRAW") && !text.Contains("SKYBOX") && !text.Contains("TRIGGER") && !text.Contains("CLIP") && !text.Contains("HINT") && !text.Contains("SKIP") && !text.Contains("INVISIBLE") && !text.Contains("AREAPORTAL") && !text.Contains("OCCLUDER") && !text.Contains("BLOCKLIGHT") && !text.Contains("BLOCK_LOS") && !text.Contains("FOG") && !text.Contains("PLAYERCLIP"))
		{
			return text.Contains("NPCCLIP");
		}
		return true;
	}

	private static bool IsMovableEntity(string cls)
	{
		switch (cls)
		{
		case "func_door":
		case "func_door_rotating":
		case "prop_door_rotating":
		case "func_movelinear":
		case "func_button":
		case "func_rot_button":
		case "func_rotating":
		case "func_platrot":
		case "func_tracktrain":
			return true;
		default:
			return false;
		}
	}

	private static bool IsNonRenderEntity(string cls)
	{
		if (string.IsNullOrEmpty(cls))
		{
			return false;
		}
		if (cls.StartsWith("trigger_"))
		{
			return true;
		}
		switch (cls)
		{
		case "func_areaportal":
		case "func_areaportalwindow":
		case "func_occluder":
		case "func_clip_vphysics":
		case "func_nav_blocker":
		case "func_nav_avoid":
		case "func_nav_prefer":
		case "func_viscluster":
		case "func_precipitation":
		case "env_fog_controller":
			return true;
		default:
			return false;
		}
	}

	private static Texture2D GrateTex()
	{
		if (_grateTex != null)
		{
			return _grateTex;
		}
		int num = 32;
		Texture2D texture2D = new Texture2D(num, num, TextureFormat.RGBA32, mipChain: true);
		texture2D.wrapMode = TextureWrapMode.Repeat;
		texture2D.filterMode = FilterMode.Bilinear;
		Color32[] array = new Color32[num * num];
		int num2 = 5;
		for (int i = 0; i < num; i++)
		{
			for (int j = 0; j < num; j++)
			{
				bool flag = j < num2 || i < num2;
				array[i * num + j] = (flag ? new Color32(158, 163, 170, byte.MaxValue) : new Color32(0, 0, 0, 0));
			}
		}
		texture2D.SetPixels32(array);
		texture2D.Apply();
		_grateTex = texture2D;
		return texture2D;
	}

	private static Color32 MatColor(string mat)
	{
		string text = (mat ?? "").ToUpperInvariant();
		if (text.Contains("BRICK"))
		{
			return new Color32(156, 88, 68, byte.MaxValue);
		}
		if (text.Contains("GRATE") || text.Contains("GRID"))
		{
			return new Color32(88, 92, 98, byte.MaxValue);
		}
		if (text.Contains("METALFLOOR"))
		{
			return new Color32(96, 100, 108, byte.MaxValue);
		}
		if (text.Contains("METAL") || text.Contains("STEEL") || text.Contains("CITADEL"))
		{
			return new Color32(122, 128, 140, byte.MaxValue);
		}
		if (text.Contains("CONCRETEFLOOR"))
		{
			return new Color32(118, 118, 116, byte.MaxValue);
		}
		if (text.Contains("CONCRETE"))
		{
			return new Color32(152, 150, 144, byte.MaxValue);
		}
		if (text.Contains("FLOOR") || text.Contains("TILE"))
		{
			return new Color32(104, 106, 110, byte.MaxValue);
		}
		if (text.Contains("PROP") || text.Contains("COMBINE") || text.Contains("DISPLAY"))
		{
			return new Color32(66, 78, 88, byte.MaxValue);
		}
		if (text.Contains("WOOD") || text.Contains("PLASTER"))
		{
			return new Color32(150, 120, 84, byte.MaxValue);
		}
		if (text.Contains("DIRT") || text.Contains("GROUND") || text.Contains("SAND"))
		{
			return new Color32(104, 88, 64, byte.MaxValue);
		}
		if (text.Contains("GLASS"))
		{
			return new Color32(150, 190, 210, byte.MaxValue);
		}
		if (text.Contains("WALL"))
		{
			return new Color32(140, 140, 138, byte.MaxValue);
		}
		if (text.Contains("NODRAW") || text.Contains("TOOLS"))
		{
			return new Color32(70, 70, 74, byte.MaxValue);
		}
		return new Color32(130, 130, 128, byte.MaxValue);
	}

	private static void SpawnLight(Vector3 pos, string lightStr, Transform parent)
	{
		GameObject gameObject = new GameObject("VmfLight");
		if (parent != null)
		{
			gameObject.transform.SetParent(parent, worldPositionStays: false);
		}
		gameObject.transform.position = pos;
		Light light = gameObject.AddComponent<Light>();
		light.type = LightType.Point;
		light.range = 8f;
		light.intensity = 1.6f;
		light.color = new Color(1f, 0.95f, 0.85f);
		if (!string.IsNullOrEmpty(lightStr))
		{
			string[] array = lightStr.Split(' ');
			if (array.Length >= 3 && byte.TryParse(array[0], out var result) && byte.TryParse(array[1], out var result2) && byte.TryParse(array[2], out var result3))
			{
				light.color = new Color((float)(int)result / 255f, (float)(int)result2 / 255f, (float)(int)result3 / 255f);
			}
		}
	}

	private static bool ContainsApprox(List<Vector3> list, Vector3 v)
	{
		foreach (Vector3 item in list)
		{
			if ((item - v).sqrMagnitude < 0.0001f)
			{
				return true;
			}
		}
		return false;
	}
}
