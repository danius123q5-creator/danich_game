using UnityEngine;

public sealed class TrainWindRotor : MonoBehaviour
{
	internal DeathTrain Train;

	private void Update()
	{
		if (Train != null && GameRoot.IsPlaying)
		{
			base.transform.Rotate(0f, Train.WindOutputPerGenerator * 95f * Time.deltaTime, 0f);
		}
	}
}
