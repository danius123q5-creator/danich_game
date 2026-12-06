using UnityEngine;
using UnityEngine.InputSystem;

public static class SharedGameInput
{
	public const KeyCode ConstructionKey = KeyCode.Q;

	public const KeyCode InteractKey = KeyCode.E;

	public const KeyCode PauseKey = KeyCode.Escape;

	public const KeyCode RotateKey = KeyCode.R;

	public static readonly bool ReviewEnabled = OnlineProtocol.Argument("-defense-validate") != null || OnlineProtocol.Argument("-train-validate") != null || OnlineProtocol.Argument("-ui-test") != null;

	public static bool ReviewConstructionHeld;

	public static int ReviewInteractFrame = -1;

	public static int ReviewDriverFrame = -1;

	public static int ReviewDriverStep;

	public static int ReviewJunctionFrame = -1;

	public static int ReviewRotateFrame = -1;

	public static int ReviewReverseFrame = -1;

	public static bool ReviewMovement;

	public static Vector2 ReviewAxes;

	public static int ReviewJumpFrame = -1;

	internal static int ReviewWheelFrame = -1;

	internal static int ReviewArtilleryFrame = -1;

	internal static int ReviewDismantleFrame = -1;

	internal static int ReviewTrainHelpFrame = -1;

	internal static float ReviewWheelDelta;

	public static bool DriverUpDown
	{
		get
		{
			if (!ReviewEnabled)
			{
				if (!Input.GetKeyDown(KeyCode.W))
				{
					return Input.GetKeyDown(KeyCode.UpArrow);
				}
				return true;
			}
			if (ReviewDriverFrame == Time.frameCount)
			{
				return ReviewDriverStep > 0;
			}
			return false;
		}
	}

	public static bool DriverDownDown
	{
		get
		{
			if (!ReviewEnabled)
			{
				if (!Input.GetKeyDown(KeyCode.S))
				{
					return Input.GetKeyDown(KeyCode.DownArrow);
				}
				return true;
			}
			if (ReviewDriverFrame == Time.frameCount)
			{
				return ReviewDriverStep < 0;
			}
			return false;
		}
	}

	internal static bool TrainHelpDown
	{
		get
		{
			if (!ReviewEnabled)
			{
				return Input.GetKeyDown(KeyCode.H);
			}
			return ReviewTrainHelpFrame == Time.frameCount;
		}
	}

	internal static bool DismantleDown
	{
		get
		{
			if (!ReviewEnabled)
			{
				return Input.GetKeyDown(KeyCode.Delete);
			}
			return ReviewDismantleFrame == Time.frameCount;
		}
	}

	internal static bool ArtilleryDown
	{
		get
		{
			if (!ReviewEnabled)
			{
				return Input.GetMouseButtonDown(0);
			}
			return ReviewArtilleryFrame == Time.frameCount;
		}
	}

	public static float WeaponWheel
	{
		get
		{
			if (ReviewEnabled)
			{
				if (ReviewWheelFrame != Time.frameCount)
				{
					return 0f;
				}
				return ReviewWheelDelta;
			}
			float y = Input.mouseScrollDelta.y;
			if (Mathf.Abs(y) <= 0.001f && Mouse.current != null)
			{
				return Mouse.current.scroll.ReadValue().y;
			}
			return y;
		}
	}

	public static float Horizontal
	{
		get
		{
			if (!ReviewEnabled)
			{
				return Input.GetAxisRaw("Horizontal");
			}
			return ReviewAxes.x;
		}
	}

	public static float Vertical
	{
		get
		{
			if (!ReviewEnabled)
			{
				return Input.GetAxisRaw("Vertical");
			}
			return ReviewAxes.y;
		}
	}

	public static bool JumpDown
	{
		get
		{
			if (!ReviewEnabled)
			{
				return Input.GetKeyDown(KeyCode.Space);
			}
			return ReviewJumpFrame == Time.frameCount;
		}
	}

	public static bool ConstructionHeld
	{
		get
		{
			if (!ReviewEnabled)
			{
				return Input.GetKey(KeyCode.Q);
			}
			return ReviewConstructionHeld;
		}
	}

	public static bool InteractDown
	{
		get
		{
			if (!ReviewEnabled)
			{
				return Input.GetKeyDown(KeyCode.E);
			}
			return ReviewInteractFrame == Time.frameCount;
		}
	}

	public static bool PauseDown
	{
		get
		{
			if (!ReviewEnabled)
			{
				return Input.GetKeyDown(KeyCode.Escape);
			}
			return false;
		}
	}

	public static bool RotateDown
	{
		get
		{
			if (!ReviewEnabled)
			{
				return Input.GetKeyDown(KeyCode.R);
			}
			return ReviewRotateFrame == Time.frameCount;
		}
	}

	public static bool JunctionDown
	{
		get
		{
			if (!ReviewEnabled)
			{
				return Input.GetKeyDown(KeyCode.J);
			}
			return ReviewJunctionFrame == Time.frameCount;
		}
	}

	public static bool ReverseDown
	{
		get
		{
			if (!ReviewEnabled)
			{
				return Input.GetKeyDown(KeyCode.X);
			}
			return ReviewReverseFrame == Time.frameCount;
		}
	}

	public static bool PlaceDown
	{
		get
		{
			if (!ReviewEnabled)
			{
				return Input.GetMouseButtonDown(0);
			}
			return false;
		}
	}

	public static bool CancelConstructionDown
	{
		get
		{
			if (!ReviewEnabled)
			{
				return Input.GetMouseButtonDown(1);
			}
			return false;
		}
	}
}
