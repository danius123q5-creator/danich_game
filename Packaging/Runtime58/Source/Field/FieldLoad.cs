using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class FieldLoad
{
	private struct Tree
	{
		public Vector3 position;

		public int seed;

		public int style;
	}

	private static readonly List<Tree> forest = new List<Tree>();

	private static GameRoot owner;

	private static float previousScale;

	public static bool Active { get; private set; }

	public static IEnumerator Wrap(IEnumerator original)
	{
		GameRoot root = GameRoot.Instance;
		if (GameRoot.CurrentMode != GameRoot.Mode.Offline)
		{
			while (original.MoveNext())
			{
				yield return original.Current;
			}
			yield break;
		}
		owner = root;
		Active = true;
		previousScale = Time.timeScale;
		Time.timeScale = 0f;
		try
		{
			while (original.MoveNext())
			{
				object current = original.Current;
				if (current is IEnumerator stage)
				{
					try
					{
						while (stage.MoveNext())
						{
							yield return stage.Current;
						}
					}
					finally
					{
						(stage as IDisposable)?.Dispose();
					}
				}
				else
				{
					yield return original.Current;
				}
			}
		}
		finally
		{
			(original as IDisposable)?.Dispose();
			Cancel(root);
		}
	}

	public static void Cancel(GameRoot root)
	{
		if ((object)owner == root)
		{
			if ((bool)root && !GameRoot.IsPlaying)
			{
				Time.timeScale = previousScale;
			}
			owner = null;
			Active = false;
			forest.Clear();
		}
	}

	public static void TreeAt(Vector3 position, int seed, int style)
	{
		if (!Active)
		{
			GameBootstrap.BuildTree(position, seed, style);
			return;
		}
		forest.Add(new Tree
		{
			position = position,
			seed = seed,
			style = style
		});
	}

	public static IEnumerator Prepare(GameRoot root)
	{
		Transform world = GameBootstrap.World;
		Buildable[] buildings = Buildable.All.ToArray();
		int treeCount = forest.Count;
		int total = Math.Max(1, treeCount + buildings.Length);
		int treesDone = 0;
		int modelsDone = 0;
		WorldCuller culler = UnityEngine.Object.FindFirstObjectByType<WorldCuller>();
		while ((bool)root && (bool)world && GameBootstrap.World == world && (treesDone < treeCount || modelsDone < buildings.Length))
		{
			double num = Time.realtimeSinceStartupAsDouble + 0.006;
			if (treesDone < treeCount)
			{
				root.loadStage = Lang.T("Подготовка ландшафта", "Preparing landscape");
				do
				{
					Tree tree = forest[treesDone++];
					GameBootstrap.BuildTree(tree.position, tree.seed, tree.style);
				}
				while (treesDone < treeCount && Time.realtimeSinceStartupAsDouble < num);
			}
			else
			{
				root.loadStage = Lang.T("Подготовка построек", "Preparing buildings");
				do
				{
					Buildable buildable = buildings[modelsDone++];
					if ((bool)buildable)
					{
						if (buildable.visualLevel != buildable.Level)
						{
							buildable.RebuildVisual();
						}
						if ((bool)culler)
						{
							culler.PrimeBuilding(buildable);
						}
					}
				}
				while (modelsDone < buildings.Length && Time.realtimeSinceStartupAsDouble < num);
			}
			root.loadProgress = 0.1f + 0.87f * (float)(treesDone + modelsDone) / (float)total;
			yield return null;
		}
		forest.Clear();
		if (!root || !world || GameBootstrap.World != world)
		{
			yield break;
		}
		root.loadStage = Lang.T("Подготовка первого кадра", "Preparing first frame");
		root.loadProgress = 0.99f;
		if ((bool)culler && CullingSettings.Enabled)
		{
			culler.UpdateBody();
			HashSet<int> prepared = new HashSet<int>();
			foreach (Buildable item in culler.lodMiddle)
			{
				if ((bool)item && prepared.Add(item.Type))
				{
					Impostors.Budget = 1;
					Impostors.Get(item.Type);
					if (Impostors.Budget == 0)
					{
						yield return null;
					}
				}
			}
			FieldSpriteClusters.Invalidate();
		}
		Camera camera = Camera.main;
		if ((bool)camera)
		{
			bool rendered = false;
			Camera.CameraCallback seen = delegate(Camera c)
			{
				if (c == camera)
				{
					rendered = true;
				}
			};
			Camera.onPostRender = (Camera.CameraCallback)Delegate.Combine(Camera.onPostRender, seen);
			try
			{
				yield return null;
				if (!rendered)
				{
					camera.Render();
				}
			}
			finally
			{
				Camera.onPostRender = (Camera.CameraCallback)Delegate.Remove(Camera.onPostRender, seen);
			}
		}
		Active = false;
	}
}
