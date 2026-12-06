using UnityEngine;

public class Door : Buildable
{
	private bool isOpen;

	private BoxCollider solid;

	public bool IsOpen => isOpen;

	protected override void Awake()
	{
		BuildCost = 40;
		MaxLevel = 3;
		BuildTime = 1.2f;
		base.Awake();
		solid = GetComponent<BoxCollider>();
		GameObject obj = new GameObject("Interact");
		obj.transform.SetParent(base.transform, worldPositionStays: false);
		BoxCollider boxCollider = obj.AddComponent<BoxCollider>();
		boxCollider.isTrigger = true;
		boxCollider.center = new Vector3(0f, 0.9f, 0f);
		boxCollider.size = new Vector3(2.3f, 1.9f, 0.7f);
	}

	protected override void ApplyLevel()
	{
		switch (Mathf.Clamp(Level, 1, 3))
		{
		case 1:
			MaxHealth = 500f;
			break;
		case 2:
			MaxHealth = 800f;
			break;
		default:
			MaxHealth = 1200f;
			break;
		}
		Health = MaxHealth;
	}

	public void Toggle()
	{
		if (!Building)
		{
			isOpen = !isOpen;
			if (solid != null)
			{
				solid.enabled = !isOpen;
			}
		}
	}

	public void SetOpen(bool open)
	{
		if (open != isOpen)
		{
			isOpen = open;
			if (solid != null)
			{
				solid.enabled = !isOpen;
			}
		}
	}

	protected override void Update()
	{
		if (!FieldLoad.Active)
		{
			base.Update();
			if (visual != null)
			{
				float b = (isOpen ? (-1.9f) : 0f);
				Vector3 localPosition = visual.localPosition;
				localPosition.y = Mathf.Lerp(localPosition.y, b, 8f * Time.deltaTime);
				visual.localPosition = localPosition;
			}
		}
	}
}
