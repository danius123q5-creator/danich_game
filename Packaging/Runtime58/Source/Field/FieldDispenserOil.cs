using System.Collections.Generic;
using UnityEngine;

public sealed class FieldDispenserOil : MonoBehaviour
{
	private readonly List<IOilSource> sources = new List<IOilSource>();

	private readonly List<OilStorage> storages = new List<OilStorage>();

	private float carry;

	private int scanFrame = -1;

	private Vector3 scanPosition;

	public static void Give(Dispenser dispenser, PlayerController player)
	{
		if (!dispenser || !player || dispenser.IsPuppet || dispenser.Building || player.IsDead || (bool)DeathTrain.Active)
		{
			return;
		}
		float num = ((dispenser.Level <= 1) ? 4f : ((dispenser.Level == 2) ? 5.5f : 7f));
		if ((player.transform.position - dispenser.transform.position).sqrMagnitude > num * num)
		{
			return;
		}
		int num2 = PlayerController.OilMax - player.Oil;
		if (num2 > 0)
		{
			FieldDispenserOil fieldDispenserOil = dispenser.GetComponent<FieldDispenserOil>();
			if (!fieldDispenserOil)
			{
				fieldDispenserOil = dispenser.gameObject.AddComponent<FieldDispenserOil>();
			}
			fieldDispenserOil.Transfer(dispenser, player, num2);
		}
	}

	private void Transfer(Dispenser dispenser, PlayerController player, int room)
	{
		int b = ((dispenser.Level <= 1) ? 8 : ((dispenser.Level == 2) ? 6 : 4));
		int num = Mathf.Min(room, b);
		float num2 = Mathf.Max(0f, (float)num - carry);
		if (scanFrame != Time.frameCount || (scanPosition - dispenser.transform.position).sqrMagnitude > 0.01f)
		{
			scanFrame = Time.frameCount;
			scanPosition = dispenser.transform.position;
			OilPipe.CollectStorages(dispenser.transform.position, storages);
			OilPipe.CollectSources(dispenser.transform.position, sources);
		}
		foreach (OilStorage storage in storages)
		{
			if (num2 <= 0.001f)
			{
				break;
			}
			if ((bool)storage && !storage.Building && !storage.IsPuppet)
			{
				float num3 = storage.OtdajIgroku(num2);
				carry += num3;
				num2 -= num3;
			}
		}
		foreach (IOilSource source in sources)
		{
			if (num2 <= 0.001f)
			{
				break;
			}
			if (source != null && !(source is OilStorage) && (!(source is Object obj) || (bool)obj) && source.OilActive && (bool)source.OilTransform)
			{
				float num4 = source.DrawOil(num2);
				carry += num4;
				num2 -= num4;
			}
		}
		int num5 = Mathf.Min(num, Mathf.FloorToInt(carry + 0.0001f));
		if (num5 > 0)
		{
			player.AddOil(num5);
			carry = Mathf.Max(0f, carry - (float)num5);
		}
	}
}
