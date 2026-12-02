using System;
using UnityEngine;

namespace EngineerDefense.BaseMode
{
    public static class Emplacements
    {
        public const int PhalanxId = 58;
        public const int CannonId = 59;
        public const int PhalanxMetal = 900, PhalanxOil = 120;
        public const int CannonMetal = 640, CannonOil = 200;

        public static void Register(ref string[] names, ref string[] english, ref int[] costs,
            ref string[] descriptions, ref string[] descriptionsEN, int[][] categories)
        {
            if (names.Length != PhalanxId || english.Length != names.Length || costs.Length != names.Length ||
                descriptions.Length != PhalanxId - 1 || descriptionsEN.Length != descriptions.Length)
                throw new InvalidOperationException("Incompatible base-mode catalogue");
            descriptions = Append(descriptions, "РСЗО выпускает залп из десяти ракет по скоплению зомби. Для стрельбы подключите установку к электросети.");
            descriptionsEN = Append(descriptionsEN, "The MLRS fires a ten-rocket salvo at groups of zombies. Connect it to the power grid to fire.");
            names = Append(names, "Phalanx", "Ствольная артиллерия");
            english = Append(english, "Phalanx", "Tube artillery");
            costs = Append(costs, PhalanxMetal, CannonMetal);
            descriptions = Append(descriptions, "Скорострельная установка ПВО. Перехватывает воздушные цели и прикрывает базу от ближайших зомби.",
                "Полевое орудие на колёсном лафете. Одиночный снаряд наносит урон группе зомби вокруг точки попадания.");
            descriptionsEN = Append(descriptionsEN, "Rapid-fire air defense. Intercepts incoming threats and fires at nearby zombies.",
                "Wheeled field gun. Each shell damages zombies around its point of impact.");
            categories[4] = Append(categories[4], PhalanxId);
            categories[6] = Append(categories[6], CannonId);
        }

        static T[] Append<T>(T[] source, params T[] items)
        {
            int start = source.Length;
            Array.Resize(ref source, start + items.Length);
            Array.Copy(items, 0, source, start, items.Length);
            return source;
        }

        public static string Description(string[] descriptions, int type)
        {
            return (uint)type < descriptions.Length ? descriptions[type] ?? "" : "";
        }

        static Vector2? cataloguePress;

        public static void ReadCataloguePress(Vector2 scroll)
        {
            cataloguePress = null;
            var input = Event.current;
            if (!GUI.enabled || input.type != EventType.MouseDown || input.button != 0) return;
            // Read in HUD coordinates before BeginScrollView clips and translates the event.
            var viewport = new Rect(UI.W * .46f, UI.H * .105f, UI.W * .5f - 24f, UI.H * .78f);
            if (viewport.Contains(input.mousePosition))
                cataloguePress = input.mousePosition - viewport.position + scroll;
        }

        public static bool CatalogueButton(Rect rect, string label, GUIStyle style)
        {
            bool pressed = GUI.enabled && cataloguePress.HasValue && rect.Contains(cataloguePress.Value);
            if (pressed)
            {
                cataloguePress = null;
                Event.current.Use();
            }
            bool activated = EngineerUI.Button(rect, label, style);
            return pressed || activated;
        }

        public static Buildable Create(GameObject root, int type)
        {
            if (type == PhalanxId) return root.AddComponent<Phalanx>();
            return root.AddComponent<FieldGun>();
        }

        public static void Collider(GameObject root, int type)
        {
            var box = root.AddComponent<BoxCollider>();
            box.size = type == PhalanxId ? new Vector3(1.6f, 2.4f, 1.65f) : new Vector3(2.2f, 1.45f, 2.5f);
            box.center = Vector3.up * (box.size.y / 2f);
        }

        public static GameObject Model(int type, int level)
        {
            var root = new GameObject(type == PhalanxId ? "PhalanxModel" : "FieldGunModel");
            var t = root.transform;
            Color steel = new Color(.22f,.26f,.29f), dark = new Color(.09f,.11f,.13f),
                ivory = new Color(.79f,.81f,.75f), olive = new Color(.36f,.42f,.25f);
            if (type == PhalanxId)
            {
                Part(t, PrimitiveType.Cylinder, 0,.16f,0, 1.65f,.16f,1.65f, dark);
                Part(t, PrimitiveType.Cube, 0,.91f,0, 1.05f,1.34f,.93f, steel);
                Part(t, PrimitiveType.Cylinder, 0,1.68f,-.1f, 1.08f,.48f,1.08f, ivory);
                Part(t, PrimitiveType.Sphere, 0,2.13f,-.1f, 1.08f,.77f,1.08f, ivory);
                Part(t, PrimitiveType.Cube, 0,1.15f,.52f, .52f,.54f,.56f, steel);
                for (int i = 0; i < 6; i++)
                {
                    float angle = i * Mathf.PI / 3;
                    Part(t, PrimitiveType.Cylinder, .15f*Mathf.Cos(angle),1.15f+.15f*Mathf.Sin(angle),1.17f,
                        .11f,.57f,.11f, dark, 90);
                }
                Part(t, PrimitiveType.Cylinder, 0,1.15f,1.49f, .42f,.1f,.42f, steel, 90);
            }
            else
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Part(t, PrimitiveType.Cylinder, side*.91f,.52f,.02f, 1.03f,.15f,1.03f, dark, 0, 90);
                    Part(t, PrimitiveType.Cylinder, side*1.04f,.52f,.02f, .52f,.09f,.52f, olive, 0, 90);
                    var leg = Part(t, PrimitiveType.Cube, side*.48f,.27f,-.95f, .21f,.22f,1.95f, olive);
                    leg.transform.localRotation = Quaternion.Euler(-11, -side*18, 0);
                }
                Part(t, PrimitiveType.Cube, 0,.72f,0, 1.47f,.48f,1.12f, olive);
                Part(t, PrimitiveType.Cube, 0,1.15f,.26f, 1.75f,.79f,.13f, olive, -12);
                Part(t, PrimitiveType.Cylinder, 0,1.30f,1.25f, .24f,1.39f,.24f, steel, 80);
                Part(t, PrimitiveType.Cube, 0,1.52f,2.56f, .36f,.35f,.48f, dark, -10);
            }
            return root;
        }

        static GameObject Part(Transform parent, PrimitiveType shape, float x, float y, float z,
            float w, float h, float d, Color color, float pitch = 0, float roll = 0)
        {
            var part = GameObject.CreatePrimitive(shape);
            var col = part.GetComponent<UnityEngine.Collider>();
            col.enabled = false;
            UnityEngine.Object.Destroy(col);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = new Vector3(x,y,z);
            part.transform.localScale = new Vector3(w,h,d);
            part.transform.localEulerAngles = new Vector3(pitch,0,roll);
            GameBootstrap.SetColor(part, color);
            return part;
        }

        public static Zombie Nearest(Vector3 center, float range)
        {
            Zombie target = null;
            float best = range * range;
            foreach (var zombie in Zombie.All)
            {
                if (!zombie) continue;
                float distance = (zombie.transform.position - center).sqrMagnitude;
                if (distance < best) { best = distance; target = zombie; }
            }
            return target;
        }

        public static void Face(Transform mount, Vector3 target)
        {
            var direction = target - mount.position;
            direction.y = 0;
            if (direction.sqrMagnitude > .001f) mount.rotation = Quaternion.LookRotation(direction);
        }
    }

    public sealed class Phalanx : AntiAir
    {
        float nextBurst;
        protected override void Awake()
        {
            base.Awake();
            BuildCost = Emplacements.PhalanxMetal;
        }
        protected override void BuildableTick()
        {
            base.BuildableTick();
            if (Time.time < nextBurst) return;
            nextBurst = Time.time + .22f;
            var target = Emplacements.Nearest(transform.position, 28);
            if (!target) return;
            var point = target.transform.position + Vector3.up * .65f;
            Emplacements.Face(transform, point);
            var muzzle = transform.TransformPoint(new Vector3(0,1.15f,1.76f));
            Effects.Tracer(muzzle, point);
            Effects.TurretShot(muzzle);
            target.TakeDamage(38, "Phalanx");
        }
    }

    public sealed class FieldGun : Buildable
    {
        float nextShot;
        protected override void Awake()
        {
            BuildCost = Emplacements.CannonMetal;
            BuildTime = 3.2f;
            MaxLevel = 1;
            base.Awake();
        }
        protected override void ApplyLevel() { Health = MaxHealth = 600; }
        protected override void BuildableTick()
        {
            if (Time.time < nextShot) return;
            var target = Emplacements.Nearest(transform.position, 95);
            if (!target) { nextShot = Time.time + .3f; return; }
            nextShot = Time.time + 3.1f;
            var impact = target.transform.position + Vector3.up * .45f;
            Emplacements.Face(transform, impact);
            var muzzle = transform.TransformPoint(new Vector3(0,1.52f,2.78f));
            Effects.CannonFire(muzzle);
            Effects.Tracer(muzzle, impact);
            Effects.Explosion(impact);
            for (int i = Zombie.All.Count - 1; i >= 0; i--)
            {
                var zombie = Zombie.All[i];
                if (zombie && (zombie.transform.position - impact).sqrMagnitude <= 25f)
                    zombie.TakeDamage(350, Lang.T("Ствольная артиллерия","Tube artillery"));
            }
        }
    }
}
