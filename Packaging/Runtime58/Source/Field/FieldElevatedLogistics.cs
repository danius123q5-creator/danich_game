using System.Collections.Generic;
using UnityEngine;

public static class FieldElevatedLogistics
{
	private sealed class DragPlacement
	{
		public int type;

		public int cursor;

		public bool nextElevated;

		public bool previewPass;

		public bool commitPass;

		public readonly List<bool> planned = new List<bool>();
	}


	private static readonly Dictionary<PlayerController, DragPlacement> drags = new Dictionary<PlayerController, DragPlacement>();

	private static Transform dragWorld;

	private static void EnsureDragWorld()
	{
		if (dragWorld != GameBootstrap.World)
		{
			dragWorld = GameBootstrap.World;
			drags.Clear();
		}
	}

	private static DragPlacement State(PlayerController p, int t, bool create)
	{
		EnsureDragWorld();
		if (drags.TryGetValue(p, out var value))
		{
			if (value.type == t)
			{
				return value;
			}
			drags.Remove(p);
		}
		if (!create)
		{
			return null;
		}
		value = new DragPlacement
		{
			type = t
		};
		drags.Add(p, value);
		return value;
	}

	public static bool IsLine(int type)
	{
		return type==27 || type==30 || type==61;
	}

	public static bool Allowed(PlayerController p)
	{
		if ((bool)p && GameRoot.IsPlaying && !DeathTrain.Active && !PlayerController.NetClient)
		{
			return IsLine(p.SelectedBuild);
		}
		return false;
	}

	public static float Offset(int type)
	{
		return UISettings.RaisedLineHeight - (type == 30 ? .5f : .95f);
	}

	public static void BeginFrame(PlayerController p)
	{
		EnsureDragWorld();
		if ((bool)p && (!Allowed(p) || Input.GetMouseButtonDown(0) || (!p.lmbArmed && !p.layingDrag)))
		{
			drags.Remove(p);
		}
	}

	public static bool Toggle(PlayerController p)
	{
		if (!Allowed(p) || !p.layingDrag || !p.lmbArmed)
		{
			return false;
		}
		DragPlacement dragPlacement = State(p, p.SelectedBuild, create: true);
		dragPlacement.nextElevated = !dragPlacement.nextElevated;
		p.Toast(dragPlacement.nextElevated ? Lang.T($"Следующие секции — навесные, {UISettings.RaisedLineHeight} м", $"Next sections elevated, {UISettings.RaisedLineHeight} m") : Lang.T("Следующие секции — на земле", "Next sections at ground level"));
		return true;
	}

	public static bool InterceptMiddle(PlayerController p)
	{
		if (Input.GetMouseButton(0))
		{
			return Toggle(p);
		}
		return false;
	}

	public static void BeginPreview(PlayerController p)
	{
		if (Allowed(p) && p.lmbArmed && p.layingDrag)
		{
			DragPlacement dragPlacement = State(p, p.SelectedBuild, create: true);
			dragPlacement.cursor = 0;
			dragPlacement.previewPass = true;
			dragPlacement.commitPass = false;
		}
	}

	public static void FinishPreview(PlayerController p)
	{
		if ((bool)p && drags.TryGetValue(p, out var value) && value.previewPass)
		{
			if (value.cursor < value.planned.Count)
			{
				value.planned.RemoveRange(value.cursor, value.planned.Count - value.cursor);
			}
			value.previewPass = false;
		}
	}

	public static void BeginCommit(PlayerController p, int t)
	{
		if (Allowed(p) && IsLine(t))
		{
			DragPlacement dragPlacement = State(p, t, create: false);
			if (dragPlacement != null)
			{
				dragPlacement.cursor = 0;
				dragPlacement.previewPass = false;
				dragPlacement.commitPass = true;
			}
		}
	}

	public static void FinishCommit(PlayerController p)
	{
		if ((bool)p)
		{
			drags.Remove(p);
		}
	}

	public static float Placement(float y, PlayerController p, int type)
	{
		if (!Allowed(p) || !IsLine(type))
		{
			return y;
		}
		DragPlacement dragPlacement = State(p, type, create: false);
		if (dragPlacement == null)
		{
			return y;
		}
		bool flag = dragPlacement.nextElevated;
		if (dragPlacement.previewPass || dragPlacement.commitPass)
		{
			if (dragPlacement.cursor < dragPlacement.planned.Count)
			{
				flag = dragPlacement.planned[dragPlacement.cursor];
			}
			else
			{
				dragPlacement.planned.Add(flag);
			}
			dragPlacement.cursor++;
		}
		else if (!p.lmbArmed || !p.layingDrag)
		{
			flag = false;
		}
		if (!flag)
		{
			return y;
		}
		return y + Offset(type);
	}

	public static GameObject Decorate(GameObject go)
	{
		if (!go || (bool)DeathTrain.Active)
		{
			return go;
		}
		Buildable component = go.GetComponent<Buildable>();
		if ((bool)component && IsLine(component.Type) && FieldElevatedSupport.IsElevated(go.transform, component.Type) && !go.GetComponent<FieldElevatedSupport>())
		{
			go.AddComponent<FieldElevatedSupport>().Configure(component.Type, isPreview: false);
		}
		return go;
	}

	public static void Preview(PlayerController p)
	{
		if (!p || !IsLine(p.SelectedBuild))
		{
			return;
		}
		foreach (GameObject dragGhost in p.dragGhosts)
		{
			if ((bool)dragGhost)
			{
				FieldElevatedSupport component = dragGhost.GetComponent<FieldElevatedSupport>();
				bool flag = dragGhost.activeSelf && FieldElevatedSupport.IsElevated(dragGhost.transform, p.SelectedBuild);
				if (flag && !component)
				{
					dragGhost.AddComponent<FieldElevatedSupport>().Configure(p.SelectedBuild, isPreview: true);
				}
				else if ((bool)component)
				{
					component.SetVisible(flag);
				}
			}
		}
		for (int i = 0; i < p.dragGhosts.Count; i++)
		{
			GameObject gameObject = p.dragGhosts[i];
			if ((bool)gameObject && gameObject.activeSelf)
			{
				FieldElevatedSupport component2 = gameObject.GetComponent<FieldElevatedSupport>();
				if ((bool)component2)
				{
					Transform a = ((i > 0 && (bool)p.dragGhosts[i - 1] && p.dragGhosts[i - 1].activeSelf) ? p.dragGhosts[i - 1].transform : null);
					Transform b = ((i + 1 < p.dragGhosts.Count && (bool)p.dragGhosts[i + 1] && p.dragGhosts[i + 1].activeSelf) ? p.dragGhosts[i + 1].transform : null);
					component2.PreviewNeighbours(a, b);
				}
			}
		}
	}

	public static Vector3 LogicPosition(Transform t)
	{
		return FieldElevatedSupport.LogicalPosition(t);
	}
}
