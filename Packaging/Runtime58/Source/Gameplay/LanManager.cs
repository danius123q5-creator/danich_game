using System;
using UnityEngine;

public sealed class LanManager : MonoBehaviour
{
	public struct LanGame
	{
		public string name;

		public string ip;

		public int players;
	}

	public static LanManager Instance;

	public const int ProtocolVersion = 3;

	public Vector3[] RemotePlayers = Array.Empty<Vector3>();

	public bool ZvZActive;

	public bool HostZvZActive;

	public float ZvZCore0;

	public float ZvZCore1;

	public float HostZvZCore0;

	public float HostZvZCore1;

	public int ZvZWinner = -1;

	public int HostZvZWinner = -1;

	public bool Active => false;

	public bool IsHost => true;

	public int WorldSeed => 0;

	public void Shutdown()
	{
	}

	public void StartHost()
	{
		throw new NotSupportedException("Multiplayer was removed from Zombie Engineer.");
	}

	public bool StartClient(string address)
	{
		return false;
	}

	public int TakeZvZSpawns()
	{
		return 0;
	}

	public void SendZvZSpawn()
	{
	}

	public void SendZombieHit(int id, float damage)
	{
	}

	public void SendPlayerHit(int id, float damage)
	{
	}

	public void SendBuildAction(int id, int action, int amount)
	{
	}

	public void SendBuildPlace(int type, Vector3 position, float yaw)
	{
	}

	public void SendBuildPlace(int type, Vector3 position, float yaw, Vector3 top, Vector3 bottom)
	{
	}

	public void SendBird(Vector3 start, Vector3 direction)
	{
	}

	public void FxPoint(char code, Vector3 point)
	{
	}

	public void FxLine(Vector3 from, Vector3 to)
	{
	}

	public void FxRocket(Vector3 from, Vector3 to)
	{
	}

	public void FxDig(Vector3 point, float radius, float depth)
	{
	}

	public void FxAirBlast(Vector3 point, float radius)
	{
	}
}
