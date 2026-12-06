using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public class VmfRuntime : MonoBehaviour
{
	private class Mover
	{
		public VmfEntity e;

		public bool rotating;

		public Vector3 closedPos;

		public Vector3 openPos;

		public Quaternion closedRot;

		public Quaternion openRot;

		public float t;

		public int dir;

		public float speed;

		public bool autoProx;

		public float autoRadius;
	}

	private class Trigger
	{
		public VmfEntity e;

		public Vector3 center;

		public Vector3 half;

		public bool inside;

		public bool fired;

		public bool once;

		public bool endZone;
	}

	private struct Pending
	{
		public VmfEntity target;

		public string input;

		public string param;

		public float at;
	}

	public static Action OnEndZone;

	private readonly List<Mover> movers = new List<Mover>();

	private readonly List<Trigger> triggers = new List<Trigger>();

	private readonly List<VmfEntity> buttons = new List<VmfEntity>();

	private readonly Dictionary<VmfEntity, float> counters = new Dictionary<VmfEntity, float>();

	private readonly List<Pending> pending = new List<Pending>();

	private Transform player;

	private float now;

	private static bool IsEndName(string name)
	{
		string text = (name ?? "").ToLowerInvariant();
		if (!text.Contains("titr") && !text.Contains("титр") && !text.Contains("credit") && !text.Contains("exit") && !text.Contains("выход") && !text.Contains("улиц") && !text.Contains("final") && !text.Contains("финал") && !text.Contains("end") && !text.Contains("конец") && !text.Contains("konec"))
		{
			return text.Contains("koniec");
		}
		return true;
	}

	public static VmfRuntime Ensure(Transform mapRoot)
	{
		VmfRuntime vmfRuntime = ((mapRoot != null) ? mapRoot.GetComponent<VmfRuntime>() : null);
		if (vmfRuntime == null && mapRoot != null)
		{
			vmfRuntime = mapRoot.gameObject.AddComponent<VmfRuntime>();
		}
		if (vmfRuntime != null)
		{
			vmfRuntime.Build();
		}
		return vmfRuntime;
	}

	private void Awake()
	{
		FindPlayer();
	}

	private void FindPlayer()
	{
		PlayerController playerController = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
		if (playerController != null)
		{
			player = playerController.transform;
		}
		else if (Camera.main != null)
		{
			player = Camera.main.transform;
		}
	}

	public void Build()
	{
		movers.Clear();
		triggers.Clear();
		buttons.Clear();
		counters.Clear();
		pending.Clear();
		if (player == null)
		{
			FindPlayer();
		}
		foreach (VmfEntity item in VmfEntity.All)
		{
			if (!(item == null))
			{
				string text = item.classname ?? "";
				switch (text)
				{
				case "func_door":
				case "func_door_rotating":
				case "func_movelinear":
				case "func_platrot":
					SetupDoor(item);
					break;
				case "func_button":
				case "func_rot_button":
					buttons.Add(item);
					break;
				case "math_counter":
					counters[item] = ParseF(item.Get("startvalue", item.Get("StartValue", "0")));
					break;
				case "logic_auto":
					Schedule(item, "OnMapSpawn", "", 0.1f);
					break;
				}
				if (text.StartsWith("trigger_"))
				{
					SetupTrigger(item);
				}
			}
		}
		foreach (VmfEntity item2 in VmfEntity.All)
		{
			if (item2 != null)
			{
				FireOutputs(item2, "OnSpawn", "");
			}
		}
	}

	private void SetupDoor(VmfEntity e)
	{
		if (e.moveRoot == null)
		{
			return;
		}
		Mover mover = new Mover
		{
			e = e,
			closedPos = e.moveRoot.position
		};
		int num = (int)ParseF(e.Get("spawnflags", "0"));
		if (e.classname == "func_door_rotating" || e.classname == "func_platrot")
		{
			mover.rotating = true;
			float num2 = ParseF(e.Get("distance", "90"));
			if (Mathf.Abs(num2) < 0.1f)
			{
				num2 = 90f;
			}
			if ((num & 2) != 0)
			{
				num2 = 0f - num2;
			}
			mover.closedRot = e.moveRoot.rotation;
			mover.openRot = mover.closedRot * Quaternion.Euler(0f, num2, 0f);
			float num3 = ParseF(e.Get("speed", "100"));
			float num4 = ((num3 > 1f) ? Mathf.Clamp(Mathf.Abs(num2) / num3, 0.25f, 4f) : 1f);
			mover.speed = 1f / num4;
			mover.autoProx = true;
		}
		else
		{
			Vector3 vector = MoveDir(e);
			float b = ProjectedSize(e.moveRoot, vector);
			float num5 = Mathf.Max(0.2f, b);
			mover.openPos = mover.closedPos + vector * num5;
			float num6 = ParseF(e.Get("speed", "100"));
			float num7 = ((num6 > 1f) ? Mathf.Clamp(num5 / (num6 * ImportScaleGuess()), 0.25f, 4f) : 1f);
			mover.speed = 1f / num7;
			mover.autoProx = string.IsNullOrEmpty(e.Targetname) && (num & 0x100) == 0 && e.classname == "func_door";
		}
		mover.autoRadius = Mathf.Max(2f, (e.boundsRadius > 0f) ? e.boundsRadius : 3f);
		movers.Add(mover);
	}

	private void SetupTrigger(VmfEntity e)
	{
		Trigger trigger = new Trigger
		{
			e = e,
			once = (e.classname == "trigger_once")
		};
		bool flag = e.boundsHalf.sqrMagnitude > 0.0001f;
		trigger.center = (flag ? e.boundsCenter : e.transform.position);
		trigger.half = (flag ? e.boundsHalf : (Vector3.one * 1.2f));
		trigger.endZone = IsEndName(e.Targetname);
		triggers.Add(trigger);
	}

	private void Update()
	{
		now += Time.deltaTime;
		if (player == null)
		{
			FindPlayer();
		}
		for (int num = this.pending.Count - 1; num >= 0; num--)
		{
			if (now >= this.pending[num].at)
			{
				Pending pending = this.pending[num];
				this.pending.RemoveAt(num);
				Fire(pending.target, pending.input, pending.param);
			}
		}
		foreach (Mover mover in movers)
		{
			if (mover.autoProx && player != null)
			{
				bool flag = (player.position - mover.closedPos).sqrMagnitude < mover.autoRadius * mover.autoRadius || (player.position - mover.openPos).sqrMagnitude < mover.autoRadius * mover.autoRadius;
				mover.dir = (flag ? 1 : (-1));
			}
			if (mover.dir == 0)
			{
				continue;
			}
			mover.t = Mathf.Clamp01(mover.t + (float)mover.dir * mover.speed * Time.deltaTime);
			if (mover.e.moveRoot != null)
			{
				if (mover.rotating)
				{
					mover.e.moveRoot.rotation = Quaternion.Slerp(mover.closedRot, mover.openRot, mover.t);
				}
				else
				{
					mover.e.moveRoot.position = Vector3.Lerp(mover.closedPos, mover.openPos, mover.t);
				}
			}
			if (mover.t <= 0f || mover.t >= 1f)
			{
				mover.dir = 0;
			}
		}
		foreach (Trigger trigger in triggers)
		{
			if (player == null)
			{
				continue;
			}
			Vector3 vector = player.position - trigger.center;
			bool flag2 = Mathf.Abs(vector.x) <= trigger.half.x + 0.4f && Mathf.Abs(vector.z) <= trigger.half.z + 0.4f && Mathf.Abs(vector.y) <= trigger.half.y + 1.6f;
			if (flag2 && !trigger.inside)
			{
				if (!trigger.once || !trigger.fired)
				{
					FireOutputs(trigger.e, "OnStartTouch", "");
					FireOutputs(trigger.e, "OnTrigger", "");
					if (trigger.endZone)
					{
						OnEndZone?.Invoke();
					}
					trigger.fired = true;
				}
			}
			else if (!flag2 && trigger.inside)
			{
				FireOutputs(trigger.e, "OnEndTouch", "");
			}
			trigger.inside = flag2;
		}
		if (!(player != null) || !Input.GetKeyDown(KeyCode.E))
		{
			return;
		}
		foreach (VmfEntity button in buttons)
		{
			if ((player.position - button.transform.position).sqrMagnitude < 9f)
			{
				FireOutputs(button, "OnPressed", "");
				FireOutputs(button, "OnUseLocked", "");
			}
		}
	}

	private void Schedule(VmfEntity target, string input, string param, float delay)
	{
		if (!(target == null))
		{
			pending.Add(new Pending
			{
				target = target,
				input = input,
				param = param,
				at = now + Mathf.Max(0f, delay)
			});
		}
	}

	private void FireOutputs(VmfEntity e, string outputName, string defParam)
	{
		if (e == null)
		{
			return;
		}
		foreach (VmfEntity.Connection output in e.outputs)
		{
			if (string.Equals(output.outputName, outputName, StringComparison.OrdinalIgnoreCase))
			{
				VmfEntity vmfEntity = VmfEntity.ByName(output.target);
				if (!(vmfEntity == null))
				{
					string param = (string.IsNullOrEmpty(output.param) ? defParam : output.param);
					Schedule(vmfEntity, output.input, param, output.delay);
				}
			}
		}
	}

	private void Fire(VmfEntity target, string input, string param)
	{
		if (target == null)
		{
			return;
		}
		string obj = target.classname ?? "";
		string a = input ?? "";
		Mover mover = FindMover(target);
		if (mover != null)
		{
			if (Eq(a, "Open"))
			{
				mover.autoProx = false;
				mover.dir = 1;
			}
			else if (Eq(a, "Close"))
			{
				mover.autoProx = false;
				mover.dir = -1;
			}
			else if (Eq(a, "Toggle"))
			{
				mover.autoProx = false;
				mover.dir = ((!(mover.t >= 0.5f)) ? 1 : (-1));
			}
			else if (Eq(a, "Lock"))
			{
				mover.autoProx = false;
			}
		}
		if (obj == "math_counter" && counters.ContainsKey(target))
		{
			float num = counters[target];
			float num2 = ParseF(target.Get("min", "0"));
			float num3 = ParseF(target.Get("max", "0"));
			bool flag = num3 != 0f || target.kv.ContainsKey("max");
			if (Eq(a, "Add"))
			{
				num += ParseF(param);
			}
			else if (Eq(a, "Subtract"))
			{
				num -= ParseF(param);
			}
			else if (Eq(a, "SetValue") || Eq(a, "SetValueNoFire"))
			{
				num = ParseF(param);
			}
			if (flag)
			{
				num = Mathf.Min(num, num3);
			}
			if (target.kv.ContainsKey("min"))
			{
				num = Mathf.Max(num, num2);
			}
			counters[target] = num;
			if (!Eq(a, "SetValueNoFire"))
			{
				FireOutputs(target, "OutValue", num.ToString(CultureInfo.InvariantCulture));
				if (flag && num >= num3)
				{
					FireOutputs(target, "OnHitMax", "");
				}
				if (target.kv.ContainsKey("min") && num <= num2)
				{
					FireOutputs(target, "OnHitMin", "");
				}
			}
		}
		if (obj == "logic_relay" && (Eq(a, "Trigger") || Eq(a, "Toggle")))
		{
			FireOutputs(target, "OnTrigger", "");
		}
		if (obj == "logic_auto" && Eq(a, "OnMapSpawn"))
		{
			FireOutputs(target, "OnMapSpawn", "");
		}
		if (Eq(a, "Trigger"))
		{
			FireOutputs(target, "OnTrigger", param);
		}
	}

	private Mover FindMover(VmfEntity e)
	{
		foreach (Mover mover in movers)
		{
			if (mover.e == e)
			{
				return mover;
			}
		}
		return null;
	}

	private static bool Eq(string a, string b)
	{
		return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
	}

	private static float ParseF(string s)
	{
		float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var result);
		return result;
	}

	private static float ImportScaleGuess()
	{
		return 0.03f;
	}

	private static float ProjectedSize(Transform root, Vector3 dir)
	{
		Renderer[] componentsInChildren = root.GetComponentsInChildren<Renderer>();
		if (componentsInChildren == null || componentsInChildren.Length == 0)
		{
			return 2f;
		}
		Bounds bounds = componentsInChildren[0].bounds;
		for (int i = 1; i < componentsInChildren.Length; i++)
		{
			bounds.Encapsulate(componentsInChildren[i].bounds);
		}
		Vector3 size = bounds.size;
		return Mathf.Abs(Vector3.Dot(new Vector3(Mathf.Abs(dir.x), Mathf.Abs(dir.y), Mathf.Abs(dir.z)), size));
	}

	private static Vector3 MoveDir(VmfEntity e)
	{
		string text = e.Get("movedir");
		if (!string.IsNullOrEmpty(text))
		{
			string[] array = text.Split(' ');
			if (array.Length >= 2 && float.TryParse(array[0], out var result) && float.TryParse(array[1], out var result2))
			{
				float f = result * (MathF.PI / 180f);
				float f2 = result2 * (MathF.PI / 180f);
				Vector3 vector = new Vector3(Mathf.Cos(f) * Mathf.Cos(f2), 0f - Mathf.Sin(f), Mathf.Cos(f) * Mathf.Sin(f2));
				if (vector.sqrMagnitude > 0.0001f)
				{
					return vector.normalized;
				}
			}
		}
		return Vector3.up;
	}
}
