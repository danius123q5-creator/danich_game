using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class FieldScene : MonoBehaviour
{
	private static FieldScene instance;

	private bool menuRateActive;

	private int previousRate;

	private int previousVSync;

	private int menuLimit;

	private readonly Queue<GameObject> dirty = new Queue<GameObject>();

	private readonly HashSet<GameObject> queued = new HashSet<GameObject>();

	private readonly Stack<Transform> newlyLoaded = new Stack<Transform>();

	public int Inspected { get; private set; }

	private void UpdateMenuRate()
	{
		if (!GameRoot.InMenu)
		{
			RestoreFrameRate();
			return;
		}
		int num = (GameRoot.Instance.LoadingWorld ? 60 : 30);
		if (menuRateActive && menuLimit == num)
		{
			return;
		}
		if (!menuRateActive)
		{
			previousRate = Application.targetFrameRate;
			previousVSync = QualitySettings.vSyncCount;
		}
		menuLimit = num;
		if (previousVSync > 0)
		{
			double value = Screen.currentResolution.refreshRateRatio.value;
			if (value > 0.0)
			{
				num = Mathf.Clamp((int)(value / (double)previousVSync + 0.01), 1, num);
			}
		}
		else if (previousRate > 0)
		{
			num = Math.Min(num, previousRate);
		}
		QualitySettings.vSyncCount = 0;
		Application.targetFrameRate = num;
		menuRateActive = true;
	}

	private void RestoreFrameRate()
	{
		if (menuRateActive)
		{
			Application.targetFrameRate = previousRate;
			QualitySettings.vSyncCount = previousVSync;
			menuRateActive = false;
		}
	}

	private void OnDisable()
	{
		RestoreFrameRate();
	}

	public static void Changed(UnityEngine.Object obj)
	{
		if ((bool)instance && (bool)obj)
		{
			GameObject gameObject = obj as GameObject;
			if (!gameObject && obj is Component component)
			{
				gameObject = component.gameObject;
			}
			if ((bool)gameObject && instance.queued.Add(gameObject))
			{
				instance.dirty.Enqueue(gameObject);
			}
		}
	}

	public static void Cloned(UnityEngine.Object obj)
	{
		if ((bool)instance && (bool)obj)
		{
			if (obj is GameObject gameObject)
			{
				instance.newlyLoaded.Push(gameObject.transform);
			}
			else if (obj is Component component)
			{
				instance.newlyLoaded.Push(component.transform);
			}
		}
	}

	private void LoadScene(Scene scene, LoadSceneMode mode)
	{
		GameObject[] rootGameObjects = scene.GetRootGameObjects();
		foreach (GameObject gameObject in rootGameObjects)
		{
			newlyLoaded.Push(gameObject.transform);
		}
	}

	private void Awake()
	{
		instance = this;
		SceneManager.sceneLoaded += LoadScene;
		if (base.gameObject.scene.isLoaded)
		{
			LoadScene(base.gameObject.scene, LoadSceneMode.Single);
		}
	}

	private void Start()
	{
		if (Array.IndexOf(Environment.GetCommandLineArgs(), "-idle-save-check") >= 0)
		{
			base.gameObject.AddComponent<FieldIdleCheck>();
		}
		if (Array.IndexOf(Environment.GetCommandLineArgs(), "-field572-check") >= 0)
		{
			base.gameObject.AddComponent<FieldCheck>();
		}
		if (Array.IndexOf(Environment.GetCommandLineArgs(), "-forest-benchmark") >= 0)
		{
			base.gameObject.AddComponent<FieldBenchmark>();
		}
	}

	private void LateUpdate()
	{
		UpdateMenuRate();
		FieldGeometry.FlushBlasts();
		if (dirty.Count == 0 && newlyLoaded.Count == 0)
		{
			return;
		}
		long num = Stopwatch.GetTimestamp() + Stopwatch.Frequency / 1200;
		for (int i = 0; i < 128 && Stopwatch.GetTimestamp() < num; i++)
		{
			GameObject gameObject;
			if (newlyLoaded.Count > 0)
			{
				Transform transform = newlyLoaded.Pop();
				if (!transform)
				{
					continue;
				}
				for (int num2 = transform.childCount - 1; num2 >= 0; num2--)
				{
					newlyLoaded.Push(transform.GetChild(num2));
				}
				gameObject = transform.gameObject;
				if (queued.Contains(gameObject))
				{
					continue;
				}
			}
			else
			{
				if (dirty.Count <= 0)
				{
					break;
				}
				gameObject = dirty.Dequeue();
				queued.Remove(gameObject);
			}
			if ((bool)gameObject && gameObject.TryGetComponent<Renderer>(out var component))
			{
				Inspected++;
				FieldSurfaces.Apply(component);
				if (component is MeshRenderer renderer)
				{
					FieldGeometry.ExistingSurface(renderer);
				}
			}
		}
	}

	private void OnDestroy()
	{
		FieldLoad.Cancel(GetComponent<GameRoot>());
		SceneManager.sceneLoaded -= LoadScene;
		if (instance == this)
		{
			instance = null;
			FieldGeometry.ClearBlasts();
		}
	}
}
