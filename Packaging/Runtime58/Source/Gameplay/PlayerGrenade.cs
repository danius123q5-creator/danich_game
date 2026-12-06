using System.Collections.Generic;
using UnityEngine;

public sealed partial class PlayerGrenade : MonoBehaviour
{
	private const float Fuse = 2.5f;

	private const float Radius = 4.5f;

	private const float Damage = 140f;

	private float born;

	

	public static void Throw(Vector3 from, Vector3 direction) { CreateShared(from,direction); }

	private static PlayerGrenade CreateShared(Vector3 from, Vector3 direction)
	{
		GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
		FieldScene.Changed(obj);
		GameObject gameObject = obj;
		if (GameBootstrap.World != null)
		{
			gameObject.transform.SetParent(GameBootstrap.World);
		}
		gameObject.name = "Player fragmentation grenade";
		gameObject.transform.position = from;
		gameObject.transform.localScale = new Vector3(0.18f, 0.28f, 0.18f);
		GameBootstrap.SetColor(gameObject, new Color(0.16f, 0.22f, 0.11f));
		return Launch(gameObject, direction);
	}

	

	internal static void BuildDynamiteModel(Transform parent)
	{
		Color color = new Color(0.58f, 0.12f, 0.08f);
		Color color2 = new Color(0.2f, 0.16f, 0.11f);
		for (int i = -1; i <= 1; i++)
		{
			for (int j = 0; j < 2; j++)
			{
				Part(PrimitiveType.Cylinder, new Vector3((float)i * 0.075f, -0.043f + (float)j * 0.078f, 0.1f), new Vector3(0.072f, 0.165f, 0.072f), color, Quaternion.Euler(90f, 0f, 0f));
			}
		}
		Part(PrimitiveType.Cube, new Vector3(0f, 0f, 0.005f), new Vector3(0.236f, 0.178f, 0.038f), color2, Quaternion.identity);
		Part(PrimitiveType.Cube, new Vector3(0f, 0f, 0.205f), new Vector3(0.236f, 0.178f, 0.038f), color2, Quaternion.identity);
		void Part(PrimitiveType shape, Vector3 position, Vector3 size, Color c, Quaternion rotation)
		{
			GameObject obj = GameObject.CreatePrimitive(shape);
			FieldScene.Changed(obj);
			Collider component = obj.GetComponent<Collider>();
			component.enabled = false;
			Object.Destroy(component);
			obj.transform.SetParent(parent, worldPositionStays: false);
			obj.transform.localPosition = position;
			obj.transform.localRotation = rotation;
			obj.transform.localScale = size;
			GameBootstrap.SetColor(obj, c);
		}
	}

	private static PlayerGrenade Launch(GameObject go, Vector3 direction, Vector3 inheritedVelocity = default(Vector3))
	{
		Rigidbody rigidbody = go.AddComponent<Rigidbody>();
		rigidbody.mass = 0.42f;
		rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
		rigidbody.linearVelocity = inheritedVelocity + direction.normalized * 17f + Vector3.up * 4.5f;
		rigidbody.angularVelocity = new Vector3(11f, 7f, 13f);
		PlayerGrenade playerGrenade = go.AddComponent<PlayerGrenade>();
		playerGrenade.born = Time.time;
		return playerGrenade;
	}

	private void Update()
	{
		if (Time.time - born >= 2.5f)
		{
			Explode();
		}
	}

	private void Explode()
	{
		Vector3 position = base.transform.position;
		{}
		Effects.Explosion(position, playerGrenade: true);
		VoxelWallDamage.Blast(position, 4.5f, 110f, playerGrenade: true);
		TravelerMode.Active?.BlastHouseStructure(position, 4.5f);
		float num = 20.25f;
		foreach (Zombie item in new List<Zombie>(Zombie.All))
		{
			if (item != null && (item.transform.position - position).sqrMagnitude <= num)
			{
				item.TakeDamage(140f, Lang.T("граната игрока", "player grenade"));
			}
		}
		LanManager instance = LanManager.Instance;
		if (GameRoot.IsPvp && instance != null && instance.Active)
		{
			RemotePlayer[] array = Object.FindObjectsByType<RemotePlayer>(FindObjectsSortMode.None);
			foreach (RemotePlayer remotePlayer in array)
			{
				if (!(remotePlayer == null) && remotePlayer.Team != GameRoot.PvpTeam)
				{
					float num2 = Vector3.Distance(remotePlayer.transform.position, position);
					if (!(num2 > 4.5f))
					{
						float num3 = Mathf.Lerp(0.45f, 1f, 1f - num2 / 4.5f);
						instance.SendPlayerHit(remotePlayer.Id, 140f * num3);
					}
				}
			}
		}
		Object.Destroy(base.gameObject);
	}

	
}
