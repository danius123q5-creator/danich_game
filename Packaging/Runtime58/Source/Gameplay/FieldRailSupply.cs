using System.Reflection;
using UnityEngine;

public static class FieldRailSupply
{
	private static DeathTrain pickupOwner;

	private static Transform pickupDeck;

	private static Vector3 pickupLocal;

	private static bool restorePending;

	private static readonly PropertyInfo riderOnBoard = typeof(DeathTrain).GetProperty("RiderOnBoard", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

	public static void ClearPickup(DeathTrain train)
	{
		if (!(pickupOwner != train))
		{
			pickupOwner = null;
			pickupDeck = null;
			restorePending = false;
		}
	}

	private static bool IsDeck(DeathTrain train, Collider collider)
	{
		if (!collider || !train.Consist || !collider.transform.IsChildOf(train.Consist))
		{
			return false;
		}
		string name = collider.gameObject.name;
		if (!(name == "Walkable steel deck"))
		{
			return name == "Deck extension floor";
		}
		return true;
	}

	private static bool FindDeck(DeathTrain train, Vector3 near, float startOffset, float range, out RaycastHit deck)
	{
		deck = default(RaycastHit);
		bool flag = false;
		float num = range;
		Transform transform = (train.Player ? train.Player.transform : null);
		RaycastHit[] array = Physics.RaycastAll(near + Vector3.up * startOffset, Vector3.down, range, -1, QueryTriggerInteraction.Ignore);
		for (int i = 0; i < array.Length; i++)
		{
			RaycastHit raycastHit = array[i];
			if ((bool)raycastHit.collider && (!transform || !raycastHit.collider.transform.IsChildOf(transform)) && raycastHit.distance < num)
			{
				num = raycastHit.distance;
				deck = raycastHit;
				flag = true;
			}
		}
		if (flag && IsDeck(train, deck.collider))
		{
			return deck.normal.y > 0.75f;
		}
		return false;
	}

	private static void AttachPickup(DeathTrain train, RaycastHit deck, ref Vector3 landing)
	{
		pickupOwner = train;
		pickupDeck = deck.collider.transform;
		landing = deck.point + Vector3.up * 0.48f;
		pickupLocal = pickupDeck.InverseTransformPoint(landing);
		restorePending = false;
	}

	public static bool TryDeckPickup(DeathTrain train, ref Vector3 landing)
	{
		pickupOwner = null;
		pickupDeck = null;
		restorePending = false;
		if (!train || !train.Consist || !train.Player || riderOnBoard == null || !(bool)riderOnBoard.GetValue(train, null))
		{
			return false;
		}
		Physics.SyncTransforms();
		Vector3 position = train.Player.transform.position;
		Vector3 forward = train.Consist.forward;
		Vector3 right = train.Consist.right;
		Vector3[] array = new Vector3[9]
		{
			forward,
			-forward,
			right,
			-right,
			forward + right,
			forward - right,
			-forward + right,
			-forward - right,
			Vector3.zero
		};
		foreach (Vector3 vector in array)
		{
			if (FindDeck(train, position + vector, 0.5f, 4f, out var deck) && !((deck.point + Vector3.up * 0.48f - position).sqrMagnitude > 14.44f))
			{
				AttachPickup(train, deck, ref landing);
				return true;
			}
		}
		return false;
	}

	public static Vector3 AlignLanding(DeathTrain train, Vector3 landing)
	{
		pickupOwner = train;
		pickupDeck = null;
		restorePending = true;
		return landing;
	}

	public static void SyncPickup(DeathTrain train, ref Vector3 landing)
	{
		if (pickupOwner != train)
		{
			return;
		}
		if (restorePending)
		{
			restorePending = false;
			Physics.SyncTransforms();
			if (FindDeck(train, landing, 0.2f, 1.1f, out var deck) && Mathf.Abs(landing.y - deck.point.y - 0.48f) < 0.12f)
			{
				AttachPickup(train, deck, ref landing);
			}
		}
		if ((bool)pickupDeck && (bool)train.Consist && pickupDeck.IsChildOf(train.Consist))
		{
			landing = pickupDeck.TransformPoint(pickupLocal);
		}
		else
		{
			pickupDeck = null;
		}
	}

	public static void Fly(DeathTrain train, Transform plane, Vector3 landing, int direction, float age)
	{
		float num = age - 7f;
		float num2 = landing.z + (float)direction * num * 24f;
		Vector3 position = new Vector3(train.CenterOfTrackAt(num2), landing.y + 27f + 0.18f * num * num, num2);
		plane.SetPositionAndRotation(rotation: Quaternion.LookRotation(new Vector3(train.CenterOfTrackAt(num2 + (float)direction) - position.x, num * 0.015f, direction)), position: position);
	}
}
