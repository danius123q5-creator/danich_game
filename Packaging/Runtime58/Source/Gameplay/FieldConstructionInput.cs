using UnityEngine;

public static class FieldConstructionInput
{
	private static DeathTrain owner;

	private static bool captured;

	public static bool Step(bool pending, bool held, ref bool capture)
	{
		if (pending)
		{
			capture = held;
			return true;
		}
		if (!capture)
		{
			return false;
		}
		capture = held;
		return true;
	}

	public static bool OwnsInput(DeathTrain train)
	{
		if (owner != train)
		{
			owner = train;
			captured = false;
		}
		if (!train)
		{
			captured = false;
			return false;
		}
		return Step(train.ConstructionPending, !SharedGameInput.ReviewEnabled && Input.GetMouseButton(0), ref captured);
	}

	public static bool CheckTransitions()
	{
		bool capture = false;
		if (Step(pending: false, held: false, ref capture))
		{
			return false;
		}
		if (!Step(pending: true, held: true, ref capture) || !capture)
		{
			return false;
		}
		if (!Step(pending: false, held: true, ref capture) || !capture)
		{
			return false;
		}
		if (!Step(pending: false, held: false, ref capture) || capture)
		{
			return false;
		}
		if (Step(pending: false, held: true, ref capture) || capture)
		{
			return false;
		}
		if (!Step(pending: true, held: true, ref capture) || !capture)
		{
			return false;
		}
		if (!Step(pending: true, held: false, ref capture) || capture)
		{
			return false;
		}
		if (Step(pending: false, held: false, ref capture))
		{
			return false;
		}
		return true;
	}
}
