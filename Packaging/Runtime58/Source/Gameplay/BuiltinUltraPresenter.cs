using UnityEngine;

public sealed class BuiltinUltraPresenter : MonoBehaviour
{
	public BuiltinUltraCamera owner;

	private void OnRenderImage(RenderTexture source, RenderTexture destination)
	{
		if (owner != null)
		{
			owner.Present(source, destination);
		}
		else
		{
			Graphics.Blit(source, destination);
		}
	}
}
