using UnityEngine;

[DefaultExecutionOrder(900)]
public sealed class TrainZombieWalk : MonoBehaviour
{
	private MeshFilter[] parts;

	private Mesh[][] walkPoses;

	private Mesh[][] runPoses;

	private Mesh[] resting;

	private CharacterController body;

	private float phase;

	internal int CurrentPose { get; private set; } = -1;

	internal bool Running { get; private set; }

	internal void Initialize(MeshFilter[] filters, Mesh[][] walk, Mesh[][] run)
	{
		parts = filters;
		walkPoses = walk;
		runPoses = run;
		resting = new Mesh[filters.Length];
		for (int i = 0; i < filters.Length; i++)
		{
			resting[i] = ((filters[i] != null) ? filters[i].sharedMesh : null);
		}
	}

	private void Start()
	{
		body = GetComponentInParent<CharacterController>();
		Zombie componentInParent = GetComponentInParent<Zombie>();
		if (componentInParent != null)
		{
			phase = Mathf.Repeat((float)componentInParent.NetId * 0.618034f, 1f);
		}
	}

	private void LateUpdate()
	{
		if (!(body == null) && parts != null && !(Time.deltaTime <= 0f))
		{
			Vector3 velocity = body.velocity;
			float num = Mathf.Sqrt(velocity.x * velocity.x + velocity.z * velocity.z);
			if (num < 0.4f)
			{
				SetPose(running: false, -1);
				return;
			}
			bool flag = runPoses != null && num >= 5.7f;
			Mesh[][] array = (flag ? runPoses : walkPoses);
			phase = Mathf.Repeat(phase + Time.deltaTime * Mathf.Clamp(num * 0.52f, 0.65f, 3.2f), 1f);
			SetPose(flag, (int)(phase * (float)array[0].Length));
		}
	}

	private void SetPose(bool running, int pose)
	{
		if (CurrentPose == pose && Running == running)
		{
			return;
		}
		CurrentPose = pose;
		Running = running;
		Mesh[][] array = (running ? runPoses : walkPoses);
		for (int i = 0; i < parts.Length; i++)
		{
			if (parts[i] != null)
			{
				parts[i].sharedMesh = ((pose < 0) ? resting[i] : array[i][pose]);
			}
		}
	}
}
