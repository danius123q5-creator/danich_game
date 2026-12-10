using System.Collections.Generic;
using UnityEngine;

public static class FieldCliffAmbush
{
	private static DeathTrain owner;

	private static int furthest;

	private static readonly List<TrainRocketeer> sentries = new List<TrainRocketeer>(2);

	public static bool IsSentry(TrainRocketeer enemy)
	{
		return sentries.Contains(enemy);
	}

	public static float Range(float normal, TrainRocketeer enemy)
	{
		if (!IsSentry(enemy))
		{
			return normal;
		}
		return 190f;
	}

	public static void Tick(DeathTrain train)
	{
		if (!train.Consist || !GameRoot.IsPlaying || train.Ending || train.Won || Time.timeScale <= 0f)
		{
			return;
		}
		int num = Mathf.FloorToInt(train.Consist.position.z / 1000f);
		if (owner != train)
		{
			owner = train;
			furthest = num;
			sentries.Clear();
			return;
		}
		for (int num2 = sentries.Count - 1; num2 >= 0; num2--)
		{
			TrainRocketeer trainRocketeer = sentries[num2];
			if (!trainRocketeer || !(Mathf.Abs(trainRocketeer.transform.position.z - train.Consist.position.z) < 240f))
			{
				if ((bool)trainRocketeer)
				{
					Object.Destroy(trainRocketeer.gameObject);
				}
				sentries.RemoveAt(num2);
			}
		}
		if (num > furthest)
		{
			furthest = num;
			int num3 = TrainCanyon.RegionAt(num * 1000);
			if (sentries.Count == 0 && (num3 == 1 || num3 == 3 || num3 == 6 || num3 == 7) && !(Random.value >= 0.1f))
			{
				Spawn(train, (!(Random.value < 0.5f)) ? 1 : (-1));
			}
		}
	}

	internal static TrainRocketeer Spawn(DeathTrain train, int side)
	{
		if (train.Wagons.Count == 0)
		{
			return null;
		}
		TrainRocketeer trainRocketeer = null;
		for (int i = 0; i < 2; i++)
		{
			float z = train.Consist.position.z + 24f + (float)i * 13f;
			for (int j = 46; j <= 140; j += 4)
			{
				if (!Physics.Raycast(new Vector3(train.CenterOfTrackAt(z) + (float)(side * j), 180f, z), Vector3.down, out var hitInfo, 180f, -5, QueryTriggerInteraction.Ignore) || hitInfo.point.y < 3f || hitInfo.normal.y < 0.35f)
				{
					continue;
				}
				Vector3 end = train.Wagons[0].position + Vector3.up * 1.8f;
				if (!Physics.Linecast(hitInfo.point + Vector3.up * 2f, end, out var hitInfo2, -5, QueryTriggerInteraction.Ignore) || hitInfo2.transform.IsChildOf(train.Consist))
				{
					TrainRocketeer trainRocketeer2 = train.SpawnRocketeer(Mathf.Max(1, train.WavesSpawned), 2 * i + ((side > 0) ? 1 : 0));
					trainRocketeer2.transform.position = hitInfo.point + Vector3.up * 0.12f;
					trainRocketeer2.gameObject.name = "Cliff partisan";
					trainRocketeer2.nextShot = Time.time + 0.15f + (float)i * 0.45f;
					sentries.Add(trainRocketeer2);
					if (!trainRocketeer)
					{
						trainRocketeer = trainRocketeer2;
					}
					break;
				}
			}
		}
		return trainRocketeer;
	}
}
