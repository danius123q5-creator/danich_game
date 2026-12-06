using UnityEngine;

public class ModelViewerApp : MonoBehaviour
{
	private ModelViewer viewer;

	private void Start()
	{
		GameObject obj = new GameObject("ViewerCamera");
		obj.transform.SetParent(base.transform, worldPositionStays: false);
		obj.transform.position = new Vector3(0f, 3f, -8f);
		Camera camera = obj.AddComponent<Camera>();
		camera.clearFlags = CameraClearFlags.Color;
		camera.backgroundColor = new Color(0.14f, 0.16f, 0.2f);
		obj.AddComponent<AudioListener>();
		GameObject gameObject = new GameObject("ModelViewer");
		gameObject.transform.SetParent(base.transform, worldPositionStays: false);
		viewer = gameObject.AddComponent<ModelViewer>();
		viewer.Init(camera);
		Cursor.lockState = CursorLockMode.None;
		Cursor.visible = true;
	}

	private void OnGUI()
	{
		UI.Begin();
		if (viewer != null && viewer.DrawGUI())
		{
			Application.Quit();
		}
	}
}
