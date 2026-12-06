using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class FieldSaveArchiveCheck
{
	private static void Check(bool ok, string label)
	{
		if (!ok)
		{
			throw new InvalidOperationException(label);
		}
		Debug.Log("SAVE ARCHIVE " + label);
	}

	public static IEnumerator Run(GameRoot root)
	{
		string isolated = PlayerPrefs.IsolatedDirectory();
		Check(!string.IsNullOrEmpty(isolated), "isolated test profile");
		string defensePath = SaveSystem.GdfPath(0);
		Check(Path.GetFullPath(defensePath).StartsWith(Path.GetFullPath(isolated), StringComparison.OrdinalIgnoreCase) && File.Exists(defensePath), "defense fixture present");
		byte[] original = File.ReadAllBytes(defensePath);
		var entries=FieldSaveArchive.List();
        Check(entries.Exists(row=>row.Defense!=null && row.Defense.slot==0),"defense slot listed");
        yield break;
    }
}
