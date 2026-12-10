using System;
using System.Collections.Generic;
using EngineerDefense.CivilUtilities;
using UnityEngine;

public partial class PlayerController : MonoBehaviour
{
	private enum Tool
	{
		Gun,
		Build,
		Wrench,
		Shovel,
		Grenade,
		Dynamite
	}

	private struct GunStats
	{
		public string name;

		public string nameEn;

		public float dmg;

		public float rate;

		public int mag;
	}

	public enum DragShape
	{
		Line,
		Rect,
		Circle,
		Random
	}

	private int movementFrame = -1;

	public float MoveSpeed = 7f;

	public float JumpSpeed = 6f;

	public float Gravity = 18f;

	public float MouseSensitivity = 2.2f;

	public float MaxHealth = 300f;

	public float RespawnDelay = 3f;

	public const int CaptureMetalBonus = 677;

	public static int ExtraOilCap = 0;

	public static bool AutoBhop;

	private const int ReserveLoadChunk = 100;

	private const int OilFundChunk = 50;

	public const float OilShare = 0.3f;

	[HideInInspector]
	public float Health;

	[HideInInspector]
	public int Metal = 700;

	[HideInInspector]
	public int Oil = 500;

	[HideInInspector]
	public int Score;

	[HideInInspector]
	public int Deaths;

	[HideInInspector]
	public int SelectedBuild;

	[HideInInspector]
	public bool Disarmed;

	private CharacterController cc;

	public static bool NoClip = false;

	private Camera cam;

	private float pitch;

	private float baseMoveSpeed;

	private float baseJumpSpeed;

	private float vSpeed;

	private float coyote;

	private float jumpBuffer;

	private float deathTime;

	private GameObject preview;

	private GameObject rangeSphere;

	private int previewType = -1;

	private Buildable aimed;

	private bool buildMenuOpen;

	private bool pawnMenuOpen;

	private bool builtSomething;

	private Car vehicle;

	private bool ziplining;

	private Vector3 zipTop;

	private Vector3 zipBot;

	private float zipT;

	private Tool trainWeapon;

	private Tool tool;

	private int gunTier;

	private int ammo;

	private int lastWave = -1;

	private float nextShot;

	private Buildable heldBuild;

	private int buildYawStep;

	private bool topBuild;

	private Vector3 topSavedPos;

	private Vector3 topSavedRot;

	private GameObject viewmodel;

	private GameObject playerBody;

	private Vector3 vmBasePos;

	private float gunRecoil;

	private float gunHeat;

	private GameObject gunMuzzle;

	private static readonly string[] BuildNames = new string[58]
	{
		"ТУРЕЛЬ", "РАЗДАТЧИК", "РАСТЯЖКА", "СТЕНА", "ДВЕРЬ", "МОСТ", "ЛЕСТНИЦА", "ФУГАС", "КОЛЮЧКА", "АВИАУДАР",
		"ТЕСЛА", "АРТИЛЛЕРИЯ", "МОСТ-УГОЛ", "МОСТ-Т", "МОСТ-КРЕСТ", "ЗЕНИТКА", "ДЛ. СТЕНА", "ВЫС. СТЕНА", "МАШИНА", "РПГ",
		"ВЕРТ. ЛЕСТНИЦА", "СТОП-ПУШКА", "ОРБ. СТАНЦИЯ", "СМОТР. БАШНЯ", "ЛЕЗВИЯ", "ФАУ-2", "ПЛАТФОРМА", "ТРУБА НЕФТИ", "ДОЗАТОР НЕФТИ", "НЕФТ. ВЫШКА",
		"КОНВЕЙЕР", "ЧАН РУДЫ", "БУРОВАЯ", "НЕФТ. КАРМАН", "ОГНЕМЁТ", "НЕФТ. ХАБ", "РЗК", "FPV-ДРОН", "БОЛЬШОЙ ФПВ-ДРУН", "ФАУ-1",
		"КВАДРО-ТУРЕЛЬ", "ПЛАЗМА-ТУРЕЛЬ", "ВЫС. ЗАБОР", "СТЕНА+КОЛЮЧКА", "СТЕНА+ТУРЕЛЬ", "РУДА-ХАБ", "ЗИП-ЛАЙН", "ГЕНЕРАТОР", "ОПОРА ЛЭП", "ЭЛЕКТРО-ХАБ",
		"РЕЛЬСЫ", "СТАНЦИЯ", "ФОНАРЬ", "ЗЕН. ПРОЖЕКТОР", "ЛАЗЕР", "НЕФТЕХРАНИЛИЩЕ", "СКЛАД МЕТАЛЛА", "РСЗО"
	};

	private static readonly string[] BuildNamesEN = new string[58]
	{
		"TURRET", "DISPENSER", "TRIPWIRE", "WALL", "DOOR", "BRIDGE", "STAIRS", "LANDMINE", "BARBED WIRE", "AIR STRIKE",
		"TESLA", "ARTILLERY", "BRIDGE-CORNER", "BRIDGE-T", "BRIDGE-CROSS", "AA GUN", "LONG WALL", "TALL WALL", "CAR", "RPG",
		"VERT. LADDER", "FREEZE GUN", "ORB. STATION", "WATCHTOWER", "BLADES", "V-2", "PLATFORM", "OIL PIPE", "OIL DOSER", "OIL DERRICK",
		"CONVEYOR", "ORE VAT", "DRILL", "OIL POCKET", "FLAMETHROWER", "OIL HUB", "SAM", "FPV DRONE", "BIG FPV DRONE", "V-1",
		"QUAD TURRET", "PLASMA TURRET", "TALL FENCE", "WALL+WIRE", "WALL+TURRET", "ORE HUB", "ZIPLINE", "GENERATOR", "POWER POLE", "POWER HUB",
		"RAILS", "STATION", "STREET LAMP", "SEARCHLIGHT", "LASER CANNON", "OIL STORAGE", "METAL STORAGE", "MLRS"
	};

	private static readonly int[] BuildCosts = new int[58]
	{
		90, 100, 60, 25, 40, 35, 30, 8, 10, 250,
		200, 250, 40, 45, 50, 120, 45, 35, 150, 40,
		30, 136, 200, 90, 450, 550, 220, 15, 150, 870,
		15, 200, 820, 200, 220, 180, 250, 20, 200, 350,
		380, 300, 35, 55, 115, 250, 12, 260, 45, 300,
		12, 220, 30, 160, 1400, 180, 180, 420
	};

	private static readonly string[] BuildDescriptions = new string[57]
	{
		"Авто-турель: сама стреляет по зомби в радиусе. С ур.2 пускает ракеты по площади. Улучшай (E) — дальше/больше урона.", "Раздатчик: лечит и выдаёт металл стоящим рядом. С уровнем — радиус и отдача больше. При подключении к нефтяной сети выдаёт нефть.", "Растяжка: срабатывает на провод, взрыв по площади. 2 заряда. Зомби её не атакуют.", "Стена: блокирует зомби. Чини ключом или строителем. Улучшай для прочности.", "Дверь: закрыта — стена, нажми E чтобы открыть/закрыть проход. Прочнее с уровнем.", "Мост: настил, по которому ходят. Перекрывай реку и ямы.", "Лестница/пандус: заехать или забраться наверх.", "Фугас-лепёшка: лежит на земле, наступил зомби — взрыв. Зомби его не атакуют.", "Колючая проволока: сильно замедляет зомби, идущих сквозь неё.", "Авиаудар (супероружие): работает на НЕФТИ — залей нефть с НПЗ вручную (E) (трубой НЕ заправляется), затем вызывает удары по толпе на всю карту. КОМПЬЮТЕР НАВЕДЕНИЯ: посмотри на землю и нажми G — авиаудар будет бить по указанному сектору. Металл не нужен.",
		"Катушка Тесла (супероружие): работает на ЭЛЕКТРИЧЕСТВЕ — подведи питание от ЭЛЕКТРОГЕНЕРАТОРА (опоры ЛЭП или электро-хаб). Бьёт молнией по ближним зомби, разряды тратят металл. Нефть НЕ нужна.", "Артиллерия (супероружие): работает на НЕФТИ — залей нефть с НПЗ (E) ИЛИ подведи к ней ТРУБУ НЕФТИ — заправит сама. Фугасы по площади на всю карту, наводится на цель.", "Угловой мост (Г): поворот настила.", "Т-мост: развилка настила.", "Крест-мост: перекрёсток настила.", "Зенитка (ПВО): сбивает гранаты и птиц-десантников, 50% за каждую зенитку. Несколько ПВО — выше шанс.", "Длинная стена: шире обычной, перекрывает больше за раз.", "Высокая стена: выше — зомби не перелезут и не достанут сверху.", "Машина: подойди и нажми E чтобы сесть, рули WASD, F — выйти. Зомби её не трогают.", "РПГ: дешёвая ракетная турель. Сама бьёт ракетами по площади — хороша против толпы, но хрупкая и медленно перезаряжается.",
		"Вертикальная лестница: встань вплотную и лезь вверх/вниз на W/S. Заберись на стены и мосты. Пробел — спрыгнуть.", "Стоп-пушка: раз в ~16с пускает волну, замораживающую ВСЕХ зомби на карте на 10 секунд. Дёшево, без расхода металла.", "Орбитальная станция: блок управления, работает на НЕФТИ — залей нефть с НПЗ (E) ИЛИ подведи к ней ТРУБУ НЕФТИ — заправит сама, металл не нужен. Когда готов — в небе появляется станция и циклит 3 атаки: точные лазеры со взрывом, выжигающий луч (ползёт от зомби к зомби) и тройная призма (3 луча крутятся вокруг базы). Тратит металл из своего бака — заряжай E.", "Смотровая башня (20 м): залезь по лестнице через люк на площадку наверху — отличная точка для стрельбы, зомби туда не достанут.", "Лезвия: крутящийся ротор рубит всех зомби рядом несколько раз в секунду. Работает как турель — сама, без зарядки и расхода металла. Дорогая в постройке.", "ФАУ-2: огромная баллистическая ракета, стоящая ВЕРТИКАЛЬНО на пусковой стойке — мощная «супер»-турель ДАЛЬНЕГО действия, работает САМА, без нефти и металла. Бьёт по толпам (3+ зомби) на дистанции до ~2000 м через всю карту: ракета стартует со стойки, идёт по высокой баллистической дуге, переворачивается и падает на цель, а ЖИРНЫЙ сплеш сносит всех вокруг (10-16). Ракеты не бьют в одного зомби дважды. Дорогая в постройке.", "Платформа: огромная площадка на 4 толстых столбах. Залезь по лестнице наверх — целый этаж под турели и линию обороны, зомби туда не достанут.", "Труба нефти: зажми ЛКМ у захваченного НПЗ и веди к базе — отпустишь, и труба ляжет цепочкой (15 мет./звено). Тянет нефть к дозатору. Зомби её ломают — защищай.", "Дозатор нефти: качает нефть из подключённого НПЗ (через трубы) и сам выдаёт её тебе, когда стоишь рядом. Поставь у базы — нефть течёт без беготни.", "Нефтяная вышка: своя нефтяная скважина (870 мет.) — не нужно захватывать НПЗ. Качает нефть в свой бак; подключи к ней трубу и веди к дозатору.",
		"Конвейер: зажми ЛКМ у захваченной ШАХТЫ и веди к базе — ляжет цепочкой (15 мет./звено). Возит руду к чану. Зомби ломают — защищай.", "Чан для руды: качает руду из ВСЕХ подключённых шахт/буровых (через конвейеры) и сам выдаёт металл тебе рядом. Больше источников на сети — больше металла в секунду.", "Буровая: своя установка добычи металла (820 мет.) — не нужно захватывать шахту. Бурит руду в свой бак; подключи к ней конвейер и веди к чану.", "Нефтяной карман: доп. бак-хранилище — пока стоит, поднимает твой МАКС. запас нефти на +365. Ставь несколько, чтобы копить больше нефти под супер-пушки. Сломают/продашь — прибавка пропадёт.", "Огнемёт: стационарный, поливает коротким конусом огня. ОГРОМНЫЙ урон, но очень малая дальность — жарит всех вблизи, вдали бесполезен. Работает сам, без расхода. Улучшай (E) — урон и радиус.", "Нефтяной хаб: узел-сумматор И раздатчик. Протяни к нему трубы от НЕСКОЛЬКИХ НПЗ/вышек — он качает нефть со ВСЕХ сразу и сам выдаёт её тебе рядом. Чем больше труб подключено — тем БЫСТРЕЕ наливает (нефтяной аналог чана для руды).", "РЗК: дальнобойная зенитно-ракетная установка на 4 тубуса. Даёт ЗАЛП 4 самонаводящихся ракет по птицам-десантникам — каждая гарантированно сбивает (ЗЕНИТКА бьёт лишь с шансом и вблизи). С 24 волны сбивает вражеские бомбардировщики — сбитый самолёт взрывается прямо в воздухе (никаких падений на базу). Улучшай (E) — дальность и скорострельность.", "Дон дрон с дрыном дон, в щещню залетел дон! FPV-дрон (он же друн): дешёвая площадка (20 мет.) — сама запускает друна-камикадзе в ближайшего зомби: взлетает, таранит цель и взрывается сплешем. Работает сам, без нефти и металла — только перезарядка. БЛИЖНИЙ радиус — держит оборону у базы (для дальнобойного бери «Большой ФПВ-друн»). Ставь пачками для роя. Улучшай (E) — быстрее, шире радиус, больше урона. рамзан ахматович одобряет.", "БОЛЬШОЙ ФПВ-ДРУН: тяжёлый барражирующий боеприпас с дельта-крылом (200 мет.) — лейтгейм-мопед для тотального ада. Взлетает с площадки, выходит на крейсер ~12 м над землёй, идёт к ближайшему зомби через полкарты и ПИКИРУЕТ в него мощным фугасом. Дёшев для своей мощи — воткни БАТАРЕЮ из 5-6 рамп на полный карман и ковровый удар по орде обеспечен. Работает сам, без нефти. Бьёт по РАЗНЫМ зомби (резерв целей). Улучшай (E) — дальность до ~2000 м, радиус взрыва до 8 и урон до 620.", "ФАУ-1: самый большой «друн» — крылатая бомба «Фау-1» на ОГРОМНОЙ наклонной рампе (350 мет.). Бомба идёт РОВНЫМ КРЕЙСЕРОМ ~10 м над землёй через полкарты в дальнего зомби и ныряет в него ГИГАНТСКИМ фугасом (радиус до 32, урон до 4200 — выносит толпу целиком). Дальнобойный (до 2000 м) и самый мощный, но дорогой и с долгой перезарядкой. Бьёт по РАЗНЫМ зомби (резерв целей). Работает сам, без нефти. Улучшай (E) — дальность, радиус взрыва и урон растут.",
		"КВАДРО-ТУРЕЛЬ: тяжёлая турель на ЧЕТЫРЕ ствола (380 мет.) — топовая автопушка ближней/средней обороны. Даёт БЫСТРЫЙ ЗАЛП из 4 стволов, распределяя огонь по ЧЕТЫРЁМ разным зомби сразу — рвёт толпу, а не одну цель. Толстая броня (до 640 ХП) и дальность до 40 м. С ур.2 плюсом ЛУПИТ ракетами по площади. Работает сама, без нефти и патронов. Улучшай (E) — урон, скорострельность, дальность и ракеты.", "ПЛАЗМА-ТУРЕЛЬ (ДЛС «Не далёкое будущее»): повстанческий плазма-тех. Стреляет быстрым ПРОБИВАЮЩИМ разрядом — цианный луч прошивает ЦЕЛУЮ ЛИНИЮ врагов до дальности (а не одну цель), поэтому топ против колонн в коридорах. Работает сама, без нефти/патронов. Улучшай (E) — урон, скорострельность, дальность и ширина пробоя.", "ВЫС. ЗАБОР: высокий глухой забор под током. Сплошной — не пройти ни тебе, ни зомби: они упираются и ломают его, а ток бьёт всех, кто стоит вплотную: постоянный урон + замедление, плюс раз в ~1с — усиленный РАЗРЯД. Ставь стенкой поперёк проходов. Работает сам, без нефти. Улучшай (E) — урон тока, разряд, замедление и прочность.", "СТЕНА+КОЛЮЧКА: длинная стена + полоса колючей проволоки в 2 метрах ПЕРЕД ней. Стена держит натиск (HP как у длинной стены), а колючка тормозит и медленно режет зомби ещё на подходе — они увязают перед стеной под твоим огнём. Одна постройка вместо двух, за одну цену. Улучшай (E) — HP стены + урон/замедление колючки.", "СТЕНА+ТУРЕЛЬ: обычная стена со встроенной автотурелью. Стена блокирует и держит удар (толстый HP), а турель сама лупит по ближайшим зомби. Мгновенная укреплённая огневая точка — одна постройка вместо стены и турели по отдельности. Улучшай (E) — HP + урон/скорострельность турели.", "РУДА-ХАБ: узел-сумматор И раздатчик металла. Протяни к нему КОНВЕЙЕРЫ от НЕСКОЛЬКИХ шахт/буровых — он тянет руду со ВСЕХ сразу в один бак и сам выдаёт тебе металл рядом. Чем больше конвейеров подключено — тем БЫСТРЕЕ наливает (металлический аналог нефтяного хаба). Ставь один хаб на кучу шахт вместо чана на каждую.", "ЗИП-ЛАЙН: якорь с тросом (200 мет.). Ставь его на землю рядом со СМОТРОВОЙ БАШНЕЙ или ПЛАТФОРМОЙ — трос автоматически натягивается от вышки к якорю. Забравшись наверх, посмотри на трос и нажми E — съедешь по нему вниз с ветерком, быстро уходя от орды. Дёшево спуститься с высокой точки, не слезая по лестнице.", "ЭЛЕКТРОГЕНЕРАТОР: источник питания для базы. Питает постройки вокруг себя в радиусе 18 метров — им больше не нужно ничего подводить, достаточно стоять в круге. Дальше ток тянется ОПОРАМИ ЛЭП. Пока генератора на карте нет, всё работает как раньше: электричество ничего не отключает, пока ты его не построил.", "ОПОРА ЛЭП: тянет питание дальше от генератора. Сама по себе не даёт ток — её надо поставить в зоне генератора или другой запитанной опоры (до 30 м), и тогда она питает всё вокруг себя в радиусе 12 м. Цепочкой опор ток доводится до дальних турелей, куда генератор не достаёт.", "ЭЛЕКТРО-ХАБ: щиток базы — к нему сходятся ЛЭП. Каждый хаб в сети даёт +30 % к её максимуму (до трёх хабов, +90 %). Питает всё вокруг на 32 м (опора — на 16), так что один хаб в центре базы заменяет лес опор. От хаба идёт провод к каждой опоре и генератору в 55 м. Сводит генераторы в ОДНУ сеть. Своего тока не даёт — он СВЯЗЫВАЕТ: дотягивается до узлов за 55 метров (опора только за 30), и все генераторы, попавшие в одну сеть, СКЛАДЫВАЮТ отдачу. Нужен, когда одного генератора уже не хватает: ставь второй где угодно на базе и связывай их хабом. Если потребление сети превысит суммарную отдачу — сеть гаснет ЦЕЛИКОМ, это перегрузка: добавь генератор или отключи лишнее.",
		"РЕЛЬСЫ: путь для грузовых вагонов. Тянутся ЗАЖАТОЙ ЛКМ, как труба и конвейер; ПКМ во время протяжки ставит колено — так делается поворот. ДОВЕДИ ПУТЬ ДО ШАХТЫ ИЛИ НПЗ — этого хватает, чтобы станция на другом конце начала набирать ресурс, конвейер к ней тянуть не обязательно. Сам путь ничего не перевозит: везёт вагон, которого надо выпустить в меню M.", "СТАНЦИЯ: конец пути. ПОДВЕДИ К НЕЙ КОНВЕЙЕР от шахты (руда) или ТРУБУ от вышки (нефть) — станция берёт ресурс из той же сети, что чан и нефтяной хаб, тянуть вплотную не нужно. Переключается между ПОГРУЗКОЙ и РАЗГРУЗКОЙ (отдаёт ресурс тебе), груз выбирается там же — в меню маршрутов (M), где и выпускается вагон. Вагон возит ПАЧКАМИ по 400: на коротком плече выгоднее конвейер, на длинном — поезд.", "ФОНАРЬ: светит вокруг себя НОЧЬЮ (радиус ~17 м) и сам зажигается на закате. Ест 1 Вт: если на карте есть генератор — подведи ЛЭП, без тока не горит.", "ЗЕНИТНЫЙ ПРОЖЕКТОР: ночью бьёт лучом в небо и шарит по нему, а когда летит самолёт, дрон или птица-десантник — ведёт её лучом, и цель видно издалека. Ест 2 Вт: подведи ЛЭП, если на карте есть генератор.", "ЛАЗЕРНАЯ ПУШКА: огромная установка (не турель!), бьёт на 80 м. Работает ТОЛЬКО от сети ЛЭП — без генератора не стреляет. Увидела зомби — копит энергию 1.6 с (трещат катушки), потом 2.4 с жжёт его зелёным лучом и переводит луч на соседа. Ток: в простое 20 Вт, при наборе энергии 80 Вт, при выстреле 60 Вт — на наборе слабую сеть легко перегрузить, ставь генераторов с запасом.", "НЕФТЕХРАНИЛИЩЕ: огромный бак на 8000 нефти (8 м), трубу подводят к его стенке. Пока в его сети жив НПЗ или вышка, оно КОПИТ нефть и никому не отдаёт — запас на чёрный день. Потеряли НПЗ — хранилище само кормит дозатор, хаб и суперпушки своей сети.", "СКЛАД МЕТАЛЛА: 3000 руды, ставится на конвейер. Пока шахта своя, склад КОПИТ руду и не отдаёт. Потеряли шахту — склад сам кормит чан и руда-хаб своей сети."
	};

	private static readonly string[] BuildDescriptionsEN = new string[57]
	{
		"Auto-turret: fires at zombies within range on its own. From lvl 2 it launches area rockets. Upgrade (E) — more range/damage.", "Dispenser: heals and gives metal to those standing nearby. Higher level — bigger radius and output. Supplies oil when connected to an oil network.", "Tripwire: triggers on the wire, area explosion. 2 charges. Zombies don't attack it.", "Wall: blocks zombies. Repair with the wrench or builder. Upgrade for durability.", "Door: closed it's a wall, press E to open/close the passage. Tougher with each level.", "Bridge: a walkway to cross. Span rivers and pits.", "Stairs/ramp: drive or climb up.", "Landmine: lies on the ground, a zombie steps on it — explosion. Zombies don't attack it.", "Barbed wire: heavily slows zombies walking through it.", "Air strike (super-weapon): runs on OIL — pour in oil from a refinery by hand (E) (NOT fuelled by pipes), then it calls strikes on the crowd across the whole map. TARGETING COMPUTER: look at the ground and press G — the air strike will hit the marked sector. No metal needed.",
		"Tesla coil (super-weapon): runs on ELECTRICITY — power it from a GENERATOR (power poles or a power hub). Zaps nearby zombies with lightning; next to a powered line its shots are paid by the grid, otherwise they spend metal. No oil needed.", "Artillery (super-weapon): runs on OIL — pour in oil from a refinery (E) OR run an OIL PIPE to it — it fuels itself. Area shells across the whole map, aims at a target.", "Corner bridge (L-shape): a turn in the walkway.", "T-bridge: a walkway junction.", "Cross bridge: a walkway crossroads.", "AA gun (air defense): shoots down grenades and paratrooper birds, 50% per AA gun. More AA — higher chance.", "Long wall: wider than a normal one, covers more at once.", "Tall wall: taller — zombies can't climb over or reach across the top.", "Car: walk up and press E to get in, steer with WASD, F to get out. Zombies leave it alone.", "RPG: a cheap rocket turret. Fires area rockets on its own — good against crowds, but fragile and slow to reload.",
		"Vertical ladder: stand up close and climb up/down with W/S. Get onto walls and bridges. Space to hop off.", "Freeze gun: every ~16s it emits a wave that freezes ALL zombies on the map for 10 seconds. Cheap, spends no metal.", "Orbital station: a control block, runs on OIL — pour in oil from a refinery (E) OR run an OIL PIPE to it — it fuels itself, no metal needed. When ready a station appears in the sky and cycles 3 attacks: precise lasers with a blast, a burning beam (creeps from zombie to zombie) and a triple prism (3 beams spin around the base). Spends metal from its tank — recharge with E.", "Watchtower (20 m): climb the ladder through the hatch to the platform up top — a great spot to shoot from, zombies can't reach it.", "Blades: a spinning rotor slices every zombie nearby several times a second. Works like a turret — on its own, no charging or metal cost. Expensive to build.", "V-2: a huge ballistic rocket standing VERTICALLY on a launch stand — a powerful LONG-RANGE 'super' turret that works ON ITS OWN, no oil or metal. Hits crowds (3+ zombies) up to ~2000 m away across the map: the rocket lifts off the stand, flies a high ballistic arc, flips over and drops onto the target, and a FAT splash wipes out everyone around (10-16). Missiles never hit the same zombie twice. Expensive to build.", "Platform: a huge deck on 4 thick pillars. Climb the ladder up top — a whole floor for turrets and a defensive line, zombies can't reach it.", "Oil pipe: hold LMB at a captured refinery and lead it to the base — release and the pipe lays as a chain (15 metal/link). Carries oil to the doser. Zombies break it — protect it.", "Oil doser: pumps oil from a connected refinery (through pipes) and hands it to you when you stand nearby. Place it by the base — oil flows without the running around.", "Oil derrick: your own oil well (870 metal) — no need to capture a refinery. Pumps oil into its tank; connect a pipe to it and lead it to the doser.",
		"Conveyor: hold LMB at a captured MINE and lead it to the base — lays as a chain (15 metal/link). Hauls ore to the vat. Zombies break it — protect it.", "Ore vat: pulls ore from ALL connected mines/drills (through conveyors) and hands metal to you nearby. More sources on the network — more metal per second.", "Drill: your own metal-mining rig (820 metal) — no need to capture a mine. Drills ore into its tank; connect a conveyor to it and lead it to the vat.", "Oil pocket: an extra storage tank — while it stands it raises your MAX oil reserve by +365. Place several to stockpile more oil for super-weapons. If it's destroyed/sold, the bonus is gone.", "Flamethrower: stationary, sprays a short cone of fire. HUGE damage, but very short range — roasts everyone close, useless at a distance. Works on its own, no cost. Upgrade (E) — damage and radius.", "Oil hub: a combiner node AND dispenser. Run pipes to it from SEVERAL refineries/derricks — it pumps oil from ALL of them at once and hands it to you nearby. The more pipes connected — the FASTER it fills (the oil equivalent of the ore vat).", "SAM: a long-range surface-to-air missile launcher with 4 tubes. Fires a SALVO of 4 homing missiles at paratrooper birds — each one is a guaranteed kill (the AA gun only hits by chance and up close). From wave 24 it downs enemy bombers — a downed plane blows up in mid-air (no crashing onto the base). Upgrade (E) — range and fire rate.", "Don drone with a dryn, don! FPV drone (aka 'drun'): a cheap pad (20 metal) — launches a kamikaze drone at the nearest zombie on its own. The drone lifts off, rams the target and detonates in a small blast. Works by itself, no oil or metal — just a reload. SHORT range — holds the line near the base (for long range take the 'Big FPV drone'). Place several for a swarm. Upgrade (E) — faster, wider radius, more damage. ramzan akhmatovich approves.", "BIG FPV DRONE: a heavy delta-wing loitering munition (200 metal) — a late-game piece for total mayhem. Lifts off the pad, climbs to a cruise ~12 m above the ground, flies across half the map to the nearest zombie and DIVES into it with a big blast. Cheap for its power — field a BATTERY of 5-6 pads on a full wallet and carpet-bomb the horde. Works on its own, no oil. Targets DIFFERENT zombies (shared reservation). Upgrade (E) — range up to ~2000 m, blast up to 8 and damage up to 620.", "V-1: the biggest 'drone' — a V-1 flying bomb on a HUGE inclined launch ramp (350 metal). The bomb cruises in LEVEL ~10 m over the ground across half the map into a distant zombie and dives into it with a GIGANTIC blast (radius up to 32, damage up to 4200 — wipes a whole crowd). Long-range (up to 2000 m) and the most powerful, but expensive with a long reload. Targets DIFFERENT zombies (shared reservation). Works on its own, no oil. Upgrade (E) — range, blast radius and damage all grow.",
		"QUAD TURRET: a heavy FOUR-barrel turret (380 metal) — the top close/mid-range auto-cannon. Fires a FAST 4-barrel BURST, splitting fire across FOUR different zombies at once — it shreds a crowd, not just one target. Thick armour (up to 640 HP) and range up to 40 m. From lvl 2 it also LOBS area rockets. Works on its own, no oil or ammo. Upgrade (E) — damage, fire rate, range and rockets.", "PLASMA TURRET (DLC 'Near Future'): captured rebel plasma-tech. Fires a fast PIERCING plasma bolt — a cyan beam rips through a WHOLE LINE of enemies up to range (not just one target), so it's top against columns in corridors. Works on its own, no oil or ammo. Upgrade (E) — damage, fire rate, range and beam width.", "TALL FENCE: a tall solid electrified fence. Nobody walks through it, you or zombies: they stop and break it, while the live panels shock everyone pressed against it: constant damage + slow, plus a stronger ZAP every ~1s. Line it across corridors. Works on its own, no oil. Upgrade (E) — shock damage, zap, slow and durability.", "WALL+WIRE: a long wall plus a strip of barbed wire 2 m in FRONT of it. The wall holds the line (long-wall HP), while the wire slows and slowly shreds zombies on the approach — they bog down in front of the wall under your fire. One build instead of two, for one price. Upgrade (E) — wall HP + wire damage/slow.", "WALL+TURRET: a normal wall with a built-in auto-turret. The wall blocks and tanks hits (thick HP), while the turret auto-fires at nearby zombies. An instant fortified firing point — one build instead of a separate wall and turret. Upgrade (E) — HP + turret damage/fire rate.", "ORE HUB: a combiner node AND metal dispenser. Run CONVEYORS to it from SEVERAL mines/drills — it pulls ore from ALL of them at once into one tank and hands metal to you nearby. The more conveyors connected — the FASTER it fills (the metal equivalent of the oil hub). One hub for many mines instead of a vat per mine.", "ZIPLINE: a cable anchor (200 metal). Place it on the ground next to a WATCHTOWER or PLATFORM — the cable auto-strings from the tower down to the anchor. Once up top, look at the cable and press E — you ride it down fast, escaping the horde in a hurry. A cheap way down from a high perch without climbing back down the ladder.", "GENERATOR: the power source for your base. Powers buildings around it within 18 m — nothing has to be wired to them, standing inside the circle is enough. POWER POLES carry the current further. While no generator exists on the map, everything works as before: electricity switches nothing off until you build it.", "POWER POLE: carries power further from the generator. It gives no current by itself — place it inside a generator's range or next to another powered pole (up to 30 m), and it then powers everything within 12 m of itself. A chain of poles reaches distant turrets the generator can't cover.", "POWER HUB: the base switchboard — power lines converge on it. Each hub in a grid adds +30% to its maximum (up to three hubs, +90%). It powers everything within 32 m (a pole: 16 m), so one hub in the middle of the base replaces a forest of poles. A wire runs from the hub to every pole and generator within 55 m. It merges generators into ONE grid. It supplies no current of its own — it LINKS: it reaches nodes up to 55 m away (a pole only 30 m), and every generator that ends up in the same grid ADDS its output. Use it when one generator is no longer enough: place a second one anywhere on the base and link them with a hub. If the grid's draw exceeds the combined output, the WHOLE grid goes dark — that's an overload: add a generator or switch something off.",
		"RAILS: track for freight wagons. Laid by HOLDING LMB, like pipes and conveyors; RMB while dragging drops a corner, which is how you turn. RUN THE TRACK UP TO A MINE OR REFINERY — that alone lets the station at the other end fill up, no conveyor needed. The track itself hauls nothing: the wagon does, and you send it from menu M.", "STATION: the end of a line. RUN A CONVEYOR to it from a mine (ore) or a PIPE from a derrick (oil) — the station draws from the same network as the vat and the oil hub, so nothing has to sit right next to it. Toggles between LOAD and UNLOAD (hands the resource to you); the cargo type is picked in the same place — the routes menu (M), where you also send out a wagon. A wagon hauls in BATCHES of 400: a conveyor wins on short runs, a train on long ones.", "STREET LAMP: lights up its surroundings AT NIGHT (~17 m) and switches on by itself at dusk. Draws 1 W: if there is a generator on the map, run a power line to it.", "SEARCHLIGHT: at night it sweeps the sky with a beam, and when a plane, drone or paratrooper bird flies over it tracks it, so the target is visible from afar. Draws 2 W: run a power line if there is a generator on the map.", "LASER CANNON: a huge installation (not a turret!), reaches 80 m. Runs ONLY on the power grid - no generator, no shots. When it sees a zombie it charges for 1.6 s (the coils crackle), then burns it with a green beam for 2.4 s and swings the beam to the next one. Power: 20 W idle, 80 W while charging, 60 W while firing - charging easily overloads a weak grid, so build generators with headroom.", "OIL STORAGE: a huge 8000-oil tank (8 m across); run a pipe to its wall. While a refinery or derrick on its network is alive it STORES oil and gives none away - a rainy-day reserve. Lose the refinery and the tank feeds the doser, hub and super-weapons on its network.", "METAL STORAGE: 3000 ore, placed on a conveyor. While your mine is held it STORES ore and gives none away. Lose the mine and it feeds the vat and ore hub on its network."
	};

	private static readonly string[] BuildCategories = new string[7] { "СТРОЙКА", "ДОБЫЧА", "ЛОГИСТИКА", "ТУРЕЛИ", "ПВО", "ЛОВУШКИ", "ТЯЖЁЛОЕ" };

	private static readonly string[] BuildCategoriesEN = new string[7] { "CONSTRUCTION", "EXTRACTION", "LOGISTICS", "TURRETS", "AIR DEFENSE", "TRAPS", "HEAVY" };

	private static readonly int[][] BuildCategoryItems = DefenseCivilCatalog.HideRailTiles(new int[7][]
	{
		new int[12]
		{
			3, 16, 17, 4, 6, 20, 23, 26, 5, 43,
			44, 52
		},
		new int[2] { 29, 32 },
		new int[12]
		{
			27, 28, 30, 31, 55, 56, 50, 51, 46, 47,
			48, 49
		},
		new int[9] { 0, 40, 41, 19, 37, 24, 34, 10, 21 },
		new int[3] { 15, 36, 53 },
		new int[4] { 2, 7, 8, 42 },
		new int[9] { 25, 39, 38, 57, 9, 11, 22, 18, 54 }
	});

	private static readonly GunStats[] Guns = new GunStats[6]
	{
		new GunStats
		{
			name = "ПИСТОЛЕТ",
			nameEn = "PISTOL",
			dmg = 22f,
			rate = 0.26f,
			mag = 12
		},
		new GunStats
		{
			name = "ПП",
			nameEn = "SMG",
			dmg = 16f,
			rate = 0.06f,
			mag = 30
		},
		new GunStats
		{
			name = "ВИНТОВКА",
			nameEn = "RIFLE",
			dmg = 34f,
			rate = 0.1f,
			mag = 25
		},
		new GunStats
		{
			name = "КАРАБИН",
			nameEn = "CARBINE",
			dmg = 46f,
			rate = 0.08f,
			mag = 30
		},
		new GunStats
		{
			name = "ПУЛЕМЁТ",
			nameEn = "MACHINE GUN",
			dmg = 30f,
			rate = 0.05f,
			mag = 60
		},
		new GunStats
		{
			name = "РЕЛЬСОТРОН",
			nameEn = "RAILGUN",
			dmg = 120f,
			rate = 0.38f,
			mag = 10
		}
	};

	private static readonly bool IsWebGL = Application.platform == RuntimePlatform.WebGLPlayer;

	private const float WebMouseScale = 0.18f;

	private const float Friction = 6f;

	private const float GroundAccel = 12f;

	private const float AirAccel = 14f;

	private const float AirCap = 1.4f;

	private const float MaxHVel = 100f;

	private Vector3 hVel;

	private static readonly RaycastHit[] _rayHits = new RaycastHit[32];

	private const float BuildReachDefault = 30f;

	private const int ZipLineType = 46;

	private (Vector3 top, Vector3 bot)? netZipSpan;

	public bool layingDrag;

	private Vector3 dragStart;

	private int dragSegs;

	private int dragTotalCost;

	public const float DragSegment = 3f;

	private const float HoldToDrag = 0.5f;

	public bool lmbArmed;

	private float lmbHeld;

	private static readonly HashSet<int> DragTypes = new HashSet<int>
	{
		3, 16, 17, 4, 6, 20, 23, 26, 5, 29,
		32, 0, 19, 2, 7, 8, 15, 36, 24, 25,
		34, 37, 38, 27, 30
	};

	private const float SnapRange = 10f;

	public static DragShape DragMode = DragShape.Line;

	private const int ZipType = 46;

	private const int PylonType = 48;

	private const int RailType = 50;

	private const float ZipMinSpan = 6f;

	private const float ZipCableLift = 0f;

	private const float ZipSpoolY = 5.9f;

	private const float ZipMinDrop = 2.5f;

	private const float PoleMinGap = 6f;

	private readonly Dictionary<long, List<Vector3>> zanyato = new Dictionary<long, List<Vector3>>();

	private float zanyatoShag = 2.6f;

	private string toast = "";

	private float toastUntil;

	public static readonly List<PlayerController> All = new List<PlayerController>();

	public static PlayerController Me;

	private ZipLine zipCurrent;

	public readonly List<GameObject> dragGhosts = new List<GameObject>();

	private int dragGhostType = -1;

	private GameObject zipCableGhost;

	private readonly List<Vector3> zipChainPoints = new List<Vector3>();

	private readonly List<GameObject> zipChainGhosts = new List<GameObject>();

	public static bool GodMode;

	private static GUIStyle _lbl;

	private static GUIStyle _ctr;

	private static GUIStyle _sm;

	private static GUIStyle _tool16;

	private static GUIStyle _line24;

	private static GUIStyle _big52;

	private static GUIStyle _lblRight;

	private static int _dragId = -1;

	private static Vector2 _dragGrab;

	private static GUIStyle _ammoStyle;

	private static GUIStyle _refStyle;

	public static bool ShowMinimap = true;

	private static Texture2D _dot;

	public static bool ShowFps = true;

	private float _fpsSmooth = 60f;

	private Vector2 buildMenuScroll;

	public static int MetalMax
	{
		get { return ResourceLimit(600); }
	}

	public static int OilMax
	{
		get { return ResourceLimit(500 + ExtraOilCap); }
	}

	public int Petrol;
    public static int ResourceLimit(int initial)
    {
        int wave=GameManager.Instance ? GameManager.Instance.WaveNumber : 1;
        return LimitAtWave(initial,wave);
    }
    public static int LimitAtWave(int initial,int wave)
    {
        return (int)System.Math.Min(int.MaxValue,System.Math.Round(initial * System.Math.Pow(1.05,System.Math.Max(0,wave-2)),System.MidpointRounding.AwayFromZero));
    }
    public bool IsDead => Health <= 0f;

	public static bool BuildMenuOpen
	{
		get
		{
			if (Me != null)
			{
				return Me.buildMenuOpen;
			}
			return false;
		}
	}

	internal bool TrainDynamiteEquipped => tool == Tool.Dynamite;

	public static bool NetClient
	{
		get
		{
			if (LanManager.Instance != null && LanManager.Instance.Active)
			{
				return !LanManager.Instance.IsHost;
			}
			return false;
		}
	}

	public static string DragModeName => DragMode switch
	{
		DragShape.Rect => Lang.T("квадрат", "rectangle"), 
		DragShape.Circle => Lang.T("круг", "circle"), 
		DragShape.Random => Lang.T("рандом по радиусу", "random in radius"), 
		_ => Lang.T("линия", "line"), 
	};

	private static GUIStyle Lbl
	{
		get
		{
			object obj = _lbl;
			if (obj == null)
			{
				obj = new GUIStyle(GUI.skin.label)
				{
					fontSize = 24,
					fontStyle = FontStyle.Bold
				};
				_lbl = (GUIStyle)obj;
			}
			return (GUIStyle)obj;
		}
	}

	private static GUIStyle LblRight
	{
		get
		{
			object obj = _lblRight;
			if (obj == null)
			{
				obj = new GUIStyle(GUI.skin.label)
				{
					fontSize = 24,
					fontStyle = FontStyle.Bold,
					alignment = TextAnchor.MiddleRight
				};
				_lblRight = (GUIStyle)obj;
			}
			return (GUIStyle)obj;
		}
	}

	private static GUIStyle Ctr
	{
		get
		{
			object obj = _ctr;
			if (obj == null)
			{
				obj = new GUIStyle(GUI.skin.label)
				{
					fontSize = 30,
					fontStyle = FontStyle.Bold,
					alignment = TextAnchor.MiddleCenter
				};
				_ctr = (GUIStyle)obj;
			}
			return (GUIStyle)obj;
		}
	}

	private static GUIStyle Sm
	{
		get
		{
			object obj = _sm;
			if (obj == null)
			{
				obj = new GUIStyle(GUI.skin.label)
				{
					fontSize = 19,
					fontStyle = FontStyle.Bold,
					alignment = TextAnchor.MiddleCenter
				};
				_sm = (GUIStyle)obj;
			}
			return (GUIStyle)obj;
		}
	}

	private static GUIStyle Tool16
	{
		get
		{
			object obj = _tool16;
			if (obj == null)
			{
				obj = new GUIStyle(GUI.skin.label)
				{
					fontSize = 16,
					fontStyle = FontStyle.Bold,
					alignment = TextAnchor.MiddleCenter
				};
				_tool16 = (GUIStyle)obj;
			}
			return (GUIStyle)obj;
		}
	}

	private static GUIStyle Line24
	{
		get
		{
			object obj = _line24;
			if (obj == null)
			{
				obj = new GUIStyle(GUI.skin.label)
				{
					fontSize = 24,
					fontStyle = FontStyle.Bold,
					alignment = TextAnchor.MiddleCenter
				};
				_line24 = (GUIStyle)obj;
			}
			return (GUIStyle)obj;
		}
	}

	private static GUIStyle Big52
	{
		get
		{
			object obj = _big52;
			if (obj == null)
			{
				obj = new GUIStyle(GUI.skin.label)
				{
					fontSize = 52,
					fontStyle = FontStyle.Bold,
					alignment = TextAnchor.MiddleCenter
				};
				_big52 = (GUIStyle)obj;
			}
			return (GUIStyle)obj;
		}
	}

	private void MoveOnFoot(Vector3 step)
	{
		movementFrame = Time.frameCount;
		cc.Move(step);
	}

	internal bool HasTrainSupport(Transform consist, bool previousSupport)
	{
		if (cc == null || !cc.enabled || !base.enabled || IsDead)
		{
			return false;
		}
		float num = cc.radius * 0.65f;
		Vector3 origin = base.transform.TransformPoint(cc.center) - Vector3.up * (cc.height * 0.5f) + Vector3.up * (num + 0.2f);
		float num2 = (previousSupport ? 3.2f : 0.47f);
		Collider collider = null;
		int num3 = Physics.SphereCastNonAlloc(origin, num, Vector3.down, _rayHits, num2, -5, QueryTriggerInteraction.Ignore);
		for (int i = 0; i < num3; i++)
		{
			RaycastHit raycastHit = _rayHits[i];
			if (!(raycastHit.collider == cc) && !(raycastHit.normal.y < 0.55f) && !(raycastHit.distance >= num2))
			{
				num2 = raycastHit.distance;
				collider = raycastHit.collider;
			}
		}
		if (collider != null)
		{
			return collider.transform.IsChildOf(consist);
		}
		return false;
	}

	internal bool TryEnterTrainCab(Transform cab, Vector3 localPosition)
	{
		if (cc == null || !cc.enabled || !base.enabled || IsDead)
		{
			return false;
		}
		Vector3 vector = cab.TransformPoint(localPosition);
		Vector3 vector2 = vector + Vector3.up * cc.center.y;
		float num = Mathf.Max(0f, cc.height * 0.5f - cc.radius);
		if (Physics.CheckCapsule(vector2 - Vector3.up * num, vector2 + Vector3.up * num, cc.radius * 0.98f, -5, QueryTriggerInteraction.Ignore))
		{
			return false;
		}
		cc.enabled = false;
		base.transform.SetPositionAndRotation(vector, Quaternion.LookRotation(Vector3.ProjectOnPlane(cab.forward, Vector3.up)));
		hVel = Vector3.zero;
		vSpeed = 0f;
		coyote = (jumpBuffer = 0f);
		pitch = 0f;
		if (cam != null)
		{
			cam.transform.localRotation = Quaternion.identity;
		}
		cc.enabled = true;
		return true;
	}

	private void LateUpdate()
	{
		if (!FieldLoad.Active)
		{
			DeathTrain active = DeathTrain.Active;
			if (!(active == null) && active.RiderOnBoard && !(active.Player != this) && GameRoot.IsPlaying && !active.Ending && !active.Won && movementFrame != Time.frameCount && !(cc == null) && cc.enabled)
			{
				cc.Move(Vector3.down * Mathf.Max(0.01f, Time.deltaTime));
			}
		}
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics()
	{
		ExtraOilCap = 0;
		GodMode = false;
		AutoBhop = PlayerPrefs.GetInt("bhop_auto") == 1;
	}

	private static int BCost(int i)
	{
        if (i == FieldGameplay.WindTurbineId) return WindTurbine.MetalCost;
		if (i == 58)
		{
			return 900;
		}
		return GameRoot.Hardcore ? Mathf.RoundToInt((float)BuildCosts[i] * 1.5f) : BuildCosts[i];
	}

	private static int OilFor(int metalCost)
	{
		if (metalCost > 0)
		{
			return Mathf.Max(1, Mathf.RoundToInt((float)metalCost * 0.3f));
		}
		return 0;
	}

	private static int BOil(int i)
	{
        if (i == FieldGameplay.WindTurbineId) return FieldGameplay.WindOil;
		if (i == 58)
		{
			return 210;
		}
		return OilFor(BCost(i));
	}

	private static bool IsPlayerBuildable(int type)
	{
		return type >= 0 && type < BuildCosts.Length && type != 1 && type != 50 && type != 51;
	}

	private static string BName(int i)
	{
		if (!Lang.EN)
		{
			return BuildNames[i];
		}
		return BuildNamesEN[i];
	}

	public static Vector2Int BuildPrice(int type)
	{
		if (type < 0 || type >= BuildCosts.Length)
		{
			return Vector2Int.zero;
		}
		return new Vector2Int(BCost(type), BOil(type));
	}

	public static string BuildName(int i)
	{
		if (i < 0 || i >= BuildNames.Length)
		{
			return "?";
		}
		return BName(i);
	}

	private static string BDesc(int i)
	{
		if (!Lang.EN)
		{
			return BuildDescriptions[i];
		}
		return BuildDescriptionsEN[i];
	}

	private static string BCat(int i)
	{
		if (!Lang.EN)
		{
			return BuildCategories[i];
		}
		return BuildCategoriesEN[i];
	}

	private void Awake()
	{
		Me = this;
		if (!All.Contains(this))
		{
			All.Add(this);
		}
		MaxHealth *= ModRuntime.PlayerHpMult;
		MoveSpeed *= ModRuntime.PlayerSpeedMult;
		baseMoveSpeed = MoveSpeed;
		baseJumpSpeed = JumpSpeed;
		Health = MaxHealth;
		Metal = Mathf.Min(Metal, MetalMax);
		ammo = Guns[0].mag;
		cc = base.gameObject.AddComponent<CharacterController>();
		cc.height = 1.8f;
		cc.radius = 0.4f;
		cc.center = Vector3.zero;
		GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
		FieldScene.Changed(obj);
		playerBody = obj;
		playerBody.transform.SetParent(base.transform, worldPositionStays: false);
		playerBody.transform.localScale = new Vector3(0.8f, 0.9f, 0.8f);
		UnityEngine.Object.Destroy(playerBody.GetComponent<Collider>());
		GameBootstrap.SetColor(playerBody, (DeathTrain.Active != null) ? new Color(0.23f, 0.26f, 0.19f) : new Color(0.3f, 0.5f, 0.9f));
		GameObject gameObject = new GameObject("PlayerCamera");
		gameObject.tag = "MainCamera";
		gameObject.transform.SetParent(base.transform, worldPositionStays: false);
		gameObject.transform.localPosition = new Vector3(0f, 0.7f, 0f);
		cam = gameObject.AddComponent<Camera>();
		gameObject.AddComponent<AudioListener>();
		if (GameBootstrap.Night)
		{
			cam.clearFlags = CameraClearFlags.Color;
			cam.backgroundColor = new Color(0.03f, 0.04f, 0.08f);
		}
		VisualFx.EnablePostFx(cam);
		if (GetComponent<FreeCam>() == null)
		{
			base.gameObject.AddComponent<FreeCam>();
		}
		BuildViewmodel();
		Cursor.lockState = CursorLockMode.Locked;
		Cursor.visible = false;
	}

	private void Update()
	{
		if (!FieldLoad.Active)
		{
			long t = HitchProbe.T();
			UpdateBody();
			HitchProbe.Add("игрок", t);
		}
	}

	private void UpdateBody()
	{
		if (!GameRoot.IsPlaying)
		{
			return;
		}
		if (TravelerMode.Active != null && TravelerMode.Active.Player == this)
		{
			if (viewmodel != null)
			{
				viewmodel.SetActive(value: false);
			}
			if (!IsDead && !TravelerMode.Active.Won)
			{
				Look();
				Move();
				TravelerMode.Active.HandlePlayer(cam);
			}
		}
		else
		{
			if ((EngineerUIReview.FreezePlayer && OnlineProtocol.Argument("-ui-test") != null) || (DeathTrain.Active != null && (DeathTrain.Active.InventoryOpen || DeathTrain.Active.Ending || DeathTrain.Active.Won)))
			{
				return;
			}
			if (Input.GetKeyDown(KeyCode.L))
			{
				QuestSystem.LogOpen = !QuestSystem.LogOpen;
			}
			if (QuestSystem.PendingMetal > 0)
			{
				int pendingMetal = QuestSystem.PendingMetal;
				QuestSystem.PendingMetal = 0;
				AddMetal(pendingMetal);
			}
			if (QuestSystem.PendingOil > 0)
			{
				int pendingOil = QuestSystem.PendingOil;
				QuestSystem.PendingOil = 0;
				AddOil(pendingOil);
			}
			if (QuestSystem.Notices.Count > 0)
			{
				Toast(QuestSystem.Notices.Dequeue());
			}
			if (GameRoot.Sandbox)
			{
				Metal = 999999;
				Oil = 999999;
			}
			if (GameRoot.ModTest)
			{
				HandleModTest();
			}
			SyncGunToWave();
			if (GameRoot.BaseLost)
			{
				if (ziplining)
				{
					DismountZip();
				}
				if (vehicle != null)
				{
					ExitVehicle();
				}
				if (preview != null)
				{
					preview.SetActive(value: false);
				}
				SetAimed(null);
				Cursor.lockState = CursorLockMode.None;
				Cursor.visible = true;
				return;
			}
			if (IsDead)
			{
				if (ziplining)
				{
					DismountZip();
				}
				if (vehicle != null)
				{
					ExitVehicle();
				}
				if (preview != null)
				{
					preview.SetActive(value: false);
				}
				SetAimed(null);
				Cursor.lockState = CursorLockMode.None;
				Cursor.visible = true;
				return;
			}
			if (vehicle != null)
			{
				DriveVehicle();
				return;
			}
			if (ziplining)
			{
				RideZip();
				return;
			}
			bool flag = DeathTrain.Active == null && SharedGameInput.ConstructionHeld;
			if (flag != buildMenuOpen)
			{
				buildMenuOpen = flag;
				Cursor.lockState = ((!buildMenuOpen && !topBuild) ? CursorLockMode.Locked : CursorLockMode.None);
				Cursor.visible = buildMenuOpen || topBuild;
				if (buildMenuOpen)
				{
					layingDrag = false;
				}
			}
			if (buildMenuOpen)
			{
				if (preview != null)
				{
					preview.SetActive(value: false);
				}
				if (rangeSphere != null)
				{
					rangeSphere.SetActive(value: false);
				}
				SetAimed(null);
				return;
			}
			if (DeathTrain.Active == null && Input.GetKeyDown(KeyCode.P) && !GameRoot.IsPvp)
			{
				pawnMenuOpen = !pawnMenuOpen;
				Cursor.lockState = ((!pawnMenuOpen) ? CursorLockMode.Locked : CursorLockMode.None);
				Cursor.visible = pawnMenuOpen;
			}
			if (pawnMenuOpen)
			{
				if (Input.GetKeyDown(KeyCode.Escape))
				{
					pawnMenuOpen = false;
					Cursor.lockState = CursorLockMode.Locked;
					Cursor.visible = false;
				}
				if (preview != null)
				{
					preview.SetActive(value: false);
				}
				if (rangeSphere != null)
				{
					rangeSphere.SetActive(value: false);
				}
				SetAimed(null);
				return;
			}
			if (PlayerUpgrades.MenuOpen)
			{
				if (preview != null)
				{
					preview.SetActive(value: false);
				}
				if (rangeSphere != null)
				{
					rangeSphere.SetActive(value: false);
				}
				SetAimed(null);
				return;
			}
			if (topBuild && (tool != Tool.Build || IsDead || Disarmed))
			{
				SetTopBuild(on: false);
			}
			if (Input.GetKeyDown(KeyCode.T) && (tool == Tool.Build || topBuild))
			{
				SetTopBuild(!topBuild);
			}
			else if (topBuild && Input.GetKeyDown(KeyCode.Escape))
			{
				SetTopBuild(on: false);
			}
			DeathTrain active = DeathTrain.Active;
			if (active != null && active.ManningCannon)
			{
				Look();
				active.UpdateManualCannon(cam);
				return;
			}
			if (topBuild)
			{
				TopBuildPan();
			}
			else
			{
				Look();
				Move();
			}
			if (active != null)
			{
				if (FieldConstructionInput.OwnsInput(active))
				{
					if (tool != Tool.Build)
					{
						SetTool(Tool.Build);
					}
					active.HandleConstructionInput(cam);
				}
				else if (!active.ExternalView)
				{
					if (active.HandleDismantleInput(cam))
					{
						AnimateViewmodel();
						return;
					}
					float weaponWheel = SharedGameInput.WeaponWheel;
					if (Input.GetKeyDown(KeyCode.Alpha1))
					{
						trainWeapon = Tool.Gun;
					}
					else if (Input.GetKeyDown(KeyCode.Alpha2))
					{
						trainWeapon = Tool.Dynamite;
					}
					else if (Mathf.Abs(weaponWheel) > 0.001f)
					{
						trainWeapon = ((trainWeapon == Tool.Gun) ? Tool.Dynamite : Tool.Gun);
					}
					if (tool != trainWeapon)
					{
						SetTool(trainWeapon);
					}
					if (tool == Tool.Dynamite)
					{
						if (Input.GetMouseButtonDown(0))
						{
							ThrowTrainDynamite(active);
						}
					}
					else if (Input.GetMouseButton(0))
					{
						FireGun();
					}
				}
				AnimateViewmodel();
				return;
			}
			if (Disarmed)
			{
				if (viewmodel != null && viewmodel.activeSelf)
				{
					viewmodel.SetActive(value: false);
				}
				SetAimed(null);
				return;
			}
			SetAimed(RaycastNoSelf(BuildReachDefault, out var best, QueryTriggerInteraction.Ignore) ? best.collider.GetComponentInParent<Buildable>() : null);
			if (Input.GetKeyDown(KeyCode.G) && AirStrike.AnyOnline() && RaycastNoSelf(300f, out var best2))
			{
				AirStrike.Designate(best2.point);
				Effects.Burst(best2.point + Vector3.up * 0.2f, new Color(1f, 0.35f, 0.2f), 10);
			}
			float weaponWheel2 = SharedGameInput.WeaponWheel;
			if (weaponWheel2 > 0.001f)
			{
				CycleTool(1);
			}
			else if (weaponWheel2 < -0.001f)
			{
				CycleTool(-1);
			}
			int num = Mathf.Min(BuildNames.Length, 9);
			for (int i = 0; i < num; i++)
			{
				if (Input.GetKeyDown((KeyCode)(49 + i)) && IsPlayerBuildable(i))
				{
					SelectedBuild = i;
					SetTool(Tool.Build);
				}
			}
			if (Input.GetMouseButtonDown(2))
			{
				MoveBuildAction();
			}
			if (heldBuild != null)
			{
				if (Input.GetKeyDown(KeyCode.R))
				{
					heldBuild.transform.Rotate(0f, 90f, 0f);
				}
				FollowHeldBuild();
			}
			else if (tool == Tool.Build && Input.GetKeyDown(KeyCode.R))
			{
				buildYawStep = (buildYawStep + 1) & 3;
			}
			switch (tool)
			{
			case Tool.Gun:
				if (Input.GetMouseButton(0))
				{
					FireGun();
				}
				break;
			case Tool.Build:
				HandleBuildInput();
				if (Input.GetMouseButtonDown(1) && !layingDrag)
				{
					SellBuild();
				}
				if (Input.GetKeyDown(KeyCode.X))
				{
					DeleteByClass();
				}
				break;
			case Tool.Wrench:
				if (Input.GetMouseButton(0))
				{
					Swing();
				}
				break;
			case Tool.Grenade:
				if (Input.GetMouseButtonDown(0))
				{
					ThrowGrenade();
				}
				break;
			case Tool.Shovel:
				if (Input.GetMouseButton(0))
				{
					Dig();
				}
				break;
			}
			if (SharedGameInput.InteractDown)
			{
				Interact();
			}
			AnimateViewmodel();
			UpdatePreview();
		}
	}

	private void RecruitPawn()
	{
		if (!AllyPawn.Unlocked)
		{
			Toast(Lang.T($"Работяги доступны с {30}-й волны", $"Workers unlock at wave {30}"));
			return;
		}
		if (AllyPawn.Count >= AllyPawn.MaxCount)
		{
			Toast(Lang.T("Отряд работяг полон", "Worker squad is full"));
			return;
		}
		int num = AllyPawn.RecruitCost();
		if (Metal < num)
		{
			Toast(Lang.T($"Нужно {num} металла на работягу", $"Need {num} metal for a worker"));
			return;
		}
		AddMetal(-num);
		AllyPawn.Spawn(this);
		QuestSystem.OnHireWorker();
		Toast(Lang.T($"Работяга нанят (−{num} мет.) · всего {AllyPawn.Count}", $"Worker hired (−{num} metal) · {AllyPawn.Count} total"));
	}

	private void UpgradePawnSquad()
	{
		if (!AllyPawn.Unlocked)
		{
			Toast(Lang.T($"Работяги доступны с {30}-й волны", $"Workers unlock at wave {30}"));
			return;
		}
		if (AllyPawn.Tier >= 5)
		{
			Toast(Lang.T("Отряд прокачан до максимума", "Squad fully upgraded"));
			return;
		}
		int num = AllyPawn.UpgradeCost();
		if (Metal < num)
		{
			Toast(Lang.T($"Нужно {num} металла на прокачку отряда", $"Need {num} metal to upgrade the squad"));
			return;
		}
		AddMetal(-num);
		AllyPawn.UpgradeTier();
		Toast(Lang.T($"Отряд работяг качнут до ур.{AllyPawn.Tier} (−{num} мет.)", $"Worker squad upgraded to tier {AllyPawn.Tier} (−{num} metal)"));
	}

	private void SyncGunToWave()
	{
		GameManager instance = GameManager.Instance;
		if (!(instance == null) && instance.WaveNumber != lastWave)
		{
			lastWave = instance.WaveNumber;
			int num = Mathf.Clamp(instance.WaveNumber, 0, Guns.Length - 1);
			if (num > gunTier)
			{
				gunTier = num;
			}
			ammo = Guns[gunTier].mag;
			if (tool == Tool.Gun)
			{
				BuildViewmodel();
			}
		}
	}

	private void SetAimed(Buildable b)
	{
		aimed = b;
		if (b != null)
		{
			b.Hovered = true;
		}
	}

	private void SetTool(Tool t)
	{
		tool = t;
		BuildViewmodel();
	}

	private void CycleTool(int dir)
	{
		Tool[] array = new Tool[4]
		{
			Tool.Gun,
			Tool.Build,
			Tool.Wrench,
			Tool.Grenade
		};
		int num = Array.IndexOf(array, tool);
		if (num < 0)
		{
			num = 0;
		}
		SetTool(array[(num + dir + array.Length) % array.Length]);
	}

	private void Look()
	{
		if (!SharedGameInput.ReviewEnabled)
		{
			float num = MouseSensitivity * (IsWebGL ? 0.18f : 1f);
			float num2 = Input.GetAxis("Mouse X") * num;
			float num3 = Input.GetAxis("Mouse Y") * num;
			if (Input.GetKey(KeyCode.LeftArrow))
			{
				num2 -= 120f * Time.deltaTime;
			}
			if (Input.GetKey(KeyCode.RightArrow))
			{
				num2 += 120f * Time.deltaTime;
			}
			base.transform.Rotate(0f, num2, 0f);
			pitch = Mathf.Clamp(pitch - num3, -85f, 85f);
			cam.transform.localEulerAngles = new Vector3(pitch, 0f, 0f);
		}
	}

	private void Move()
	{
		if (NoClip && !GameRoot.Sandbox)
		{
			NoClip = false;
			cc.enabled = true;
		}
		if (Input.GetKeyDown(KeyCode.V))
		{
			if (!GameRoot.Sandbox)
			{
				Toast(Lang.T("Ноклип только в песочнице", "Noclip is sandbox-only"));
			}
			else
			{
				NoClip = !NoClip;
				cc.enabled = !NoClip;
				Toast(Lang.T(NoClip ? "\ud83d\udef8 Ноклип ВКЛ — полёт сквозь стены (W/S лететь, Space вверх, Ctrl вниз, Shift быстрее)" : "Ноклип выкл", NoClip ? "\ud83d\udef8 Noclip ON — fly through walls (W/S move, Space up, Ctrl down, Shift faster)" : "Noclip OFF"));
			}
		}
		if (NoClip)
		{
			float axisRaw = Input.GetAxisRaw("Horizontal");
			float axisRaw2 = Input.GetAxisRaw("Vertical");
			float num = MoveSpeed * (Input.GetKey(KeyCode.LeftShift) ? 3.5f : 1.6f);
			Vector3 vector = cam.transform.forward * axisRaw2 + cam.transform.right * axisRaw;
			if (Input.GetKey(KeyCode.Space))
			{
				vector += Vector3.up;
			}
			if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C))
			{
				vector += Vector3.down;
			}
			if (vector.sqrMagnitude > 0.0001f)
			{
				base.transform.position += vector.normalized * num * Time.deltaTime;
			}
			vSpeed = 0f;
			return;
		}
		float num2 = SharedGameInput.Horizontal;
		float num3 = SharedGameInput.Vertical;
		if (DeathTrain.Active != null && DeathTrain.Active.Driving)
		{
			num2 = 0f;
			num3 = 0f;
		}
		if (Input.GetKey(KeyCode.LeftArrow))
		{
			num2 += 1f;
		}
		if (Input.GetKey(KeyCode.RightArrow))
		{
			num2 -= 1f;
		}
		num2 = Mathf.Clamp(num2, -1f, 1f);
		if (Input.GetKey(KeyCode.UpArrow))
		{
			num3 = Mathf.Max(num3, 1f);
		}
		if (Input.GetKey(KeyCode.DownArrow))
		{
			num3 = Mathf.Min(num3, -1f);
		}
		bool flag = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C);
		bool flag2 = Input.GetKey(KeyCode.LeftShift) && !flag;
		if (TravelerMode.Active != null && TravelerMode.Active.Player == this)
		{
			flag2 = TravelerMode.Active.Sprint(flag2 && Mathf.Abs(num2) + Mathf.Abs(num3) > 0.01f);
		}
		if (baseMoveSpeed > 0f)
		{
			MoveSpeed = baseMoveSpeed * PlayerUpgrades.SpeedMult;
			JumpSpeed = baseJumpSpeed * PlayerUpgrades.JumpMult;
		}
		float num4 = MoveSpeed * (flag ? 0.5f : (flag2 ? 1.7f : 1f));
		float b = (flag ? 1f : 1.8f);
		cc.height = Mathf.Lerp(cc.height, b, 12f * Time.deltaTime);
		cc.center = new Vector3(0f, cc.height * 0.5f - 0.9f, 0f);
		Vector3 localPosition = cam.transform.localPosition;
		localPosition.y = Mathf.Lerp(localPosition.y, flag ? 0.3f : 0.7f, 12f * Time.deltaTime);
		cam.transform.localPosition = localPosition;
		if (NearClimb() && (num3 > 0.1f || !cc.isGrounded) && !SharedGameInput.JumpDown)
		{
			vSpeed = 0f;
			float num5 = num3 * MoveSpeed * 0.6f;
			Vector3 vector2 = base.transform.right * num2;
			MoveOnFoot((vector2 * MoveSpeed * 0.5f + Vector3.up * num5) * Time.deltaTime);
			return;
		}
		Vector3 vector3 = base.transform.right * num2 + base.transform.forward * num3;
		vector3.y = 0f;
		if (vector3.sqrMagnitude > 0.0001f)
		{
			vector3.Normalize();
		}
		bool isGrounded = cc.isGrounded;
		coyote = (isGrounded ? 0.1f : (coyote - Time.deltaTime));
		if (SharedGameInput.JumpDown)
		{
			jumpBuffer = 0.1f;
		}
		else
		{
			jumpBuffer -= Time.deltaTime;
		}
		if (!AutoBhop)
		{
			bool num6 = jumpBuffer > 0f && coyote > 0f && !flag;
			hVel = vector3 * num4;
			if (num6)
			{
				vSpeed = JumpSpeed;
				jumpBuffer = 0f;
				coyote = 0f;
			}
			else if (isGrounded && vSpeed < 0f)
			{
				vSpeed = -1f;
			}
			vSpeed -= Gravity * Time.deltaTime;
			MoveOnFoot((hVel + Vector3.up * vSpeed) * Time.deltaTime);
			return;
		}
		bool flag3 = (jumpBuffer > 0f || Input.GetKey(KeyCode.Space)) && coyote > 0f && !flag;
		if (isGrounded && !flag3)
		{
			GroundFriction(Time.deltaTime);
			AccelToward(vector3, num4, 12f, Time.deltaTime);
			if (vSpeed < 0f)
			{
				vSpeed = -1f;
			}
		}
		else
		{
			if (flag3)
			{
				vSpeed = JumpSpeed;
				jumpBuffer = 0f;
				coyote = 0f;
			}
			AirAccelToward(vector3, num4, 14f, 1.4f, Time.deltaTime);
		}
		vSpeed -= Gravity * Time.deltaTime;
		if (hVel.magnitude > 100f)
		{
			hVel = hVel.normalized * 100f;
		}
		QuestSystem.OnBhop(hVel.magnitude);
		MoveOnFoot((hVel + Vector3.up * vSpeed) * Time.deltaTime);
	}

	private void GroundFriction(float dt)
	{
		float magnitude = hVel.magnitude;
		if (magnitude < 0.1f)
		{
			hVel = Vector3.zero;
			return;
		}
		float num = ((magnitude < 3f) ? 3f : magnitude);
		hVel *= Mathf.Max(magnitude - num * 6f * dt, 0f) / magnitude;
	}

	private void AccelToward(Vector3 wishdir, float wishspeed, float accel, float dt)
	{
		float num = wishspeed - Vector3.Dot(hVel, wishdir);
		if (!(num <= 0f))
		{
			hVel += wishdir * Mathf.Min(accel * wishspeed * dt, num);
		}
	}

	private void AirAccelToward(Vector3 wishdir, float wishspeed, float accel, float cap, float dt)
	{
		float num = Mathf.Min(wishspeed, cap) - Vector3.Dot(hVel, wishdir);
		if (!(num <= 0f))
		{
			hVel += wishdir * Mathf.Min(accel * wishspeed * dt, num);
		}
	}

	private bool NearClimb()
	{
		Collider[] array = Physics.OverlapBox(base.transform.position + Vector3.up * 0.9f, new Vector3(0.45f, 0.9f, 0.45f), base.transform.rotation, -1, QueryTriggerInteraction.Collide);
		foreach (Collider collider in array)
		{
			if (collider.GetComponent<ClimbZone>() != null)
			{
				Buildable componentInParent = collider.GetComponentInParent<Buildable>();
				if (componentInParent == null || (!componentInParent.Building && !componentInParent.IsPuppet))
				{
					return true;
				}
			}
			Ladder componentInParent2 = collider.GetComponentInParent<Ladder>();
			if (componentInParent2 != null && !componentInParent2.Building && !componentInParent2.IsPuppet)
			{
				return true;
			}
		}
		return false;
	}

	private bool RaycastNoSelf(float dist, out RaycastHit best, QueryTriggerInteraction triggers = QueryTriggerInteraction.UseGlobal)
	{
		Vector3 origin;
		Vector3 direction;
		if (topBuild)
		{
			Ray ray = cam.ScreenPointToRay(Input.mousePosition);
			origin = ray.origin;
			direction = ray.direction;
			if (dist < 120f)
			{
				dist = 120f;
			}
		}
		else
		{
			origin = cam.transform.position;
			direction = cam.transform.forward;
		}
		var hits = _rayHits;
		int num = Physics.RaycastNonAlloc(origin, direction, hits, dist, Physics.DefaultRaycastLayers, triggers);
		if (num == hits.Length) {
			hits = Physics.RaycastAll(origin, direction, dist, Physics.DefaultRaycastLayers, triggers);
			num = hits.Length;
		}
		float num2 = float.MaxValue;
		bool result = false;
		best = default(RaycastHit);
		for (int i = 0; i < num; i++)
		{
			if (!(hits[i].collider.GetComponentInParent<PlayerController>() == this) && hits[i].distance < num2)
			{
				num2 = hits[i].distance;
				best = hits[i];
				result = true;
			}
		}
		return result;
	}

	private void SetTopBuild(bool on)
	{
		if (on != topBuild)
		{
			topBuild = on;
			layingDrag = false;
			if (on)
			{
				topSavedPos = cam.transform.localPosition;
				topSavedRot = cam.transform.localEulerAngles;
				cam.transform.localPosition = new Vector3(0f, 42f, 0f);
				cam.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
				Cursor.lockState = CursorLockMode.None;
				Cursor.visible = true;
				vSpeed = 0f;
				hVel = Vector3.zero;
				Toast(Lang.T("Вид СВЕРХУ: мышью веди трубы/конвейеры, R — поворот, WASD — двигать вид, ПРОБЕЛ — прыжок. T/Esc — выйти", "TOP view: drag pipes/conveyors with the mouse, R to rotate, WASD to pan, SPACE to jump. T/Esc to exit"));
			}
			else
			{
				cam.transform.localPosition = topSavedPos;
				cam.transform.localEulerAngles = topSavedRot;
				Cursor.lockState = CursorLockMode.Locked;
				Cursor.visible = false;
			}
		}
	}

	private void TopBuildPan()
	{
		float axisRaw = Input.GetAxisRaw("Horizontal");
		float axisRaw2 = Input.GetAxisRaw("Vertical");
		Vector3 forward = base.transform.forward;
		forward.y = 0f;
		forward.Normalize();
		Vector3 right = base.transform.right;
		right.y = 0f;
		right.Normalize();
		Vector3 vector = right * axisRaw + forward * axisRaw2;
		if (vector.sqrMagnitude > 1f)
		{
			vector.Normalize();
		}
		bool isGrounded = cc.isGrounded;
		if (isGrounded && vSpeed < 0f)
		{
			vSpeed = -2f;
		}
		if (isGrounded && SharedGameInput.JumpDown)
		{
			vSpeed = JumpSpeed;
		}
		vSpeed -= Gravity * Time.deltaTime;
		Vector3 vector2 = vector * (MoveSpeed * 1.8f) + Vector3.up * vSpeed;
		MoveOnFoot(vector2 * Time.deltaTime);
	}

	internal void SetTrainCannonView(bool aiming)
	{
		if (viewmodel != null)
		{
			viewmodel.SetActive(!aiming);
		}
	}

	private void FireGun()
	{
		GunStats gunStats = Guns[gunTier];
		if (Time.time < nextShot)
		{
			return;
		}
		if (DeathTrain.Active != null && !DeathTrain.Active.ConsumeAmmo(1))
		{
			nextShot = Time.time + 0.3f;
			Toast("Нет патронов 7.62 мм");
			return;
		}
		nextShot = Time.time + gunStats.rate * 0.55f / Mathf.Max(0.1f, PlayerUpgrades.FireRateMult);
		Vector3 position = cam.transform.position;
		Vector3 b = position + cam.transform.forward * 150f;
		RaycastHit best;
		bool flag = RaycastNoSelf(150f, out best);
		if (DeathTrain.Active != null)
		{
			DeathTrain.Active.RecordMoonShot(position, cam.transform.forward, flag ? best.distance : float.PositiveInfinity);
		}
		if (flag)
		{
			b = best.point;
			FieldGeometry.Hit(best);
			Zombie componentInParent = best.collider.GetComponentInParent<Zombie>();
			if (componentInParent != null)
			{
				componentInParent.TakeDamage(gunStats.dmg, Lang.T("ВЫ", "YOU"));
			}
			else
			{
				TrainRaiderVehicle componentInParent2 = best.collider.GetComponentInParent<TrainRaiderVehicle>();
				if (componentInParent2 != null)
				{
					componentInParent2.TakeDamage(gunStats.dmg);
				}
				Buildable componentInParent3 = best.collider.GetComponentInParent<Buildable>();
				if (VoxelWallDamage.Supports(componentInParent3))
				{
					VoxelWallDamage.Hit(componentInParent3, best.point, cam.transform.forward, gunStats.dmg);
				}
				else if (componentInParent3 != null && !NetClient)
				{
					componentInParent3.TakeDamage(gunStats.dmg);
				}
				else
				{
					HitPlayer(best, gunStats.dmg);
				}
			}
			GpuDestructionWorld.Blast(best.point, 0.55f, new Color(0.48f, 0.43f, 0.36f), 96);
		}
		Effects.Tracer(position + cam.transform.forward * 0.8f, b);
		Effects.GunShot(position);
		Effects.MuzzleFlash(cam.transform.TransformPoint(new Vector3(0.32f, -0.26f, 0.95f)));
		gunRecoil = 1f;
		gunHeat = 1f;
	}

	private void AnimateViewmodel()
	{
		if (viewmodel == null || !viewmodel.activeSelf)
		{
			return;
		}
		gunRecoil = Mathf.MoveTowards(gunRecoil, 0f, 6f * Time.deltaTime);
		gunHeat = Mathf.MoveTowards(gunHeat, 0f, 0.5f * Time.deltaTime);
		viewmodel.transform.localPosition = vmBasePos + new Vector3(0f, 0.012f, -0.1f) * gunRecoil;
		viewmodel.transform.localRotation = Quaternion.Euler(-7f * gunRecoil, 0f, 0f);
		if (!(gunMuzzle != null))
		{
			return;
		}
		Renderer component = gunMuzzle.GetComponent<Renderer>();
		if (component != null)
		{
			Material material = component.material;
			material.EnableKeyword("_EMISSION");
			if (material.HasProperty("_EmissionColor"))
			{
				material.SetColor("_EmissionColor", new Color(1f, 0.35f, 0.1f) * (gunHeat * 3f));
			}
		}
	}

	private void ThrowGrenade()
	{
		if (!(Time.time < nextShot))
		{
			if (DeathTrain.Active != null && !DeathTrain.Active.ConsumeAmmo(1))
			{
				nextShot = Time.time + 0.3f;
				Toast("Нет патронов 7.62 мм");
			}
			else
			{
				nextShot = Time.time + 0.65f;
				PlayerGrenade.Throw(cam.transform.position + cam.transform.forward * 0.75f + Vector3.down * 0.12f, cam.transform.forward);
			}
		}
	}

	private void ThrowTrainDynamite(DeathTrain train)
	{
		if (!(Time.time < nextShot))
		{
			nextShot = Time.time + 0.65f;
			Transform transform = cam.transform;
			Vector3 origin = transform.position + transform.forward * 0.8f + Vector3.down * 0.1f;
			if (train.TryThrowDynamite(origin, transform.forward))
			{
				gunRecoil = 1f;
			}
			else if (train.Resource(TrainResource.Dynamite) == 0)
			{
				Toast(Lang.T("Нет динамита", "No dynamite"));
			}
		}
	}

	public void AddAmmo(int n)
	{
		ammo = Guns[gunTier].mag;
	}

	public void AddMetal(int delta)
	{
		DeathTrain active = DeathTrain.Active;
		if (active != null && active.Player == this)
		{
			delta = active.AddTrainMetal(delta);
		}
		else
		{
			Metal = Mathf.Clamp((int)System.Math.Min(int.MaxValue,(long)Metal + delta), 0, MetalMax);
		}
		if (delta > 0)
		{
			QuestSystem.OnEarnMetal(delta);
		}
	}

	public void AddOil(int delta)
	{
		Oil = Mathf.Clamp((int)System.Math.Min(int.MaxValue,(long)Oil + delta), 0, OilMax);
		if (delta > 0)
		{
			QuestSystem.OnEarnOil(delta);
		}
	}

	private static float BuildReach(int type)
	{
		if (type != 46 && type != 48)
		{
			return 30f;
		}
		return 90f;
	}

	private void BuildPrimary()
	{
		if (RaycastNoSelf(BuildReach(SelectedBuild), out var best))
		{
			Buildable componentInParent = best.collider.GetComponentInParent<Buildable>();
			if (!(componentInParent != null) || !componentInParent.NeedsRepair)
			{
				PlaceOne(pos: new Vector3(best.point.x, PlaceY(SelectedBuild, best.point.x, best.point.z), best.point.z), type: SelectedBuild, yaw: BuildYaw(), cost: BCost(SelectedBuild));
			}
			else if (NetClient)
			{
				LanManager.Instance.SendBuildAction(componentInParent.NetId, 3, 60);
			}
			else
			{
				componentInParent.Repair(60f);
			}
		}
	}

	private bool PlaceOne(int type, Vector3 pos, float yaw, int cost)
	{
		Buildable placed;
		return PlaceOne(type, pos, yaw, cost, out placed);
	}

	private bool PlaceOne(int type, Vector3 pos, float yaw, int cost, out Buildable placed)
	{
		placed = null;
		if ((type == 46 || type == 48) && ExistingPost(pos,type) != null) return false;
		if (!IsPlayerBuildable(type))
		{
			return false;
		}
		if (Metal < cost)
		{
			return false;
		}
		int num = FieldGameplay.PlacementOil(cost, type);
		if (Oil < num)
		{
			Toast(Lang.T($"Не хватает нефти: нужно {num}", $"Not enough oil: need {num}"));
			return false;
		}
		if (NetClient)
		{
			if ((type == 46 || type == 48) && netZipSpan.HasValue)
			{
				LanManager.Instance.SendBuildPlace(type, pos, yaw, netZipSpan.Value.top, netZipSpan.Value.bot);
			}
			else
			{
				LanManager.Instance.SendBuildPlace(type, pos, yaw);
			}
			AddMetal(-cost);
			AddOil(-num);
			builtSomething = true;
			QuestSystem.OnBuild(type, topBuild);
			return true;
		}
		GameObject gameObject = Buildable.Create(type, pos, Quaternion.Euler(0f, yaw, 0f), this);
		if (gameObject != null)
		{
			placed = gameObject.GetComponent<Buildable>();
			if (placed != null)
			{
				placed.BuildCost = cost;
			}
			Achievements.DefensePlacement(type);
			AddMetal(-cost);
			AddOil(-num);
			builtSomething = true;
			QuestSystem.OnBuild(type, topBuild);
			return true;
		}
		return false;
	}

	private void HandleBuildInput()
	{
		FieldElevatedLogistics.BeginFrame(this);
		if (Input.GetMouseButtonDown(0))
		{
			lmbArmed = true;
			lmbHeld = 0f;
			layingDrag = false;
			if (RaycastNoSelf(BuildReach(SelectedBuild), out var best))
			{
				dragStart = SnapDragPoint(SelectedBuild, best.point);
			}
		}
		else if (lmbArmed && Input.GetMouseButton(0))
		{
			lmbHeld += Time.deltaTime;
			if (!layingDrag && lmbHeld >= 0.5f && IsDragBuild(SelectedBuild))
			{
				layingDrag = true;
			}
			if (layingDrag && (SelectedBuild == 46 || SelectedBuild == 48) && Input.GetMouseButtonDown(1))
			{
				ChainZipPoint();
			}
			else if (layingDrag && SelectedBuild == 50 && Input.GetMouseButtonDown(1))
			{
				ChainRailPoint();
			}
		}
		else if (lmbArmed && Input.GetMouseButtonUp(0))
		{
			lmbArmed = false;
			if (layingDrag)
			{
				EndDragBuild();
			}
			else
			{
				PlaceSingleClick();
			}
			layingDrag = false;
		}
	}

	private void PlaceSingleClick()
	{
		if (IsDragBuild(SelectedBuild))
		{
			if (RaycastNoSelf(BuildReach(SelectedBuild), out var best))
			{
				Vector3 vector = SnapDragPoint(SelectedBuild, best.point);
				LayLine(SelectedBuild, vector, vector);
			}
		}
		else
		{
			BuildPrimary();
		}
	}

	private static bool IsDragBuild(int type)
	{
		return IsPlayerBuildable(type);
	}

	private static bool IsWallDrag(int type)
	{
		if (type != 3 && type != 16 && type != 17 && type != 4 && type != 8)
		{
			return type == 42;
		}
		return true;
	}

	private static float DragStep(int type)
	{
		switch (type)
		{
		case 16:
			return 4.4f;
		case 3:
		case 4:
		case 17:
			return 2.2f;
		case 8:
			return 2.4f;
		case 42:
			return 2.6f;
		case 61:
		case 27:
		case 30:
			return 3f;
		case 50:
			return 3f;
		case 23:
		case 26:
			return 8f;
		case 5:
		case 12:
		case 13:
		case 14:
			return 3.2f;
		case 29:
		case 32:
			return 4f;
		default:
			return 2.6f;
		}
	}

	private void BeginDragBuild()
	{
		if (RaycastNoSelf(BuildReach(SelectedBuild), out var best))
		{
			dragStart = SnapDragPoint(SelectedBuild, best.point);
			layingDrag = true;
		}
	}

	private void EndDragBuild()
	{
		layingDrag = false;
		if (RaycastNoSelf(BuildReach(SelectedBuild), out var best))
		{
			LayLine(SelectedBuild, dragStart, SnapDragPoint(SelectedBuild, best.point));
		}
	}

	private Vector3 SnapDragPoint(int type, Vector3 p)
	{
		float bestSq = 100f;
		bool found = false;
		Vector3 best = p;
		switch (type)
		{
		case 27:
			foreach (IOilSource item in OilSources.All)
			{
				if (item != null && item.OilTransform != null)
				{
					Consider(item.OilTransform.position);
				}
			}
			break;
		case 30:
			foreach (IMetalSource item2 in MetalSources.All)
			{
				if (item2 != null && item2.MetalTransform != null)
				{
					Consider(item2.MetalTransform.position);
				}
			}
			break;
		}
		if (!found)
		{
			return p;
		}
		return best;
		void Consider(Vector3 tp)
		{
			float num = tp.x - p.x;
			float num2 = tp.z - p.z;
			float num3 = num * num + num2 * num2;
			if (num3 < bestSq)
			{
				bestSq = num3;
				best = new Vector3(tp.x, p.y, tp.z);
				found = true;
			}
		}
	}

	private float SurfaceY(float x, float z)
	{
		float num = GameBootstrap.Hill(x, z);
		RaycastHit[] array = Physics.RaycastAll(new Vector3(x, num + 40f, z), Vector3.down, 60f, -1, QueryTriggerInteraction.Ignore);
		float num2 = num;
		RaycastHit[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			RaycastHit raycastHit = array2[i];
			if (!(raycastHit.point.y <= num2 + 0.05f) && raycastHit.collider.GetComponentInParent<Buildable>() != null)
			{
				num2 = raycastHit.point.y;
			}
		}
		return num2;
	}

	public float PlaceY(int type, float x, float z)
	{
		if (type != 27 && type != 30 && type != 61)
		{
			return FieldElevatedLogistics.Placement(SurfaceY(x, z), this, type);
		}
		return FieldElevatedLogistics.Placement(GameBootstrap.Hill(x, z), this, type);
	}

	private static bool IsPathBuild(int type)
	{
		return false;
	}

	public static void NextDragMode()
	{
		DragMode = (DragShape)((int)(DragMode + 1) % 4);
	}

	private static bool LineOnly(int type)
	{
		if (type != 27 && type != 30 && type != 61 && type != 50 && type != 46)
		{
			return type == 48;
		}
		return true;
	}

	private List<(Vector3 pos, float yaw)> DragPieces(int type, Vector3 a, Vector3 b)
	{
		List<(Vector3, float)> list = new List<(Vector3, float)>();
		float step = DragStep(type);
		if (DragMode != DragShape.Line && !LineOnly(type))
		{
			ShapePieces(list, type, a, b, step);
			return list;
		}
		if (IsPathBuild(type))
		{
			Vector3 lhs = b - a;
			lhs.y = 0f;
			float f = (Mathf.Round(Mathf.Atan2(lhs.x, lhs.z) / (MathF.PI / 2f)) * 90f + (float)buildYawStep * 90f) * (MathF.PI / 180f);
			Vector3 vector = new Vector3(Mathf.Sin(f), 0f, Mathf.Cos(f));
			float num = Vector3.Dot(lhs, vector);
			if (num < 0f)
			{
				vector = -vector;
				num = 0f - num;
			}
			AppendLeg(list, a, a + vector * num, step, type, skipFirst: false);
		}
		else
		{
			AppendLeg(list, a, b, step, type, skipFirst: false);
		}
		return list;
	}

	private void ShapePieces(List<(Vector3 pos, float yaw)> list, int type, Vector3 a, Vector3 b, float step)
	{
		Vector3 vector = b - a;
		vector.y = 0f;
		float y = base.transform.eulerAngles.y;
		if (DragMode == DragShape.Rect)
		{
			int num = Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(vector.x) / step) + 1);
			int num2 = Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(vector.z) / step) + 1);
			float num3 = ((num > 1) ? (vector.x / (float)(num - 1)) : 0f);
			float num4 = ((num2 > 1) ? (vector.z / (float)(num2 - 1)) : 0f);
			for (int i = 0; i < num; i++)
			{
				for (int j = 0; j < num2; j++)
				{
					list.Add((a + new Vector3(num3 * (float)i, 0f, num4 * (float)j), y));
				}
			}
			return;
		}
		float magnitude = vector.magnitude;
		if (DragMode == DragShape.Circle)
		{
			int num5 = Mathf.Max(3, Mathf.RoundToInt(MathF.PI * 2f * magnitude / step));
			for (int k = 0; k < num5; k++)
			{
				float num6 = (float)k * MathF.PI * 2f / (float)num5;
				Vector3 vector2 = new Vector3(Mathf.Sin(num6), 0f, Mathf.Cos(num6)) * magnitude;
				float num7 = num6 * 57.29578f + 90f;
				if (IsWallDrag(type))
				{
					num7 += 90f;
				}
				list.Add((a + vector2, num7));
			}
		}
		else
		{
			int num8 = Mathf.Max(1, Mathf.RoundToInt(MathF.PI * magnitude * magnitude / (step * step) * 0.35f));
			System.Random random = new System.Random((Mathf.RoundToInt(a.x * 3f) * 73856093) ^ (Mathf.RoundToInt(a.z * 3f) * 19349663) ^ (Mathf.RoundToInt(b.x * 2f) * 83492791) ^ (Mathf.RoundToInt(b.z * 2f) * 2654435));
			for (int l = 0; l < num8; l++)
			{
				double num9 = random.NextDouble() * 3.1415927410125732 * 2.0;
				double num10 = Math.Sqrt(random.NextDouble()) * (double)magnitude;
				list.Add((a + new Vector3((float)(Math.Sin(num9) * num10), 0f, (float)(Math.Cos(num9) * num10)), (float)(random.NextDouble() * 360.0)));
			}
		}
	}

	private void AppendLeg(List<(Vector3 pos, float yaw)> list, Vector3 p0, Vector3 p1, float step, int type, bool skipFirst)
	{
		Vector3 vector = p1 - p0;
		vector.y = 0f;
		float magnitude = vector.magnitude;
		if (!(magnitude < 0.01f))
		{
			Vector3 vector2 = vector / magnitude;
			float num = Mathf.Atan2(vector2.x, vector2.z) * 57.29578f;
			if (IsWallDrag(type))
			{
				num += 90f;
			}
			int num2 = Mathf.Max(1, Mathf.RoundToInt(magnitude / step));
			float num3 = magnitude / (float)num2;
			for (int i = (skipFirst ? 1 : 0); i <= num2; i++)
			{
				list.Add((p0 + vector2 * ((float)i * num3), num));
			}
		}
	}

	private void ChainRailPoint()
	{
		if (RaycastNoSelf(BuildReach(SelectedBuild), out var best))
		{
			Vector3 b = SnapDragPoint(SelectedBuild, best.point);
			LayLine(50, dragStart, b);
			dragStart = b;
		}
	}

	private void ChainZipPoint()
	{
		if (RaycastNoSelf(BuildReach(SelectedBuild), out var best))
		{
			Vector3 vector = SnapDragPoint(SelectedBuild, best.point);
			Vector3 vector2 = dragStart;
			if (zipChainPoints.Count == 0)
			{
				zipChainPoints.Add(vector2);
			}
			zipChainPoints.Add(vector);
			LayZipLine(vector2, vector, SelectedBuild);
			dragStart = ZipLine.SnapToJoint(vector, SelectedBuild);
		}
	}

	private void LayZipLine(Vector3 a, Vector3 b, int spanType = 46)
	{
		if (spanType != ZipLine.PylonType)
		{
			LaySpan(a, b, spanType);
			return;
		}
		PlanPowerLine(a, b);
		if (powerRoute.Count == 1)
		{
			if (!ExistingPost(powerRoute[0], spanType)) LaySpan(powerRoute[0], powerRoute[0], spanType);
			return;
		}
		for (int i = 1; i < powerRoute.Count; i++)
			if (!LaySpan(powerRoute[i - 1], powerRoute[i], spanType)) break;
	}

	private const float PowerPoleSpacing = 7f;
	private readonly List<Vector3> powerRoute = new List<Vector3>();

	private void PlanPowerLine(Vector3 a, Vector3 b)
	{
		powerRoute.Clear();
		a = ZipLine.SnapToPowerNode(ZipLine.SnapToJoint(a, ZipLine.PylonType), out _);
		b = ZipLine.SnapToPowerNode(ZipLine.SnapToJoint(b, ZipLine.PylonType), out _);
		Vector3 delta = b - a;
		delta.y = 0f;
		float length = delta.magnitude;
		AddPoint(a);
		if (length < 1.5f) return;
		// A short final drag snaps to the last mast, just like a manual connection.
		float lastDistance = 0f;
		for (float d = PowerPoleSpacing; d <= length; d += PowerPoleSpacing)
		{
			AddPoint(a + delta * (d / length));
			lastDistance = d;
		}
		if (length - lastDistance >= 1.5f) AddPoint(b);

		void AddPoint(Vector3 point)
		{
			var existing = ExistingPost(point, ZipLine.PylonType);
			if (existing) point = existing.transform.position;
			else point.y = PlaceY(ZipLine.PylonType, point.x, point.z);
			if (powerRoute.Count == 0 || (point - powerRoute[powerRoute.Count - 1]).sqrMagnitude > .001f)
				powerRoute.Add(point);
		}
	}

	private bool LaySpan(Vector3 a, Vector3 b, int spanType)
	{
		int num = BCost(spanType);
		Buildable anchor = null, anchor2 = null;
		if (spanType == ZipLine.PylonType)
		{
			ZipLine.SnapToPowerNode(a, out anchor);
			ZipLine.SnapToPowerNode(b, out anchor2);
		}
		else
		{
			a = ZipLine.SnapToJoint(a, spanType);
			b = ZipLine.SnapToJoint(b, spanType);
		}
		Vector3 vector = b - a;
		vector.y = 0f;
		if (vector.magnitude < 1.5f)
		{
			Vector3 vector2 = new Vector3(a.x, PlaceY(spanType, a.x, a.z), a.z);
			if (!PoleTooClose(vector2, spanType))
			{
				return PlaceOne(spanType, vector2, BuildYaw(), num);
			}
			return false;
		}
		Vector3 vector3 = ((a.y >= b.y) ? a : b);
		Vector3 vector4 = ((a.y >= b.y) ? b : a);
		Vector3 vector5 = new Vector3(vector4.x, PlaceY(spanType, vector4.x, vector4.z), vector4.z);
		Vector3 vector6 = vector3 - vector5;
		vector6.y = 0f;
		float num2 = ((vector6.sqrMagnitude > 0.001f) ? (Mathf.Atan2(vector6.x, vector6.z) * 57.29578f) : BuildYaw());
		Vector3 vector7 = new Vector3(vector3.x, PlaceY(spanType, vector3.x, vector3.z), vector3.z);
		ZipLine zipLine = ExistingPost(vector7, spanType);
		ZipLine zipLine2 = ExistingPost(vector5, spanType);
		if (zipLine != null)
		{
			vector7 = zipLine.transform.position;
		}
		if (zipLine2 != null)
		{
			vector5 = zipLine2.transform.position;
		}
		if (zipLine != null && zipLine2 != null)
		{
			zipLine.AddConnection(zipLine2);
		}
		else
		{
			if ((zipLine == null && PoleTooClose(vector7, spanType)) || (zipLine2 == null && PoleTooClose(vector5, spanType)))
			{
				return false;
			}
			int num3 = ((zipLine == null) ? 1 : 0) + ((zipLine2 == null) ? 1 : 0);
			int num4 = num * num3;
			if (Metal < num4 || Oil < OilFor(num) * num3)
			{
				Toast(Lang.T($"Нужно {num4} металла и {OilFor(num) * num3} нефти: опор {num3} по {num}", $"Need {num4} metal and {OilFor(num) * num3} oil: {num3} mast(s), {num} each"));
				return false;
			}
			float num5 = ZipLine.AnchorHeight(spanType) + 0f;
			Vector3 vector8 = vector7 + Vector3.up * num5;
			Vector3 vector9 = vector5 + Vector3.up * num5;
			float yaw = num2 + 180f;
			Buildable placed = null;
			if (zipLine2 != null)
			{
				netZipSpan = (vector8, vector9);
				bool num6 = PlaceOne(spanType, vector7, yaw, num, out placed);
				netZipSpan = null;
				if (!num6)
				{
					return false;
				}
			}
			else
			{
				netZipSpan = null;
				if (zipLine == null && !PlaceOne(spanType, vector7, yaw, num))
				{
					return false;
				}
				netZipSpan = (vector8, vector9);
				bool num7 = PlaceOne(spanType, vector5, num2, num, out placed);
				netZipSpan = null;
				if (!num7)
				{
					return false;
				}
			}
			if (placed is ZipLine zipLine3)
			{
				zipLine3.SetSpan(vector8, vector9);
			}
			Buildable buildable = anchor ?? anchor2;
			if (buildable != null)
			{
				string text = ((buildable.Type >= 0 && buildable.Type < BuildNames.Length) ? BName(buildable.Type) : "?");
				Toast(Lang.T("ЛЭП подключена: " + text, "Power line connected: " + text));
			}
		}
		return true;
	}

	private bool PoleTooClose(Vector3 p, int type)
	{
		return false;
	}

	private static ZipLine ExistingPost(Vector3 p, int type)
	{
		ZipLine result = null;
		float num = 2.25f;
		foreach (ZipLine item in ZipLine.All)
		{
			if (!(item == null) && item.Type == type && !(item is ExtraSpan) && !item.IsPuppet)
			{
				Vector3 vector = item.transform.position - p;
				vector.y = 0f;
				if (vector.sqrMagnitude < num)
				{
					num = vector.sqrMagnitude;
					result = item;
				}
			}
		}
		return result;
	}

	private static long ZanKey(int x, int z)
	{
		return ((long)x << 32) ^ (uint)z;
	}

	private void SobratZanyatye(int type)
	{
		zanyato.Clear();
		zanyatoShag = Mathf.Max(0.5f, DragStep(type));
		foreach (Buildable item in Buildable.All)
		{
			if (!(item == null) && item.Type == type)
			{
				ZanyatMesto(item.transform.position);
			}
		}
	}

	private void ZanyatMesto(Vector3 p)
	{
		long key = ZanKey(Mathf.FloorToInt(p.x / zanyatoShag), Mathf.FloorToInt(p.z / zanyatoShag));
		if (!zanyato.TryGetValue(key, out var value))
		{
			value = new List<Vector3>(4);
			zanyato[key] = value;
		}
		value.Add(p);
	}

	private bool MestoZanyato(Vector3 p)
	{
		float num = zanyatoShag * 0.5f;
		float num2 = num * num;
		int num3 = Mathf.FloorToInt(p.x / zanyatoShag);
		int num4 = Mathf.FloorToInt(p.z / zanyatoShag);
		for (int i = -1; i <= 1; i++)
		{
			for (int j = -1; j <= 1; j++)
			{
				if (!zanyato.TryGetValue(ZanKey(num3 + i, num4 + j), out var value))
				{
					continue;
				}
				for (int k = 0; k < value.Count; k++)
				{
					Vector3 vector = value[k];
					if (!(Mathf.Abs(vector.y - p.y) > 1.5f))
					{
						float num5 = vector.x - p.x;
						float num6 = vector.z - p.z;
						if (num5 * num5 + num6 * num6 < num2)
						{
							return true;
						}
					}
				}
			}
		}
		return false;
	}

	public void LayLine(int type, Vector3 a, Vector3 b, bool buildState = false)
	{
		FieldElevatedLogistics.BeginCommit(this, type);
		if (type == 46 || type == 48)
		{
			LayZipLine(a, b, type);
			FieldElevatedLogistics.FinishCommit(this);
			return;
		}
		int num = BCost(type);
		Vector3 vector = b - a;
		vector.y = 0f;
		if (vector.magnitude < DragStep(type) * 0.75f)
		{
			Vector3 vector2 = new Vector3(a.x, PlaceY(type, a.x, a.z), a.z);
			SobratZanyatye(type);
			if (MestoZanyato(vector2))
			{
				Toast(Lang.T("Здесь уже стоит такая постройка", "Same building already stands here"));
				FieldElevatedLogistics.FinishCommit(this);
			}
			else
			{
				PlaceOne(type, vector2, BuildYaw(), num);
				FieldElevatedLogistics.FinishCommit(this);
			}
			return;
		}
		SobratZanyatye(type);
		foreach (var item2 in DragPieces(type, a, b))
		{
			if (Metal < num)
			{
				break;
			}
			Vector3 item = item2.pos;
			item.y = PlaceY(type, item.x, item.z);
			if (!MestoZanyato(item) && PlaceOne(type, item, item2.yaw, num))
			{
				ZanyatMesto(item);
			}
		}
		FieldElevatedLogistics.FinishCommit(this);
	}

	private float BuildYaw()
	{
		float num = base.transform.eulerAngles.y;
		if (SelectedBuild == 23 || SelectedBuild == 26)
		{
			num += 180f;
		}
		return num;
	}

	private void SellBuild()
	{
		if (!RaycastNoSelf(BuildReachDefault, out var best, QueryTriggerInteraction.Ignore))
		{
			return;
		}
		Buildable componentInParent = best.collider.GetComponentInParent<Buildable>();
		if (!(componentInParent != null))
		{
			if (best.collider.GetComponentInParent<Refinery>())
				Toast(Lang.T("Это НПЗ на карте. Его можно захватить.", "This refinery is a map objective. You can capture it."));
			return;
		}
		if (componentInParent is Dispenser { Critical: not false })
		{
			Toast(Lang.T("Раздатчик — это ваша БАЗА, снести нельзя!", "The Dispenser is your BASE, you can't tear it down!"));
			Effects.Burst(componentInParent.transform.position + Vector3.up * 1.5f, new Color(1f, 0.3f, 0.2f), 6);
			return;
		}
		AddMetal(componentInParent.BuildCost);
		AddOil(FieldGameplay.PlacementOil(componentInParent.BuildCost, componentInParent.Type));
		if (NetClient)
		{
			LanManager.Instance.SendBuildAction(componentInParent.NetId, 4, 0);
		}
		else
		{
			componentInParent.Dismantle();
		}
	}

	public void Toast(string s)
	{
		toast = s;
		toastUntil = Time.time + 2.5f;
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetAll()
	{
		All.Clear();
		Me = null;
	}

	public void Hint(string s, float seconds)
	{
		toast = s;
		toastUntil = Time.time + seconds;
	}

	private void MoveBuildAction()
	{
		if (FieldElevatedLogistics.InterceptMiddle(this))
		{
			return;
		}
		Collider[] componentsInChildren;
		if (heldBuild == null)
		{
			if (!RaycastNoSelf(30f, out var best))
			{
				return;
			}
			Buildable componentInParent = best.collider.GetComponentInParent<Buildable>();
			if (componentInParent == null)
			{
				return;
			}
			if (componentInParent is Dispenser { Critical: not false } && !GameRoot.Infinite)
			{
				Toast(Lang.T("Раздатчик-базу переносить нельзя", "Can't move the base Dispenser"));
				return;
			}
			if (componentInParent.Building)
			{
				Toast(Lang.T("Постройка ещё строится", "Building is still under construction"));
				return;
			}
			heldBuild = componentInParent;
			componentInParent.BeingMoved = true;
			componentsInChildren = componentInParent.GetComponentsInChildren<Collider>();
			foreach (Collider collider in componentsInChildren)
			{
				if (collider != null)
				{
					collider.enabled = false;
				}
			}
			Toast(Lang.T("Перенос: наведись и нажми СКМ, чтобы поставить", "Move: aim and press MMB to place it"));
			return;
		}
		PlaceHeldAtCrosshair();
		componentsInChildren = heldBuild.GetComponentsInChildren<Collider>();
		foreach (Collider collider2 in componentsInChildren)
		{
			if (collider2 != null)
			{
				collider2.enabled = true;
			}
		}
		heldBuild.BeingMoved = false;
		heldBuild.GridRefresh();
		Effects.Burst(heldBuild.transform.position + Vector3.up, new Color(0.4f, 1f, 0.5f), 6);
		heldBuild = null;
	}

	private void FollowHeldBuild()
	{
		if (!(heldBuild == null))
		{
			PlaceHeldAtCrosshair();
		}
	}

	private void PlaceHeldAtCrosshair()
	{
		if (!(heldBuild == null) && RaycastNoSelf(80f, out var best))
		{
			Vector3 point = best.point;
			point.y = GameBootstrap.Hill(point.x, point.z) + 0.02f;
			heldBuild.transform.position = point;
		}
	}

	private void DeleteByClass()
	{
		if (!RaycastNoSelf(BuildReachDefault, out var best, QueryTriggerInteraction.Ignore))
		{
			Toast(Lang.T("наведись на постройку, чтобы снести весь её класс", "aim at a building to delete its whole class"));
			return;
		}
		Buildable componentInParent = best.collider.GetComponentInParent<Buildable>();
		if (componentInParent == null)
		{
			return;
		}
		int type = componentInParent.Type;
		string text = ((type >= 0 && type < BuildNames.Length) ? BName(type) : "?");
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		List<Buildable> list = new List<Buildable>();
		foreach (Buildable item in Buildable.All)
		{
			if (!(item == null) && item.Type == type && !(item is Dispenser { Critical: not false }))
			{
				list.Add(item);
			}
		}
		foreach (Buildable item2 in list)
		{
			num2 += item2.BuildCost;
			num3 += FieldGameplay.PlacementOil(item2.BuildCost, item2.Type);
			if (NetClient)
			{
				LanManager.Instance.SendBuildAction(item2.NetId, 4, 0);
			}
			else
			{
				item2.Dismantle();
			}
			num++;
		}
		if (num > 0)
		{
			AddMetal(num2);
			AddOil(num3);
			Toast(Lang.T($"Снесено «{text}»: {num} шт. (возврат {num2} мет.)", $"Deleted \"{text}\": {num} pcs. (refund {num2} metal)"));
		}
		else
		{
			Toast(Lang.T("«" + text + "» — нечего сносить", "\"" + text + "\" — nothing to delete"));
		}
	}

	private void Interact()
	{
		if (ZipLine.TryBoard(this) || !RaycastNoSelf(8f, out var best))
		{
			return;
		}
		Refinery componentInParent = best.collider.GetComponentInParent<Refinery>();
		if (componentInParent != null)
		{
			componentInParent.CollectOil(this);
			return;
		}
		Car componentInParent2 = best.collider.GetComponentInParent<Car>();
		if (componentInParent2 != null && !componentInParent2.Building && !componentInParent2.IsPuppet)
		{
			EnterVehicle(componentInParent2);
			return;
		}
		Door componentInParent3 = best.collider.GetComponentInParent<Door>();
		if (componentInParent3 != null)
		{
			componentInParent3.Toggle();
			if (NetClient)
			{
				LanManager.Instance.SendBuildAction(componentInParent3.NetId, 5, 0);
			}
			return;
		}
		Buildable componentInParent4 = best.collider.GetComponentInParent<Buildable>();
		if (componentInParent4 == null)
		{
			return;
		}
		if(componentInParent4.Type==47 && !componentInParent4.Building && Petrol>0 && !NetClient) {
            int fill=Mathf.Min(Petrol,Mathf.FloorToInt(Petroleum.Capacity(47)-componentInParent4.PetrolStock));
            componentInParent4.PetrolStock+=fill; Petrol-=fill; Toast(Lang.T($"В баке {componentInParent4.PetrolStock:0} бензина",$"Generator fuel {componentInParent4.PetrolStock:0}")); return;
        }
        if (componentInParent4.IsFunding)
		{
			if (componentInParent4.FundingPaid < componentInParent4.FundingRequired)
			{
				if (Metal <= 0)
				{
					return;
				}
				int num = Mathf.Min(Metal, Mathf.Min(componentInParent4.FundChunk, componentInParent4.FundingRemaining));
				if (num <= 0)
				{
					return;
				}
				if (NetClient)
				{
					if (componentInParent4.UpgradeReadyIn <= 0f)
					{
						AddMetal(-num);
						componentInParent4.MarkNetCooldown();
						LanManager.Instance.SendBuildAction(componentInParent4.NetId, 1, num);
					}
				}
				else if (componentInParent4.Fund(num))
				{
					AddMetal(-num);
				}
			}
			else if (componentInParent4.OilPaid < componentInParent4.OilRequired && (componentInParent4.ReserveIsOil ? Petrol : Oil) > 0 && !NetClient)
			{
				int num2 = Mathf.Min(componentInParent4.ReserveIsOil ? Petrol : Oil, Mathf.Min(50, componentInParent4.OilRemaining));
				if (num2 > 0 && componentInParent4.FundOil(num2))
				{
					if(componentInParent4.ReserveIsOil) Petrol-=num2; else AddOil(-num2);
				}
			}
		}
		else if (componentInParent4.UsesReserve)
		{
			bool reserveIsOil = componentInParent4.ReserveIsOil;
			int num3 = (reserveIsOil ? Petrol : Metal);
			if (componentInParent4.Reserve < componentInParent4.ReserveMax && num3 > 0)
			{
				int num4 = Mathf.Min(num3, Mathf.Min(100, componentInParent4.ReserveMax - componentInParent4.Reserve));
				if (num4 <= 0)
				{
					return;
				}
				if (NetClient)
				{
					if (reserveIsOil)
					{
						Petrol -= num4;
					}
					else
					{
						AddMetal(-num4);
					}
					LanManager.Instance.SendBuildAction(componentInParent4.NetId, 2, num4);
				}
				else
				{
					int num5 = componentInParent4.Refill(num4);
					if (reserveIsOil)
					{
						Petrol -= num5;
					}
					else
					{
						AddMetal(-num5);
					}
				}
			}
			else
			{
				if (!componentInParent4.CanUpgrade || num3 <= 0)
				{
					return;
				}
				int num6 = Mathf.Min(num3, componentInParent4.InvestAmount);
				if (NetClient)
				{
					if (componentInParent4.UpgradeReadyIn <= 0f)
					{
						if (reserveIsOil)
						{
							Petrol -= num6;
						}
						else
						{
							AddMetal(-num6);
						}
						componentInParent4.MarkNetCooldown();
						LanManager.Instance.SendBuildAction(componentInParent4.NetId, 0, num6);
					}
				}
				else if (componentInParent4.Invest(num6))
				{
					if (reserveIsOil)
					{
						Petrol -= num6;
					}
					else
					{
						AddMetal(-num6);
					}
				}
			}
		}
		else if (componentInParent4.CanUpgrade && Metal > 0)
		{
			int num7 = Mathf.Min(Metal, componentInParent4.InvestAmount);
			if (NetClient)
			{
				if (componentInParent4.UpgradeReadyIn <= 0f)
				{
					AddMetal(-num7);
					componentInParent4.MarkNetCooldown();
					LanManager.Instance.SendBuildAction(componentInParent4.NetId, 0, num7);
				}
			}
			else if (componentInParent4.Invest(num7))
			{
				AddMetal(-num7);
			}
		}
		else if (componentInParent4.NeedsRepair)
		{
			if (NetClient)
			{
				LanManager.Instance.SendBuildAction(componentInParent4.NetId, 3, 80);
			}
			else
			{
				componentInParent4.Repair(80f);
			}
		}
	}

	public void BoardZip(Vector3 top, Vector3 bottom, ZipLine line = null)
	{
		if (!ziplining)
		{
			ziplining = true;
			zipCurrent = line;
			zipTop = top;
			zipBot = bottom;
			zipT = 0f;
			cc.enabled = false;
			hVel = Vector3.zero;
			vSpeed = 0f;
			if (preview != null)
			{
				preview.SetActive(value: false);
			}
			if (rangeSphere != null)
			{
				rangeSphere.SetActive(value: false);
			}
			SetAimed(null);
			Toast(Lang.T("\ud83d\uded7 Едем по тросу — F/Space/E спрыгнуть", "\ud83d\uded7 Riding the cable — F/Space/E to drop off"));
		}
	}

	private void RideZip()
	{
		Look();
		float num = Mathf.Max(1f, Vector3.Distance(zipTop, zipBot));
		zipT += 22f * Time.deltaTime / num;
		Vector3 vector = Vector3.Lerp(zipTop, zipBot, Mathf.Clamp01(zipT));
		Vector3 vector2 = vector + Vector3.down * 1.1f;
		float num2 = cc.height * 0.5f;
		if (Physics.Raycast(vector2 + Vector3.up * 30f, Vector3.down, out var hitInfo, 60f, -1, QueryTriggerInteraction.Ignore))
		{
			float num3 = hitInfo.point.y + num2 + 0.3f;
			if (vector2.y < num3)
			{
				vector2.y = Mathf.Min(num3, vector.y);
			}
		}
		base.transform.position = vector2;
		if (Input.GetKeyDown(KeyCode.F) || SharedGameInput.JumpDown || Input.GetKeyDown(KeyCode.E))
		{
			DismountZip();
		}
		else if (!(zipT < 1f))
		{
			Vector3 look = ((cam != null) ? cam.transform.forward : base.transform.forward);
			ZipLine zipLine = ZipLine.FindNext(zipBot, look, zipCurrent);
			if (zipLine == null)
			{
				DismountZip();
				return;
			}
			Vector3 vector3 = zipBot;
			bool flag = (zipLine.TopPoint - vector3).sqrMagnitude <= (zipLine.BotPoint - vector3).sqrMagnitude;
			zipCurrent = zipLine;
			zipTop = (flag ? zipLine.TopPoint : zipLine.BotPoint);
			zipBot = (flag ? zipLine.BotPoint : zipLine.TopPoint);
			zipT = 0f;
		}
	}

	private void DismountZip()
	{
		if (ziplining)
		{
			ziplining = false;
			zipCurrent = null;
			Vector3 position = base.transform.position;
			float num = cc.height * 0.5f;
			float num2 = Mathf.Max(0.01f, num - cc.radius);
			if (Physics.CheckCapsule(position - Vector3.up * num2, position + Vector3.up * num2, cc.radius * 0.9f, -1, QueryTriggerInteraction.Ignore) && Physics.Raycast(position + Vector3.up * 30f, Vector3.down, out var hitInfo, 60f, -1, QueryTriggerInteraction.Ignore))
			{
				base.transform.position = new Vector3(position.x, hitInfo.point.y + num + cc.skinWidth + 0.05f, position.z);
			}
			cc.enabled = true;
			hVel = Vector3.zero;
			vSpeed = 0f;
		}
	}

	private void EnterVehicle(Car car)
	{
		vehicle = car;
		car.SetOccupied(o: true);
		cc.enabled = false;
		if (playerBody != null)
		{
			playerBody.SetActive(value: false);
		}
		if (viewmodel != null)
		{
			viewmodel.SetActive(value: false);
		}
		if (preview != null)
		{
			preview.SetActive(value: false);
		}
		if (rangeSphere != null)
		{
			rangeSphere.SetActive(value: false);
		}
		SetAimed(null);
		pitch = 14f;
		cam.transform.localPosition = new Vector3(0f, 3.4f, -7f);
		cam.transform.localEulerAngles = new Vector3(pitch, 0f, 0f);
	}

	private void DriveVehicle()
	{
		if (Input.GetKeyDown(KeyCode.F))
		{
			ExitVehicle();
			return;
		}
		float axisRaw = Input.GetAxisRaw("Vertical");
		float axisRaw2 = Input.GetAxisRaw("Horizontal");
		vehicle.Drive(axisRaw, axisRaw2);
		base.transform.position = vehicle.transform.position;
		base.transform.rotation = Quaternion.Euler(0f, vehicle.transform.eulerAngles.y, 0f);
	}

	private void ExitVehicle()
	{
		Car car = vehicle;
		vehicle = null;
		if (car != null)
		{
			car.SetOccupied(o: false);
		}
		Vector3 obj = ((car != null) ? car.transform.position : base.transform.position);
		Vector3 vector = ((car != null) ? car.transform.right : base.transform.right);
		Vector3 position = obj + vector * 2.6f;
		position.y = GameBootstrap.Hill(position.x, position.z) + 1.2f;
		base.transform.position = position;
		cc.enabled = true;
		if (playerBody != null)
		{
			playerBody.SetActive(value: true);
		}
		if (viewmodel != null)
		{
			viewmodel.SetActive(value: true);
		}
		pitch = 0f;
		cam.transform.localPosition = new Vector3(0f, 0.7f, 0f);
		cam.transform.localEulerAngles = Vector3.zero;
	}

	private void Dig()
	{
		if (Time.time < nextShot)
		{
			return;
		}
		if (DeathTrain.Active != null && !DeathTrain.Active.ConsumeAmmo(1))
		{
			nextShot = Time.time + 0.3f;
			Toast("Нет патронов 7.62 мм");
			return;
		}
		nextShot = Time.time + 0.2f;
		if (RaycastNoSelf(5f, out var best) && best.collider is MeshCollider)
		{
			GameBootstrap.Dig(best.point, 2.5f, 0.7f);
			if (LanManager.Instance != null && LanManager.Instance.Active)
			{
				LanManager.Instance.FxDig(best.point, 2.5f, 0.7f);
			}
			Effects.Dirt(best.point);
		}
	}

	private void Swing()
	{
		if (Time.time < nextShot)
		{
			return;
		}
		if (DeathTrain.Active != null && !DeathTrain.Active.ConsumeAmmo(1))
		{
			nextShot = Time.time + 0.3f;
			Toast("Нет патронов 7.62 мм");
			return;
		}
		nextShot = Time.time + 0.45f;
		if (!RaycastNoSelf(3.5f, out var best))
		{
			return;
		}
		Zombie componentInParent = best.collider.GetComponentInParent<Zombie>();
		if (componentInParent != null)
		{
			componentInParent.TakeDamage(40f, Lang.T("ВЫ", "YOU"));
		}
		else if (!HitPlayer(best, 45f))
		{
			Buildable componentInParent2 = best.collider.GetComponentInParent<Buildable>();
			if (componentInParent2 != null && componentInParent2.NeedsRepair)
			{
				componentInParent2.Repair(100f);
			}
		}
	}

	private bool HitPlayer(RaycastHit hit, float dmg)
	{
		if (!GameRoot.IsPvp || LanManager.Instance == null || !LanManager.Instance.Active)
		{
			return false;
		}
		RemotePlayer componentInParent = hit.collider.GetComponentInParent<RemotePlayer>();
		if (componentInParent == null || componentInParent.Team == GameRoot.PvpTeam)
		{
			return false;
		}
		LanManager.Instance.SendPlayerHit(componentInParent.Id, dmg);
		return true;
	}

	private GameObject MakeCableGhost(GameObject reuse, Vector3 from, Vector3 to, Color col)
	{
		GameObject gameObject = reuse;
		if (gameObject == null)
		{
			GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
			FieldScene.Changed(obj);
			gameObject = obj;
			UnityEngine.Object.Destroy(gameObject.GetComponent<Collider>());
			GameBootstrap.MakeGhost(gameObject, col);
		}
		gameObject.SetActive(value: true);
		Vector3 vector = to - from;
		float magnitude = vector.magnitude;
		gameObject.transform.position = (from + to) * 0.5f;
		if (magnitude > 0.001f)
		{
			gameObject.transform.up = vector.normalized;
		}
		gameObject.transform.localScale = new Vector3(0.07f, Mathf.Max(0.1f, magnitude * 0.5f), 0.07f);
		GameBootstrap.SetGhostColor(gameObject, col);
		return gameObject;
	}

	private void ShowPowerPreview(Vector3 a, Vector3 b)
	{
		PlanPowerLine(a, b);
		int type = ZipLine.PylonType;
		int cost = BCost(type);
		dragSegs = 0;
		foreach (Vector3 point in powerRoute)
			if (!ExistingPost(point, type)) dragSegs++;
		dragTotalCost = dragSegs * cost;
		Color tint = Metal >= dragTotalCost && Oil >= dragSegs * OilFor(cost)
			? new Color(.3f, 1f, .3f, .16f) : new Color(1f, .4f, .3f, .16f);
		for (int i = 0; i < powerRoute.Count; i++)
		{
			if (i == dragGhosts.Count) dragGhosts.Add(null);
			if (!dragGhosts[i])
			{
				dragGhosts[i] = Models.BuildVisual(type, 1);
				GameBootstrap.MakeGhost(dragGhosts[i], tint);
			}
			var ghost = dragGhosts[i];
			ghost.SetActive(true);
			ghost.transform.position = powerRoute[i];
			GameBootstrap.SetGhostColor(ghost, tint);
			if (i == 0) continue;
			if (i - 1 == zipChainGhosts.Count) zipChainGhosts.Add(null);
			Vector3 up = Vector3.up * ZipLine.AnchorHeight(type);
			zipChainGhosts[i - 1] = MakeCableGhost(zipChainGhosts[i - 1], powerRoute[i - 1] + up, powerRoute[i] + up, tint);
		}
		for (int i = powerRoute.Count; i < dragGhosts.Count; i++)
			if (dragGhosts[i]) dragGhosts[i].SetActive(false);
		for (int i = powerRoute.Count - 1; i < zipChainGhosts.Count; i++)
			if (zipChainGhosts[i]) zipChainGhosts[i].SetActive(false);
	}

	private void ShowZipPreview(Vector3 a, Vector3 b)
	{
		a = ZipLine.SnapToJoint(a, SelectedBuild);
		b = ZipLine.SnapToJoint(b, SelectedBuild);
		if (SelectedBuild == 48)
		{
			a = ZipLine.SnapToPowerNode(a, out var anchor);
			b = ZipLine.SnapToPowerNode(b, out anchor);
		}
		Vector3 vector = ((a.y >= b.y) ? a : b);
		Vector3 vector2 = ((a.y >= b.y) ? b : a);
		Vector3 vector3 = b - a;
		vector3.y = 0f;
		int num = BCost(SelectedBuild);
		Color c = ((Metal >= num) ? new Color(0.3f, 1f, 0.3f, 0.16f) : new Color(1f, 0.4f, 0.3f, 0.16f));
		dragSegs = Mathf.Max(1, zipChainPoints.Count);
		dragTotalCost = num * dragSegs;
		Color col = new Color(0.35f, 0.8f, 1f, 0.16f);
		for (int i = 0; i + 1 < zipChainPoints.Count; i++)
		{
			while (zipChainGhosts.Count <= i)
			{
				zipChainGhosts.Add(null);
			}
			zipChainGhosts[i] = MakeCableGhost(zipChainGhosts[i], zipChainPoints[i], zipChainPoints[i + 1], col);
		}
		for (int j = Mathf.Max(0, zipChainPoints.Count - 1); j < zipChainGhosts.Count; j++)
		{
			if (zipChainGhosts[j] != null)
			{
				zipChainGhosts[j].SetActive(value: false);
			}
		}
		if (dragGhosts.Count == 0)
		{
			GameObject gameObject = Models.BuildVisual(SelectedBuild, 1);
			GameBootstrap.MakeGhost(gameObject, c);
			dragGhosts.Add(gameObject);
		}
		GameObject gameObject2 = dragGhosts[0];
		if (gameObject2 == null)
		{
			gameObject2 = Models.BuildVisual(SelectedBuild, 1);
			GameBootstrap.MakeGhost(gameObject2, c);
			dragGhosts[0] = gameObject2;
		}
		gameObject2.SetActive(value: true);
		Vector3 vector4 = new Vector3(vector2.x, PlaceY(SelectedBuild, vector2.x, vector2.z) + 0.02f, vector2.z);
		gameObject2.transform.position = vector4;
		Vector3 vector5 = vector - vector4;
		vector5.y = 0f;
		gameObject2.transform.rotation = Quaternion.Euler(0f, (vector5.sqrMagnitude > 0.001f) ? (Mathf.Atan2(vector5.x, vector5.z) * 57.29578f) : BuildYaw(), 0f);
		GameBootstrap.SetGhostColor(gameObject2, c);
		GameObject gameObject3 = ((dragGhosts.Count > 1) ? dragGhosts[1] : null);
		if (gameObject3 == null)
		{
			gameObject3 = Models.BuildVisual(SelectedBuild, 1);
			GameBootstrap.MakeGhost(gameObject3, c);
			if (dragGhosts.Count > 1)
			{
				dragGhosts[1] = gameObject3;
			}
			else
			{
				dragGhosts.Add(gameObject3);
			}
		}
		bool flag = vector3.magnitude >= 6f;
		gameObject3.SetActive(flag);
		if (flag)
		{
			gameObject3.transform.position = new Vector3(vector.x, PlaceY(SelectedBuild, vector.x, vector.z) + 0.02f, vector.z);
			gameObject3.transform.rotation = gameObject2.transform.rotation * Quaternion.Euler(0f, 180f, 0f);
			GameBootstrap.SetGhostColor(gameObject3, c);
		}
		for (int k = 2; k < dragGhosts.Count; k++)
		{
			if (dragGhosts[k] != null)
			{
				dragGhosts[k].SetActive(value: false);
			}
		}
		if (vector3.magnitude < 6f)
		{
			if (zipCableGhost != null)
			{
				zipCableGhost.SetActive(value: false);
			}
			return;
		}
		if (zipCableGhost == null)
		{
			GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
			FieldScene.Changed(obj);
			zipCableGhost = obj;
			UnityEngine.Object.Destroy(zipCableGhost.GetComponent<Collider>());
			GameBootstrap.MakeGhost(zipCableGhost, c);
		}
		zipCableGhost.SetActive(value: true);
		Vector3 vector6 = new Vector3(vector.x, PlaceY(SelectedBuild, vector.x, vector.z), vector.z);
		float num2 = ZipLine.AnchorHeight(SelectedBuild) + 0f;
		Vector3 vector7 = vector6 + Vector3.up * num2;
		Vector3 vector8 = vector4 + Vector3.up * num2;
		Vector3 vector9 = vector8 - vector7;
		float magnitude = vector9.magnitude;
		zipCableGhost.transform.position = (vector7 + vector8) * 0.5f;
		if (magnitude > 0.001f)
		{
			zipCableGhost.transform.up = vector9.normalized;
		}
		zipCableGhost.transform.localScale = new Vector3(0.07f, Mathf.Max(0.1f, magnitude * 0.5f), 0.07f);
		GameBootstrap.SetGhostColor(zipCableGhost, c);
	}

	public void ShowDragPath(Vector3 a, Vector3 b)
	{
		FieldElevatedLogistics.BeginPreview(this);
		if (dragGhostType != SelectedBuild)
		{
			ClearDragGhosts();
			dragGhostType = SelectedBuild;
		}
		if (SelectedBuild == 46 || SelectedBuild == 48)
		{
			if (SelectedBuild == ZipLine.PylonType) ShowPowerPreview(a, b);
			else ShowZipPreview(a, b);
			return;
		}
		b = SnapDragPoint(SelectedBuild, b);
		Vector3 vector = b - a;
		vector.y = 0f;
		List<(Vector3, float)> list;
		if (vector.magnitude < DragStep(SelectedBuild) * 0.75f)
		{
			float num = base.transform.eulerAngles.y;
			if (IsWallDrag(SelectedBuild))
			{
				num += 90f;
			}
			list = new List<(Vector3, float)> { (a, num) };
		}
		else
		{
			list = DragPieces(SelectedBuild, a, b);
		}
		int num2 = BCost(SelectedBuild);
		dragSegs = list.Count;
		dragTotalCost = list.Count * num2;
		Color c = ((Metal >= list.Count * num2) ? new Color(0.3f, 1f, 0.3f, 0.16f) : new Color(1f, 0.4f, 0.3f, 0.16f));
		for (int i = 0; i < list.Count; i++)
		{
			if (i >= dragGhosts.Count)
			{
				GameObject gameObject = Models.BuildVisual(SelectedBuild, 1);
				GameBootstrap.MakeGhost(gameObject, c);
				dragGhosts.Add(gameObject);
			}
			GameObject gameObject2 = dragGhosts[i];
			if (gameObject2 == null)
			{
				gameObject2 = Models.BuildVisual(SelectedBuild, 1);
				GameBootstrap.MakeGhost(gameObject2, c);
				dragGhosts[i] = gameObject2;
			}
			gameObject2.SetActive(value: true);
			Vector3 item = list[i].Item1;
			item.y = PlaceY(SelectedBuild, item.x, item.z) + 0.02f;
			gameObject2.transform.position = item;
			gameObject2.transform.rotation = Quaternion.Euler(0f, list[i].Item2, 0f);
			GameBootstrap.SetGhostColor(gameObject2, c);
		}
		for (int j = list.Count; j < dragGhosts.Count; j++)
		{
			if (dragGhosts[j] != null)
			{
				dragGhosts[j].SetActive(value: false);
			}
		}
		FieldElevatedLogistics.FinishPreview(this);
		FieldElevatedLogistics.Preview(this);
	}

	public void HideDragPath()
	{
		foreach (var cableGhost in zipChainGhosts)
			if (cableGhost && cableGhost.activeSelf) cableGhost.SetActive(false);
		for (int i = 0; i < dragGhosts.Count; i++)
		{
			if (dragGhosts[i] != null)
			{
				dragGhosts[i].SetActive(value: false);
			}
		}
		if (zipCableGhost != null)
		{
			zipCableGhost.SetActive(value: false);
		}
	}

	private void ClearDragGhosts()
	{
		for (int i = 0; i < dragGhosts.Count; i++)
		{
			if (dragGhosts[i] != null)
			{
				UnityEngine.Object.Destroy(dragGhosts[i]);
			}
		}
		dragGhosts.Clear();
		if (zipCableGhost != null)
		{
			UnityEngine.Object.Destroy(zipCableGhost);
			zipCableGhost = null;
		}
		for (int j = 0; j < zipChainGhosts.Count; j++)
		{
			if (zipChainGhosts[j] != null)
			{
				UnityEngine.Object.Destroy(zipChainGhosts[j]);
			}
		}
		zipChainGhosts.Clear();
		zipChainPoints.Clear();
	}

	private void UpdatePreview()
	{
		Me = this;
		bool flag = false;
		Vector3 vector = Vector3.zero;
		if (tool == Tool.Build && !IsDead)
		{
			if (preview == null || previewType != SelectedBuild)
			{
				if (preview != null)
				{
					UnityEngine.Object.Destroy(preview);
				}
				preview = Models.BuildVisual(SelectedBuild, 1);
				previewType = SelectedBuild;
				GameBootstrap.MakeGhost(preview, new Color(0.3f, 1f, 0.3f, 0.18f));
			}
			if (RaycastNoSelf(BuildReach(SelectedBuild), out var best))
			{
				Buildable componentInParent = best.collider.GetComponentInParent<Buildable>();
				if (componentInParent == null || !componentInParent.NeedsRepair)
				{
					flag = true;
					vector = new Vector3(best.point.x, PlaceY(SelectedBuild, best.point.x, best.point.z) + 0.02f, best.point.z);
				}
			}
		}
		PowerLinks.SetBuildCursor((tool == Tool.Build && !IsDead) ? SelectedBuild : (-1), flag, vector);
		if (layingDrag && IsDragBuild(SelectedBuild))
		{
			if (preview != null)
			{
				preview.SetActive(value: false);
			}
			if (flag)
			{
				ShowDragPath(dragStart, vector);
			}
			else
			{
				HideDragPath();
			}
			return;
		}
		HideDragPath();
		if (preview != null)
		{
			preview.SetActive(flag);
		}
		if (flag)
		{
			preview.transform.position = vector;
			preview.transform.rotation = Quaternion.Euler(0f, BuildYaw(), 0f);
			bool flag2 = Metal >= BCost(SelectedBuild) && Oil >= BOil(SelectedBuild);
			GameBootstrap.SetGhostColor(preview, flag2 ? new Color(0.3f, 1f, 0.3f, 0.18f) : new Color(1f, 0.3f, 0.3f, 0.18f));
		}
	}

	public void Heal(float amount)
	{
		if (!IsDead)
		{
			Health = Mathf.Min(MaxHealth, Health + amount);
		}
	}

	private void HandleModTest()
	{
		if (Input.GetKeyDown(KeyCode.F5))
		{
			ModRuntime.Load();
			ModRuntime.OnGameStart();
			Toast(Lang.T($"Моды перезагружены: {ModRuntime.RuleCount} правил", $"Mods reloaded: {ModRuntime.RuleCount} rules"));
		}
		if (Input.GetKeyDown(KeyCode.F6))
		{
			ModRuntime.OnGameStart();
			Toast("→ GAME_START");
		}
		if (Input.GetKeyDown(KeyCode.F7))
		{
			ModRuntime.OnWaveStart();
			Toast("→ WAVE_START");
		}
		if (Input.GetKeyDown(KeyCode.F8))
		{
			ModRuntime.OnWaveClear();
			Toast("→ WAVE_CLEAR");
		}
		if (Input.GetKeyDown(KeyCode.F9))
		{
			ModRuntime.OnZombieKilled();
			Toast("→ ZOMBIE_KILLED");
		}
		if (Input.GetKeyDown(KeyCode.F10))
		{
			ModRuntime.OnPlayerDamaged();
			Toast("→ PLAYER_DAMAGED");
		}
		if (Input.GetKeyDown(KeyCode.F11))
		{
			ModRuntime.OnPlayerDied();
			Toast("→ PLAYER_DIED");
		}
		if (Input.GetKeyDown(KeyCode.F12))
		{
			ModRuntime.OnBuildingBuilt();
			Toast("→ BUILDING_BUILT");
		}
	}

	public void TakeDamage(float amount) { TakeDamage(amount,false); }
    internal void TakeDamage(float amount,bool birdDroppedSource)
    {
		if (!IsDead && !GodMode && !GameRoot.Sandbox)
		{
			Health = Mathf.Max(0f, Health - amount);
			ModRuntime.OnPlayerDamaged();
			if (IsDead)
			{
				if(birdDroppedSource && !HasBaseAirDefense()) Achievements.DefenseAward("base-bird-death-no-aa");
                deathTime = Time.time;
                Deaths++;
				GameManager.Instance?.RecordDefenseDeath();
				ModRuntime.OnPlayerDied();
			}
		}
	}

	private static bool HasBaseAirDefense()
    {
        foreach(var building in Buildable.All) {
            if(building && building.Team==0 && !building.IsPuppet && building.Health>0 &&
               System.Array.IndexOf(BuildCategoryItems[4],building.Type)>=0) return true;
        }
        return false;
    }
    private void Respawn()
	{
		Health = MaxHealth;
		cc.enabled = false;
		base.transform.position = GameBootstrap.PlayerSpawn();
		cc.enabled = true;
	}

	private GameObject VPrim(PrimitiveType type, Vector3 pos, Vector3 scale, Color c, Vector3 euler = default(Vector3))
	{
		GameObject obj = GameObject.CreatePrimitive(type);
		FieldScene.Changed(obj);
		UnityEngine.Object.Destroy(obj.GetComponent<Collider>());
		obj.transform.SetParent(viewmodel.transform, worldPositionStays: false);
		obj.transform.localPosition = pos;
		obj.transform.localEulerAngles = euler;
		obj.transform.localScale = scale;
		GameBootstrap.SetColor(obj, c);
		FieldViewFinish.Apply(obj, type, c);
		return obj;
	}

	private void BuildViewmodel()
	{
		if (!(cam == null))
		{
			if (viewmodel != null)
			{
				UnityEngine.Object.Destroy(viewmodel);
			}
			viewmodel = new GameObject("Viewmodel");
			viewmodel.transform.SetParent(cam.transform, worldPositionStays: false);
			viewmodel.transform.localPosition = new Vector3(0.32f, -0.28f, 0.55f);
			vmBasePos = viewmodel.transform.localPosition;
			gunMuzzle = null;
			new Color(0.18f, 0.18f, 0.2f);
			Color c = new Color(0.35f, 0.37f, 0.4f);
			switch (tool)
			{
			case Tool.Gun:
			{
				Color c2 = new Color(0.1f, 0.115f, 0.12f);
				Color c3 = new Color(0.24f, 0.27f, 0.28f);
				Color c4 = new Color(0.34f, 0.16f, 0.065f);
				Color c5 = new Color(0.55f, 0.27f, 0.09f);
				Color c6 = new Color(0.66f, 0.43f, 0.29f);
				VPrim(PrimitiveType.Cube, new Vector3(0f, 0.01f, 0.04f), new Vector3(0.18f, 0.15f, 0.43f), c2);
				VPrim(PrimitiveType.Cube, new Vector3(0f, 0.095f, 0.03f), new Vector3(0.17f, 0.045f, 0.34f), c3);
				VPrim(PrimitiveType.Cube, new Vector3(0f, -0.015f, -0.33f), new Vector3(0.15f, 0.18f, 0.3f), c4, new Vector3(-7f, 0f, 0f));
				VPrim(PrimitiveType.Cube, new Vector3(0f, 0.035f, -0.48f), new Vector3(0.18f, 0.24f, 0.1f), c5, new Vector3(-7f, 0f, 0f));
				VPrim(PrimitiveType.Cube, new Vector3(0f, 0.07f, 0.37f), new Vector3(0.105f, 0.105f, 0.38f), c5);
				VPrim(PrimitiveType.Cylinder, new Vector3(0f, 0.09f, 0.62f), new Vector3(0.026f, 0.31f, 0.026f), c2, new Vector3(90f, 0f, 0f));
				gunMuzzle = VPrim(PrimitiveType.Cylinder, new Vector3(0f, 0.09f, 0.91f), new Vector3(0.047f, 0.105f, 0.047f), c, new Vector3(90f, 0f, 0f));
				VPrim(PrimitiveType.Cube, new Vector3(0f, -0.13f, 0.08f), new Vector3(0.13f, 0.22f, 0.14f), c2, new Vector3(12f, 0f, 0f));
				VPrim(PrimitiveType.Cube, new Vector3(0f, -0.29f, 0.115f), new Vector3(0.12f, 0.19f, 0.13f), c2, new Vector3(24f, 0f, 0f));
				VPrim(PrimitiveType.Cube, new Vector3(0f, -0.42f, 0.18f), new Vector3(0.105f, 0.13f, 0.12f), c2, new Vector3(34f, 0f, 0f));
				VPrim(PrimitiveType.Cube, new Vector3(0f, -0.16f, -0.14f), new Vector3(0.105f, 0.24f, 0.11f), c4, new Vector3(-17f, 0f, 0f));
				VPrim(PrimitiveType.Cube, new Vector3(0f, 0.17f, 0.14f), new Vector3(0.035f, 0.09f, 0.035f), c3);
				VPrim(PrimitiveType.Cube, new Vector3(0f, 0.18f, 0.69f), new Vector3(0.035f, 0.1f, 0.035f), c3);
				VPrim(PrimitiveType.Cube, new Vector3(0f, -0.23f, -0.2f), new Vector3(0.15f, 0.11f, 0.16f), c6, new Vector3(-18f, 0f, 0f));
				VPrim(PrimitiveType.Cube, new Vector3(0.08f, -0.34f, -0.31f), new Vector3(0.17f, 0.17f, 0.38f), c6, new Vector3(-28f, 8f, -8f));
				break;
			}
			case Tool.Grenade:
				VPrim(PrimitiveType.Sphere, new Vector3(0f, -0.02f, 0.05f), new Vector3(0.17f, 0.24f, 0.17f), new Color(0.16f, 0.22f, 0.11f));
				VPrim(PrimitiveType.Cylinder, new Vector3(0f, 0.15f, 0.05f), new Vector3(0.06f, 0.06f, 0.06f), c);
				VPrim(PrimitiveType.Cube, new Vector3(0.07f, 0.16f, 0.05f), new Vector3(0.04f, 0.02f, 0.15f), c, new Vector3(0f, 0f, -18f));
				break;
			case Tool.Dynamite:
				PlayerGrenade.BuildDynamiteModel(viewmodel.transform);
				break;
			case Tool.Build:
				viewmodel.transform.localPosition = new Vector3(0.23f, -0.2f, 0.66f);
				vmBasePos = viewmodel.transform.localPosition;
				BuilderToolgun.Create(viewmodel.transform);
				break;
			case Tool.Wrench:
				VPrim(PrimitiveType.Cube, new Vector3(0f, -0.04f, 0f), new Vector3(0.04f, 0.04f, 0.42f), c);
				VPrim(PrimitiveType.Cube, new Vector3(0f, 0.05f, 0.22f), new Vector3(0.14f, 0.06f, 0.08f), c);
				break;
			case Tool.Shovel:
				VPrim(PrimitiveType.Cube, new Vector3(0f, -0.04f, 0f), new Vector3(0.04f, 0.04f, 0.5f), new Color(0.4f, 0.28f, 0.16f));
				VPrim(PrimitiveType.Cube, new Vector3(0f, 0f, 0.32f), new Vector3(0.18f, 0.03f, 0.22f), c);
				break;
			}
		}
	}

	private void Panel(Rect r)
	{
		EngineerUI.Panel(r, Mathf.Max(0.25f, UISettings.PanelAlpha));
	}

	private void Bar(float x, float y, float w, float h, float frac, Color fill, string label)
	{
		GUI.color = new Color(0.12f, 0.12f, 0.13f, 0.95f);
		GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
		GUI.color = fill;
		GUI.DrawTexture(new Rect(x, y, w * Mathf.Clamp01(frac), h), Texture2D.whiteTexture);
		GUI.color = Color.white;
		GUI.Label(new Rect(x, y - 2f, w, h), label, Sm);
	}

	private Rect Place(int id, Rect baseRect)
	{
		Vector2 vector = UISettings.Offsets[id];
		Rect result = new Rect(baseRect.x + vector.x, baseRect.y + vector.y, baseRect.width, baseRect.height);
		if (UISettings.EditLayout)
		{
			Vector3 mousePosition = Input.mousePosition;
			Vector2 vector2 = new Vector2(mousePosition.x, (float)Screen.height - mousePosition.y) / UI.Scale;
			bool mouseButton = Input.GetMouseButton(0);
			if (mouseButton && _dragId == -1 && result.Contains(vector2))
			{
				_dragId = id;
				_dragGrab = vector2;
			}
			if (_dragId == id)
			{
				if (!mouseButton)
				{
					_dragId = -1;
				}
				else
				{
					UISettings.Offsets[id] += vector2 - _dragGrab;
					_dragGrab = vector2;
					result = new Rect(baseRect.x + UISettings.Offsets[id].x, baseRect.y + UISettings.Offsets[id].y, baseRect.width, baseRect.height);
				}
			}
			GUI.color = new Color(0.3f, 1f, 0.5f, 0.9f);
			float num = 2f;
			GUI.DrawTexture(new Rect(result.x, result.y, result.width, num), Texture2D.whiteTexture);
			GUI.DrawTexture(new Rect(result.x, result.yMax - num, result.width, num), Texture2D.whiteTexture);
			GUI.DrawTexture(new Rect(result.x, result.y, num, result.height), Texture2D.whiteTexture);
			GUI.DrawTexture(new Rect(result.xMax - num, result.y, num, result.height), Texture2D.whiteTexture);
			GUI.color = Color.white;
		}
		return result;
	}

	private void DrawTurretAmmo()
	{
		if (cam == null)
		{
			return;
		}
		if (_ammoStyle == null)
		{
			_ammoStyle = new GUIStyle(GUI.skin.label)
			{
				fontSize = 14,
				fontStyle = FontStyle.Bold,
				alignment = TextAnchor.MiddleCenter
			};
		}
		foreach (Buildable item in Buildable.All)
		{
			if (!(item == null) && item is Sentry && item.UsesReserve && !item.Building)
			{
				Vector3 vector = cam.WorldToScreenPoint(item.transform.position + Vector3.up * 2.3f);
				if (!(vector.z <= 0.5f) && !(vector.z > 65f))
				{
					float num = vector.x / UI.Scale;
					float num2 = ((float)Screen.height - vector.y) / UI.Scale;
					int reserve = item.Reserve;
					int num3 = Mathf.Max(1, item.ReserveMax);
					float num4 = (float)reserve / (float)num3;
					GUI.color = ((reserve <= 0) ? new Color(1f, 0.3f, 0.3f) : ((num4 < 0.25f) ? new Color(1f, 0.75f, 0.2f) : new Color(0.55f, 1f, 0.55f)));
					GUI.Label(new Rect(num - 80f, num2 - 10f, 160f, 20f), (reserve <= 0) ? Lang.T("НЕТ ПАТРОНОВ", "NO AMMO") : (Lang.T("патроны ", "ammo ") + reserve), _ammoStyle);
				}
			}
		}
		GUI.color = Color.white;
	}

	private void DrawRefineries()
	{
		if (cam == null)
		{
			return;
		}
		if (_refStyle == null)
		{
			_refStyle = new GUIStyle(GUI.skin.label)
			{
				fontSize = 14,
				fontStyle = FontStyle.Bold,
				alignment = TextAnchor.MiddleCenter,
				wordWrap = false
			};
		}
		foreach (Refinery item in Refinery.All)
		{
			if (item == null)
			{
				continue;
			}
			Vector3 vector = cam.WorldToScreenPoint(item.transform.position + Vector3.up * 7.2f);
			if (!(vector.z <= 0.5f) && !(vector.z > 140f))
			{
				float num = vector.x / UI.Scale;
				float num2 = ((float)Screen.height - vector.y) / UI.Scale;
				float num3 = 188f;
				Rect position = new Rect(num - num3 * 0.5f, num2 - 18f, num3, 52f);
				GUI.color = new Color(0f, 0f, 0f, 0.5f);
				GUI.DrawTexture(position, Texture2D.whiteTexture);
				string text;
				Color color;
				if (!item.Captured)
				{
					text = ((item.Capture > 0f) ? Lang.T($"ЗАХВАТ {Mathf.RoundToInt(item.Capture / 4f * 100f)}%", $"CAPTURE {Mathf.RoundToInt(item.Capture / 4f * 100f)}%") : Lang.T("НЕЙТРАЛЕН", "NEUTRAL"));
					color = new Color(0.8f, 0.8f, 0.8f);
				}
				else if (item.NearZombies > 0)
				{
					text = Lang.T("ПОД АТАКОЙ!", "UNDER ATTACK!");
					color = new Color(1f, 0.5f, 0.2f);
				}
				else
				{
					text = Lang.T("ЗАХВАЧЕН", "CAPTURED");
					color = new Color(0.4f, 1f, 0.5f);
				}
				GUI.color = color;
				GUI.Label(new Rect(position.x, position.y + 1f, num3, 18f), Lang.T("НПЗ — " + text, "REFINERY — " + text), _refStyle);
				float value = (item.Captured ? (item.Control / 100f) : (item.Capture / 4f));
				Rect position2 = new Rect(position.x + 8f, position.y + 21f, num3 - 16f, 7f);
				GUI.color = new Color(0f, 0f, 0f, 0.6f);
				GUI.DrawTexture(position2, Texture2D.whiteTexture);
				GUI.color = ((!item.Captured) ? new Color(0.6f, 0.8f, 1f) : ((item.NearZombies > 0) ? new Color(1f, 0.5f, 0.2f) : new Color(0.4f, 0.9f, 0.5f)));
				GUI.DrawTexture(new Rect(position2.x, position2.y, position2.width * Mathf.Clamp01(value), position2.height), Texture2D.whiteTexture);
				GUI.color = new Color(1f, 0.85f, 0.35f);
				GUI.Label(new Rect(position.x, position.y + 30f, num3, 18f), Lang.T($"бочка: {Mathf.FloorToInt(item.Oil)}/{Mathf.RoundToInt(280f)}   E — набрать", $"barrel: {Mathf.FloorToInt(item.Oil)}/{Mathf.RoundToInt(280f)}   E — collect"), _refStyle);
			}
		}
		GUI.color = Color.white;
	}

	private void DrawMines()
	{
		if (cam == null)
		{
			return;
		}
		if (_refStyle == null)
		{
			_refStyle = new GUIStyle(GUI.skin.label)
			{
				fontSize = 14,
				fontStyle = FontStyle.Bold,
				alignment = TextAnchor.MiddleCenter,
				wordWrap = false
			};
		}
		foreach (OreMine item in OreMine.All)
		{
			if (item == null)
			{
				continue;
			}
			Vector3 vector = cam.WorldToScreenPoint(item.transform.position + Vector3.up * 6.6f);
			if (!(vector.z <= 0.5f) && !(vector.z > 140f))
			{
				float num = vector.x / UI.Scale;
				float num2 = ((float)Screen.height - vector.y) / UI.Scale;
				float num3 = 188f;
				Rect position = new Rect(num - num3 * 0.5f, num2 - 18f, num3, 52f);
				GUI.color = new Color(0f, 0f, 0f, 0.5f);
				GUI.DrawTexture(position, Texture2D.whiteTexture);
				string text;
				Color color;
				if (!item.Captured)
				{
					text = ((item.Capture > 0f) ? Lang.T($"ЗАХВАТ {Mathf.RoundToInt(item.Capture / 4f * 100f)}%", $"CAPTURE {Mathf.RoundToInt(item.Capture / 4f * 100f)}%") : Lang.T("НЕЙТРАЛЬНА", "NEUTRAL"));
					color = new Color(0.8f, 0.8f, 0.8f);
				}
				else if (item.NearZombies > 0)
				{
					text = Lang.T("ПОД АТАКОЙ!", "UNDER ATTACK!");
					color = new Color(1f, 0.5f, 0.2f);
				}
				else
				{
					text = Lang.T("ЗАХВАЧЕНА", "CAPTURED");
					color = new Color(0.4f, 1f, 0.5f);
				}
				GUI.color = color;
				GUI.Label(new Rect(position.x, position.y + 1f, num3, 18f), Lang.T("ШАХТА — " + text, "MINE — " + text), _refStyle);
				float value = (item.Captured ? (item.Control / 100f) : (item.Capture / 4f));
				Rect position2 = new Rect(position.x + 8f, position.y + 21f, num3 - 16f, 7f);
				GUI.color = new Color(0f, 0f, 0f, 0.6f);
				GUI.DrawTexture(position2, Texture2D.whiteTexture);
				GUI.color = ((!item.Captured) ? new Color(0.6f, 0.8f, 1f) : ((item.NearZombies > 0) ? new Color(1f, 0.5f, 0.2f) : new Color(0.4f, 0.9f, 0.5f)));
				GUI.DrawTexture(new Rect(position2.x, position2.y, position2.width * Mathf.Clamp01(value), position2.height), Texture2D.whiteTexture);
				GUI.color = new Color(0.8f, 0.85f, 1f);
				GUI.Label(new Rect(position.x, position.y + 30f, num3, 18f), Lang.T($"руда: {Mathf.FloorToInt(item.Ore)}/{Mathf.RoundToInt(400f)}   конвейер→чан", $"ore: {Mathf.FloorToInt(item.Ore)}/{Mathf.RoundToInt(400f)}   conveyor→vat"), _refStyle);
			}
		}
		GUI.color = Color.white;
	}

	private void DrawDepots()
	{
		if (cam == null)
		{
			return;
		}
		if (_refStyle == null)
		{
			_refStyle = new GUIStyle(GUI.skin.label)
			{
				fontSize = 14,
				fontStyle = FontStyle.Bold,
				alignment = TextAnchor.MiddleCenter,
				wordWrap = false
			};
		}
		foreach (MapDepot item in MapDepot.All)
		{
			if (item == null)
			{
				continue;
			}
			Vector3 vector = cam.WorldToScreenPoint(item.transform.position + Vector3.up * (item.IsOil ? 7.6f : 6.4f));
			if (!(vector.z <= 0.5f) && !(vector.z > 140f))
			{
				float num = vector.x / UI.Scale;
				float num2 = ((float)Screen.height - vector.y) / UI.Scale;
				float num3 = 330f;
				Rect position = new Rect(num - num3 * 0.5f, num2 - 18f, num3, 52f);
				GUI.color = new Color(0f, 0f, 0f, 0.5f);
				GUI.DrawTexture(position, Texture2D.whiteTexture);
				string text = (item.IsOil ? Lang.T("НЕФТЕХРАН", "OIL DEPOT") : Lang.T("СКЛАД МЕТАЛЛА", "METAL DEPOT"));
				string text2;
				Color color;
				if (item.Stock <= 0f && (!item.Opened || !item.Fed))
				{
					text2 = Lang.T("ПУСТО", "EMPTY");
					color = new Color(0.55f, 0.55f, 0.55f);
				}
				else if (!item.Opened)
				{
					text2 = ((item.Open > 0f) ? Lang.T($"ВСКРЫТИЕ {Mathf.RoundToInt(item.Open / 3f * 100f)}%", $"OPENING {Mathf.RoundToInt(item.Open / 3f * 100f)}%") : Lang.T("ЗАКРЫТ", "LOCKED"));
					color = new Color(0.8f, 0.8f, 0.8f);
				}
				else if (item.NearZombies > 0)
				{
					text2 = Lang.T("ЗОМБИ РЯДОМ!", "ZOMBIES NEAR!");
					color = new Color(1f, 0.5f, 0.2f);
				}
				else
				{
					text2 = Lang.T("ОТКРЫТ", "OPEN");
					color = new Color(0.4f, 1f, 0.5f);
				}
				GUI.color = color;
				GUI.Label(new Rect(position.x, position.y + 1f, num3, 18f), text + " — " + text2, _refStyle);
				float value = (item.Opened ? (item.Stock / item.Cap) : (item.Open / 3f));
				Rect position2 = new Rect(position.x + 8f, position.y + 21f, num3 - 16f, 7f);
				GUI.color = new Color(0f, 0f, 0f, 0.6f);
				GUI.DrawTexture(position2, Texture2D.whiteTexture);
				GUI.color = (item.IsOil ? new Color(1f, 0.6f, 0.2f) : new Color(0.55f, 0.8f, 1f));
				GUI.DrawTexture(new Rect(position2.x, position2.y, position2.width * Mathf.Clamp01(value), position2.height), Texture2D.whiteTexture);
				GUI.color = (item.IsOil ? new Color(1f, 0.85f, 0.35f) : new Color(0.8f, 0.85f, 1f));
				string arg = (item.IsOil ? Lang.T($"нефть {Mathf.FloorToInt(item.Stock)}", $"oil {Mathf.FloorToInt(item.Stock)}") : Lang.T($"металл {Mathf.FloorToInt(item.Stock)}", $"metal {Mathf.FloorToInt(item.Stock)}"));
				string arg2 = ((!item.Opened) ? Lang.T("   стой рядом — вскрыть", "   stand near to open") : (item.Fed ? Lang.T("   копит от сети · стой — забрать", "   filling · stand to take") : Lang.T("   стой рядом — забрать", "   stand near to take")));
				GUI.Label(new Rect(position.x, position.y + 30f, num3, 18f), $"{arg}/{(int)item.Cap}{arg2}", _refStyle);
			}
		}
		GUI.color = Color.white;
	}

	private void DrawAllyPawns()
	{
		if (cam == null)
		{
			return;
		}
		GUIStyle style = new GUIStyle(GUI.skin.label)
		{
			fontSize = 22,
			fontStyle = FontStyle.Bold,
			alignment = TextAnchor.MiddleCenter
		};
		GUI.color = new Color(0.35f, 1f, 0.45f);
		foreach (AllyPawn item in AllyPawn.All)
		{
			if (!(item == null))
			{
				Vector3 vector = cam.WorldToScreenPoint(item.transform.position + Vector3.up * 2.6f);
				if (!(vector.z <= 0.5f) && !(vector.z > 120f))
				{
					float num = vector.x / UI.Scale;
					float num2 = ((float)Screen.height - vector.y) / UI.Scale;
					GUI.Label(new Rect(num - 20f, num2 - 22f, 40f, 24f), "▼", style);
				}
			}
		}
		GUI.color = Color.white;
	}

	private void MmDot(Rect box, Vector3 center, float scale, Vector3 wp, Color c, float sz)
	{
		float num = (wp.x - center.x) * scale;
		float num2 = (wp.z - center.z) * scale;
		float num3 = box.x + box.width * 0.5f + num;
		float num4 = box.y + box.height * 0.5f - num2;
		if (!(num3 < box.x) && !(num3 > box.xMax) && !(num4 < box.y) && !(num4 > box.yMax))
		{
			GUI.color = c;
			GUI.DrawTexture(new Rect(num3 - sz * 0.5f, num4 - sz * 0.5f, sz, sz), _dot);
		}
	}

	private void DrawMinimap()
	{
		if (_dot == null)
		{
			_dot = Texture2D.whiteTexture;
		}
		float num = 190f;
		float y = ((GridHud.Visible && GridHud.Corner == 0) ? (UI.H - 250f - 44f - 10f - num) : (UI.H - num - 14f));
		Rect rect = new Rect(UI.W - num - 14f, y, num, num);
		float scale = num * 0.5f / 130f;
		Vector3 position = base.transform.position;
		GUI.color = new Color(0f, 0f, 0f, 0.55f);
		GUI.DrawTexture(rect, _dot);
		GUI.color = new Color(0.4f, 0.9f, 0.5f, 0.5f);
		GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 2f), _dot);
		GUI.DrawTexture(new Rect(rect.x, rect.yMax - 2f, rect.width, 2f), _dot);
		GUI.DrawTexture(new Rect(rect.x, rect.y, 2f, rect.height), _dot);
		GUI.DrawTexture(new Rect(rect.xMax - 2f, rect.y, 2f, rect.height), _dot);
		foreach (Buildable item in Buildable.All)
		{
			if (item != null)
			{
				MmDot(rect, position, scale, item.transform.position, new Color(0.35f, 0.8f, 1f), 3f);
			}
		}
		foreach (Refinery item2 in Refinery.All)
		{
			if (item2 != null)
			{
				MmDot(rect, position, scale, item2.transform.position, new Color(1f, 0.85f, 0.3f), 4f);
			}
		}
		foreach (OreMine item3 in OreMine.All)
		{
			if (item3 != null)
			{
				MmDot(rect, position, scale, item3.transform.position, new Color(1f, 0.85f, 0.3f), 4f);
			}
		}
		foreach (MapDepot item4 in MapDepot.All)
		{
			if (item4 != null && item4.Stock > 0f)
			{
				MmDot(rect, position, scale, item4.transform.position, item4.IsOil ? new Color(1f, 0.55f, 0.15f) : new Color(0.6f, 0.8f, 1f), 4f);
			}
		}
		foreach (AllyPawn item5 in AllyPawn.All)
		{
			if (item5 != null)
			{
				MmDot(rect, position, scale, item5.transform.position, new Color(0.35f, 1f, 0.45f), 3f);
			}
		}
		foreach (Zombie item6 in Zombie.All)
		{
			if (item6 != null)
			{
				MmDot(rect, position, scale, item6.transform.position, new Color(1f, 0.3f, 0.3f), 3f);
			}
		}
		GUI.color = Color.white;
		GUI.DrawTexture(new Rect(rect.x + num * 0.5f - 2.5f, rect.y + num * 0.5f - 2.5f, 5f, 5f), _dot);
		GUI.color = Color.white;
	}

	private void OnGUI()
	{
		
		{
			FieldPanelControls.PlayerGui();
			long t = HitchProbe.T();
			OnGUIBody();
			HitchProbe.Add("худ", t);
		}
	}

	private static string _vt(int type)
	{
		int num = PowerConsumer.DrawOf(type);
		if (num <= 0)
		{
			return "";
		}
		return "  · " + num + " Вт";
	}

	private void OnGUIBody()
	{
		if ((TravelerMode.Active != null && TravelerMode.Active.Player == this) || (GameRoot.Instance != null && GameRoot.Instance.LoadingWorld) || (DeathTrain.Active != null && (DeathTrain.Active.Ending || DeathTrain.Active.Won || DeathTrain.Active.InventoryOpen || GameRoot.BaseLost)))
		{
			return;
		}
		UI.Begin();
		float num = UI.W * 0.5f;
		float num2 = UI.H * 0.5f;
		if (ShowFps && !GridHud.Visible)
		{
			if (Event.current.type == EventType.Repaint)
			{
				float unscaledDeltaTime = Time.unscaledDeltaTime;
				if (unscaledDeltaTime > 0f)
				{
					_fpsSmooth = Mathf.Lerp(_fpsSmooth, 1f / unscaledDeltaTime, 0.1f);
				}
			}
			int num3 = Mathf.RoundToInt(_fpsSmooth);
			GUIStyle style = new GUIStyle(GUI.skin.label)
			{
				fontSize = 15,
				fontStyle = FontStyle.Bold,
				alignment = TextAnchor.MiddleLeft
			};
			GUI.color = ((num3 >= 55) ? new Color(0.5f, 1f, 0.5f) : ((num3 >= 30) ? new Color(1f, 0.9f, 0.4f) : new Color(1f, 0.5f, 0.4f)));
			GUI.Label(new Rect(12f, 6f, 120f, 22f), $"{num3} FPS", style);
			GUI.color = Color.white;
		}
		float crosshair = UISettings.Crosshair;
		if (crosshair > 0.01f && (DeathTrain.Active == null || !DeathTrain.Active.ExternalView))
		{
			GUI.color = Color.white;
			GUI.DrawTexture(new Rect(num - 14f * crosshair, num2 - 2f * crosshair, 28f * crosshair, 4f * crosshair), Texture2D.whiteTexture);
			GUI.DrawTexture(new Rect(num - 2f * crosshair, num2 - 14f * crosshair, 4f * crosshair, 28f * crosshair), Texture2D.whiteTexture);
		}
		if (QuestSystem.LogOpen && !buildMenuOpen)
		{
			QuestSystem.DrawLog(UI.W, UI.H);
		}
		if (GameRoot.ModTest && !buildMenuOpen)
		{
			GUIStyle style2 = new GUIStyle(GUI.skin.label)
			{
				fontSize = 14,
				fontStyle = FontStyle.Bold,
				wordWrap = false
			};
			Panel(new Rect(10f, 96f, 520f, 96f));
			GUI.color = (ModRuntime.Active ? new Color(0.5f, 1f, 0.5f) : new Color(1f, 0.6f, 0.4f));
			GUI.Label(new Rect(20f, 100f, 500f, 22f), Lang.T(string.Format("ТЕСТ НОД — моды: {0} ({1} правил)", ModRuntime.Active ? "ВКЛ" : "выкл", ModRuntime.RuleCount), string.Format("NODE TEST — mods: {0} ({1} rules)", ModRuntime.Active ? "ON" : "off", ModRuntime.RuleCount)), style2);
			GUI.color = new Color(0.85f, 0.9f, 0.95f);
			GUI.Label(new Rect(20f, 124f, 500f, 22f), "F5 " + Lang.T("перезагрузить моды", "reload mods"), style2);
			GUI.Label(new Rect(20f, 146f, 500f, 22f), "F6 GAME_START  F7 WAVE_START  F8 WAVE_CLEAR  F9 ZOMBIE_KILLED", style2);
			GUI.Label(new Rect(20f, 168f, 500f, 22f), "F10 PLAYER_DAMAGED  F11 PLAYER_DIED  F12 BUILDING_BUILT", style2);
			GUI.color = Color.white;
		}
		if (layingDrag && IsDragBuild(SelectedBuild))
		{
			int num4 = dragSegs * OilFor((dragSegs > 0) ? (dragTotalCost / dragSegs) : 0);
			bool num5 = Metal >= dragTotalCost;
			bool flag = Oil >= num4;
			GUIStyle gUIStyle = new GUIStyle(GUI.skin.label)
			{
				fontSize = 20,
				fontStyle = FontStyle.Bold,
				alignment = TextAnchor.MiddleCenter,
				richText = true,
				wordWrap = false
			};
			string text = (num5 ? "#9dff9d" : "#ff6a55");
			string text2 = (flag ? "#ffd95a" : "#ff6a55");
			string text3 = Lang.T($"{DragModeName} · {dragSegs} шт · <color={text}>{dragTotalCost} мет</color> + <color={text2}>{num4} нефти</color> · End — режим", $"{DragModeName} · {dragSegs} pcs · <color={text}>{dragTotalCost} metal</color> + <color={text2}>{num4} oil</color> · End — mode");
			float num6 = Mathf.Min(UI.W - 40f, gUIStyle.CalcSize(new GUIContent(text3)).x + 36f);
			GUI.color = new Color(0f, 0f, 0f, 0.7f);
			GUI.DrawTexture(new Rect(num - num6 * 0.5f, num2 + 42f, num6, 34f), Texture2D.whiteTexture);
			GUI.color = Color.white;
			GUI.Label(new Rect(num - num6 * 0.5f, num2 + 42f, num6, 34f), text3, gUIStyle);
		}
		if (GameRoot.Hardcore && !buildMenuOpen)
		{
			DrawTurretAmmo();
		}
		if (Refinery.All.Count > 0 && !buildMenuOpen)
		{
			DrawRefineries();
		}
		if (OreMine.All.Count > 0 && !buildMenuOpen)
		{
			DrawMines();
		}
		if (MapDepot.All.Count > 0 && !buildMenuOpen)
		{
			DrawDepots();
		}
		if (AllyPawn.All.Count > 0 && !buildMenuOpen)
		{
			DrawAllyPawns();
		}
		if (ShowMinimap && DeathTrain.Active == null && !buildMenuOpen && !topBuild && Event.current.type == EventType.Repaint)
		{
			DrawMinimap();
		}
		Rect r = Place(2, new Rect(UI.W - 392f, 10f, 380f, 46f));
		Panel(r);
		GUI.color = Color.yellow;
		GUI.Label(new Rect(r.x + 12f, r.y + 7f, 360f, 34f), Lang.T($"УБИТО: {Score}", $"KILLS: {Score}"), LblRight);
		Rect r2 = Place(4, new Rect(UI.W - 392f, 60f, 380f, 38f));
		Panel(r2);
		GUI.color = new Color(1f, 0.45f, 0.45f);
		GUI.Label(new Rect(r2.x + 12f, r2.y + 5f, 360f, 28f), Lang.T($"СМЕРТЕЙ: {Deaths}", $"DEATHS: {Deaths}"), LblRight);
		GUI.color = Color.white;
		if (!buildMenuOpen)
		{
			Killfeed.Draw();
		}
		if (!GridHud.Visible)
		{
			Rect rect = Place(0, new Rect(20f, UI.H - 110f, 520f, 48f));
			Bar(rect.x, rect.y, rect.width, rect.height, Health / MaxHealth, new Color(0.2f, 0.8f, 0.25f), Lang.T($"ХП {Mathf.RoundToInt(Health)}", $"HP {Mathf.RoundToInt(Health)}"));
		}
		if (topBuild)
		{
			GUIStyle style3 = new GUIStyle(GUI.skin.label)
			{
				fontSize = 18,
				fontStyle = FontStyle.Bold,
				alignment = TextAnchor.MiddleCenter,
				wordWrap = false
			};
			GUI.color = new Color(0.55f, 0.95f, 0.55f);
			GUI.Label(new Rect(num - 520f, 14f, 1040f, 26f), Lang.T("СТРОЙКА СВЕРХУ:  ЛКМ — веди линию,  R — поворот,  WASD — двигать вид,  ПРОБЕЛ — прыжок,  T / Esc — выйти", "TOP-DOWN BUILD:  LMB — drag a line,  R — rotate,  WASD — pan,  SPACE — jump,  T / Esc — exit"), style3);
			GUI.color = Color.white;
		}
		Rect r3 = Place(1, new Rect(num - 170f, UI.H - 92f, 340f, 40f));
		bool visible = GridHud.Visible;
		if (!visible)
		{
			Panel(r3);
			GUI.color = UISettings.Accent;
			DeathTrain active = DeathTrain.Active;
			string text4 = ((active != null && active.Player == this) ? $"{active.Resource(TrainResource.Metal)}/{active.MetalCapacity}" : Metal.ToString());
			GUI.Label(new Rect(r3.x, r3.y + 2f, 340f, 36f), Lang.T("МЕТАЛЛ: " + text4, "METAL: " + text4), Ctr);
			GUI.color = Color.white;
		}
		float y = ((Refinery.All.Count > 0) ? (r3.y - 66f) : (r3.y - 24f));
		GUIStyle style4 = new GUIStyle(GUI.skin.label)
		{
			fontSize = 15,
			fontStyle = FontStyle.Bold,
			alignment = TextAnchor.MiddleCenter
		};
		GUI.color = new Color(0.55f, 0.9f, 1f);
		GUI.Label(new Rect(r3.x, y, 340f, 20f), Lang.T($"скорость: {hVel.magnitude:0.0} м/с", $"speed: {hVel.magnitude:0.0} m/s"), style4);
		GUI.color = Color.white;
		if (Refinery.All.Count > 0 && !visible)
		{
			Rect r4 = Place(5, new Rect(num - 170f, UI.H - 134f, 340f, 36f));
			Panel(r4);
			GUI.color = ((Oil > 0) ? new Color(1f, 0.85f, 0.35f) : new Color(0.7f, 0.7f, 0.7f));
			GUI.Label(new Rect(r4.x, r4.y + 2f, 340f, 32f), Lang.T($"НЕФТЬ: {Oil}/{OilMax}", $"OIL: {Oil}/{OilMax}"), Ctr);
			GUI.color = Color.white;
		}
		string text5 = ((tool == Tool.Gun) ? Lang.T("[1] АК " + Guns[gunTier].name + "   патроны ∞", "[1] AK " + Guns[gunTier].nameEn + "   ammo ∞") : ((tool == Tool.Build && IsDragBuild(SelectedBuild)) ? Lang.T(string.Format("[2] {0} ({1} мет. + {2} нефти /звено)   клик = 1 шт   зажми ЛКМ 0.5с и веди = ряд/линия{3}   ПКМ=продать  X=снести класс  Q=меню", BName(SelectedBuild), BCost(SelectedBuild), BOil(SelectedBuild), IsPathBuild(SelectedBuild) ? "   R=повернуть ось" : ""), string.Format("[2] {0} ({1} metal + {2} oil /link)   click = 1   hold LMB 0.5s and drag = row/line{3}   RMB=sell  X=delete class  Q=menu", BName(SelectedBuild), BCost(SelectedBuild), BOil(SelectedBuild), IsPathBuild(SelectedBuild) ? "   R=rotate axis" : "")) : ((tool == Tool.Build) ? Lang.T($"[2] СТРОЙКА {BName(SelectedBuild)} ({BCost(SelectedBuild)} мет. + {BOil(SelectedBuild)} нефти)   ЛКМ=ставить  E=улучшить  ПКМ=продать  X=снести класс  Q=меню", $"[2] BUILD {BName(SelectedBuild)} ({BCost(SelectedBuild)} metal + {BOil(SelectedBuild)} oil)   LMB=place  E=upgrade  RMB=sell  X=delete class  Q=menu") : ((tool == Tool.Wrench) ? Lang.T("[3] КЛЮЧ — ближний бой + починка", "[3] WRENCH — melee + repair") : ((tool != Tool.Grenade) ? Lang.T("ЛОПАТА", "SHOVEL") : Lang.T("[4] ГРАНАТА — ЛКМ бросить · взрыв через 2,5 с", "[4] GRENADE — LMB throw · 2.5 s fuse"))))));
		DeathTrain active2 = DeathTrain.Active;
		text5 = ((!(active2 != null)) ? (text5 + Lang.T("     колесо=оружие   СКМ=перенести постройку   L=задания", "     wheel=weapon   MMB=move building   L=quests")) : (((trainWeapon == Tool.Dynamite) ? $"[2] Пачка динамита ×{active2.Resource(TrainResource.Dynamite)} · ЛКМ бросить" : $"[1] АК‑47 · патроны 7.62: {active2.Resource(TrainResource.Ammo762)}") + "   Колесо — оружие   Q — стройка   E — взаимодействие   I — ресурсы   E у пульта · W/S — ступени · R — поворот"));
		Rect r5 = FieldPanelControls.Place(Place(3, new Rect(8f, UI.H - 44f, UI.W - 16f, 34f)));
		Panel(r5);
		GUI.color = Color.white;
		FieldPanelControls.Label(new Rect(r5.x, r5.y + 1f, r5.width, 30f), text5, Tool16);
		GameManager instance = GameManager.Instance;
		if (instance != null && !GameRoot.IsPvp && !GameRoot.IsTutorial && !GameRoot.IsZvZ)
		{
			if (instance.IsPrep)
			{
				Panel(new Rect(num - 400f, 8f, 800f, 64f));
				GUI.color = Color.cyan;
				GUI.Label(new Rect(num - 400f, 12f, 800f, 28f), Lang.T("ПОДГОТОВКА — стройте базу!", "PREP — build your base!"), Line24);
				GUI.Label(new Rect(num - 400f, 42f, 800f, 24f), GameRoot.Infinite ? Lang.T($"след. волна: {instance.WaveNumber + 1}  (бесконечный режим)", $"next wave: {instance.WaveNumber + 1}  (endless mode)") : Lang.T($"след. волна: {instance.WaveNumber + 1}/{instance.EvacWave} волн", $"next wave: {instance.WaveNumber + 1}/{instance.EvacWave} waves"), Sm);
				if (GameRoot.Sandbox)
				{
					GUI.Label(new Rect(num - 300f, 78f, 600f, 64f), Lang.T("ПЕСОЧНИЦА — J начинает волну", "SANDBOX — J starts a wave"), Line24);
				}
				else
				{
					GUI.Label(new Rect(num - 300f, 78f, 600f, 64f), Lang.T($"{Mathf.CeilToInt(instance.PhaseTimeLeft)}с", $"{Mathf.CeilToInt(instance.PhaseTimeLeft)}s"), Big52);
				}
				float a = 0.6f + 0.4f * Mathf.PingPong(Time.unscaledTime * 1.5f, 1f);
				if (!builtSomething)
				{
					GUI.color = new Color(1f, 0.9f, 0.3f, a);
					GUI.Label(new Rect(num - 350f, 146f, 700f, 32f), Lang.T("нажмите Q для стройки", "press Q to build"), Line24);
				}
				if (!NetClient)
				{
					GUI.color = new Color(1f, 0.3f, 0.3f, a);
					GUI.Label(new Rect(num - 380f, 180f, 760f, 28f), GameRoot.Sandbox ? Lang.T("нажмите J, чтобы запустить волну (песочница)", "press J to launch a wave (sandbox)") : Lang.T("если вы готовы — нажмите J, чтобы начать волну", "if you're ready — press J to start the wave"), Sm);
				}
				GUI.color = new Color(0.5f, 0.9f, 1f, a);
				GUI.Label(new Rect(num - 400f, 238f, 800f, 26f), AllyPawn.Unlocked ? Lang.T($"P — меню работяг (пешек {AllyPawn.Count}/{AllyPawn.MaxCount}, ур.{AllyPawn.Tier})", $"P — worker menu (pawns {AllyPawn.Count}/{AllyPawn.MaxCount}, tier {AllyPawn.Tier})") : Lang.T($"работяги — с {30}-й волны (меню P)", $"workers — from wave {30} (P menu)"), Sm);
				if (GameRoot.Hardcore)
				{
					GUI.color = new Color(1f, 0.7f, 0.3f, a);
					GUI.Label(new Rect(num - 400f, 208f, 800f, 26f), Lang.T("хардкор: постройки дороже, раздатчик отдаёт лишь накопленный металл", "hardcore: buildings cost more, the dispenser only gives out accumulated metal"), Sm);
				}
				GUI.color = Color.white;
			}
			else
			{
				Panel(new Rect(num - 360f, 8f, 720f, 62f));
				GUI.color = new Color(1f, 0.55f, 0.35f);
				GUI.Label(new Rect(num - 360f, 11f, 720f, 30f), Lang.T($"ВОЛНА {instance.WaveNumber}   зомби: {instance.ZombiesLeft}", $"WAVE {instance.WaveNumber}   zombies: {instance.ZombiesLeft}"), Line24);
				GUI.color = new Color(0.85f, 0.85f, 0.85f);
				GUI.Label(new Rect(num - 360f, 40f, 720f, 24f), Lang.T("чтобы сдаться нажмите K (заберёт всю нефть и металл)", "press K to surrender (takes all oil & metal)"), Sm);
				GUI.color = Color.white;
			}
		}
		bool flag2 = false;
		foreach (Bomber item in Bomber.All)
		{
			if (item != null && item.enemy)
			{
				flag2 = true;
				break;
			}
		}
		if (flag2)
		{
			Panel(new Rect(num - 320f, 74f, 640f, 32f));
			GUI.color = new Color(1f, 0.3f, 0.22f, 0.55f + 0.45f * Mathf.PingPong(Time.unscaledTime * 3f, 1f));
			GUI.Label(new Rect(num - 320f, 77f, 640f, 26f), Lang.T("ВОЗДУШНЫЙ НАЛЁТ — сбивайте самолёты РЗК!", "AIR RAID — shoot down the planes with SAM!"), Line24);
			GUI.color = Color.white;
		}
		if (AirStrike.AnyOnline() && instance != null && !instance.IsPrep)
		{
			Panel(new Rect(12f, 100f, 470f, 28f));
			GUI.color = (AirStrike.HasDesignation ? new Color(1f, 0.55f, 0.35f) : new Color(0.9f, 0.85f, 0.8f));
			GUIStyle style5 = new GUIStyle(GUI.skin.label)
			{
				fontSize = 15,
				fontStyle = FontStyle.Bold,
				alignment = TextAnchor.MiddleLeft
			};
			GUI.Label(new Rect(20f, 103f, 456f, 22f), AirStrike.HasDesignation ? Lang.T("АВИАУДАР наведён на сектор", "AIR STRIKE aimed at the sector") : Lang.T("G — навести авиаудар на сектор", "G — aim the air strike at a sector"), style5);
			GUI.color = Color.white;
		}
		if (vehicle != null)
		{
			Panel(new Rect(num - 320f, UI.H - 96f, 640f, 40f));
			GUI.color = new Color(0.7f, 0.95f, 1f);
			GUI.Label(new Rect(num - 320f, UI.H - 92f, 640f, 32f), Lang.T("WASD — ехать       F — выйти", "WASD — drive       F — exit"), Line24);
			GUI.color = Color.white;
		}
		if (Time.time < toastUntil && !string.IsNullOrEmpty(toast))
		{
			Panel(new Rect(num - 340f, UI.H - 150f, 680f, 38f));
			GUI.color = new Color(1f, 0.92f, 0.7f);
			GUI.Label(new Rect(num - 340f, UI.H - 146f, 680f, 30f), toast, Line24);
			GUI.color = Color.white;
		}
		if (aimed != null)
		{
			float num7 = 460f;
			float num8 = num - num7 * 0.5f;
			bool flag3 = aimed.UsesReserve && aimed.Reserve >= aimed.ReserveMax && aimed.CanUpgrade;
			bool flag4 = !aimed.Building && (aimed.IsFunding || (aimed.CanUpgrade && !aimed.UsesReserve) || flag3);
			float num9 = ((aimed.IsFunding && aimed.FundingRequired > 0 && aimed.OilRequired > 0) ? 140f : (flag4 ? 116f : 92f));
			float num10 = UI.H - 150f - num9;
			if (aimed.Type >= 0 && aimed.Type < BuildDescriptions.Length)
			{
				float num11 = 74f;
				float num12 = num10 - 12f - num11;
				GUI.color = new Color(0f, 0f, 0f, 0.8f);
				GUI.DrawTexture(new Rect(num8 - 8f, num12, num7 + 16f, num11), Texture2D.whiteTexture);
				GUI.color = new Color(1f, 0.9f, 0.55f);
				GUIStyle style6 = new GUIStyle(GUI.skin.label)
				{
					fontSize = 18,
					fontStyle = FontStyle.Bold,
					alignment = TextAnchor.MiddleLeft
				};
				GUIStyle style7 = new GUIStyle(GUI.skin.label)
				{
					fontSize = 14,
					wordWrap = true,
					alignment = TextAnchor.UpperLeft
				};
				GUI.Label(new Rect(num8, num12 + 5f, num7, 22f), BName(aimed.Type), style6);
				GUI.color = Color.white;
				GUI.Label(new Rect(num8, num12 + 28f, num7, num11 - 32f), BDesc(aimed.Type), style7);
			}
			Panel(new Rect(num8 - 8f, num10 - 8f, num7 + 16f, num9));
			GUI.color = Color.white;
			GUI.Label(new Rect(num8, num10, num7, 22f), Lang.T($"{BName(aimed.Type)}  -  УР {aimed.Level}  -  ваше", $"{BName(aimed.Type)}  -  LVL {aimed.Level}  -  yours"), Sm);
			Bar(num8, num10 + 24f, num7, 20f, aimed.Health / aimed.MaxHealth, new Color(0.2f, 0.8f, 0.25f), Lang.T($"{Mathf.Max(0, Mathf.RoundToInt(aimed.Health))} / {Mathf.RoundToInt(aimed.MaxHealth)} ХП", $"{Mathf.Max(0, Mathf.RoundToInt(aimed.Health))} / {Mathf.RoundToInt(aimed.MaxHealth)} HP"));
			string text6 = null;
			if (aimed is MetalVat metalVat && !aimed.Building)
			{
				text6 = metalVat.Prichina;
			}
			else if (aimed is OreHub oreHub && !aimed.Building)
			{
				text6 = oreHub.Prichina;
			}
			if (text6 != null)
			{
				float num13 = num10 - 8f + num9 + 6f;
				GUI.color = new Color(0f, 0f, 0f, 0.8f);
				GUI.DrawTexture(new Rect(num8 - 8f, num13, num7 + 16f, 46f), Texture2D.whiteTexture);
				GUI.color = new Color(1f, 0.9f, 0.5f);
				GUIStyle style8 = new GUIStyle(GUI.skin.label)
				{
					fontSize = 15,
					fontStyle = FontStyle.Bold,
					wordWrap = true
				};
				GUI.Label(new Rect(num8, num13 + 3f, num7, 42f), text6, style8);
				GUI.color = Color.white;
			}
			if (aimed.Building)
			{
				Bar(num8, num10 + 48f, num7, 20f, 1f, new Color(0.9f, 0.7f, 0.2f), Lang.T("строится...", "building..."));
			}
			else if (aimed.IsFunding)
			{
				bool flag5 = aimed.FundingRequired > 0;
				bool num14 = aimed.OilRequired > 0;
				bool flag6 = aimed.FundingPaid >= aimed.FundingRequired;
				float num15 = num10 + 48f;
				if (flag5)
				{
					float frac = (float)aimed.FundingPaid / (float)Mathf.Max(1, aimed.FundingRequired);
					int num16 = Mathf.Min(Metal, Mathf.Min(aimed.FundChunk, aimed.FundingRemaining));
					Bar(label: flag6 ? Lang.T($"металл готов ({aimed.FundingRequired})", $"metal ready ({aimed.FundingRequired})") : ((Metal > 0) ? Lang.T($"E: вложить +{num16}   ({aimed.FundingPaid}/{aimed.FundingRequired})", $"E: invest +{num16}   ({aimed.FundingPaid}/{aimed.FundingRequired})") : Lang.T($"нужен металл   ({aimed.FundingPaid}/{aimed.FundingRequired})", $"need metal   ({aimed.FundingPaid}/{aimed.FundingRequired})")), x: num8, y: num15, w: num7, h: 20f, frac: frac, fill: flag6 ? new Color(0.3f, 0.6f, 0.45f) : new Color(0.4f, 0.8f, 1f));
					num15 += 24f;
				}
				if (num14)
				{
					float frac2 = (float)aimed.OilPaid / (float)Mathf.Max(1, aimed.OilRequired);
					int supply = aimed.ReserveIsOil ? Petrol : Oil;
					int num17 = Mathf.Min(supply, Mathf.Min(50, aimed.OilRemaining));
					string label = ((aimed.OilPaid >= aimed.OilRequired) ? Lang.T($"топливо готово ({aimed.OilRequired})", $"fuel ready ({aimed.OilRequired})") : ((flag5 && !flag6) ? Lang.T($"затем топливо   ({aimed.OilPaid}/{aimed.OilRequired})", $"fuel next   ({aimed.OilPaid}/{aimed.OilRequired})") : ((supply > 0) ? Lang.T($"E: топливо +{num17}   ({aimed.OilPaid}/{aimed.OilRequired})", $"E: fuel +{num17}   ({aimed.OilPaid}/{aimed.OilRequired})") : Lang.T($"нужна нефть с НПЗ   ({aimed.OilPaid}/{aimed.OilRequired})", $"need oil from a refinery   ({aimed.OilPaid}/{aimed.OilRequired})"))));
					Bar(num8, num15, num7, 20f, frac2, new Color(1f, 0.8f, 0.3f), label);
					num15 += 24f;
				}
				if (aimed.UpgradeReadyIn > 0f)
				{
					Bar(num8, num15, num7, 20f, 1f - aimed.UpgradeReadyIn / aimed.UpgradeCooldown, new Color(0.9f, 0.6f, 0.2f), Lang.T($"перезаряд {aimed.UpgradeReadyIn:0.0}с", $"reload {aimed.UpgradeReadyIn:0.0}s"));
				}
				else
				{
					Bar(num8, num15, num7, 20f, 1f, new Color(0.25f, 0.6f, 0.3f), Lang.T("готово (E)", "ready (E)"));
				}
			}
			else if (aimed.UsesReserve)
			{
				bool reserveIsOil = aimed.ReserveIsOil;
				int num18 = (reserveIsOil ? Petrol : Metal);
				string text7 = (reserveIsOil ? Lang.T("нужен бензин", "need petrol") : Lang.T("нужен металл", "need metal"));
				float frac3 = (float)aimed.Reserve / (float)Mathf.Max(1, aimed.ReserveMax);
				if (aimed.Reserve < aimed.ReserveMax)
				{
					int num19 = Mathf.Min(num18, Mathf.Min(100, aimed.ReserveMax - aimed.Reserve));
					string label2 = ((num18 > 0) ? Lang.T($"E: зарядить +{num19}   (заряд {aimed.Reserve}/{aimed.ReserveMax})", $"E: load +{num19}   (charge {aimed.Reserve}/{aimed.ReserveMax})") : (text7 + "   " + Lang.T($"(заряд {aimed.Reserve}/{aimed.ReserveMax})", $"(charge {aimed.Reserve}/{aimed.ReserveMax})")));
					Bar(num8, num10 + 48f, num7, 20f, frac3, reserveIsOil ? new Color(1f, 0.8f, 0.3f) : new Color(0.4f, 0.8f, 1f), label2);
				}
				else if (aimed.CanUpgrade)
				{
					float frac4 = (float)aimed.Invested / (float)aimed.UpgradeCost;
					string label3 = ((num18 > 0) ? Lang.T($"E: апгрейд +{Mathf.Min(num18, aimed.InvestAmount)}   ({aimed.Invested}/{aimed.UpgradeCost})", $"E: upgrade +{Mathf.Min(num18, aimed.InvestAmount)}   ({aimed.Invested}/{aimed.UpgradeCost})") : Lang.T("ПОЛНО — " + text7 + " на апгрейд", "FULL — " + text7 + " to upgrade"));
					Bar(num8, num10 + 48f, num7, 20f, frac4, new Color(0.2f, 0.7f, 0.9f), label3);
					if (aimed.UpgradeReadyIn > 0f)
					{
						Bar(num8, num10 + 72f, num7, 20f, 1f - aimed.UpgradeReadyIn / aimed.UpgradeCooldown, new Color(0.9f, 0.6f, 0.2f), Lang.T($"перезаряд {aimed.UpgradeReadyIn:0.0}с", $"reload {aimed.UpgradeReadyIn:0.0}s"));
					}
					else
					{
						Bar(num8, num10 + 72f, num7, 20f, 1f, new Color(0.25f, 0.6f, 0.3f), Lang.T("готово (E)", "ready (E)"));
					}
				}
				else
				{
					Bar(num8, num10 + 48f, num7, 20f, 1f, new Color(0.3f, 0.6f, 0.4f), Lang.T($"заряд {aimed.Reserve}/{aimed.ReserveMax}  (МАКС)", $"charge {aimed.Reserve}/{aimed.ReserveMax}  (MAX)"));
				}
			}
			else if (aimed.CanUpgrade)
			{
				float frac5 = (float)aimed.Invested / (float)aimed.UpgradeCost;
				string label4 = ((Metal > 0) ? Lang.T($"E: вложить +{Mathf.Min(Metal, aimed.InvestAmount)}   ({aimed.Invested}/{aimed.UpgradeCost})", $"E: invest +{Mathf.Min(Metal, aimed.InvestAmount)}   ({aimed.Invested}/{aimed.UpgradeCost})") : Lang.T($"нужен металл   ({aimed.Invested}/{aimed.UpgradeCost})", $"need metal   ({aimed.Invested}/{aimed.UpgradeCost})"));
				Bar(num8, num10 + 48f, num7, 20f, frac5, new Color(0.2f, 0.7f, 0.9f), label4);
				if (aimed.UpgradeReadyIn > 0f)
				{
					Bar(num8, num10 + 72f, num7, 20f, 1f - aimed.UpgradeReadyIn / aimed.UpgradeCooldown, new Color(0.9f, 0.6f, 0.2f), Lang.T($"перезаряд {aimed.UpgradeReadyIn:0.0}с", $"reload {aimed.UpgradeReadyIn:0.0}s"));
				}
				else
				{
					Bar(num8, num10 + 72f, num7, 20f, 1f, new Color(0.25f, 0.6f, 0.3f), Lang.T("готово (E)", "ready (E)"));
				}
			}
			else if (aimed.NeedsRepair)
			{
				Bar(num8, num10 + 48f, num7, 20f, aimed.Health / aimed.MaxHealth, new Color(0.2f, 0.8f, 0.4f), Lang.T("E: чинить", "E: repair"));
			}
			else
			{
				Bar(num8, num10 + 48f, num7, 20f, 1f, new Color(0.4f, 0.4f, 0.45f), Lang.T("МАКС УРОВЕНЬ", "MAX LEVEL"));
			}
		}
		if (GameRoot.BaseLost && GameRoot.IsPlaying)
		{
			GUI.color = new Color(0f, 0f, 0f, 0.82f);
			GUI.DrawTexture(new Rect(0f, 0f, UI.W, UI.H), Texture2D.whiteTexture);
			GUI.color = Color.white;
			GUIStyle style9 = new GUIStyle(GUI.skin.label)
			{
				fontSize = 70,
				fontStyle = FontStyle.Bold,
				alignment = TextAnchor.MiddleCenter
			};
			GUI.color = new Color(0.9f, 0.25f, 0.2f);
			GUI.Label(new Rect(0f, num2 - 200f, UI.W, 100f), Lang.T("БАЗА ПАЛА", "BASE HAS FALLEN"), style9);
			GUIStyle style10 = new GUIStyle(GUI.skin.label)
			{
				fontSize = 28,
				fontStyle = FontStyle.Bold,
				alignment = TextAnchor.MiddleCenter
			};
			GUI.color = new Color(0.9f, 0.55f, 0.3f);
			GUI.Label(new Rect(0f, num2 - 110f, UI.W, 40f), Lang.T("раздатчик уничтожен — игра окончена", "dispenser destroyed — game over"), style10);
			GUI.color = Color.white;
			GUIStyle style11 = new GUIStyle(GUI.skin.button)
			{
				fontSize = 30,
				fontStyle = FontStyle.Bold
			};
			GUI.backgroundColor = new Color(0.75f, 0.35f, 0.32f);
			if (EngineerUI.Button(new Rect(UI.W * 0.74f - 180f, num2 + 10f, 360f, 84f), Lang.T("В МЕНЮ", "TO MENU"), style11) && GameRoot.Instance != null)
			{
				GameRoot.Instance.ExitToMenu();
			}
			GUI.backgroundColor = Color.white;
			return;
		}
		if (IsDead)
		{
			EngineerUI.ModalBackdrop(Lang.T("РАНЕНИЕ", "CASUALTY"));
			GUI.color = new Color(0f, 0f, 0f, 0.78f);
			GUI.DrawTexture(new Rect(0f, 0f, UI.W, UI.H), Texture2D.whiteTexture);
			GUI.color = Color.white;
			GUIStyle style12 = new GUIStyle(GUI.skin.label)
			{
				fontSize = 72,
				fontStyle = FontStyle.Bold,
				alignment = TextAnchor.MiddleCenter
			};
			GUI.color = new Color(0.85f, 0.2f, 0.18f);
			GUI.Label(new Rect(0f, num2 - 200f, UI.W, 100f), Lang.T("ВЫ ПОГИБЛИ", "YOU DIED"), style12);
			if (GameRoot.Hardcore)
			{
				GUIStyle style13 = new GUIStyle(GUI.skin.label)
				{
					fontSize = 26,
					fontStyle = FontStyle.Bold,
					alignment = TextAnchor.MiddleCenter
				};
				GUI.color = new Color(0.9f, 0.55f, 0.2f);
				GUI.Label(new Rect(0f, num2 - 110f, UI.W, 36f), Lang.T("ХАРДКОР — прогресс сброшен", "HARDCORE — progress reset"), style13);
			}
			GUI.color = Color.white;
			GUIStyle style14 = new GUIStyle(GUI.skin.button)
			{
				fontSize = 34,
				fontStyle = FontStyle.Bold
			};
			float num20 = 360f;
			float height = 90f;
			float x = UI.W * 0.74f - num20 * 0.5f;
			GUI.backgroundColor = new Color(0.3f, 0.7f, 0.35f);
			if (EngineerUI.Button(text: GameRoot.Hardcore ? Lang.T("ЗАНОВО (волна 1)", "RESTART (wave 1)") : Lang.T("РЕСПАВН", "RESPAWN"), rect: new Rect(x, num2 - 10f, num20, height), style: style14))
			{
				if (GameRoot.Hardcore)
				{
					if (GameRoot.Instance != null)
					{
						GameRoot.Instance.RestartRun();
					}
				}
				else
				{
					Respawn();
				}
				Cursor.lockState = CursorLockMode.Locked;
				Cursor.visible = false;
			}
			GUI.backgroundColor = new Color(0.75f, 0.35f, 0.32f);
			if (EngineerUI.Button(new Rect(x, num2 + 92f, num20, height), Lang.T("ВЫЙТИ", "EXIT"), style14) && GameRoot.Instance != null)
			{
				GameRoot.Instance.ExitToMenu();
			}
			GUI.backgroundColor = Color.white;
		}
		if (buildMenuOpen)
		{
			DrawSideBuildCatalogue();
		}
		if (pawnMenuOpen && !IsDead)
		{
			DrawPawnMenu();
		}
	}

	private void DrawSideBuildCatalogue()
	{
		FieldGameplay.CatalogueInput(buildMenuScroll);
		EngineerUI.ModalBackdrop(Lang.T("КАТАЛОГ СТРОИТЕЛЬСТВА", "CONSTRUCTION CATALOGUE"));
		float num = UI.W * 0.5f;
		float x = UI.W * 0.46f;
		float num2 = UI.H * 0.105f;
		float num3 = UI.H * 0.78f;
		GUIStyle gUIStyle = new GUIStyle(GUI.skin.label)
		{
			fontSize = 18,
			fontStyle = FontStyle.Bold
		};
		GUIStyle gUIStyle2 = new GUIStyle(GUI.skin.button)
		{
			fontSize = 17,
			fontStyle = FontStyle.Bold,
			wordWrap = true
		};
		GUI.Label(new Rect(x, num2 - 34f, num, 30f), Lang.T("УдерживайтеQ · выберите предмет · отпуститеQ", "HoldQ · choose an item · releaseQ"), gUIStyle);
		float num4 = 0f;
		int[][] buildCategoryItems = BuildCategoryItems;
		foreach (int[] array in buildCategoryItems)
		{
			num4 += (float)(38 + Mathf.CeilToInt((float)array.Length / 3f) * 90);
		}
		buildMenuScroll = GUI.BeginScrollView(new Rect(x, num2, num, num3), buildMenuScroll, new Rect(0f, 0f, num - 24f, num4));
		float num5 = 0f;
		
		num5=0;
		int num6 = -1;
		for (int j = 0; j < BuildCategoryItems.Length; j++)
		{
			GUI.Label(new Rect(6f, num5, num - 45f, 28f), BCat(j), gUIStyle);
			num5 += 34f;
			int[] array2 = BuildCategoryItems[j];
			float num7 = (num - 42f) / 3f;
			for (int k = 0; k < array2.Length; k++)
			{
				int num8 = array2[k];
				Rect rect = new Rect((float)(k % 3) * (num7 + 4f), num5 + (float)(k / 3 * 90), num7, 84f);
				
				if (rect.Contains(Event.current.mousePosition))
				{
					num6 = num8;
				}
				GUI.backgroundColor = ((num8 == SelectedBuild) ? EngineerUI.Amber : Color.white);
				if (FieldGameplay.Choose(rect, Lang.T(BName(num8) + "\n" + BCost(num8) + " металла · " + BOil(num8) + " нефти" + _vt(num8), BName(num8) + "\n" + BCost(num8) + " metal · " + BOil(num8) + " oil" + _vt(num8)), gUIStyle2))
				{
					SelectedBuild = num8;
					SetTool(Tool.Build);
				}
			}
			
			num5 += (float)(Mathf.CeilToInt((float)array2.Length / 3f) * 90);
		}
		GUI.backgroundColor = Color.white;
		GUI.EndScrollView();
		if (num6 >= 0)
		{
			GUIStyle style = new GUIStyle(GUI.skin.label)
			{
				fontSize = 15,
				wordWrap = true
			};
			GUI.Label(new Rect(x, num2 + num3 + 5f, num, UI.H * 0.075f), BDesc(num6), style);
		}
	}

	private void DrawPawnMenu()
	{
		EngineerUI.ModalBackdrop(Lang.T("РАБОТЯГИ", "WORKERS"));
		float num = UI.W * 0.74f;
		float num2 = UI.H * 0.5f;
		GUI.color = new Color(0f, 0f, 0f, 0.6f);
		GUI.DrawTexture(new Rect(0f, 0f, UI.W, UI.H), Texture2D.whiteTexture);
		float num3 = 620f;
		float num4 = 380f;
		Rect position = new Rect(num - num3 * 0.5f, num2 - num4 * 0.5f, num3, num4);
		GUI.color = new Color(0.09f, 0.11f, 0.15f, 0.96f);
		GUI.DrawTexture(position, Texture2D.whiteTexture);
		GUI.color = Color.white;
		GUIStyle style = new GUIStyle(GUI.skin.label)
		{
			fontSize = 26,
			fontStyle = FontStyle.Bold,
			alignment = TextAnchor.MiddleCenter
		};
		GUIStyle style2 = new GUIStyle(GUI.skin.label)
		{
			fontSize = 15,
			alignment = TextAnchor.UpperCenter,
			wordWrap = true
		};
		GUIStyle style3 = new GUIStyle(GUI.skin.button)
		{
			fontSize = 17,
			fontStyle = FontStyle.Bold,
			alignment = TextAnchor.MiddleCenter,
			wordWrap = true
		};
		GUI.Label(new Rect(position.x, position.y + 14f, num3, 34f), Lang.T("РАБОТЯГИ", "WORKERS"), style);
		bool unlocked = AllyPawn.Unlocked;
		GUI.Label(new Rect(position.x + 24f, position.y + 54f, num3 - 48f, 120f), Lang.T($"Отряд: {AllyPawn.Count}/{AllyPawn.MaxCount} · уровень {AllyPawn.Tier}/{5}\n\nЧинят и качают постройки, строят кольцо турелей у базы, захватывают НПЗ и носят тебе металл/нефть. Гибнут рядом с зомби.", $"Squad: {AllyPawn.Count}/{AllyPawn.MaxCount} · tier {AllyPawn.Tier}/{5}\n\nThey repair & upgrade buildings, ring the base with turrets, capture refineries and haul metal/oil to you. They die near zombies."), style2);
		if (!unlocked)
		{
			GUI.color = new Color(1f, 0.6f, 0.35f);
			GUI.Label(new Rect(position.x, position.y + 182f, num3, 30f), Lang.T($"Разблокируются на {30}-й волне (лейт-гейм)", $"Unlock at wave {30} (late game)"), new GUIStyle(GUI.skin.label)
			{
				fontSize = 17,
				fontStyle = FontStyle.Bold,
				alignment = TextAnchor.MiddleCenter
			});
			GUI.color = Color.white;
		}
		float num5 = 260f;
		float num6 = 70f;
		float num7 = 20f;
		float x = num - num5 - num7 * 0.5f;
		float x2 = num + num7 * 0.5f;
		float y = position.y + num4 - num6 - 66f;
		int num8 = AllyPawn.RecruitCost();
		GUI.backgroundColor = ((unlocked && AllyPawn.Count < AllyPawn.MaxCount && Metal >= num8) ? new Color(0.35f, 0.65f, 0.4f) : new Color(0.42f, 0.36f, 0.36f));
		if (EngineerUI.Button(text: (AllyPawn.Count >= AllyPawn.MaxCount) ? Lang.T("Отряд полон", "Squad full") : Lang.T($"Нанять работягу\n{num8} мет.", $"Hire worker\n{num8} metal"), rect: new Rect(x, y, num5, num6), style: style3))
		{
			RecruitPawn();
		}
		int num9 = AllyPawn.UpgradeCost();
		GUI.backgroundColor = ((unlocked && AllyPawn.Tier < 5 && Metal >= num9) ? new Color(0.4f, 0.55f, 0.8f) : new Color(0.42f, 0.36f, 0.36f));
		string text = ((AllyPawn.Tier >= 5) ? Lang.T("Отряд макс.", "Squad maxed") : Lang.T($"Качать отряд → ур.{AllyPawn.Tier + 1}\n{num9} мет.", $"Upgrade squad → tier {AllyPawn.Tier + 1}\n{num9} metal"));
		if (EngineerUI.Button(new Rect(x2, y, num5, num6), text, style3))
		{
			UpgradePawnSquad();
		}
		GUI.backgroundColor = Color.white;
		if (EngineerUI.Button(new Rect(num - 90f, position.y + num4 - 44f, 180f, 32f), Lang.T("Закрыть (P)", "Close (P)"), GUI.skin.button))
		{
			pawnMenuOpen = false;
			Cursor.lockState = CursorLockMode.Locked;
			Cursor.visible = false;
		}
		GUI.color = Color.white;
	}

	private void OnDestroy()
	{
		All.Remove(this);
		if (Me == this)
		{
			Me = null;
		}
	}

	static PlayerController()
	{
		FieldGameplay.Catalogue(ref BuildNames, ref BuildNamesEN, ref BuildCosts, ref BuildDescriptions, ref BuildDescriptionsEN, BuildCategoryItems);
        string[] ru={"НПС · переработка","Бензинохранилище","Бензиновая труба","saulik-antidron · дрон-перехватчик","Дозатор нефти","Ветряк"};
        string[] en={"Petrol processor","Petrol tank","Petrol pipe","saulik-antidron interceptor","Oil dispenser","Wind turbine"};
        string[] hints={"Подведи нефть по трубе. Станция перерабатывает её в бензин без электричества. Бензиновая сеть объединяет станции, по 12 генераторов на станцию.","Хранит 8000 бензина в подключённом кластере.","Зажми ЛКМ и тяни. СКМ переключает наземные и навесные секции. Высота задаётся в настройках игры.","Вылетает с площадки, перехватывает птицу-десантника и возвращается.","Подведи нефтяную трубу и подойди к дозатору, чтобы забрать сырую нефть.","Высота 60 м. Вырабатывает 30 Вт без топлива. Для передачи энергии поставь рядом опору ЛЭП."};
        string[] hintsEn={"Refines piped crude into petrol without electricity. Each linked processor supports 12 generators.","Stores 8000 petrol on its connected network.","Drag to lay. Middle click switches between ground and elevated sections. Set the height in Game settings.","Launches to intercept an incoming paratrooper bird and returns to its pad.","Connect a crude oil pipe and stand nearby to collect oil.","60 m tall. Generates 30 W without fuel. Place a power pole nearby."};
        BuildNames=System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Concat(BuildNames,ru));
        BuildNamesEN=System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Concat(BuildNamesEN,en));
        BuildDescriptions=System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Concat(BuildDescriptions,hints));
        BuildDescriptionsEN=System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Concat(BuildDescriptionsEN,hintsEn));
        BuildCosts=System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Concat(BuildCosts,new[]{280,180,15,180,BuildCosts[28],WindTurbine.MetalCost}));
        BuildCategoryItems[2]=System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Concat(BuildCategoryItems[2],new[]{59,60,61,OilDispenser.BuildType,FieldGameplay.WindTurbineId}));
        BuildCategoryItems[4]=System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Concat(BuildCategoryItems[4],new[]{62}));
        BuildNames[28]="Дозатор бензина"; BuildNamesEN[28]="Petrol dispenser";
        BuildDescriptions[28]="Подключи бензиновую трубу. Дозатор выдаёт бензин игроку рядом.";
        BuildDescriptionsEN[28]="Connect a petrol pipe. Stand nearby to collect petrol.";
        BuildDescriptions[27]="Подключает источник нефти к НПС или дозатору нефти. СКМ при протяжке переключает навес."; BuildDescriptionsEN[27]="Feeds crude to a processor or oil dispenser. Middle click while dragging to raise the pipe.";
        BuildDescriptions[47]="Подключи бензиновую трубу к НПС. Генератор даёт 25 Вт, пока в сети есть бензин.";
        BuildDescriptionsEN[47]="Connect to a processor by petrol pipe. Generates 25 W while fuel lasts.";
        foreach(int id in new[]{9,11,22,25,39,57,58}) {
            BuildDescriptions[id]=BuildNames[id]+" · Подойди с бензином и нажми E для заправки.";
            BuildDescriptionsEN[id]=BuildNamesEN[id]+" · Bring petrol and press E to refuel.";
        }
	}
}
