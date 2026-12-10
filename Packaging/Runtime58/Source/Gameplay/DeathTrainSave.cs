using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class DeathTrainSave
{
	public int schema = 3;

	public int extraWagons;

	public int moonShots;

	public int lostStarterWagons;

	public float[] wagonIntegrity;

	public int[] nightBatches;

	public int[] raids;

	public int[] liveRaiders;

	public double elapsed;

	public float trainZ;

	public float engine;

	public float reserve;

	public float health;

	public float playerHealth;

	public float fuelRemainder;

	public int playerScore;

	public int playerDeaths;

	public int[] resources;

	public List<int> installed = new List<int>();

	public List<int> looted = new List<int>();

	public List<TrainMount> mounts = new List<TrainMount>();

	public bool[] spawned = new bool[10];

	public int[] remaining = new int[10];

	public bool victory;

	public int tractionNotch;

	public List<int> collectedCrates = new List<int>();

	public List<TrainCrateRemainder> partialCrates = new List<TrainCrateRemainder>();

	public int[] serpents = new int[10];

	public int[] rocketeers;

	public List<float> stationPositions;

	public List<int> bypasses;

	public bool reserveDrive;

	public bool reverseTravel;

	public bool bridgeBypass;

	public bool bridgeDiscovered;

	public int locomotive;

	public int unlockedLocomotives;

	public int sandstormSeed;

	public int brokenStarterMask;

	public double nextSandstorm;

	public double sandstormEnd;

	public bool sandstormDamageApplied;

	public double nextSupplyFlight;

	public double supplyFlightStart;

	public int supplyFlightSide;

	public Vector3 supplyLanding;

	public float speed;
}
