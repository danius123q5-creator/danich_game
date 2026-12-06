using System.Collections.Generic;
using UnityEngine;

public class VidnostLetuna : MonoBehaviour
{
	private static readonly List<VidnostLetuna> Vse = new List<VidnostLetuna>();

	private static readonly List<VidnostLetuna> _mertvye = new List<VidnostLetuna>();

	private static float _sled;

	private Renderer[] rends;

	private TrailRenderer[] hvosty;

	private bool skryt;

	private void Perekl(bool vidno)
	{
		if (rends != null)
		{
			Renderer[] array = rends;
			foreach (Renderer renderer in array)
			{
				if (renderer != null)
				{
					renderer.enabled = vidno;
				}
			}
		}
		if (!vidno || hvosty == null)
		{
			return;
		}
		TrailRenderer[] array2 = hvosty;
		foreach (TrailRenderer trailRenderer in array2)
		{
			if (trailRenderer != null)
			{
				trailRenderer.Clear();
			}
		}
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void Sbros()
	{
		Vse.Clear();
		_mertvye.Clear();
		_sled = 0f;
	}

	public static void Povesit(GameObject go)
	{
		if (!(go == null) && !(go.GetComponent<VidnostLetuna>() != null))
		{
			go.AddComponent<VidnostLetuna>();
		}
	}

	private void OnEnable()
	{
		if (!Vse.Contains(this))
		{
			Vse.Add(this);
		}
	}

	private void Sobrat()
	{
		List<Renderer> list = new List<Renderer>();
		List<TrailRenderer> list2 = new List<TrailRenderer>();
		Renderer[] componentsInChildren = GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer renderer in componentsInChildren)
		{
			if (!(renderer == null))
			{
				list.Add(renderer);
				if (renderer is TrailRenderer item)
				{
					list2.Add(item);
				}
			}
		}
		rends = list.ToArray();
		hvosty = list2.ToArray();
	}

	private void OnDisable()
	{
		Vse.Remove(this);
		Vernut();
	}

	private void Vernut()
	{
		if (skryt)
		{
			skryt = false;
			Perekl(vidno: true);
		}
	}

	private void LateUpdate()
	{
		if (_sled == (float)Time.frameCount)
		{
			return;
		}
		_sled = Time.frameCount;
		_mertvye.Clear();
		for (int i = 0; i < Vse.Count; i++)
		{
			VidnostLetuna vidnostLetuna = Vse[i];
			if (vidnostLetuna == null)
			{
				_mertvye.Add(vidnostLetuna);
				continue;
			}
			if (vidnostLetuna.rends == null)
			{
				vidnostLetuna.Sobrat();
			}
			if (vidnostLetuna.rends.Length == 0)
			{
				continue;
			}
			bool flag = WorldCuller.VidnoIgroku(vidnostLetuna.transform.position);
			Renderer[] array = vidnostLetuna.rends;
			foreach (Renderer renderer in array)
			{
				if (renderer == null)
				{
					continue;
				}
				bool flag2 = ((renderer is TrailRenderer || renderer is ParticleSystemRenderer) ? NearEffects.Visible(vidnostLetuna.transform.position) : flag);
				if (renderer is TrailRenderer trailRenderer)
				{
					if (trailRenderer.enabled != flag2)
					{
						trailRenderer.Clear();
					}
					trailRenderer.emitting = flag2;
				}
				if (renderer.enabled != flag2)
				{
					renderer.enabled = flag2;
				}
			}
			vidnostLetuna.skryt = !flag;
		}
		for (int k = 0; k < _mertvye.Count; k++)
		{
			Vse.Remove(_mertvye[k]);
		}
	}
}
