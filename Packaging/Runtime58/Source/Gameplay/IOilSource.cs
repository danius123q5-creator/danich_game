using UnityEngine;

public interface IOilSource
{
	bool OilActive { get; }

	Transform OilTransform { get; }

	float DrawOil(float amount);
}
