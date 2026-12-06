using System.Collections.Generic;
using UnityEngine;

public static class FieldSpriteClusters
{
	private struct SpritePose
	{
		public Buildable building;

		public int type;

		public Vector3 position;

		public Quaternion rotation;
	}

	private static readonly List<SpritePose> previousMiddle = new List<SpritePose>();

	private static readonly List<SpritePose> previousDistant = new List<SpritePose>();

	private static Vector3 previousRight;

	private static bool ready;

	private static bool RefreshPoses(List<Buildable> buildings, List<SpritePose> poses)
	{
		bool result = buildings.Count != poses.Count;
		for (int i = 0; i < buildings.Count; i++)
		{
			Buildable buildable = buildings[i];
			Transform transform = buildable.transform;
			SpritePose spritePose = new SpritePose
			{
				building = buildable,
				type = buildable.Type,
				position = transform.position,
				rotation = transform.rotation
			};
			if (i >= poses.Count)
			{
				poses.Add(spritePose);
				continue;
			}
			SpritePose spritePose2 = poses[i];
			if (!(spritePose2.building == buildable) || spritePose2.type != spritePose.type || !spritePose2.position.Equals(spritePose.position) || !spritePose2.rotation.Equals(spritePose.rotation))
			{
				poses[i] = spritePose;
				result = true;
			}
		}
		if (poses.Count > buildings.Count)
		{
			poses.RemoveRange(buildings.Count, poses.Count - buildings.Count);
		}
		return result;
	}

	public static void Update(Camera camera, List<Buildable> middle, List<Buildable> distant)
	{
		Vector3 vector = (camera ? camera.transform.right : Vector3.right);
		bool flag = RefreshPoses(middle, previousMiddle);
		flag |= RefreshPoses(distant, previousDistant);
		if (!ready || flag || !vector.Equals(previousRight))
		{
			LodSpriteClusters.Update(camera, middle, distant);
			ready = Impostors.Budget > 0;
			previousRight = vector;
		}
	}

	public static void Invalidate()
	{
		ready = false;
		previousMiddle.Clear();
		previousDistant.Clear();
	}
}
