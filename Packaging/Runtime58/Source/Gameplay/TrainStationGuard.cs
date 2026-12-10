using UnityEngine;

public sealed class TrainStationGuard : MonoBehaviour
{
	public DeathTrain Owner;

	public Zombie Enemy;

	public Vector3 Home;

	internal bool UnderCover;

	public bool ReturningHome
	{
		get
		{
			if (Owner != null && Owner.Player != null)
			{
				return Vector3.Distance(Owner.Player.transform.position, Home) >= 95f;
			}
			return false;
		}
	}
}
