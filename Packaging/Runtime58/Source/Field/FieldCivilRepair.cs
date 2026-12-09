public static class FieldCivilRepair
{
	internal static bool Eligible(Buildable b)
	{
		if (!b)
		{
			return false;
		}
		switch (b.Type)
		{
		case 1:
		case 4:
		case 5:
		case 6:
		case 12:
		case 13:
		case 14:
		case 20:
		case 26:
		case 27:
		case Petroleum.Pipe:
		case OilDispenser.BuildType:
		case 28:
		case 29:
		case 30:
		case 31:
		case 32:
		case 33:
		case 35:
		case 45:
		case 46:
		case 47:
		case 48:
		case 49:
		case 50:
		case 51:
		case 52:
		case 55:
		case 56:
			return true;
		default:
			return false;
		}
	}

	public static void Finish(Buildable b)
	{
		if (!b || b.IsPuppet || b.Health <= 0f || b.Health < b.MaxHealth - 0.01f || b.Building)
		{
			return;
		}
		bool flag = false;
		BreakablePart[] componentsInChildren = b.GetComponentsInChildren<BreakablePart>(includeInactive: true);
		foreach (BreakablePart breakablePart in componentsInChildren)
		{
			if (breakablePart && breakablePart.GetComponentInParent<Buildable>()==b && breakablePart.RestoreModel())
			{
				flag = true;
			}
		}
		if (flag)
		{
			FieldBounds component = b.GetComponent<FieldBounds>();
			if ((bool)component)
			{
				component.testedView = -1;
				component.voxelLine = false;
			}
		}
	}
}
