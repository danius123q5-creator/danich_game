using UnityEngine;

[DefaultExecutionOrder(1100)]
public sealed class FieldBirdQAObserver : MonoBehaviour
{
	public Vector3 Anchor;

	private void Update()
	{
		base.transform.position = Anchor;
	}

	private void LateUpdate()
	{
		base.transform.position = Anchor;
	}
}
