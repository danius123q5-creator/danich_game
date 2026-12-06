using UnityEngine;

public interface IMetalSource
{
	bool MetalActive { get; }

	Transform MetalTransform { get; }

	float DrawMetal(float amount);
}
