using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class GpuSimulationManager : MonoBehaviour
{
	private struct InputData
	{
		public Vector4 position;

		public Vector4 targetSpeed;
	}

	private struct Request
	{
		public int id;

		public InputData input;
	}

	private struct Result
	{
		public Vector3 velocity;

		public Vector3 target;

		public float speed;

		public int frame;
	}

	private class Slot
	{
		public GpuSimulationManager owner;

		public ComputeBuffer input;

		public ComputeBuffer output;

		public InputData[] data;

		public int[] ids;

		public int count;

		public int capacity;

		public int frame;

		public int epoch;

		public bool busy;

		public Action<AsyncGPUReadbackRequest> callback;

		public Slot(GpuSimulationManager owner)
		{
			this.owner = owner;
			callback = Complete;
		}

		public void Ensure(int count)
		{
			if (capacity < count)
			{
				capacity = Mathf.NextPowerOfTwo(Mathf.Max(64, count));
				input?.Release();
				output?.Release();
				input = new ComputeBuffer(capacity, 32);
				output = new ComputeBuffer(capacity, 16);
				data = new InputData[capacity];
				ids = new int[capacity];
			}
		}

		private void Complete(AsyncGPUReadbackRequest request)
		{
			busy = false;
			if (owner == null || !owner.isActiveAndEnabled || epoch != owner.epoch || request.hasError)
			{
				return;
			}
			owner.Readbacks++;
			owner.MaxLatencyFrames = Mathf.Max(owner.MaxLatencyFrames, Time.frameCount - frame);
			NativeArray<Vector4> nativeArray = request.GetData<Vector4>();
			for (int i = 0; i < count && i < nativeArray.Length; i++)
			{
				if (owner.pending.ContainsKey(ids[i]))
				{
					Vector3 vector = new Vector3(nativeArray[i].x, nativeArray[i].y, nativeArray[i].z);
					InputData inputData = data[i];
					owner.result[ids[i]] = new Result
					{
						velocity = vector,
						target = new Vector3(inputData.targetSpeed.x, inputData.targetSpeed.y, inputData.targetSpeed.z),
						speed = inputData.targetSpeed.w,
						frame = frame
					};
					if (owner.validate)
					{
						Vector3 vector2 = SimulationBackend.CpuSteer(new Vector3(inputData.position.x, inputData.position.y, inputData.position.z), new Vector3(inputData.targetSpeed.x, inputData.targetSpeed.y, inputData.targetSpeed.z), inputData.targetSpeed.w);
						owner.MaximumValidationError = Mathf.Max(owner.MaximumValidationError, (vector2 - vector).magnitude);
					}
				}
			}
		}

		public void Release()
		{
			input?.Release();
			output?.Release();
		}
	}

	private readonly Dictionary<int, Request> pending = new Dictionary<int, Request>(4096);

	private readonly Dictionary<int, Result> result = new Dictionary<int, Result>(4096);

	private ComputeShader shader;

	private int kernel;

	private int epoch;

	private Slot[] slots;

	private bool validate;

	public int Dispatches;

	public int Readbacks;

	public int CacheHits;

	public int CpuFallbacks;

	public int MaxPending;

	public int MaxLatencyFrames;

	public float MaximumValidationError;

	private void Awake()
	{
		validate = OnlineProtocol.Argument("-crowdBenchmark") != null;
		shader = Resources.Load<ComputeShader>("GpuSimulation");
		if (!SystemInfo.supportsComputeShaders || shader == null || !shader.HasKernel("ZombieSteering"))
		{
			shader = null;
			base.enabled = false;
			return;
		}
		ComputeShader obj = UnityEngine.Object.Instantiate(shader);
		FieldScene.Cloned(obj);
		shader = obj;
		kernel = shader.FindKernel("ZombieSteering");
		slots = new Slot[3]
		{
			new Slot(this),
			new Slot(this),
			new Slot(this)
		};
	}

	public Vector3 Enqueue(Zombie zombie, Vector3 target, float speed)
	{
		int instanceID = zombie.GetInstanceID();
		Vector3 position = zombie.transform.position;
		pending[instanceID] = new Request
		{
			id = instanceID,
			input = new InputData
			{
				position = new Vector4(position.x, position.y, position.z, 0f),
				targetSpeed = new Vector4(target.x, target.y, target.z, speed)
			}
		};
		MaxPending = Mathf.Max(MaxPending, pending.Count);
		if (result.TryGetValue(instanceID, out var value) && Time.frameCount - value.frame <= 3 && (target - value.target).sqrMagnitude < 0.25f && Mathf.Abs(speed - value.speed) < 0.001f)
		{
			CacheHits++;
			return value.velocity;
		}
		CpuFallbacks++;
		return SimulationBackend.CpuSteer(position, target, speed);
	}

	public void Forget(int id)
	{
		pending.Remove(id);
		result.Remove(id);
	}

	private void LateUpdate()
	{
		if (shader == null || pending.Count == 0 || slots == null)
		{
			return;
		}
		Slot slot = null;
		Slot[] array = slots;
		foreach (Slot slot2 in array)
		{
			if (!slot2.busy)
			{
				slot = slot2;
				break;
			}
		}
		if (slot == null)
		{
			return;
		}
		slot.Ensure(pending.Count);
		slot.count = 0;
		foreach (Request value in pending.Values)
		{
			slot.data[slot.count] = value.input;
			slot.ids[slot.count] = value.id;
			slot.count++;
		}
		slot.frame = Time.frameCount;
		slot.epoch = epoch;
		slot.input.SetData(slot.data, 0, 0, slot.count);
		shader.SetInt("_ZombieCount", slot.count);
		shader.SetBuffer(kernel, "_ZombieInput", slot.input);
		shader.SetBuffer(kernel, "_ZombieOutput", slot.output);
		shader.Dispatch(kernel, Mathf.CeilToInt((float)slot.count / 64f), 1, 1);
		Dispatches++;
		slot.busy = true;
		AsyncGPUReadback.Request(slot.output, slot.count * 16, 0, slot.callback);
	}

	private void OnDisable()
	{
		epoch++;
		pending.Clear();
		result.Clear();
	}

	private void OnDestroy()
	{
		if (slots != null)
		{
			Slot[] array = slots;
			for (int i = 0; i < array.Length; i++)
			{
				array[i].Release();
			}
		}
		if (shader != null)
		{
			UnityEngine.Object.Destroy(shader);
		}
	}
}
