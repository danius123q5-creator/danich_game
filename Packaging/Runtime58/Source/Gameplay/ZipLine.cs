using System.Collections.Generic;
using UnityEngine;

public partial class ZipLine : Buildable
{
	public new static readonly List<ZipLine> All = new List<ZipLine>();

	private const float SearchRange = 42f;

	private const float BoardReach = 4.5f;

	private const float BoardVertical = 9.5f;

	public const float RideSpeed = 22f;

	public const int PylonType = 48;

	private Vector3 topPoint;

	private Vector3 botPoint;

	private bool linked;

	private Transform cable;

	private float nextScan;

	private bool manual;

	private bool costSynced;

	private const float MergeRadius = 6f;

	private Vector3 drawnTop;

	private Vector3 drawnBot;

	private const float FarPostRadius = 3f;

	private bool spanPartnerSeen;

	private readonly List<Transform> anchors = new List<Transform>();

	public const float JointRange = 3f;

	public const float SnapRange = 2f;

	public const float PowerSnapRange = 2f;

	private const float PowerStandoff = 1.6f;

	public static readonly int[] SuperGunTypes = new int[8] { 10, 11, 22, 25, 39, 40, 41, 54 };

	public bool IsPowerLine => Type == 48;

	public bool Linked => linked;

	public Vector3 TopPoint => topPoint;

	public Vector3 BotPoint => botPoint;

	public bool Manual => manual;

	private float MyAnchorY => AnchorHeight(Type);

	public float SpanLength => Vector3.Distance(topPoint, botPoint);

	public void AddConnection(ZipLine other) {
        if(other && other!=this) StoreSpan(transform.position+Vector3.up*AnchorHeight(Type),other.transform.position+Vector3.up*AnchorHeight(Type));
    }
    private void StoreSpan(Vector3 a,Vector3 b) {
        if((a-b).sqrMagnitude<2.25f) return;
        foreach(var line in All) {
            if(!line || line.Type!=Type || !line.linked || (line!=this && line.transform.parent!=transform)) continue;
            if(((line.topPoint-a).sqrMagnitude<.01f && (line.botPoint-b).sqrMagnitude<.01f) ||
                ((line.topPoint-b).sqrMagnitude<.01f && (line.botPoint-a).sqrMagnitude<.01f)) return;
        }
        if(!manual || !linked) {SetSpan(a,b);return;}
        var go=new GameObject("Cable branch"); go.transform.SetParent(transform,false);
        var extra=go.AddComponent<ExtraSpan>(); extra.Type=Type; extra.Team=Team; extra.SetSpan(a,b);
    }
    public void SaveConnections(List<string> row) {
        foreach(var line in GetComponentsInChildren<ExtraSpan>()) {
            if(!line.Linked)continue; Vector3 a=line.TopPoint,b=line.BotPoint;
            row.Add("wire="+string.Join(":",System.Array.ConvertAll(new[]{a.x,a.y,a.z,b.x,b.y,b.z},v=>v.ToString("R",System.Globalization.CultureInfo.InvariantCulture))));
        }
    }
    public void LoadConnection(string token) {
        var parts=token.Split(':'); if(parts.Length!=6)return; float[] xyz=new float[6];
        for(int i=0;i<6;i++)if(!float.TryParse(parts[i],System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out xyz[i]))return;
        StoreSpan(new Vector3(xyz[0],xyz[1],xyz[2]),new Vector3(xyz[3],xyz[4],xyz[5]));
    }
    public void SetSpan(Vector3 top, Vector3 bot)
	{
		if (bot.y > top.y)
		{
			Vector3 vector = top;
			top = bot;
			bot = vector;
		}
		manual = true;
		topPoint = top;
		botPoint = bot;
		linked = true;
		DrawCable();
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetLines()
	{
		All.Clear();
	}

	protected override void OnEnable()
	{
		if (!(this is ExtraSpan)) base.OnEnable();
		if (!All.Contains(this))
		{
			All.Add(this);
		}
	}

	protected override void OnDisable()
	{
		if (!(this is ExtraSpan)) base.OnDisable();
		All.Remove(this);
		if (cable != null)
		{
			Object.Destroy(cable.gameObject);
		}
		ClearTopAnchor();
	}

	protected override void Awake()
	{
		if(this is ExtraSpan){ Building=false; return; }
		BuildCost = 12;
		MaxLevel = 1;
		BuildTime = 2.5f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		MaxHealth = 260f;
		Health = MaxHealth;
	}

	protected override void Update()
	{
		if(this is ExtraSpan) { if(Time.time >= nextScan) { nextScan=Time.time+1; CheckFarPost(); } return; }
		if (FieldLoad.Active)
		{
			return;
		}
		if (!costSynced && Type != 0)
		{
			costSynced = true;
			if (IsPowerLine)
			{
				BuildCost = 45;
			}
		}
		base.Update();
	}

	protected override void BuildableTick()
	{
		if (nextScan <= 0f)
		{
			nextScan = Time.time + Random.value;
		}
		else if (manual)
		{
			if (cable == null)
			{
				DrawCable();
			}
			if (linked && Time.time >= nextScan)
			{
				nextScan = Time.time + 1f;
				CheckFarPost();
				MergeToElder();
			}
		}
		else if (Time.time >= nextScan)
		{
			nextScan = Time.time + 1f;
			Relink();
			MergeToElder();
		}
	}

	private void MergeToElder()
	{
        foreach(var older in All) {
            if(!older || older is ExtraSpan || older==this || older.Type!=Type || older.Team!=Team || older.NetId>=NetId || older.Building) continue;
            if((older.transform.position-transform.position).sqrMagnitude>=2.25f) continue;
            Vector3 oldAnchor=transform.position+Vector3.up*AnchorHeight(Type);
            Vector3 anchor=older.transform.position+Vector3.up*AnchorHeight(Type);
            foreach(var span in All.ToArray()) {
                if(!span || span.Type!=Type || !span.manual || !span.linked) continue;
                Vector3 a=span.topPoint,b=span.botPoint;
                if((a-oldAnchor).sqrMagnitude<2.25f) a=anchor;
                if((b-oldAnchor).sqrMagnitude<2.25f) b=anchor;
                if(a==span.topPoint && b==span.botPoint && span!=this && span.transform.parent!=transform) continue;
                if(span==this || span.transform.parent==transform) older.StoreSpan(a,b);
                else span.SetSpan(a,b);
            }
            gameObject.SetActive(false); Object.Destroy(gameObject); break;
        }
	}

	private static Vector3 ElderAnchor(Vector3 e, int type)
	{
		ZipLine zipLine = null;
		foreach (ZipLine item in All)
		{
			if (!(item == null) && item.Type == type)
			{
				Vector3 vector = item.transform.position - e;
				vector.y = 0f;
				if (vector.sqrMagnitude <= 0.25f)
				{
					zipLine = item;
					break;
				}
			}
		}
		if (zipLine == null)
		{
			return e;
		}
		ZipLine zipLine2 = zipLine;
		foreach (ZipLine item2 in All)
		{
			if (!(item2 == null) && item2.Type == type && !item2.Building)
			{
				Vector3 vector2 = item2.transform.position - zipLine.transform.position;
				vector2.y = 0f;
				if (vector2.sqrMagnitude <= 36f && item2.NetId < zipLine2.NetId)
				{
					zipLine2 = item2;
				}
			}
		}
		if (zipLine2 == zipLine)
		{
			return e;
		}
		return zipLine2.transform.position + Vector3.up * AnchorHeight(type);
	}

	private void CheckFarPost()
	{
		Vector3 position = base.transform.position;
		Vector3 vector = topPoint - position;
		vector.y = 0f;
		Vector3 vector2 = botPoint - position;
		vector2.y = 0f;
		Vector3 vector3 = ((vector.sqrMagnitude >= vector2.sqrMagnitude) ? topPoint : botPoint);
		foreach (ZipLine item in All)
		{
			if (!(item == null) && !(item == this) && !(item is ExtraSpan) && item.Type==Type)
			{
				Vector3 vector4 = item.transform.position - vector3;
				vector4.y = 0f;
				if (vector4.sqrMagnitude <= 9f)
				{
					spanPartnerSeen = true;
					return;
				}
			}
		}
		if (spanPartnerSeen)
		{
			linked = false;
			if (cable != null)
			{
				Object.Destroy(cable.gameObject);
				cable = null;
			}
			ClearTopAnchor();
		}
	}

	public static float AnchorHeight(int type)
	{
		if (type != 48)
		{
			return 5.9f;
		}
		return 6.87f;
	}

	public bool PowerSpan(out Vector3 a, out Vector3 b)
	{
		a = topPoint;
		b = botPoint;
		if (IsPowerLine && linked)
		{
			return !Building;
		}
		return false;
	}

	public bool CableEndsNear(Vector3 p, float r)
	{
		if (linked)
		{
			if (!((topPoint - p).sqrMagnitude <= r * r))
			{
				return (botPoint - p).sqrMagnitude <= r * r;
			}
			return true;
		}
		return false;
	}

	private bool IsEndOfManualSpan()
	{
		Vector3 position = base.transform.position;
		foreach (ZipLine item in All)
		{
			if (!(item == null) && !(item == this) && item.manual && item.linked && item.IsPowerLine == IsPowerLine)
			{
				Vector3 vector = item.topPoint - position;
				vector.y = 0f;
				Vector3 vector2 = item.botPoint - position;
				vector2.y = 0f;
				if (vector.sqrMagnitude <= 9f || vector2.sqrMagnitude <= 9f)
				{
					return true;
				}
			}
		}
		return false;
	}

	private void Relink()
	{
		botPoint = base.transform.position + Vector3.up * MyAnchorY;
		Vector3 vector = Vector3.zero;
		bool flag = false;
		float num = (IsPowerLine ? 30f : 42f);
		float num2 = num * num;
		if (IsEndOfManualSpan())
		{
			if (linked || cable != null)
			{
				linked = false;
				if (cable != null)
				{
					Object.Destroy(cable.gameObject);
					cable = null;
				}
				ClearTopAnchor();
			}
			return;
		}
		foreach (ZipLine item in All)
		{
			if (!(item == null) && !(item == this) && !item.Building && !item.IsPuppet && item.IsPowerLine == IsPowerLine)
			{
				Vector3 vector2 = item.transform.position + Vector3.up * item.MyAnchorY;
				Vector3 vector3 = vector2 - base.transform.position;
				vector3.y = 0f;
				float sqrMagnitude = vector3.sqrMagnitude;
				if (!(sqrMagnitude < 1f) && sqrMagnitude < num2)
				{
					num2 = sqrMagnitude;
					vector = vector2;
					flag = true;
				}
			}
		}
		if (IsPowerLine)
		{
			foreach (Buildable item2 in Buildable.All)
			{
				if (!(item2 == null) && !(item2 == this) && !item2.Building && !item2.IsPuppet && IsPowerAnchor(item2.Type))
				{
					Vector3 vector4 = item2.transform.position + Vector3.up * 1.4f;
					Vector3 vector5 = vector4 - base.transform.position;
					vector5.y = 0f;
					float sqrMagnitude2 = vector5.sqrMagnitude;
					if (sqrMagnitude2 < num2)
					{
						num2 = sqrMagnitude2;
						vector = vector4;
						flag = true;
					}
				}
			}
		}
		if (flag)
		{
			if (!IsPowerLine && Mathf.Abs(vector.y - botPoint.y) < 0.5f)
			{
				vector.y = botPoint.y + 0.5f;
			}
		}
		else if (!IsPowerLine)
		{
			foreach (Buildable item3 in Buildable.All)
			{
				if (item3 == null || item3 == this || item3.Building || item3.IsPuppet)
				{
					continue;
				}
				float num3;
				if (item3.Type == 23)
				{
					num3 = 19.7f;
				}
				else
				{
					if (item3.Type != 26)
					{
						continue;
					}
					num3 = 9.7f;
				}
				Vector3 vector6 = item3.transform.position + Vector3.up * (num3 + 0.25f);
				if (!(vector6.y <= botPoint.y + 3f))
				{
					Vector3 vector7 = vector6 - base.transform.position;
					vector7.y = 0f;
					float sqrMagnitude3 = vector7.sqrMagnitude;
					if (sqrMagnitude3 < num2)
					{
						num2 = sqrMagnitude3;
						vector = vector6;
						flag = true;
					}
				}
			}
		}
		bool flag2 = linked;
		Vector3 vector8 = topPoint;
		linked = flag;
		if (flag)
		{
			topPoint = vector;
		}
		if (linked != flag2 || (linked && (vector8 - topPoint).sqrMagnitude > 0.01f))
		{
			DrawCable();
		}
	}

	private void DrawCable()
	{
		if (cable != null)
		{
			Object.Destroy(cable.gameObject);
			cable = null;
		}
		drawnTop = topPoint;
		drawnBot = botPoint;
		if (linked)
		{
			GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
			FieldScene.Changed(obj);
			GameObject gameObject = obj;
			Object.Destroy(gameObject.GetComponent<Collider>());
			if (GameBootstrap.World != null)
			{
				gameObject.transform.SetParent(GameBootstrap.World, worldPositionStays: true);
			}
			Vector3 vector = botPoint - topPoint;
			float magnitude = vector.magnitude;
			gameObject.transform.position = (topPoint + botPoint) * 0.5f;
			if (magnitude > 0.001f)
			{
				gameObject.transform.up = vector.normalized;
			}
			float num = (IsPowerLine ? 0.045f : 0.07f);
			gameObject.transform.localScale = new Vector3(num, Mathf.Max(0.1f, magnitude * 0.5f), num);
			GameBootstrap.SetColor(gameObject, IsPowerLine ? new Color(0.42f, 0.26f, 0.13f) : new Color(0.09f, 0.09f, 0.1f));
			cable = gameObject.transform;
			DrawTopAnchor();
		}
	}

	private void ClearTopAnchor()
	{
		for (int i = 0; i < anchors.Count; i++)
		{
			if (anchors[i] != null)
			{
				Object.Destroy(anchors[i].gameObject);
			}
		}
		anchors.Clear();
	}

	private void DrawTopAnchor()
	{
		ClearTopAnchor();
		if (!(cable == null))
		{
			Vector3 vector = botPoint - topPoint;
			vector.y = 0f;
			MakeAnchor(topPoint, vector);
			if (manual)
			{
				MakeAnchor(botPoint, -vector);
			}
		}
	}

	private void MakeAnchor(Vector3 at, Vector3 along)
	{
		GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
		FieldScene.Changed(obj);
		GameObject gameObject = obj;
		Object.Destroy(gameObject.GetComponent<Collider>());
		if (GameBootstrap.World != null)
		{
			gameObject.transform.SetParent(GameBootstrap.World, worldPositionStays: true);
		}
		gameObject.transform.position = at;
		if (along.sqrMagnitude > 0.001f)
		{
			gameObject.transform.rotation = Quaternion.LookRotation(along.normalized, Vector3.up);
		}
		gameObject.transform.localScale = (IsPowerLine ? new Vector3(0.26f, 0.26f, 0.34f) : new Vector3(0.5f, 0.5f, 0.75f));
		GameBootstrap.SetColor(gameObject, new Color(0.2f, 0.21f, 0.23f));
		anchors.Add(gameObject.transform);
		GameObject obj2 = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
		FieldScene.Changed(obj2);
		GameObject gameObject2 = obj2;
		Object.Destroy(gameObject2.GetComponent<Collider>());
		if (GameBootstrap.World != null)
		{
			gameObject2.transform.SetParent(GameBootstrap.World, worldPositionStays: true);
		}
		gameObject2.transform.position = at;
		Vector3 up = ((along.sqrMagnitude > 0.001f) ? Vector3.Cross(along.normalized, Vector3.up) : Vector3.right);
		gameObject2.transform.up = up;
		gameObject2.transform.localScale = (IsPowerLine ? new Vector3(0.24f, 0.14f, 0.24f) : new Vector3(0.55f, 0.09f, 0.55f));
		GameBootstrap.SetColor(gameObject2, IsPowerLine ? new Color(0.25f, 0.55f, 0.6f) : new Color(0.45f, 0.42f, 0.16f));
		anchors.Add(gameObject2.transform);
	}

	public static List<ZipLine> SegmentsFrom(Vector3 point, ZipLine exclude = null)
	{
		List<ZipLine> list = new List<ZipLine>();
		foreach (ZipLine item in All)
		{
			if (!(item == null) && !(item == exclude) && item.linked && !item.Building && !item.IsPuppet && !item.IsPowerLine && (item.topPoint - point).sqrMagnitude <= 9f)
			{
				list.Add(item);
			}
		}
		return list;
	}

	public static ZipLine FindNext(Vector3 from, Vector3 look, ZipLine exclude)
	{
		FindNextSpan(from, look, exclude, out var link, out var _, out var _);
		return link;
	}

	public static bool FindNextSpan(Vector3 from, Vector3 look, ZipLine exclude, out ZipLine link, out Vector3 a, out Vector3 b)
	{
		link = null;
		a = from;
		b = from;
		float num = -2f;
		float num2 = 9f;
		look.y = 0f;
		if (look.sqrMagnitude > 0.0001f)
		{
			look.Normalize();
		}
		foreach (ZipLine item in All)
		{
			if (item == null || item == exclude || !item.linked || item.Building || item.IsPuppet || item.IsPowerLine)
			{
				continue;
			}
			bool flag = (item.topPoint - from).sqrMagnitude <= num2;
			bool flag2 = (item.botPoint - from).sqrMagnitude <= num2;
			if (!flag && !flag2)
			{
				continue;
			}
			if (flag && flag2)
			{
				flag = (item.topPoint - from).sqrMagnitude <= (item.botPoint - from).sqrMagnitude;
			}
			Vector3 vector = (flag ? item.topPoint : item.botPoint);
			Vector3 vector2 = (flag ? item.botPoint : item.topPoint);
			Vector3 lhs = vector2 - vector;
			lhs.y = 0f;
			if (!(lhs.sqrMagnitude < 0.0001f))
			{
				lhs.Normalize();
				float num3 = ((look.sqrMagnitude > 0.0001f) ? Vector3.Dot(lhs, look) : 1f);
				if (num3 > num)
				{
					num = num3;
					link = item;
					a = vector;
					b = vector2;
				}
			}
		}
		if (num <= -0.25f)
		{
			link = null;
			return false;
		}
		return link != null;
	}

	public static bool IsSuperGun(int type)
	{
		for (int i = 0; i < SuperGunTypes.Length; i++)
		{
			if (SuperGunTypes[i] == type)
			{
				return true;
			}
		}
		return false;
	}

	public static bool IsPowerAnchor(int type)
	{
		if (!PowerGrid.IsGenerator(type) && type != 49)
		{
			return IsSuperGun(type);
		}
		return true;
	}

	public static Vector3 SnapToPowerNode(Vector3 p, out Buildable anchor)
	{
		anchor = null;
		float num = 4f;
		foreach (Buildable item in Buildable.All)
		{
			if (!(item == null) && !item.Building && IsPowerAnchor(item.Type))
			{
				Vector3 vector = item.transform.position - p;
				vector.y = 0f;
				float sqrMagnitude = vector.sqrMagnitude;
				if (sqrMagnitude < num)
				{
					num = sqrMagnitude;
					anchor = item;
				}
			}
		}
		if (anchor == null)
		{
			return p;
		}
		Vector3 position = anchor.transform.position;
		Vector3 vector2 = p - position;
		vector2.y = 0f;
		vector2 = ((vector2.sqrMagnitude > 0.0001f) ? vector2.normalized : Vector3.forward);
		return new Vector3(position.x, p.y, position.z) + vector2 * 1.6f;
	}

	public static Vector3 SnapToJoint(Vector3 p, int spanType)
	{
		float num = 2.25f;
		Vector3 result = p;
		bool flag = spanType == 48;
		foreach (ZipLine item in All)
		{
			if (!(item == null) && item.linked && !item.IsPuppet && item.IsPowerLine == flag)
			{
				float sqrMagnitude = (item.topPoint - p).sqrMagnitude;
				if (sqrMagnitude < num)
				{
					num = sqrMagnitude;
					result = item.topPoint;
				}
				float sqrMagnitude2 = (item.botPoint - p).sqrMagnitude;
				if (sqrMagnitude2 < num)
				{
					num = sqrMagnitude2;
					result = item.botPoint;
				}
			}
		}
		return result;
	}

	public static bool TryBoard(PlayerController p)
	{
		if (p == null)
		{
			return false;
		}
		Vector3 position = p.transform.position;
		Vector3 forward = p.transform.forward;
		forward.y = 0f;
		forward = ((forward.sqrMagnitude > 0.0001f) ? forward.normalized : Vector3.forward);
		ZipLine zipLine = null;
		float num = -2f;
		bool flag = true;
		foreach (ZipLine item in All)
		{
			if (item == null || !item.linked || item.Building || item.IsPuppet || item.IsPowerLine)
			{
				continue;
			}
			Vector3 vector = item.topPoint - position;
			float num2 = Mathf.Abs(vector.y);
			vector.y = 0f;
			if (num2 <= 9.5f && vector.sqrMagnitude <= 20.25f)
			{
				Vector3 vector2 = item.botPoint - item.topPoint;
				vector2.y = 0f;
				if (vector2.sqrMagnitude > 0.0001f)
				{
					float num3 = Vector3.Dot(forward, vector2.normalized);
					if (num3 > num)
					{
						num = num3;
						zipLine = item;
						flag = true;
					}
				}
			}
			Vector3 vector3 = item.botPoint - position;
			float num4 = Mathf.Abs(vector3.y);
			vector3.y = 0f;
			if (!(num4 <= 9.5f) || !(vector3.sqrMagnitude <= 20.25f))
			{
				continue;
			}
			Vector3 vector4 = item.topPoint - item.botPoint;
			vector4.y = 0f;
			if (vector4.sqrMagnitude > 0.0001f)
			{
				float num5 = Vector3.Dot(forward, vector4.normalized);
				if (num5 > num)
				{
					num = num5;
					zipLine = item;
					flag = false;
				}
			}
		}
		if (zipLine == null)
		{
			return false;
		}
		if (!flag)
		{
			p.BoardZip(zipLine.botPoint, zipLine.topPoint, zipLine);
			return true;
		}
		p.BoardZip(zipLine.topPoint, zipLine.botPoint, zipLine);
		return true;
	}
}

public sealed class ExtraSpan : ZipLine {}
