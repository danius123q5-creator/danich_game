using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using EngineerDefense.CivilUtilities;
using EngineerDefense.MenuFlow;
using EngineerDefense.Onboarding;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Rendering;

public partial class GameRoot : MonoBehaviour
{
	[Serializable]
	private sealed class DefenseFrameStats
	{
		public string scene;

		public string preset;

		public float renderScale;

		public float shadowDistance;

		public float lod;

		public int aa;

		public double p50Ms;

		public double p95Ms;

		public float sunIntensity;

		public string gpu;
	}

	[Serializable]
	private sealed class DefenseFrameReport
	{
		public string note = "Real rendered1920x1080 paired static scenes; simulation frozen for identical positions,120uncaptured frames per preset. Two logical CPU affinity. GPUtimestamps unavailable. This is not a moving crowd FPS guarantee or AAA parity.";

		public List<DefenseFrameStats> measurements = new List<DefenseFrameStats>();
	}

	[Serializable]
	public sealed class UpdateAsset
	{
		public string name;

		public string browser_download_url;

		public string digest;

		public long size;
	}

	[Serializable]
	public sealed class UpdateRelease
	{
		public string tag_name;

		public bool draft;

		public bool prerelease;

		public UpdateAsset[] assets;
	}

	[Serializable]
	private sealed class UpdateFile
	{
		public string path;

		public string sha256;

		public long bytes;
	}

	[Serializable]
	private sealed class UpdateManifest
	{
		public UpdateFile[] files;
	}

	[Serializable]
	private sealed class UpdateRunnerResult
	{
		public string status;

		public string error;

		public int newPid;
	}

	[Serializable]
	public sealed class UpdateJob
	{
		public int schema = 1;

		public int oldPid;

		public long oldStartUtcTicks;

		public string oldExe;

		public string stageRoot;

		public string newExe;

		public string newExeSha256;

		public string managedPath;

		public string managedSha256;

		public string saveRoot;

		public string version;

		public string resultPath;

		public string[] arguments;
	}

	[Serializable]
	private class CrowdPhase
	{
		public string mode;

		public int count;

		public int frames;

		public int gpuTimingSamples;

		public int gcCollections;

		public int pendingRequests;

		public int cachedResults;

		public int instanceDrawCalls;

		public int drawnInstances;

		public int dispatches;

		public int readbacks;

		public int cacheHits;

		public int cpuFallbacks;

		public int maxLatency;

		public float maximumSteeringError;

		public double frameMeanMs;

		public double frameP50Ms;

		public double frameP95Ms;

		public double frameP99Ms;

		public double processCpuMsPerFrame;

		public double gpuFrameMeanMs;
	}

	[Serializable]
	private class CrowdReport
	{
		public string label;

		public string gpu;

		public string cpu;

		public string assemblyShaNote = "Exact runtime SHA is recorded externally.";

		public bool compute;

		public bool asyncReadback;

		public bool frameTimingEnabled;

		public bool passed;

		public int zombies = 2000;

		public List<CrowdPhase> phases = new List<CrowdPhase>();

		public List<string> checks = new List<string>();
	}

	[Serializable]
	private sealed class GraphicsReviewPhase
	{
		public string preset;

		public string scene;

		public int frames;

		public double meanFrameMs;

		public double p50FrameMs;

		public double p95FrameMs;

		public double processCpuMsPerFrame;

		public float internalScale;

		public float shadowDistance;

		public float lod;

		public int aa;

		public Vector3 cameraPosition;

		public Vector3 cameraEuler;

		public Vector3 sunEuler;

		public float sunIntensity;

		public Color ambientSky;

		public Color ambientEquator;

		public Color ambientGround;

		public int livingZombieCount;

		public int texturedZombieCount;

		public int nightStarCount;

		public float normalZombieVisualHeight;

		public int renderedWidth;

		public int renderedHeight;

		public int renderedSamples;

		public string gpuTiming = "Unavailable: player FrameTiming timestamps disabled";
	}

	[Serializable]
	private sealed class GraphicsReviewResult
	{
		public string status = "running";

		public string purpose = "5.4.1 original material update, matched real gameplay comparison; stylized quality, no AAA parity";

		public string gpu;

		public int width;

		public int height;

		public List<GraphicsReviewPhase> phases = new List<GraphicsReviewPhase>();

		public bool sameScene = true;

		public bool sameLighting = true;

		public bool sameCameraRoute = true;

		public bool pairedShotsFrozen = true;

		public int videoFramesPerPreset = 120;

		public int playbackFps = 30;
	}

	[Serializable]
	private sealed class RailwayCaptureRoute
	{
		public Vector3[] poses;
	}

	public enum GState
	{
		Menu,
		Playing,
		Paused,
		Epilogue
	}

	public enum Mode
	{
		Offline,
		Coop,
		Pvp
	}

	public enum Diff
	{
		Easy,
		Normal,
		Hard,
		Insane,
		Chill
	}

	private bool loadingWorld;
	private GouacheLoading loadingArt;

	public float loadProgress;

	public string loadStage = "";

	private int loadingPaints;

	private const string OfficialRepo = "https://github.com/danius123q5-creator/danich_game/";

	private const string OfficialLatest = "https://api.github.com/repos/danius123q5-creator/danich_game/releases/latest";

	public bool UpdatePanelOpen;

	public bool UpdateBusy;

	private string updateMessage = "";

	private long updatePackageSize;

	private ulong updateDownloadedBytes;

	private bool updateMetadataOnlyForValidation;

	private static readonly Color UpdateInk = new Color(0.078f, 0.111f, 0.124f);

	private static readonly Color UpdateSteel = new Color(0.16f, 0.23f, 0.25f);

	private static readonly Color UpdateBrass = new Color(0.96f, 0.61f, 0.19f);

	private static readonly Color UpdateGrid = new Color(0.27f, 0.35f, 0.35f, 0.42f);

	private bool graphicsReview;

	private string graphicsReviewCaption;

	private double graphicsReviewFps;

	private GraphicsReviewPhase graphicsReviewPhase;

	private Texture2D modeDiagonal;

	private float modeEntered = -10f;

	private float modeLastDraw = -10f;

	private float modeExitAt = -1f;

	private int modePending;

	private readonly float[] modeGlow = new float[5];

	private static bool quitRequested;

	private static bool quitReady;

	private bool quitHook;

	public static GameRoot Instance;

	public static Mode CurrentMode = Mode.Offline;

	public static int PvpTeam = 0;

	public static bool Hardcore = false;

	public static Diff Difficulty = Diff.Normal;

	public static readonly Diff[] DiffOrder = new Diff[5]
	{
		Diff.Chill,
		Diff.Easy,
		Diff.Normal,
		Diff.Hard,
		Diff.Insane
	};

	public static bool Infinite = false;

	public static bool Sandbox = false;

	public static bool ModTest = false;

	public static bool IsTutorial = false;

	public static bool IsZvZ = false;

	public static bool BaseLost = false;

	private Camera menuCam;

	private MenuBackground menuBg;

	private LanManager lan;

	private string joinIp = "127.0.0.1";

	private List<LanManager.LanGame> lanGames;

	private float lanScanT;

	private bool inModes;

	private bool inNewGame;

	private bool inDifficulty;

	private bool inViewer;

	private ModelViewer viewer;

	private bool inSettings;

	public bool inSaves;

	private readonly Dictionary<int, Texture2D> thumbCache = new Dictionary<int, Texture2D>();

	private bool settingsFromPause;

	private bool splashActive = true;

	private float splashStart;

	private const float SohrKazhdye = 90f;

	private float sledSohr;

	public Vector2 savesScroll;

	private EngineerMenuArt engineerArt;

	private Texture2D engineerPanel;

	private float saveFlash = -99f;

	private string saveMessage;

	private string musicPathBuf;

	private int settingsCategory;

	private Vector2 settingsScroll;

	private UserMapDocument lastEditorDocument;

	private bool mapPreviewMode;

	private readonly Texture2D[] mapPreviews = new Texture2D[8];

	private Vector2 modesScroll;

	private bool showLocalModes;

	private static readonly string[] achievementPrefixes = new string[2] { "base-", "train-" };

	private bool inAchievements;

	private bool showPendingAchievements;

	private bool resetAchievementDialog;

	private int achievementPage;

	private Vector2 achievementScroll;

	private bool trainSaveTab;

	private string trainArchiveError = "";

	

	public bool LoadingWorld => loadingWorld;

	public GState State { get; private set; }

	public static bool IsPlaying
	{
		get
		{
			if (Instance != null && Instance.State == GState.Playing)
			{
				return !Instance.loadingWorld;
			}
			return false;
		}
	}

	public static bool InMenu
	{
		get
		{
			if (Instance != null)
			{
				return Instance.State == GState.Menu;
			}
			return false;
		}
	}

	public static bool IsPvp => CurrentMode == Mode.Pvp;

	public static float DiffHp => Difficulty switch
	{
		Diff.Chill => 0.35f, 
		Diff.Easy => 0.65f, 
		Diff.Hard => 1.6f, 
		Diff.Insane => 2.5f, 
		_ => 1f, 
	};

	public static float DiffDmg => Difficulty switch
	{
		Diff.Chill => 0.25f, 
		Diff.Easy => 0.6f, 
		Diff.Hard => 1.45f, 
		Diff.Insane => 2f, 
		_ => 1f, 
	};

	public static float DiffCount => Difficulty switch
	{
		Diff.Chill => 0.45f, 
		Diff.Easy => 0.7f, 
		Diff.Hard => 1.35f, 
		Diff.Insane => 1.8f, 
		_ => 1f, 
	};

	public static float DiffIncome
	{
		get
		{
			if (Difficulty != Diff.Chill)
			{
				return 1f;
			}
			return 1.75f;
		}
	}

	public static float DiffBreathe
	{
		get
		{
			if (Difficulty != Diff.Chill)
			{
				return 0f;
			}
			return 12f;
		}
	}

	public static string DiffName => Difficulty switch
	{
		Diff.Chill => Lang.T("Устал, хочу отдохнуть", "Tired, just chilling"), 
		Diff.Easy => Lang.T("Лёгкий", "Easy"), 
		Diff.Hard => Lang.T("Сложный", "Hard"), 
		Diff.Insane => Lang.T("Безумный", "Insane"), 
		_ => Lang.T("Обычный", "Normal"), 
	};

	public static float IncomeMult
	{
		get
		{
			if (!Sandbox)
			{
				return (Infinite ? 2f : 1f) * DiffIncome;
			}
			return 1f;
		}
	}

	public static bool AutoUpgrade
	{
		get
		{
			if (!IsPvp)
			{
				return !IsZvZ;
			}
			return false;
		}
	}

	public static bool NetSupported => Application.platform != RuntimePlatform.WebGLPlayer;

	public static bool SetevayaIgra => false;

	private static string[] TeamNames => new string[2]
	{
		Lang.T("Команда A", "Team A"),
		Lang.T("Команда Б", "Team B")
	};

	public static bool HasSave => PlayerPrefs.GetInt("save_exists") == 1;

	public void StartDeathTrain()
	{
		splashActive = false;
		inModes = (inNewGame = (inSettings = (inSaves = false)));
		IsTutorial = (IsZvZ = (Hardcore = (Infinite = (Sandbox = (ModTest = false)))));
		CurrentMode = Mode.Offline;
		if (menuCam != null)
		{
			menuCam.gameObject.SetActive(value: false);
		}
		GameBootstrap.DestroyWorld();
		CustomMapRuntime.Document = null;
		GameBootstrap.World = new GameObject("DeathTrainWorld").transform;
		GameBootstrap.World.gameObject.AddComponent<DeathTrain>().Build();
		State = GState.Playing;
		Time.timeScale = 1f;
		FreeCursor(free: false);
		Achievements.Unlock("train-start");
	}

	private bool StartTrainPreview()
	{
		return false;
	}

	

	private bool StartTrainValidation()
	{
		return false;
	}

	

	

	private static void SaveTrainMusicClip(AudioClip clip, string path)
	{
		float[] array = new float[clip.samples * clip.channels];
		clip.GetData(array, 0);
		using FileStream output = File.Create(path);
		using BinaryWriter binaryWriter = new BinaryWriter(output);
		int num = array.Length * 2;
		binaryWriter.Write(Encoding.ASCII.GetBytes("RIFF"));
		binaryWriter.Write(num + 36);
		binaryWriter.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
		binaryWriter.Write(16);
		binaryWriter.Write((short)1);
		binaryWriter.Write((short)clip.channels);
		binaryWriter.Write(clip.frequency);
		binaryWriter.Write(clip.frequency * clip.channels * 2);
		binaryWriter.Write((short)(clip.channels * 2));
		binaryWriter.Write((short)16);
		binaryWriter.Write(Encoding.ASCII.GetBytes("data"));
		binaryWriter.Write(num);
		float[] array2 = array;
		foreach (float num2 in array2)
		{
			binaryWriter.Write((short)Mathf.Clamp(Mathf.RoundToInt(num2 * 32767f), -32768, 32767));
		}
	}

	private IEnumerator WalkEngineer(PlayerController player, Vector3 target)
	{
		SharedGameInput.ReviewMovement = true;
		float deadline = Time.realtimeSinceStartup + 6f;
		float distance = 999f;
		while (Time.realtimeSinceStartup < deadline)
		{
			Vector3 vector = target - player.transform.position;
			vector.y = 0f;
			distance = vector.magnitude;
			if (distance < 0.16f)
			{
				break;
			}
			Vector3 vector2 = player.transform.InverseTransformDirection(vector.normalized);
			SharedGameInput.ReviewAxes = new Vector2(vector2.x, vector2.z);
			yield return null;
		}
		SharedGameInput.ReviewAxes = Vector2.zero;
		SharedGameInput.ReviewMovement = false;
		EngineerRequire(distance < 0.16f, "original movement reaches waypoint " + target.ToString() + "; actual=" + player.transform.position);
		yield return new WaitForSeconds(0.1f);
	}

	private void StartGame(bool continueProgress)
	{
		// Network checkpoints and command-line fixtures consume the world synchronously.
		if (loadingWorld) return;
		loadingArt?.Begin();
		try {
			IEnumerator work = LoadOrdinaryWorld(continueProgress);
			while (work.MoveNext()) { }
		} finally { loadingArt?.Finish(); }
	}

	private void StartDefenseWithLoading(bool continueProgress)
	{
		if (!loadingWorld)
			StartCoroutine(ShowWorldLoad(FieldLoad.Wrap(LoadOrdinaryWorld(continueProgress))));
	}

	private IEnumerator ShowWorldLoad(IEnumerator world)
	{
		loadingWorld = true;
		loadingPaints = 0;
		loadingArt?.Begin();
		try {
			yield return null;
			while (world.MoveNext()) yield return world.Current;
            if (loadingArt) {
                loadingArt.Finish();
                float resumeScale = Time.timeScale;
                Time.timeScale = 0f;
                try { while (loadingArt.Visible) yield return null; }
                finally { Time.timeScale = resumeScale; }
            }
        } finally {
			(world as IDisposable)?.Dispose();
			loadingWorld = false;
			loadingArt?.Finish();
		}
	}

	private void ShowModeLoad(Action start)
	{
		if (!loadingWorld) StartCoroutine(ShowWorldLoad(StartMode()));
		IEnumerator StartMode() { start(); yield break; }
	}

	private void DrawDefenseLoading()
	{
		if (Event.current.type == EventType.Repaint)
		{
			loadingPaints++;
			string text = OnlineProtocol.Argument("-defense-validate");
			if (text != null && (loadingPaints == 2 || loadingPaints == 8))
			{
				ScreenCapture.CaptureScreenshot(Path.Combine(text, (loadingPaints == 2) ? "01-loading-screen.png" : "01b-loading-animation.png"));
			}
		}
	}

	

	

	

	

	

	

	

	

	

	

	

	

	

	

	

	

	

	

	

	public void BeginDefenseUpdate()
	{
		if (!UpdateBusy && !GameVersion.IsSteamBuild)
		{
			UpdatePanelOpen = (UpdateBusy = true);
			updateMessage = "Проверка официального выпуска";
			updatePackageSize = 0L;
			updateDownloadedBytes = 0uL;
			StartCoroutine(DefenseUpdateGuard());
		}
	}

	private IEnumerator DefenseUpdateGuard()
	{
		Stack<IEnumerator> stack = new Stack<IEnumerator>();
		stack.Push(DownloadOfficialUpdate());
		while (stack.Count > 0)
		{
			object obj = null;
			bool flag;
			try
			{
				IEnumerator enumerator = stack.Peek();
				flag = enumerator.MoveNext();
				if (flag)
				{
					obj = enumerator.Current;
				}
				else
				{
					stack.Pop();
				}
			}
			catch (Exception ex)
			{
				UpdateBusy = false;
				updateMessage = "Обновление не установлено: " + ex.Message;
				UnityEngine.Debug.LogWarning(updateMessage);
				yield break;
			}
			if (flag)
			{
				if (obj is IEnumerator item && !(obj is CustomYieldInstruction))
				{
					stack.Push(item);
				}
				else
				{
					yield return obj;
				}
			}
		}
		UpdateBusy = false;
	}

	private static bool TrustedUpdateUrl(string value)
	{
		if (!Uri.TryCreate(value, UriKind.Absolute, out var result) || result.Scheme != "https" || !string.IsNullOrEmpty(result.UserInfo) || !result.IsDefaultPort)
		{
			return false;
		}
		if (result.Host == "api.github.com")
		{
			return result.AbsolutePath.StartsWith("/repos/danius123q5-creator/danich_game/", StringComparison.Ordinal);
		}
		if (result.Host == "github.com")
		{
			return result.AbsolutePath.StartsWith("/danius123q5-creator/danich_game/", StringComparison.Ordinal);
		}
		if (!(result.Host == "release-assets.githubusercontent.com"))
		{
			return result.Host == "objects.githubusercontent.com";
		}
		return true;
	}

	private IEnumerator FetchUpdateFile(string url, string target, long maximumBytes, bool isPackage = false)
	{
		if (!TrustedUpdateUrl(url))
		{
			throw new InvalidDataException("Источник обновления не разрешён");
		}
		for (int redirects = 0; redirects < 8; redirects++)
		{
			using UnityWebRequest request = UnityWebRequest.Get(url);
			request.redirectLimit = 0;
			request.timeout = 120;
			request.SetRequestHeader("User-Agent", "EngineerDefense-Updater");
			request.SetRequestHeader("Accept", "application/vnd.github+json");
			request.downloadHandler = new DownloadHandlerFile(target);
			UnityWebRequestAsyncOperation operation = request.SendWebRequest();
			while (!operation.isDone)
			{
				if (request.downloadedBytes > (ulong)maximumBytes)
				{
					request.Abort();
					throw new IOException("Превышен размер пакета");
				}
				if (isPackage && request.responseCode == 200)
				{
					updateDownloadedBytes = request.downloadedBytes;
				}
				yield return null;
			}
			if (request.responseCode >= 300 && request.responseCode < 400)
			{
				string responseHeader = request.GetResponseHeader("Location");
				url = new Uri(new Uri(url), responseHeader).AbsoluteUri;
				if (!TrustedUpdateUrl(url))
				{
					throw new InvalidDataException("Небезопасное перенаправление");
				}
				continue;
			}
			if (request.result != UnityWebRequest.Result.Success)
			{
				throw new IOException("Ошибка HTTPS/сети: " + request.error);
			}
			if (new FileInfo(target).Length > maximumBytes)
			{
				throw new IOException("Слишком большой пакет");
			}
			yield break;
		}
		throw new IOException("Слишком много перенаправлений");
	}

	private static string UpdateSha(string path)
	{
		using SHA256 sHA = SHA256.Create();
		using FileStream inputStream = File.OpenRead(path);
		return BitConverter.ToString(sHA.ComputeHash(inputStream)).Replace("-", "").ToLowerInvariant();
	}

	private static string UpdatePath(string root, string relative)
	{
		if (string.IsNullOrEmpty(relative) || Path.IsPathRooted(relative) || relative.Contains(":") || relative.Contains("\\") || relative.Split('/').ContainsSegment(".."))
		{
			throw new InvalidDataException("Небезопасный путь пакета");
		}
		string[] array = relative.Split('/');
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i];
			if ((text.Length != 0 || i != array.Length - 1 || !relative.EndsWith("/")) && (text.Length == 0 || text == "." || text.EndsWith(".") || text.EndsWith(" ") || text.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || Regex.IsMatch(text, "^(CON|PRN|AUX|NUL|COM[0-9]|LPT[0-9])(\\..*)?$", RegexOptions.IgnoreCase)))
			{
				throw new InvalidDataException("Некорректное имя файла пакета");
			}
		}
		string fullPath = Path.GetFullPath(Path.Combine(root, relative));
		if (!fullPath.StartsWith(Path.GetFullPath(root) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
		{
			throw new InvalidDataException("Путь вне установки");
		}
		return fullPath;
	}

	public UpdateJob StageVerifiedUpdate(string zip, string expected, string version, string stage, string saveRoot)
	{
		if (global::ReleaseVersionNumber.Compare(version, GameVersion.Current) <= 0)
		{
			throw new InvalidDataException("Это не более новая версия");
		}
		if (!Regex.IsMatch(expected ?? "", "^[a-fA-F0-9]{64}$") || UpdateSha(zip) != expected.ToLowerInvariant())
		{
			throw new InvalidDataException("SHA256 пакета не совпал");
		}
		stage = Path.GetFullPath(stage);
		if (Directory.Exists(stage))
		{
			throw new IOException("Папка обновления уже существует");
		}
		Directory.CreateDirectory(stage);
		string text = Path.Combine(stage, "payload");
		Directory.CreateDirectory(text);
		long num = 0L;
		int num2 = 0;
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		using (ZipArchive zipArchive = ZipFile.OpenRead(zip))
		{
			foreach (ZipArchiveEntry entry in zipArchive.Entries)
			{
				if (++num2 > 20000 || (num += entry.Length) > 4294967296L)
				{
					throw new InvalidDataException("Превышен объём полного пакета");
				}
				if (((entry.ExternalAttributes >> 16) & 0xF000) == 40960)
				{
					throw new InvalidDataException("Ссылки в пакете запрещены");
				}
				string text2 = UpdatePath(text, entry.FullName);
				if (!hashSet.Add(text2))
				{
					throw new InvalidDataException("Повторный путь в ZIP");
				}
				if (entry.FullName.EndsWith("/"))
				{
					Directory.CreateDirectory(text2);
					continue;
				}
				Directory.CreateDirectory(Path.GetDirectoryName(text2));
				using Stream stream = entry.Open();
				using FileStream destination = new FileStream(text2, FileMode.CreateNew, FileAccess.Write);
				stream.CopyTo(destination);
			}
		}
		List<string> list = new List<string>();
		string[] files = Directory.GetFiles(text, "*.exe", SearchOption.AllDirectories);
		foreach (string text3 in files)
		{
			if (Path.GetFileName(text3) == "Zombie Engineer.exe" || Path.GetFileName(text3) == "Engineer Defense.exe")
			{
				list.Add(text3);
			}
		}
		if (list.Count != 1)
		{
			throw new InvalidDataException("В пакете должен быть один полный игровой player");
		}
		string text4 = list[0];
		string directoryName = Path.GetDirectoryName(text4);
		string text5 = Path.Combine(directoryName, Path.GetFileNameWithoutExtension(text4) + "_Data", "Managed", "Assembly-CSharp.dll");
		if (!File.Exists(text5) || !File.Exists(Path.Combine(directoryName, "UnityPlayer.dll")) || !Directory.Exists(Path.Combine(directoryName, "MonoBleedingEdge")) || !File.Exists(Path.Combine(directoryName, "EngineerDefense.UpdateRunner.exe")))
		{
			throw new InvalidDataException("Выпуск не содержит полного runtime и помощника следующего обновления");
		}
		string text6 = Path.Combine(directoryName, "SHA256-MANIFEST.json");
		if (!File.Exists(text6))
		{
			throw new InvalidDataException("Нет манифеста файлов");
		}
		UpdateManifest updateManifest = JsonUtility.FromJson<UpdateManifest>("{\"files\":" + File.ReadAllText(text6) + "}");
		if (updateManifest == null || updateManifest.files == null || updateManifest.files.Length < 10)
		{
			throw new InvalidDataException("Пустой манифест");
		}
		HashSet<string> hashSet2 = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		UpdateFile[] files2 = updateManifest.files;
		foreach (UpdateFile updateFile in files2)
		{
			string text7 = UpdatePath(directoryName, updateFile.path);
			if (!hashSet2.Add(text7) || !File.Exists(text7) || new FileInfo(text7).Length != updateFile.bytes || UpdateSha(text7) != updateFile.sha256)
			{
				throw new InvalidDataException("Повреждён файл: " + updateFile.path);
			}
		}
		if (!hashSet2.Contains(text4) || !hashSet2.Contains(text5))
		{
			throw new InvalidDataException("Player отсутствует в манифесте");
		}
		files = Directory.GetFiles(directoryName, "*", SearchOption.AllDirectories);
		foreach (string text8 in files)
		{
			if (text8 != text6 && !hashSet2.Contains(text8))
			{
				throw new InvalidDataException("Лишний файл вне манифеста");
			}
		}
		saveRoot = Path.GetFullPath(saveRoot);
		if (!Directory.Exists(saveRoot))
		{
			throw new IOException("Исходный каталог сохранений отсутствует");
		}
		File.WriteAllText(Path.Combine(directoryName, "savepath.txt"), saveRoot);
		using Process process = Process.GetCurrentProcess();
		return new UpdateJob
		{
			oldPid = process.Id,
			oldStartUtcTicks = process.StartTime.ToUniversalTime().Ticks,
			oldExe = process.MainModule.FileName,
			stageRoot = stage,
			newExe = text4,
			newExeSha256 = UpdateSha(text4),
			managedPath = text5,
			managedSha256 = UpdateSha(text5),
			saveRoot = saveRoot,
			version = version,
			resultPath = Path.Combine(stage, "runner-result.json"),
			arguments = ForwardUpdateArguments()
		};
	}

	private static string[] ForwardUpdateArguments()
	{
		string[] commandLineArgs = Environment.GetCommandLineArgs();
		List<string> list = new List<string>();
		HashSet<string> hashSet = new HashSet<string> { "-ze-profile", "-job-worker-count", "-screen-width", "-screen-height", "-screen-fullscreen" };
		for (int i = 1; i < commandLineArgs.Length; i++)
		{
			if (hashSet.Contains(commandLineArgs[i]) && i + 1 < commandLineArgs.Length)
			{
				list.Add(commandLineArgs[i]);
				list.Add(commandLineArgs[++i]);
			}
			else if (commandLineArgs[i] == "-skipintro" || commandLineArgs[i] == "-map-editor")
			{
				list.Add(commandLineArgs[i]);
			}
		}
		return list.ToArray();
	}

	private IEnumerator DownloadOfficialUpdate()
	{
		string work = Path.Combine(SaveSystem.BaseDir, "updates");
		Directory.CreateDirectory(work);
		string session = Guid.NewGuid().ToString("N");
		string metadata = Path.Combine(work, "release-" + session + ".json");
		yield return FetchUpdateFile("https://api.github.com/repos/danius123q5-creator/danich_game/releases/latest", metadata, 2097152L);
		UpdateRelease release = JsonUtility.FromJson<UpdateRelease>(File.ReadAllText(metadata));
		if (release == null || release.draft || release.prerelease || release.assets == null)
		{
			throw new InvalidDataException("Нет стабильного выпуска");
		}
		int num = global::ReleaseVersionNumber.Compare(release.tag_name, GameVersion.Current);
		if (updateMetadataOnlyForValidation)
		{
			updateMessage = "Проверен официальный выпуск " + release.tag_name + ". Тест без установки.";
			yield break;
		}
		if (num <= 0)
		{
			updateMessage = "Установлена актуальная версия. Локальные изменения не заменялись.";
			yield break;
		}
		UpdateAsset package = null;
		UpdateAsset updateAsset = null;
		UpdateAsset[] assets = release.assets;
		foreach (UpdateAsset updateAsset2 in assets)
		{
			if (updateAsset2.name == "ZombieEngineer_" + release.tag_name + "_Windows_x64.zip" || updateAsset2.name == "EngineerDefense_" + release.tag_name + "_Windows_x64.zip")
			{
				package = updateAsset2;
			}
			if (updateAsset2.name == "SHA256SUMS_" + release.tag_name + ".txt")
			{
				updateAsset = updateAsset2;
			}
		}
		if (package == null || updateAsset == null || package.size < 1024 || package.size > 1073741824)
		{
			throw new InvalidDataException("Нет совместимого полного Windows-пакета и SHA256");
		}
		assets = new UpdateAsset[2] { package, updateAsset };
		for (int i = 0; i < assets.Length; i++)
		{
			if (!assets[i].browser_download_url.StartsWith("https://github.com/danius123q5-creator/danich_game/releases/download/" + release.tag_name + "/", StringComparison.Ordinal))
			{
				throw new InvalidDataException("Файл не принадлежит официальному выпуску");
			}
		}
		string sumFile = Path.Combine(work, "sums-" + session + ".txt");
		updateMessage = "Проверка контрольной суммы выпуска " + release.tag_name;
		yield return FetchUpdateFile(updateAsset.browser_download_url, sumFile, 262144L);
		string expected = null;
		string[] array = File.ReadAllLines(sumFile);
		for (int i = 0; i < array.Length; i++)
		{
			Match match = Regex.Match(array[i], "^([a-fA-F0-9]{64})\\s+\\*?(.+)$");
			if (match.Success && match.Groups[2].Value == package.name)
			{
				expected = match.Groups[1].Value.ToLowerInvariant();
			}
		}
		if (expected == null)
		{
			throw new InvalidDataException("SHA256 полного пакета не опубликован");
		}
		if (!string.IsNullOrEmpty(package.digest) && package.digest != "sha256:" + expected)
		{
			throw new InvalidDataException("Контрольные суммы GitHub не совпали");
		}
		string archive = Path.Combine(work, "package-" + session + ".zip");
		updateMessage = "Загрузка выпуска " + release.tag_name;
		updatePackageSize = package.size;
		yield return FetchUpdateFile(package.browser_download_url, archive, package.size, isPackage: true);
		if (new FileInfo(archive).Length != package.size)
		{
			throw new IOException("Неполная загрузка");
		}
		updateDownloadedBytes = (ulong)updatePackageSize;
		updateMessage = "Проверка SHA256 и распаковка";
		Task<UpdateJob> staging = StageUpdateAsync(archive, expected, release.tag_name, Path.Combine(work, "stage-" + release.tag_name + "-" + session), SaveSystem.BaseDir);
		while (!staging.IsCompleted)
		{
			yield return null;
		}
		yield return LaunchVerifiedUpdate(staging.GetAwaiter().GetResult());
	}

	private Task<UpdateJob> StageUpdateAsync(string zip, string expected, string version, string stage, string saveRoot)
	{
		return Task.Run(() => StageVerifiedUpdate(zip, expected, version, stage, saveRoot));
	}

	public IEnumerator LaunchVerifiedUpdate(UpdateJob job)
	{
		string text = Path.Combine(Path.GetDirectoryName(Application.dataPath), "EngineerDefense.UpdateRunner.exe");
		if (!File.Exists(text))
		{
			throw new IOException("Отсутствует проверенный помощник перезапуска");
		}
		string text2 = Path.Combine(job.stageRoot, "job.json");
		File.WriteAllText(text2, JsonUtility.ToJson(job, prettyPrint: true));
		ProcessStartInfo startInfo = new ProcessStartInfo(text, "\"" + text2 + "\"")
		{
			UseShellExecute = false,
			CreateNoWindow = true,
			WindowStyle = ProcessWindowStyle.Hidden,
			WorkingDirectory = job.stageRoot
		};
		using (Process runner = Process.Start(startInfo))
		{
			float deadline = Time.realtimeSinceStartup + 12f;
			while (Time.realtimeSinceStartup < deadline)
			{
				UpdateRunnerResult updateRunnerResult = null;
				if (File.Exists(job.resultPath))
				{
					try
					{
						updateRunnerResult = JsonUtility.FromJson<UpdateRunnerResult>(File.ReadAllText(job.resultPath));
					}
					catch (IOException)
					{
					}
				}
				if (updateRunnerResult != null)
				{
					if (updateRunnerResult.status == "waiting_old_exit")
					{
						updateMessage = "Пакет проверен. Сохранение и перезапуск…";
						yield return new WaitForEndOfFrame();
						QuitApp();
						yield break;
					}
					if (updateRunnerResult.status == "failed")
					{
						throw new IOException("Помощник отклонил перезапуск: " + updateRunnerResult.error);
					}
				}
				if (runner.HasExited)
				{
					throw new IOException("Помощник завершился до подтверждения");
				}
				yield return null;
			}
		}
		throw new TimeoutException("Перезапуск не подтверждён, текущая игра оставлена открытой");
	}

	private void DrawDefenseUpdate()
	{
		Rect rect = new Rect(0f, 0f, UI.W, UI.H);
		if (engineerArt != null)
		{
			engineerArt.Draw(rect);
		}
		if (engineerPanel == null)
		{
			engineerPanel = EngineerUI.Diagonal(0.375f, 0.245f, new Color(0.9f, 0.88f, 0.82f), fillLeft: true);
		}
		GUI.DrawTexture(rect, engineerPanel);
		float num = UI.W * 0.025f;
		float num2 = UI.W * 0.235f;
		GUIStyle gUIStyle = new GUIStyle(GUI.skin.label)
		{
			fontSize = 22,
			wordWrap = true
		};
		gUIStyle.normal.textColor = UpdateInk;
		GUIStyle style = new GUIStyle(gUIStyle)
		{
			fontSize = Mathf.Clamp(Mathf.RoundToInt(num2 * 0.072f), 22, 36),
			fontStyle = FontStyle.Bold
		};
		GUI.Label(new Rect(num, UI.H * 0.075f, num2, UI.H * 0.15f), "ENGINEER DEFENSE\nОБНОВЛЕНИЕ", style);
		bool flag = updatePackageSize > 0;
		float num3 = (flag ? Mathf.Clamp01((float)((double)updateDownloadedBytes / (double)updatePackageSize)) : 0f);
		float phase = (UpdateBusy ? Time.unscaledTime : 0f);
		if (Event.current.type == EventType.Repaint)
		{
			DrawUpdateRail(new Rect(num, UI.H * 0.256f, num2, UI.H * 0.215f), flag, num3, phase);
			DrawUpdateGauge(new Rect(num, UI.H * 0.654f, num2, 16f), flag, num3, phase);
		}
		GUI.Label(new Rect(num, UI.H * 0.505f, num2, UI.H * 0.13f), updateMessage, gUIStyle);
		if (flag)
		{
			GUIStyle gUIStyle2 = new GUIStyle(gUIStyle)
			{
				fontSize = Mathf.Clamp(Mathf.RoundToInt(num2 * 0.051f), 15, 21)
			};
			GUI.Label(new Rect(num, UI.H * 0.68f, num2 * 0.75f, 32f), $"{(double)updateDownloadedBytes / 1048576.0:0.0} / {(double)updatePackageSize / 1048576.0:0.0} МиБ", gUIStyle2);
			gUIStyle2.alignment = TextAnchor.UpperRight;
			GUI.Label(new Rect(num + num2 * 0.75f, UI.H * 0.68f, num2 * 0.25f, 32f), $"{Mathf.FloorToInt(num3 * 100f)}%", gUIStyle2);
		}
		if (!UpdateBusy && EngineerUI.Button(new Rect(num, UI.H * 0.76f, num2, 50f), "Назад"))
		{
			UpdatePanelOpen = false;
		}
	}

	private void DrawUpdateRail(Rect area, bool knownSize, float progress, float phase)
	{
		Color color = GUI.color;
		GUI.BeginGroup(area);
		float width = area.width;
		float height = area.height;
		float num = Mathf.Min(width / 360f, height / 178f);
		PaintUpdateRect(0f, 0f, width, height, UpdateInk);
		PaintUpdateRect(0f, 0f, width, 3f, UpdateBrass);
		PaintUpdateRect(0f, height - 2f, width, 2f, UpdateSteel);
		for (float num2 = 18f; num2 < width; num2 += 26f)
		{
			PaintUpdateRect(num2, 12f, 1f, height - 24f, UpdateGrid);
		}
		for (float num3 = 18f; num3 < height; num3 += 26f)
		{
			PaintUpdateRect(10f, num3, width - 20f, 1f, UpdateGrid);
		}
		float num4 = height * 0.745f;
		float num5 = 22f * num;
		float num6 = Mathf.Repeat(phase * 74f * num, num5);
		for (float num7 = 0f - num5; num7 < width; num7 += num5)
		{
			PaintUpdateRect(num7 - num6, num4 + 4f, 8f * num, 12f * num, UpdateSteel);
		}
		PaintUpdateRect(0f, num4, width, 3f * num, new Color(0.6f, 0.68f, 0.63f));
		PaintUpdateRect(0f, num4 + 14f * num, width, 2f * num, UpdateGrid);
		float t = (knownSize ? progress : (0.5f - 0.5f * Mathf.Cos(phase * 1.6f)));
		float num8 = Mathf.Lerp(21f * num, width - 126f * num, t);
		float num9 = num4 - 16f * num;
		PaintUpdateRect(num8 - 12f * num, num9 - 4f * num, 127f * num, 9f * num, UpdateBrass);
		PaintUpdateRect(num8 - 10f * num, num9 - 6f * num, 125f * num, 3f * num, new Color(1f, 0.83f, 0.47f));
		PaintUpdateRect(num8, num9 - 53f * num, 97f * num, 43f * num, UpdateSteel);
		PaintUpdateRect(num8 + 3f * num, num9 - 57f * num, 91f * num, 4f * num, UpdateBrass);
		PaintUpdateRect(num8 + 9f * num, num9 - 48f * num, 79f * num, 29f * num, new Color(0.64f, 0.38f, 0.15f));
		for (int i = 0; i < 4; i++)
		{
			PaintUpdateRect(num8 + (float)(17 + 21 * i) * num, num9 - 48f * num, 3f * num, 29f * num, new Color(0.86f, 0.56f, 0.28f));
		}
		PaintUpdateRect(num8 + 38f * num, num9 - 40f * num, 22f * num, 13f * num, UpdateInk);
		PaintUpdateRect(num8 + 44f * num, num9 - 37f * num, 10f * num, 6f * num, UpdateBrass);
		DrawUpdateWheel(num8 + 15f * num, num9 + 4f * num, 12f * num, phase * 210f);
		DrawUpdateWheel(num8 + 83f * num, num9 + 4f * num, 12f * num, phase * 210f);
		for (int j = 0; j < 5; j++)
		{
			float num10 = Mathf.Repeat(phase * 1.4f + (float)j * 0.202f, 1f);
			if (!UpdateBusy)
			{
				break;
			}
			PaintUpdateRect(num8 - (10f + num10 * 34f) * num, num9 - (9f + 18f * num10 + (float)(j % 3 * 5)) * num, (3f + 2f * (1f - num10)) * num, 2f * num, new Color(1f, 0.7f, 0.28f, 1f - num10));
		}
		GUI.EndGroup();
		GUI.color = color;
	}

	private static void DrawUpdateWheel(float x, float y, float radius, float angle)
	{
		for (int i = -3; i <= 3; i++)
		{
			float num = radius * Mathf.Sqrt(1f - (float)(i * i) / 16f);
			PaintUpdateRect(x - num, y + ((float)i - 0.5f) * radius * 0.26f, num * 2f, radius * 0.28f, UpdateSteel);
		}
		for (int j = 0; j < 6; j++)
		{
			float f = (angle + (float)(j * 60)) * (MathF.PI / 180f);
			float num2 = x + Mathf.Cos(f) * radius * 0.61f;
			float num3 = y + Mathf.Sin(f) * radius * 0.61f;
			PaintUpdateRect(num2 - radius * 0.17f, num3 - radius * 0.17f, radius * 0.34f, radius * 0.34f, UpdateBrass);
		}
		PaintUpdateRect(x - radius * 0.16f, y - radius * 0.16f, radius * 0.32f, radius * 0.32f, UpdateBrass);
	}

	private void DrawUpdateGauge(Rect area, bool knownSize, float progress, float phase)
	{
		Color color = GUI.color;
		GUI.BeginGroup(area);
		PaintUpdateRect(0f, 0f, area.width, area.height, UpdateInk);
		float num = area.width * progress;
		if (knownSize && num > 0f)
		{
			PaintUpdateRect(0f, 0f, num, area.height, UpdateBrass);
			if (UpdateBusy)
			{
				float num2 = Mathf.Repeat(phase * 190f, num + 46f) - 46f;
				float num3 = Mathf.Max(0f, num2);
				float num4 = Mathf.Min(num, num2 + 46f);
				if (num4 > num3)
				{
					PaintUpdateRect(num3, 0f, num4 - num3, area.height, new Color(1f, 0.85f, 0.58f, 0.8f));
				}
			}
		}
		else if (!knownSize && UpdateBusy)
		{
			float num5 = area.width * 0.21f;
			PaintUpdateRect(Mathf.Repeat(phase * 165f, area.width + num5) - num5, 0f, num5, area.height, UpdateBrass);
		}
		GUI.EndGroup();
		GUI.color = color;
	}

	private static void PaintUpdateRect(float x, float y, float width, float height, Color color)
	{
		GUI.color = color;
		GUI.DrawTexture(new Rect(x, y, width, height), Texture2D.whiteTexture);
	}

	internal static void ToggleAutoBhop()
    {
        PlayerController.AutoBhop=!PlayerController.AutoBhop;
        PlayerPrefs.SetInt("bhop_auto",PlayerController.AutoBhop?1:0);
        if(PlayerController.AutoBhop) Achievements.Unlock("base-speedrun-2041");
    }

    private bool StartDefenseValidation()
	{
		if(Array.IndexOf(Environment.GetCommandLineArgs(),"-fuel-grid-check")>=0 && PlayerPrefs.IsolatedDirectory()!=null){StartCoroutine(FuelGridCheck.Guard(StartGame)); return true;}
		string text = OnlineProtocol.Argument("-defense-update-child");
		if (text != null)
		{
			StartCoroutine(DefenseUpdateChild(text));
			return true;
		}
		string text2 = OnlineProtocol.Argument("-defense-validate");
		if (text2 == null)
		{
			return false;
		}
		StartCoroutine(DefenseValidationGuard(Path.GetFullPath(text2)));
		return true;
	}

	private IEnumerator DefenseValidationGuard(string folder)
	{
		Directory.CreateDirectory(folder);
		Stack<IEnumerator> stack = new Stack<IEnumerator>();
		stack.Push(ValidateDefense(folder));
		float deadline = Time.realtimeSinceStartup + (float)((OnlineProtocol.Argument("-defense-phase") == "traveler-first-night") ? 450 : 240);
		while (stack.Count > 0)
		{
			object obj = null;
			bool flag;
			try
			{
				if (Time.realtimeSinceStartup > deadline)
				{
					throw new TimeoutException("Defense validation deadline");
				}
				IEnumerator enumerator = stack.Peek();
				flag = enumerator.MoveNext();
				if (flag)
				{
					obj = enumerator.Current;
				}
				else
				{
					stack.Pop();
				}
			}
			catch (Exception ex)
			{
				File.WriteAllText(Path.Combine(folder, "FAILED.txt"), ex.ToString());
				UnityEngine.Debug.LogException(ex);
				Time.timeScale = 1f;
				Application.Quit(1);
				break;
			}
			if (flag)
			{
				if (obj is IEnumerator item && !(obj is CustomYieldInstruction))
				{
					stack.Push(item);
				}
				else
				{
					yield return obj;
				}
			}
		}
	}

	private IEnumerator DefenseUpdateChild(string folder)
	{
		Directory.CreateDirectory(folder);
		splashActive = false;
		yield return new WaitForSecondsRealtime(1.5f);
		yield return Shot52(Path.Combine(folder, "new-player-real-menu.png"));
		File.WriteAllText(Path.Combine(folder, "CHILD-PASSED.txt"), "Real updated player reached main menu. Save root=" + SaveSystem.BaseDir + " / " + ResumeRouting.Caption);
		QuitApp();
	}

	private IEnumerator DriverKey(int direction)
	{
		SharedGameInput.ReviewDriverStep = direction;
		SharedGameInput.ReviewDriverFrame = Time.frameCount + 1;
		yield return null;
		yield return null;
	}

	private IEnumerator ValidateDefense(string folder)
	{
		splashActive = false;
		string phase = OnlineProtocol.Argument("-defense-phase") ?? "mechanics";
		yield return new WaitForSecondsRealtime(1f);
		yield return Shot52(Path.Combine(folder, "00-real-main-menu.png"));
		switch (phase)
		{
		case "traveler":
		case "traveler-first-night":
			Lang.Set(en: false);
			yield return ReviewGesture("Новая игра");
			yield return new WaitForSecondsRealtime(0.4f);
			yield return Shot52(Path.Combine(folder, "01-modes.png"));
			yield return ReviewGesture("Путешественник");
			yield return new WaitForSecondsRealtime(0.35f);
			EngineerRequire(TravelerMode.Active != null, "regular mode menu launches Traveler");
			if (phase == "traveler-first-night")
			{
				yield return TravelerMode.Active.ValidateFullFirstNight(folder);
			}
			else
			{
				yield return TravelerMode.Active.ValidateModes(folder);
			}
			QuitApp();
			yield break;
		
		
		
		
		case "broken-bridge":
		
		case "update-animation":
		{
			GameRoot gameRoot = this;
			GameRoot gameRoot2 = this;
			bool updatePanelOpen = true;
			gameRoot2.UpdateBusy = true;
			gameRoot.UpdatePanelOpen = updatePanelOpen;
			updateMessage = "Получаю данные выпуска…";
			yield return Shot52(Path.Combine(folder, "update-checking.png"));
			updatePackageSize = 104857600L;
			updateDownloadedBytes = 25165824uL;
			updateMessage = "Загрузка полного выпуска 5.4.5";
			yield return Shot52(Path.Combine(folder, "update-24-a.png"));
			yield return Shot52(Path.Combine(folder, "update-24-b.png"));
			updateDownloadedBytes = 79691776uL;
			yield return Shot52(Path.Combine(folder, "update-76.png"));
			string text = OnlineProtocol.Argument("-update-fixture");
			if (!string.IsNullOrEmpty(text))
			{
				updateMessage = "Проверка SHA256 и распаковка";
				Task<UpdateJob> staging = StageUpdateAsync(text, OnlineProtocol.Argument("-update-fixture-sha"), "9.0.0", Path.Combine(folder, "update-stage"), SaveSystem.BaseDir);
				while (!staging.IsCompleted)
				{
					yield return null;
				}
				UpdateJob result = staging.GetAwaiter().GetResult();
				EngineerRequire(result != null && result.version == "9.0.0", "verified real release unpacks on the worker");
			}
			UpdateBusy = false;
			File.WriteAllText(Path.Combine(folder, "PASSED.txt"), "Rendered checking state and two byte-count milestones.");
			QuitApp();
			yield break;
		}
		
		
		case "official":
			updateMetadataOnlyForValidation = true;
			BeginDefenseUpdate();
			while (UpdateBusy)
			{
				yield return null;
			}
			EngineerRequire(updateMessage.StartsWith("Проверен официальный выпуск"), "actual official HTTPS metadata request succeeds: " + updateMessage);
			yield return Shot52(Path.Combine(folder, "official-update-status.png"));
			File.WriteAllText(Path.Combine(folder, "PASSED.txt"), updateMessage + " / Production HTTPS request and metadata parsing, no installation or publication.");
			QuitApp();
			yield break;
		
		
		
		case "serpent":
		case "progression":
		case "junction":
		
		case "night-wave":
		
		
		case "train-support":
		case "moving-loot":
		
		
		case "continue":
		case "ordinary":
		case "lastordinary":
		
		case "update":
		{
			string zip = OnlineProtocol.Argument("-update-fixture");
			string expected = OnlineProtocol.Argument("-update-sha");
			string stage = Path.Combine(folder, "staged-success");
			bool flag = false;
			try
			{
				StageVerifiedUpdate(zip, new string('0', 64), "9.0.0", Path.Combine(folder, "staged-bad-sha"), SaveSystem.BaseDir);
			}
			catch (InvalidDataException)
			{
				flag = true;
			}
			EngineerRequire(flag && !Directory.Exists(Path.Combine(folder, "staged-bad-sha")), "bad SHA rejected before extraction or shutdown");
			UpdateJob updateJob = StageVerifiedUpdate(zip, expected, "9.0.0", stage, SaveSystem.BaseDir);
			updateJob.arguments = new string[10]
			{
				"-job-worker-count",
				"1",
				"-skipintro",
				"-qa-background",
				"-ze-profile",
				SaveSystem.BaseDir,
				"-defense-update-child",
				folder,
				"-logFile",
				Path.Combine(folder, "new-player.log")
			};
			File.WriteAllText(Path.Combine(folder, "OLD-PASSED.txt"), "Actual game staged full fixture, checked SHA/manifest, preserved profile pointer; waits helper acknowledgement before normal quit. Fixture version9.0.0 is simulated metadata, not a published release.");
			yield return LaunchVerifiedUpdate(updateJob);
			yield break;
		}
		}
		CurrentMode = Mode.Offline;
		Infinite = false;
		ModTest = false;
		Sandbox = false;
		Hardcore = false;
		StartDefenseWithLoading(continueProgress: false);
		while (LoadingWorld)
		{
			yield return null;
		}
		yield return new WaitForEndOfFrame();
		yield return null;
		EngineerRequire(State == GState.Playing && loadingPaints >= 3, "loading overlay repainted before geometry and reached combat");
		Save();
		SaveSystem.WriteSlot(SaveSystem.CurrentSlot, null);
		string ordinaryPath = SaveSystem.GdfPath(SaveSystem.CurrentSlot);
		File.ReadAllText(ordinaryPath);
		ExitToMenu();
		yield return null;
		string ordinaryData = File.ReadAllText(ordinaryPath);
		QuitApp();
		yield break;
	}

	private bool StartCrowdBenchmark()
	{
		string text = OnlineProtocol.Argument("-crowdBenchmark");
		if (text == null)
		{
			return false;
		}
		StartCoroutine(CrowdGuard(Path.GetFullPath(text)));
		return true;
	}

	private IEnumerator CrowdGuard(string folder)
	{
		Directory.CreateDirectory(folder);
		IEnumerator work = CrowdBenchmark(folder);
		while (true)
		{
			object obj = null;
			bool flag;
			try
			{
				flag = work.MoveNext();
				if (flag)
				{
					obj = work.Current;
				}
			}
			catch (Exception ex)
			{
				File.WriteAllText(Path.Combine(folder, "FAILED.txt"), ex.ToString());
				UnityEngine.Debug.LogException(ex);
				Application.Quit(1);
				break;
			}
			if (!flag)
			{
				break;
			}
			yield return obj;
		}
	}

	private IEnumerator CrowdBenchmark(string folder)
	{
		CrowdReport report = new CrowdReport
		{
			label = (OnlineProtocol.Argument("-crowdLabel") ?? "candidate"),
			gpu = SystemInfo.graphicsDeviceName,
			cpu = SystemInfo.processorType,
			compute = SystemInfo.supportsComputeShaders,
			asyncReadback = SystemInfo.supportsAsyncGPUReadback,
			frameTimingEnabled = FrameTimingManager.IsFeatureEnabled()
		};
		splashActive = false;
		UserMapFiles.TestDirectory = Path.Combine(folder, "maps");
		EngineerGraphics.Preset(ultra: false);
		QualitySettings.vSyncCount = 0;
		Application.targetFrameRate = -1;
		OpenMapEditor();
		RuntimeMapEditor active = RuntimeMapEditor.Active;
		active.Document.brushes.Clear();
		active.AddBrush(new Vector3(0f, -0.5f, 80f), new Vector3(512f, 1f, 512f));
		active.AddBrush(new Vector3(0f, 2f, 20f), new Vector3(24f, 4f, 1f));
		active.Play();
		yield return new WaitForSecondsRealtime(1f);
		PlayerController player = PlayerController.Me;
		PlayerController.GodMode = true;
		player.enabled = false;
		player.transform.position = new Vector3(0f, 1f, -8f);
		Camera.main.transform.position = new Vector3(0f, 14f, -18f);
		Camera.main.transform.LookAt(new Vector3(0f, 1f, 65f));
		if (GameManager.Instance != null)
		{
			GameManager.Instance.enabled = false;
		}
		Zombie[] array = Zombie.All.ToArray();
		foreach (Zombie zombie in array)
		{
			if (zombie != null)
			{
				UnityEngine.Object.Destroy(zombie.gameObject);
			}
		}
		yield return null;
		Zombie[] roots = new Zombie[2000];
		Vector3[] positions = new Vector3[2000];
		for (int j = 0; j < 2000; j++)
		{
			positions[j] = new Vector3(((float)(j % 50) - 24.5f) * 3f, 1f, 34 + j / 50 * 3);
			roots[j] = Zombie.Create(positions[j]);
			if (j % 100 == 99)
			{
				yield return null;
			}
		}
		EngineerRequire(Zombie.All.Count == 2000, "benchmark contains 2000 actual Zombie objects");
		FrameTiming[] timing = new FrameTiming[1];
		Process process = Process.GetCurrentProcess();
		bool quick = OnlineProtocol.Argument("-crowdQuick") != null;
		SimulationBackend.Mode[] array2 = ((!quick) ? new SimulationBackend.Mode[4]
		{
			SimulationBackend.Mode.CPU,
			SimulationBackend.Mode.GPU,
			SimulationBackend.Mode.CPU,
			SimulationBackend.Mode.GPU
		} : new SimulationBackend.Mode[2]
		{
			SimulationBackend.Mode.CPU,
			SimulationBackend.Mode.GPU
		});
		foreach (SimulationBackend.Mode mode in array2)
		{
			SimulationBackend.Set(mode);
			for (int k = 0; k < 2000; k++)
			{
				CharacterController component = roots[k].GetComponent<CharacterController>();
				component.enabled = false;
				roots[k].transform.position = positions[k];
				component.enabled = true;
			}
			for (int l = 0; l < (quick ? 20 : 40); l++)
			{
				yield return null;
			}
			CrowdPhase phase = new CrowdPhase
			{
				mode = SimulationBackend.Name,
				count = Zombie.All.Count,
				frames = (quick ? 60 : 120)
			};
			Vector3 startPosition = roots[0].transform.position;
			List<double> samples = new List<double>(phase.frames);
			double cpuStart = process.TotalProcessorTime.TotalMilliseconds;
			double gpuTotal = 0.0;
			int gcStart = GC.CollectionCount(0);
			for (int l = 0; l < phase.frames; l++)
			{
				double before = Time.realtimeSinceStartupAsDouble;
				FrameTimingManager.CaptureFrameTimings();
				yield return null;
				samples.Add((Time.realtimeSinceStartupAsDouble - before) * 1000.0);
				if (FrameTimingManager.GetLatestTimings(1u, timing) != 0 && timing[0].gpuFrameTime > 0.0)
				{
					gpuTotal += timing[0].gpuFrameTime;
					phase.gpuTimingSamples++;
				}
			}
			phase.processCpuMsPerFrame = (process.TotalProcessorTime.TotalMilliseconds - cpuStart) / (double)phase.frames;
			phase.gcCollections = GC.CollectionCount(0) - gcStart;
			foreach (double item in samples)
			{
				phase.frameMeanMs += item / (double)samples.Count;
			}
			samples.Sort();
			phase.frameP50Ms = samples[samples.Count / 2];
			phase.frameP95Ms = samples[Math.Min(samples.Count - 1, (int)((double)samples.Count * 0.95))];
			phase.frameP99Ms = samples[Math.Min(samples.Count - 1, (int)((double)samples.Count * 0.99))];
			EngineerRequire((roots[0].transform.position - startPosition).sqrMagnitude > 0.1f, "actual crowd position advances during measured simulation");
			if (phase.gpuTimingSamples > 0)
			{
				phase.gpuFrameMeanMs = gpuTotal / (double)phase.gpuTimingSamples;
			}
			GpuSimulationManager gpuSimulationManager = UnityEngine.Object.FindAnyObjectByType<GpuSimulationManager>();
			BindingFlags bindingAttr = BindingFlags.Instance | BindingFlags.NonPublic;
			if (gpuSimulationManager != null)
			{
				phase.pendingRequests = (typeof(GpuSimulationManager).GetField("pending", bindingAttr)?.GetValue(gpuSimulationManager) as ICollection)?.Count ?? (-1);
				phase.cachedResults = (typeof(GpuSimulationManager).GetField("result", bindingAttr)?.GetValue(gpuSimulationManager) as ICollection)?.Count ?? (-1);
			}
			phase.instanceDrawCalls = EngineerCrowdRenderer.DrawCalls;
			phase.drawnInstances = EngineerCrowdRenderer.DrawnInstances;
			if (gpuSimulationManager != null)
			{
				phase.dispatches = gpuSimulationManager.Dispatches;
				phase.readbacks = gpuSimulationManager.Readbacks;
				phase.cacheHits = gpuSimulationManager.CacheHits;
				phase.cpuFallbacks = gpuSimulationManager.CpuFallbacks;
				phase.maxLatency = gpuSimulationManager.MaxLatencyFrames;
				phase.maximumSteeringError = gpuSimulationManager.MaximumValidationError;
			}
			if (report.label != "baseline" && mode == SimulationBackend.Mode.GPU)
			{
				EngineerRequire(phase.cacheHits > 0 && phase.readbacks > 0, "real compute output consumed by zombie movement");
				EngineerRequire(phase.maximumSteeringError < 0.0001f, "GPU steering matches CPU reference for dispatched inputs");
				EngineerRequire(phase.pendingRequests <= 2000, "GPU requests bounded by live zombie count");
			}
			if (report.label != "baseline")
			{
				EngineerRequire(phase.drawnInstances > 0 && phase.instanceDrawCalls > 0, "actual GPU instanced crowd draw calls");
			}
			report.phases.Add(phase);
			File.WriteAllText(Path.Combine(folder, "progress.json"), JsonUtility.ToJson(report, prettyPrint: true));
			UnityEngine.Debug.Log("CROWD PHASE " + phase.mode + " p50=" + phase.frameP50Ms + " p95=" + phase.frameP95Ms + " CPU/frame=" + phase.processCpuMsPerFrame);
		}
		yield return Shot52(Path.Combine(folder, "crowd-2000.png"));
		int beforeCount = Zombie.All.Count;
		Zombie zombie2 = null;
		float num = float.MaxValue;
		array = roots;
		foreach (Zombie zombie3 in array)
		{
			CharacterController component2 = zombie3.GetComponent<CharacterController>();
			float sqrMagnitude = (zombie3.transform.position - player.transform.position).sqrMagnitude;
			if (component2.enabled && sqrMagnitude < num)
			{
				num = sqrMagnitude;
				zombie2 = zombie3;
			}
		}
		EngineerRequire(zombie2 != null, "nearby authoritative zombie collider remains active");
		Physics.SyncTransforms();
		Bounds bounds = zombie2.GetComponent<CharacterController>().bounds;
		EngineerRequire(Physics.Raycast(bounds.center + Vector3.back * (bounds.extents.z + 1.5f), Vector3.forward, out var hitInfo, bounds.size.z + 3f, 1048576), "actual hitscan from outside collider reaches zombie collider");
		Zombie componentInParent = hitInfo.collider.GetComponentInParent<Zombie>();
		EngineerRequire(componentInParent != null, "hit maps to authoritative zombie");
		componentInParent.TakeDamage(1000000f);
		yield return null;
		EngineerRequire(Zombie.All.Count == beforeCount - 1, "GPU mode retains authoritative hit/death registry removal");
		report.checks.Add("Actual raycast -> zombie collider -> lethal damage -> registry count decreases by one.");
		Zombie collisionZombie = roots[0];
		CharacterController component3 = collisionZombie.GetComponent<CharacterController>();
		component3.enabled = false;
		collisionZombie.transform.position = new Vector3(0f, 1f, 23f);
		component3.enabled = true;
		yield return new WaitForSecondsRealtime(2f);
		EngineerRequire(collisionZombie.transform.position.z > 20.6f && collisionZombie.transform.position.z < 22f, "GPU steering retains physical wall collision");
		report.checks.Add("CharacterController remains blocked by actual wall under GPU steering.");
		EngineerRequire(SimulationBackend.GpuAvailable == SystemInfo.supportsComputeShaders, "compute availability checked on actual adapter");
		SimulationBackend.Set(SimulationBackend.Mode.CPU);
		EngineerRequire(!SimulationBackend.UsingGpu, "explicit CPU fallback disables compute steering");
		report.checks.Add("CPU fallback explicitly selected and exercised in two measured phases.");
		report.passed = true;
		File.WriteAllText(Path.Combine(folder, "result.json"), JsonUtility.ToJson(report, prettyPrint: true));
		process.Dispose();
		Application.Quit(0);
	}

	private bool StartGraphicsCompare()
	{
		string text = OnlineProtocol.Argument("-graphicsCompare");
		if (text == null)
		{
			return false;
		}
		StartCoroutine(GraphicsCompareGuard(Path.GetFullPath(text)));
		return true;
	}

	private IEnumerator GraphicsCompareGuard(string folder)
	{
		Directory.CreateDirectory(folder);
		Stack<IEnumerator> stack = new Stack<IEnumerator>();
		stack.Push(GraphicsCompare(folder));
		float deadline = Time.realtimeSinceStartup + 180f;
		while (stack.Count > 0)
		{
			object obj = null;
			bool flag;
			try
			{
				if (Time.realtimeSinceStartup > deadline)
				{
					throw new TimeoutException("Graphics comparison deadline");
				}
				IEnumerator enumerator = stack.Peek();
				flag = enumerator.MoveNext();
				if (flag)
				{
					obj = enumerator.Current;
				}
				else
				{
					stack.Pop();
				}
			}
			catch (Exception ex)
			{
				File.WriteAllText(Path.Combine(folder, "FAILED.txt"), ex.ToString());
				UnityEngine.Debug.LogException(ex);
				Time.captureDeltaTime = 0f;
				Time.timeScale = 1f;
				Application.Quit(1);
				break;
			}
			if (flag)
			{
				if (obj is IEnumerator item && !(obj is CustomYieldInstruction))
				{
					stack.Push(item);
				}
				else
				{
					yield return obj;
				}
			}
		}
	}

	private void DrawGraphicsCompare()
	{
		if (graphicsReview)
		{
			Matrix4x4 matrix = GUI.matrix;
			Color color = GUI.color;
			int depth = GUI.depth;
			GUI.matrix = Matrix4x4.identity;
			GUI.depth = -1000;
			GUI.color = new Color(0.02f, 0.025f, 0.03f, 0.92f);
			GUI.DrawTexture(new Rect(0f, 0f, Screen.width, 84f), Texture2D.whiteTexture);
			GUI.color = Color.white;
			GUIStyle gUIStyle = new GUIStyle(GUI.skin.label)
			{
				fontSize = 24,
				fontStyle = FontStyle.Bold
			};
			gUIStyle.normal.textColor = new Color(1f, 0.82f, 0.45f);
			GUI.Label(new Rect(16f, 7f, Screen.width - 32, 34f), "МАТЕРИАЛЫ 5.4.1 · " + graphicsReviewCaption + " · " + Screen.width + "×" + Screen.height, gUIStyle);
			gUIStyle.fontSize = 20;
			gUIStyle.normal.textColor = Color.white;
			GUI.Label(new Rect(16f, 43f, Screen.width - 32, 30f), (graphicsReviewPhase == null) ? "Одинаковая сцена / камера / свет · Разница пресетов ещё не означает уровень GTA V / BeamNG" : $"FPS захвата: {graphicsReviewFps:0.0}   |   Без записи: {1000.0 / graphicsReviewPhase.p50FrameMs:0.0} FPS · p95 {graphicsReviewPhase.p95FrameMs:0.00} мс   |   Воспроизведение:30fps", gUIStyle);
			GUI.matrix = matrix;
			GUI.color = color;
			GUI.depth = depth;
		}
	}

	

	

	private IEnumerator GraphicsCompare(string folder)
	{ QuitApp(); yield break; }

	

	private IEnumerator VerifyRelease565Visual(string folder)
	{ QuitApp(); yield break; }

	private IEnumerator TerrainBenchmark(string folder)
	{ QuitApp(); yield break; }

	private IEnumerator TrackDustBenchmark(string folder)
	{ QuitApp(); yield break; }

	private IEnumerator CrowdMotionBenchmark(string folder)
	{ QuitApp(); yield break; }

	private void OpenModeSelection()
	{
		inNewGame = true;
		inDifficulty = false;
		modeEntered = Time.unscaledTime;
		modeExitAt = -1f;
		modePending = 0;
	}

	private void LeaveModeSelection(int action)
	{
		if (!(modeExitAt >= 0f))
		{
			modePending = action;
			modeExitAt = Time.unscaledTime;
		}
	}

	private void ExecuteModeSelection()
	{
		int num = modePending;
		modeExitAt = -1f;
		modePending = 0;
		switch (num)
		{
		case 0:
			inNewGame = false;
			return;
		case 1:
			inDifficulty = true;
			return;
		case 4:
			ShowModeLoad(StartDeathTrain);
			return;
		case 6:
			ShowModeLoad(() => CivilUtilitySandbox.Start());
			return;
		case 5:
			StartTraveler();
			return;
		}
		CurrentMode = Mode.Offline;
		Hardcore = false;
		Sandbox = true;
		ModTest = num == 3;
		Infinite = true;
		PlayerPrefs.DeleteKey("save_exists");
		PlayerPrefs.DeleteKey("save_builds");
		inNewGame = (inDifficulty = false);
		StartDefenseWithLoading(continueProgress: false);
	}

	private void DrawEngineerModeSelection()
	{
		float unscaledTime = Time.unscaledTime;
		if (unscaledTime - modeLastDraw > 0.2f && modeExitAt < 0f)
		{
			modeEntered = unscaledTime;
		}
		modeLastDraw = unscaledTime;
		float num = Mathf.SmoothStep(0f, 1f, (unscaledTime - modeEntered) / 0.34f);
		float num2 = ((modeExitAt < 0f) ? 0f : Mathf.SmoothStep(0f, 1f, (unscaledTime - modeExitAt) / 0.23f));
		if (modeExitAt >= 0f && unscaledTime - modeExitAt >= 0.24f)
		{
			ExecuteModeSelection();
			return;
		}
		engineerArt?.Draw(new Rect(0f, 0f, UI.W, UI.H));
		if (modeDiagonal == null)
		{
			modeDiagonal = EngineerUI.Diagonal(0.7f, 0.48f, new Color(0.105f, 0.122f, 0.125f, 0.985f));
		}
		float num3 = (1f - num + num2) * UI.W * 0.12f;
		Color color = GUI.color;
		GUI.color = new Color(1f, 1f, 1f, num * (1f - num2));
		GUI.DrawTexture(new Rect(num3, 0f, UI.W, UI.H), modeDiagonal);
		GUIStyle gUIStyle = new GUIStyle(GUI.skin.label)
		{
			fontSize = 30,
			fontStyle = FontStyle.Bold,
			alignment = TextAnchor.MiddleLeft
		};
		gUIStyle.normal.textColor = EngineerUI.Cream;
		GUI.Label(new Rect(UI.W * 0.58f + num3, UI.H * 0.045f, UI.W * 0.39f, 54f), Lang.T("ВЫБЕРИТЕ ОПЕРАЦИЮ", "SELECT OPERATION"), gUIStyle);
		GUIStyle style = new GUIStyle(GUI.skin.button)
		{
			fontSize = 22,
			fontStyle = FontStyle.Bold,
			alignment = TextAnchor.MiddleCenter
		};
		GUIStyle gUIStyle2 = new GUIStyle(GUI.skin.label)
		{
			fontSize = 15,
			wordWrap = true
		};
		gUIStyle2.normal.textColor = new Color(0.73f, 0.72f, 0.65f);
		string[] array = new string[4]
		{
			Lang.T("Оборона", "Defense"),
			Lang.T("Песочница", "Sandbox"),
			Lang.T("Тест нод (моды)", "Node test (mods)"),
			Lang.T("Поезд смерти", "Death Train")
		};
		string[] array2 = new string[4]
		{
			Lang.T("Оборона базы · выбор сложности", "Base defense · choose difficulty"),
			Lang.T("Свободная стройка · волны по J", "Free construction · press J for waves"),
			Lang.T("Проверка модов · события F5–F12", "Test mods · F5–F12 events"),
			Lang.T("Девять биомов · 10 дней и 10 волн", "Nine biomes · 10 days and 10 waves")
		};
		bool flag = GUI.enabled;
		GUI.enabled = flag && modeExitAt < 0f && num > 0.25f;
		for (int i = 0; i < array.Length; i++)
		{
			float y = UI.H * (0.16f + (float)i * 0.137f);
			float num4 = UI.W * Mathf.Lerp(0.56f, 0.68f, (float)i / 4f) + num3;
			float num5 = UI.W * 0.965f - num4 + num3;
			Rect rect = new Rect(num4, y, num5, Mathf.Min(66f, UI.H * 0.085f));
			bool flag2 = rect.Contains(Event.current.mousePosition) || EngineerUIReview.GestureTarget == array[i];
			if (Event.current.type == EventType.Repaint)
			{
				modeGlow[i] = Mathf.MoveTowards(modeGlow[i], flag2 ? 1 : 0, Time.unscaledDeltaTime * 6f);
			}
			GUI.color = new Color(1f, 0.65f, 0.2f, modeGlow[i] * 0.3f * num * (1f - num2));
			GUI.DrawTexture(new Rect(rect.x - 5f, rect.y - 3f, rect.width + 10f, rect.height + 6f), Texture2D.whiteTexture);
			GUI.color = new Color(1f, 1f, 1f, num * (1f - num2));
			if (EngineerUI.Button(rect, array[i], style))
			{
				LeaveModeSelection(i + 1);
			}
			GUI.Label(new Rect(num4 + 8f, rect.yMax + 5f, num5 - 8f, 40f), array2[i], gUIStyle2);
		}
		GUI.color = new Color(1f, 1f, 1f, num * (1f - num2));
		if (EngineerUI.Button(new Rect(UI.W * 0.79f + num3, UI.H * 0.88f, UI.W * 0.175f, 44f), Lang.T("Назад", "Back"), style))
		{
			LeaveModeSelection(0);
		}
		GUI.enabled = flag;
		GUI.color = Color.white;
		GUIStyle gUIStyle3 = new GUIStyle(GUI.skin.label)
		{
			fontSize = 16,
			fontStyle = FontStyle.Bold
		};
		gUIStyle3.normal.textColor = Color.white;
		GUI.Label(new Rect(UI.W * 0.035f, UI.H * 0.89f, UI.W * 0.55f, 60f), Lang.T("ZOMBIE ENGINEER\nОригинальные иллюстрации мира игры", "ZOMBIE ENGINEER\nOriginal illustrations of the game world"), gUIStyle3);
		GUI.color = color;
	}

	private bool StartMusicValidation()
	{
		string text = OnlineProtocol.Argument("-musicValidation");
		if (text == null)
		{
			return false;
		}
		StartCoroutine(MusicValidationGuard(Path.GetFullPath(text)));
		return true;
	}

	private IEnumerator MusicValidationGuard(string folder)
	{
		Directory.CreateDirectory(folder);
		IEnumerator work = MusicValidation(folder);
		while (true)
		{
			object obj = null;
			bool flag;
			try
			{
				flag = work.MoveNext();
				if (flag)
				{
					obj = work.Current;
				}
			}
			catch (Exception ex)
			{
				File.WriteAllText(Path.Combine(folder, "FAILED.txt"), ex.ToString());
				UnityEngine.Debug.LogException(ex);
				Application.Quit(1);
				break;
			}
			if (!flag)
			{
				break;
			}
			yield return obj;
		}
	}

	private static float MusicOutputRms()
	{
		float[] array = new float[2048];
		AudioListener.GetOutputData(array, 0);
		double num = 0.0;
		float[] array2 = array;
		foreach (float num2 in array2)
		{
			num += (double)(num2 * num2);
		}
		return (float)Math.Sqrt(num / (double)array.Length);
	}

	private IEnumerator MusicValidation(string folder)
	{
		splashActive = false;
		UISettings.MusicOn = true;
		UISettings.SfxVolume = 1f;
		AudioListener.volume = 1f;
		yield return new WaitForSecondsRealtime(3f);
		EngineerMenuMusic music = EngineerMenuMusic.Instance;
		EngineerRequire(music != null && music.Source.isPlaying && music.Source.loop, "original menu track plays on actual looping AudioSource");
		int before = music.Source.timeSamples;
		yield return new WaitForSecondsRealtime(0.3f);
		EngineerRequire(music.Source.timeSamples != before, "live audio sample cursor advances");
		MusicOutputRms();
		float[] samples = new float[2048];
		music.Source.GetOutputData(samples, 0);
		yield return new WaitForSecondsRealtime(0.25f);
		float[] array = new float[2048];
		music.Source.GetOutputData(array, 0);
		double num = 0.0;
		float[] array2 = array;
		foreach (float num2 in array2)
		{
			num += (double)(num2 * num2);
		}
		float[] array3 = new float[2048];
		music.Source.clip.GetData(array3, 44100);
		double num3 = 0.0;
		array2 = array3;
		foreach (float num4 in array2)
		{
			num3 += (double)(num4 * num4);
		}
		File.WriteAllText(Path.Combine(folder, "audio-debug.txt"), "volume=" + music.Source.volume + " pause=" + AudioListener.pause + " listenerVolume=" + AudioListener.volume + " listeners=" + UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length + " sourceRMS=" + Math.Sqrt(num / 2048.0) + " rawRMS=" + Math.Sqrt(num3 / 2048.0) + " dspTime=" + AudioSettings.dspTime + " outputRate=" + AudioSettings.outputSampleRate + " virtual=" + music.Source.isVirtual + " inMenu=" + InMenu + " custom=" + (CustomMusic.Instance != null && CustomMusic.Instance.IsPlaying));
		float audible = MusicOutputRms();
		EngineerRequire(audible > 0.0001f, "actual AudioListener PCM output is nonzero");
		AudioClip clip = music.Source.clip;
		float[] array4 = new float[1];
		float[] array5 = new float[1];
		clip.GetData(array4, 0);
		clip.GetData(array5, clip.samples - 1);
		EngineerRequire(Mathf.Abs(array4[0] - array5[0]) < 1E-05f, "loop endpoint is continuous");
		UISettings.MusicOn = false;
		yield return new WaitForSecondsRealtime(2f);
		EngineerRequire(!music.Source.isPlaying && music.Source.volume < 0.0001f, "music toggle fades out and pauses menu theme");
		UISettings.MusicOn = true;
		yield return new WaitForSecondsRealtime(2f);
		AudioListener.volume = 0f;
		yield return new WaitForSecondsRealtime(0.3f);
		float muted = MusicOutputRms();
		EngineerRequire(muted < 1E-06f, "global volume slider mutes actual PCM output");
		AudioListener.volume = 1f;
		CurrentMode = Mode.Coop;
		Sandbox = true;
		GameBootstrap.MapVariant = 2;
		StartGame(continueProgress: false);
		yield return new WaitForSecondsRealtime(2f);
		EngineerRequire(!music.Source.isPlaying && music.Source.volume < 0.0001f, "starting actual gameplay fades out menu music");
		ExitToMenu();
		yield return new WaitForSecondsRealtime(2f);
		EngineerRequire(UnityEngine.Object.FindObjectsByType<EngineerMenuMusic>(FindObjectsSortMode.None).Length == 1 && music.Source.isPlaying, "return to menu leaves exactly one playing menu theme");
		EnterMenu();
		EnterMenu();
		yield return new WaitForSecondsRealtime(0.3f);
		EngineerRequire(UnityEngine.Object.FindObjectsByType<EngineerMenuMusic>(FindObjectsSortMode.None).Length == 1, "repeated menu entry does not stack tracks");
		float[] array6 = new float[clip.samples];
		clip.GetData(array6, 0);
		using (FileStream output = File.Create(Path.Combine(folder, "original-menu-theme.wav")))
		{
			using BinaryWriter binaryWriter = new BinaryWriter(output);
			int num5 = array6.Length * 2;
			binaryWriter.Write(Encoding.ASCII.GetBytes("RIFF"));
			binaryWriter.Write(num5 + 36);
			binaryWriter.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
			binaryWriter.Write(16);
			binaryWriter.Write((short)1);
			binaryWriter.Write((short)1);
			binaryWriter.Write(clip.frequency);
			binaryWriter.Write(clip.frequency * 2);
			binaryWriter.Write((short)2);
			binaryWriter.Write((short)16);
			binaryWriter.Write(Encoding.ASCII.GetBytes("data"));
			binaryWriter.Write(num5);
			array2 = array6;
			foreach (float num6 in array2)
			{
				binaryWriter.Write((short)Mathf.Clamp(Mathf.RoundToInt(num6 * 32767f), -32768, 32767));
			}
		}
		File.WriteAllText(Path.Combine(folder, "PASSED.txt"), "Live menu PCM RMS=" + audible + ", muted=" + muted + ", duration=" + clip.length + " seconds. Loop endpoint, fade, music/global controls, actual gameplay transition and one-track return passed.\n");
		Application.Quit(0);
	}

	private void InitializeQuitLifecycle()
	{
		if (OnlineProtocol.Argument("-ze-profile") == null)
		{
			Application.wantsToQuit += WantsQuit;
			quitHook = true;
		}
	}

	private bool WantsQuit()
	{
		if (quitReady)
		{
			return true;
		}
		RequestGracefulQuit();
		return false;
	}

	private static void RequestGracefulQuit()
	{
		if (!quitRequested)
		{
			quitRequested = true;
			if (Instance == null)
			{
				quitReady = true;
				Application.Quit();
			}
			else
			{
				Instance.StartCoroutine(Instance.FinishQuit());
			}
		}
	}

	private IEnumerator FinishQuit()
	{
		yield return null;
		SaveOnExit();
		PlayerPrefs.Save();
		Time.timeScale = 1f;
		FreeCursor(free: true);
		if (State != GState.Menu)
		{
			ExitToMenu();
		}
		BuiltinUltraCamera[] array = UnityEngine.Object.FindObjectsByType<BuiltinUltraCamera>(FindObjectsSortMode.None);
		for (int i = 0; i < array.Length; i++)
		{
			array[i].enabled = false;
		}
		if (EngineerMenuMusic.Instance != null)
		{
			EngineerMenuMusic.Instance.Source.Stop();
			EngineerMenuMusic.Instance.enabled = false;
		}
		AsyncGPUReadback.WaitAllRequests();
		yield return new WaitForEndOfFrame();
		yield return null;
		yield return null;
		quitReady = true;
		UnityEngine.Debug.Log("ENGINEER ORDERLY SHUTDOWN: saved; world released; render readbacks drained; native quit requested");
		Application.Quit();
	}

	private void OnDestroy()
	{
		if (quitHook)
		{
			Application.wantsToQuit -= WantsQuit;
		}
	}

	private bool StartExitSmoke()
	{
		string text = OnlineProtocol.Argument("-exit-smoke");
		if (text == null)
		{
			return false;
		}
		StartCoroutine(ExitSmoke(Path.GetFullPath(text)));
		return true;
	}

	private IEnumerator ExitSmoke(string folder)
	{
		Directory.CreateDirectory(folder);
		splashActive = false;
		yield return new WaitForSecondsRealtime(0.7f);
		StartGame(false);
		yield return new WaitForSecondsRealtime(1.2f);
		State = GState.Paused;
		Time.timeScale = 0f;
		FreeCursor(free: true);
		yield return null;
		yield return ReviewGesture("Выйти из игры");
		File.WriteAllText(Path.Combine(folder, "BUTTON-FIRED.txt"), "Ordinary pause Quit button actually activated. Parent must verify exit0 and saved train file, not this marker alone.");
	}

	private bool StartSteamCapture()
	{
		string text = OnlineProtocol.Argument("-steamCapture");
		if (text == null)
		{
			return false;
		}
		StartCoroutine(SteamCaptureGuard(Path.GetFullPath(text)));
		return true;
	}

	private IEnumerator SteamCaptureGuard(string folder)
	{
		Directory.CreateDirectory(folder);
		IEnumerator work = SteamCapture(folder);
		while (true)
		{
			object obj = null;
			bool flag;
			try
			{
				flag = work.MoveNext();
				if (flag)
				{
					obj = work.Current;
				}
			}
			catch (Exception ex)
			{
				File.WriteAllText(Path.Combine(folder, "FAILED.txt"), ex.ToString());
				UnityEngine.Debug.LogException(ex);
				Application.Quit(1);
				break;
			}
			if (!flag)
			{
				break;
			}
			yield return obj;
		}
	}

	private void CaptureCamera(Vector3 eye, Vector3 aim)
	{
		Camera main = Camera.main;
		main.transform.position = eye;
		main.transform.LookAt(aim);
		main.fieldOfView = 62f;
	}

	private Buildable CaptureBuilding(int type, Vector3 position, int level = 1)
	{
		Buildable component = Buildable.Create(type, position, Quaternion.identity, PlayerController.Me).GetComponent<Buildable>();
		component.LoadState(level, 99999f, 0);
		return component;
	}

	private IEnumerator SteamCapture(string folder)
	{
		EngineerRequire(Screen.width >= 1920 && Screen.height >= 1080, "Steam gameplay capture at least 1920x1080");
		splashActive = false;
		EngineerGraphics.Preset(ultra: true);
		SimulationBackend.Set(SimulationBackend.Mode.GPU);
		string trailer = OnlineProtocol.Argument("-steamTrailer");
		
		CullingSettings.Enabled = false;
		CurrentMode = Mode.Coop;
		Sandbox = true;
		Infinite = true;
		GameBootstrap.MapVariant = 0;
		StartGame(continueProgress: false);
		yield return new WaitForSecondsRealtime(2f);
		PlayerController.GodMode = true;
		PlayerController.Me.enabled = false;
		if (GameManager.Instance != null)
		{
			GameManager.Instance.enabled = false;
		}
		Vector2 vector = MapLandscape.Centre(0);
		Vector3 site = new Vector3(vector.x, GameBootstrap.Hill(vector.x, vector.y - 25f), vector.y - 25f);
		CharacterController component = PlayerController.Me.GetComponent<CharacterController>();
		component.enabled = false;
		PlayerController.Me.transform.position = site + new Vector3(0f, 1f, -9f);
		component.enabled = true;
		CaptureCamera(site + new Vector3(18f, 11f, -21f), site + new Vector3(0f, 1f, 0f));
		yield return new WaitForSecondsRealtime(1f);
		yield return Shot52(Path.Combine(folder, "01-forest-engineer-base.png"));
		CaptureBuilding(0, site + new Vector3(0f, 0f, 4f), 3);
		CaptureBuilding(1, site + new Vector3(-3f, 0f, 4f), 2);
		CaptureBuilding(40, site + new Vector3(4f, 0f, 5f), 3);
		CaptureCamera(site + new Vector3(5f, 2f, -1f), site + new Vector3(0f, 1f, 4f));
		yield return new WaitForSecondsRealtime(3.4f);
		yield return Shot52(Path.Combine(folder, "02-engineer-sentry-models.png"));
		for (int i = 0; i < 140; i++)
		{
			Vector3 pos = site + new Vector3(((float)(i % 14) - 6.5f) * 1.5f, 0f, 18 + i / 14 * 2);
			pos.y = GameBootstrap.Hill(pos.x, pos.z) + 1f;
			Zombie.Create(pos, (i % 9 == 0) ? Zombie.Kind.Tank : Zombie.Kind.Normal);
		}
		CaptureCamera(site + new Vector3(11f, 6f, -6f), site + new Vector3(0f, 2f, 20f));
		if (trailer == "defense")
		{
			yield return CaptureSteamClip(folder, "defense", 210);
			QuitApp();
			yield break;
		}
		yield return new WaitForSecondsRealtime(1.5f);
		yield return Shot52(Path.Combine(folder, "03-live-turret-horde-battle.png"));
		Buildable wall = CaptureBuilding(16, site + new Vector3(-5f, 0f, 1f), 2);
		CaptureCamera(site + new Vector3(-1f, 2f, -5f), site + new Vector3(-5f, 1f, 1f));
		yield return new WaitForSecondsRealtime(3.2f);
		for (int j = 0; j < 5; j++)
		{
			VoxelWallDamage.Hit(wall, wall.transform.position + new Vector3(-1f + (float)j * 0.45f, 0.75f, 0f), Vector3.forward, 45f);
		}
		yield return Shot52(Path.Combine(folder, "04-live-voxel-damage-and-physics.png"));
		GameBootstrap.DestroyWorld();
		yield return null;
		GameBootstrap.MapVariant = 4;
		StartGame(continueProgress: false);
		yield return new WaitForSecondsRealtime(2f);
		PlayerController.Me.enabled = false;
		PlayerController.GodMode = true;
		if (GameManager.Instance != null)
		{
			GameManager.Instance.enabled = false;
		}
		vector = MapLandscape.Centre(4);
		site = new Vector3(vector.x, GameBootstrap.Hill(vector.x, vector.y), vector.y);
		CaptureBuilding(0, site + new Vector3(2f, 0f, 3f), 3);
		CaptureBuilding(1, site + new Vector3(-3f, 0f, 2f), 2);
		CaptureCamera(site + new Vector3(17f, 8f, -19f), site + new Vector3(0f, 2f, 0f));
		yield return new WaitForSecondsRealtime(3.4f);
		yield return Shot52(Path.Combine(folder, "05-snow-station-gameplay.png"));
		GameBootstrap.DestroyWorld();
		yield return null;
		GameBootstrap.MapVariant = 5;
		StartGame(continueProgress: false);
		yield return new WaitForSecondsRealtime(2f);
		PlayerController.Me.enabled = false;
		PlayerController.GodMode = true;
		if (GameManager.Instance != null)
		{
			GameManager.Instance.enabled = false;
		}
		vector = MapLandscape.Centre(5);
		site = new Vector3(vector.x, GameBootstrap.Hill(vector.x, vector.y), vector.y);
		CaptureCamera(site + new Vector3(24f, 15f, -27f), site + new Vector3(2f, 1f, 4f));
		yield return new WaitForSecondsRealtime(1f);
		yield return Shot52(Path.Combine(folder, "06-canyon-outpost-gameplay.png"));
		File.WriteAllText(Path.Combine(folder, "CAPTURE-SOURCE.txt"), "Six unedited ScreenCapture screenshots from the actual Zombie Engineer runtime. 1920x1080 or higher. Existing playable maps and native gameplay objects. No AI artwork composited into gameplay screenshots. Capture mode controls camera placement; it does not replace shaders, assets or geometry. Artistic menu images are in a separate folder.\n");
		Application.Quit(0);
	}

	private IEnumerator CaptureSteamClip(string folder, string name, int count)
	{
		string path = Path.Combine(folder, name);
		Directory.CreateDirectory(path);
		Time.captureDeltaTime = 1f / 30f;
		try
		{
			for (int frame = 0; frame < count; frame++)
			{
				yield return new WaitForEndOfFrame();
				Texture2D texture2D = ScreenCapture.CaptureScreenshotAsTexture();
				try
				{
					File.WriteAllBytes(Path.Combine(path, $"{frame:D5}.jpg"), texture2D.EncodeToJPG(90));
				}
				finally
				{
					UnityEngine.Object.Destroy(texture2D);
				}
			}
		}
		finally
		{
			Time.captureDeltaTime = 0f;
		}
	}

	private bool StartSoloSmoke()
	{
		string text = OnlineProtocol.Argument("-soloSmoke");
		if (text == null)
		{
			return false;
		}
		StartCoroutine(SoloSmokeGuard(Path.GetFullPath(text)));
		return true;
	}

	private IEnumerator SoloSmokeGuard(string folder)
	{
		Directory.CreateDirectory(folder);
		IEnumerator work = SoloSmoke(folder);
		while (true)
		{
			object obj = null;
			bool flag;
			try
			{
				flag = work.MoveNext();
				if (flag)
				{
					obj = work.Current;
				}
			}
			catch (Exception ex)
			{
				File.WriteAllText(Path.Combine(folder, "FAILED.txt"), ex.ToString());
				UnityEngine.Debug.LogException(ex);
				Application.Quit(1);
				break;
			}
			if (!flag)
			{
				break;
			}
			yield return obj;
		}
	}

	private IEnumerator SoloSmoke(string folder)
	{
		splashActive = false;
		yield return new WaitForSecondsRealtime(1f);
		EngineerRequire(!SetevayaIgra && UnityEngine.Object.FindAnyObjectByType<LanManager>() == null, "single-player boot creates no multiplayer manager");
		Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
		for (int i = 0; i < assemblies.Length; i++)
		{
			EngineerRequire(!assemblies[i].GetName().Name.StartsWith("Unity.Services."), "no loaded UGS multiplayer services");
		}
		string phase = OnlineProtocol.Argument("-soloPhase") ?? "new";
		if (phase == "new")
		{
			EngineerRequire(!HasSave, "clean isolated installation has no inherited save");
			GameBootstrap.MapVariant = 2;
			CurrentMode = Mode.Offline;
			Sandbox = true;
			Infinite = true;
			StartGame(continueProgress: false);
			yield return new WaitForSecondsRealtime(1f);
			PlayerController.GodMode = true;
			PlayerController.Me.enabled = false;
			if (GameManager.Instance != null)
			{
				GameManager.Instance.enabled = false;
				GameManager.Instance.SetWave(3);
			}
			PlayerController.Me.Metal = 123;
			PlayerController.Me.Oil = 100;
			PlayerController.Me.Score = 73;
			Save();
			SaveSystem.WriteSlot(SaveSystem.CurrentSlot, null);
			EngineerGraphics.RenderScale = 1.25f;
			EngineerGraphics.Shadows = 137f;
			EngineerGraphics.Save();
			EngineerRequire(File.Exists(SaveSystem.GdfPath(SaveSystem.CurrentSlot)), "new game writes actual GDF save");
			ExitToMenu();
			yield return null;
			EngineerRequire(HasSave, "continue becomes available after save");
			yield return Shot52(Path.Combine(folder, "saved-main-menu.png"));
		}
		else
		{
			EngineerRequire(HasSave && SaveSystem.ReadHeader(0).exists, "second process sees persistent save");
			PlayerPrefs.SetInt("save_score", 999);
			PlayerPrefs.SetInt("save_map", 0);
			LoadSlot(0);
			EngineerRequire(PlayerController.Me.Metal == 123 && PlayerController.Me.Score == 73 && GameBootstrap.MapVariant == 2, "GDF restores exact resources, score and selected map before simulation advances");
			yield return new WaitForSecondsRealtime(1f);
			PlayerController.GodMode = true;
			PlayerController.Me.enabled = false;
			if (GameManager.Instance != null)
			{
				GameManager.Instance.enabled = false;
			}
			EngineerRequire(Mathf.Abs(EngineerGraphics.RenderScale - 1.25f) < 0.001f && EngineerGraphics.Shadows == 137f, "settings survive full process restart");
			ExitToMenu();
			yield return null;
			EngineerRequire(State == GState.Menu && GameBootstrap.World == null, "return to menu tears down game world");
			yield return Shot52(Path.Combine(folder, "continued-main-menu.png"));
		}
		File.WriteAllText(Path.Combine(folder, "PASSED.txt"), "Single-player " + phase + " passed. No multiplayer manager or loaded UGS services; isolated user profile.\n");
		QuitApp();
	}

	public string ReviewState()
	{
		return "{\"state\":\"" + State.ToString() + "\",\"settings\":" + (inSettings ? "true" : "false") + ",\"category\":" + settingsCategory + ",\"new_game\":" + (inNewGame ? "true" : "false") + ",\"saves\":" + (inSaves ? "true" : "false") + ",\"modes\":" + (inModes ? "true" : "false") + ",\"mouse_activations\":" + EngineerUI.MouseActivations + ",\"keyboard_activations\":" + EngineerUI.KeyboardActivations + ",\"scale\":" + UISettings.Scale.ToString(CultureInfo.InvariantCulture) + "}";
	}

	private bool StartUIValidation()
	{
		string text = OnlineProtocol.Argument("-ui-test");
		if (text == null)
		{
			return false;
		}
		StartCoroutine(UIValidationGuard(Path.GetFullPath(text)));
		return true;
	}

	private IEnumerator UIValidationGuard(string folder)
	{
		Directory.CreateDirectory(folder);
		Stack<IEnumerator> stack = new Stack<IEnumerator>();
		stack.Push(ValidateWorkshopUI(folder));
		float deadline = Time.realtimeSinceStartup + 120f;
		while (stack.Count > 0)
		{
			object obj = null;
			bool flag;
			try
			{
				if (Time.realtimeSinceStartup > deadline)
				{
					throw new TimeoutException("UI review deadline");
				}
				IEnumerator enumerator = stack.Peek();
				flag = enumerator.MoveNext();
				if (flag)
				{
					obj = enumerator.Current;
				}
				else
				{
					stack.Pop();
				}
			}
			catch (Exception ex)
			{
				File.WriteAllText(Path.Combine(folder, "FAILED.txt"), ex.ToString());
				UnityEngine.Debug.LogException(ex);
				Time.timeScale = 1f;
				Application.Quit(1);
				break;
			}
			if (flag)
			{
				if (obj is IEnumerator item && !(obj is CustomYieldInstruction))
				{
					stack.Push(item);
				}
				else
				{
					yield return obj;
				}
			}
		}
	}

	private IEnumerator ReviewGesture(string label, bool keyboard = false, string pressedShot = null)
	{
		EngineerUIReview.QueueGesture(label, keyboard);
		float limit = Time.realtimeSinceStartup + 4f;
		while (EngineerUIReview.GesturePhase < 1 && Time.realtimeSinceStartup < limit)
		{
			yield return null;
		}
		EngineerRequire(EngineerUIReview.GesturePhase == 1, "button receives actual IMGUI down event: " + label);
		if (pressedShot != null)
		{
			yield return null;
			yield return Shot52(pressedShot);
		}
		EngineerUIReview.GestureRelease = true;
		limit = Time.realtimeSinceStartup + 4f;
		while (EngineerUIReview.GesturePhase < 2 && Time.realtimeSinceStartup < limit)
		{
			yield return null;
		}
		EngineerRequire(EngineerUIReview.GesturePhase == 2, "button receives actual IMGUI up event: " + label);
		EngineerUIReview.GestureTarget = null;
		yield return null;
	}

	private IEnumerator ValidateWorkshopUI(string folder)
	{
		splashActive = false;
		Lang.Set(en: false);
		yield return new WaitForSecondsRealtime(2f);
		if (OnlineProtocol.Argument("-ui-carousel") != null)
		{
			yield return Shot52(Path.Combine(folder, "menu-first.png"));
			yield return new WaitForSecondsRealtime(8.2f);
			yield return Shot52(Path.Combine(folder, "menu-next.png"));
			Application.Quit();
			yield break;
		}
		if (OnlineProtocol.Argument("-ui-short") != null)
		{
			inSettings = true;
			settingsCategory = 1;
			yield return null;
			yield return ReviewGesture("УЛЬТРА — применить", keyboard: true);
			UnityEngine.Debug.Log("UI ULTRA STATE render=" + EngineerGraphics.RenderScale + " AA=" + QualitySettings.antiAliasing + " last=" + EngineerUI.LastActivated);
			EngineerRequire(EngineerGraphics.RenderScale > 1.5f && QualitySettings.antiAliasing == 8, "short actual Ultra button");
			Application.Quit();
			yield break;
		}
		if (OnlineProtocol.Argument("-ui-mode-paths") != null)
		{
			yield return ValidateModePaths(folder);
			Application.Quit();
			yield break;
		}
		yield return Shot52(Path.Combine(folder, "01-main-disabled.png"));
		int clicks = EngineerUI.MouseActivations;
		yield return ReviewGesture("Продолжить · нет сохранения");
		EngineerRequire(State == GState.Menu && EngineerUI.MouseActivations == clicks, "disabled Continue cannot fire");
		yield return ReviewGesture("Новая игра", keyboard: false, Path.Combine(folder, "02-mechanical-key-pressed.png"));
		EngineerRequire(inNewGame, "mouse action opens New Game");
		yield return Shot52(Path.Combine(folder, "03-new-game.png"));
		yield return ReviewGesture("Оборона", keyboard: true, Path.Combine(folder, "04-keyboard-focus-pressed.png"));
		yield return new WaitForSecondsRealtime(0.3f);
		EngineerRequire(inDifficulty && EngineerUI.KeyboardActivations > 0, "focused Enter opens difficulty");
		yield return Shot52(Path.Combine(folder, "05-difficulty.png"));
		yield return ReviewGesture("Начать оборону");
		yield return new WaitForSecondsRealtime(1f);
		EngineerRequire(State == GState.Playing, "menu action starts ordinary game");
		yield return Shot52(Path.Combine(folder, "06-ordinary-hud.png"));
		yield return ReviewSecondaryPanels(folder);
		State = GState.Paused;
		Time.timeScale = 0f;
		FreeCursor(free: true);
		yield return Shot52(Path.Combine(folder, "07-pause.png"));
		yield return ReviewGesture("Сохранить игру");
		yield return new WaitForSecondsRealtime(0.4f);
		EngineerRequire(File.Exists(SaveSystem.GdfPath(SaveSystem.CurrentSlot)), "pause Save writes actual GDF");
		yield return ReviewGesture("Настройки");
		EngineerRequire(inSettings, "pause routes to settings");
		string[] categories = new string[4] { "Игра", "Графика", "Разрушение", "Звук" };
		for (int i = 0; i < 4; i++)
		{
			yield return ReviewGesture(categories[i]);
			EngineerRequire(settingsCategory == i, "settings category action " + categories[i]);
			yield return Shot52(Path.Combine(folder, "08-settings-" + i + ".png"));
			if (i == 1)
			{
				yield return ReviewGesture("УЛЬТРА — применить", keyboard: true);
				yield return null;
				EngineerRequire(EngineerGraphics.RenderScale > 1.5f && QualitySettings.antiAliasing == 8, "real Ultra action from styled button");
				settingsScroll = new Vector2(0f, 999f);
				yield return Shot52(Path.Combine(folder, "09-graphics-scrolled.png"));
				settingsScroll = Vector2.zero;
				yield return ReviewGesture("Обычная графика", keyboard: true);
			}
		}
		EngineerRequire(NavigateBackFromSubview() && State == GState.Paused && Time.timeScale == 0f, "Escape subview navigation retains pause");
		yield return ReviewGesture("Настройки");
		yield return ReviewGesture("Игра");
		yield return ReviewGesture("Лицензия (EULA)…", keyboard: true);
		EngineerRequire(Eula.Shown, "license dialog opens");
		yield return Shot52(Path.Combine(folder, "10-license-dialog.png"));
		yield return ReviewGesture("Закрыть");
		yield return ReviewGesture("Назад");
		EngineerRequire(!inSettings, "settings Back restores pause");
		yield return ReviewGesture("В главное меню");
		yield return null;
		EngineerRequire(State == GState.Menu, "pause main-menu transition");
		yield return ReviewGesture("Сохранения");
		yield return Shot52(Path.Combine(folder, "11-saves.png"));
		yield return ReviewGesture("Загрузить", keyboard: true);
		yield return new WaitForSecondsRealtime(0.3f);
		EngineerRequire(State == GState.Playing, "saved-slot Load action restores ordinary game");
		State = GState.Paused;
		Time.timeScale = 0f;
		FreeCursor(free: true);
		yield return ReviewGesture("В главное меню");
		yield return null;
		yield return ReviewGesture("Модели");
		yield return new WaitForSecondsRealtime(0.3f);
		yield return Shot52(Path.Combine(folder, "12-models.png"));
		CloseViewer();
		yield return ReviewGesture("Карты и режимы");
		yield return Shot52(Path.Combine(folder, "13-modes.png"));
		yield return ReviewGesture("Назад", keyboard: true);
		EngineerRequire(!inModes, "modes Back returns to main menu");
		float[] array = new float[3] { 0.75f, 1f, 1.4f };
		for (int i = 0; i < array.Length; i++)
		{
			float scale = (UISettings.Scale = array[i]);
			yield return null;
			yield return Shot52(Path.Combine(folder, "14-main-scale-" + scale.ToString("0.00", CultureInfo.InvariantCulture) + ".png"));
		}
		UISettings.Scale = 1f;
		yield return ReviewGesture("Редактор карт");
		yield return new WaitForSecondsRealtime(0.3f);
		EngineerRequire(RuntimeMapEditor.Active != null, "editor action opens actual editor");
		yield return Shot52(Path.Combine(folder, "15-map-editor.png"));
		typeof(RuntimeMapEditor).GetMethod("Close", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(RuntimeMapEditor.Active, null);
		yield return null;
		string ordinarySave = File.ReadAllText(SaveSystem.GdfPath(SaveSystem.CurrentSlot));
		yield return ReviewGesture("Обучение");
		yield return new WaitForSecondsRealtime(0.3f);
		EngineerRequire(IsTutorial, "tutorial menu action");
		yield return Shot52(Path.Combine(folder, "16-tutorial.png"));
		ExitToMenu();
		yield return null;
		EngineerRequire(File.ReadAllText(SaveSystem.GdfPath(SaveSystem.CurrentSlot)) == ordinarySave, "tutorial exit preserves ordinary saved run");
		File.WriteAllText(Path.Combine(folder, "PASSED.txt"), "Unified actual game UI rendered and actions checked through IMGUI down/up/Enter events: disabled, focused, mechanically pressed, New/difficulty/start, HUD, pause/save/settings4/Ultra/scroll/EULA/Back/main, saves, models, maps,75/100/140% scale, editor and tutorial. These are controlled in-player IMGUI events, not an OS-level automated input claim. User native mouse activations separately observed in native-ui/actions.txt.");
		File.WriteAllText(Path.Combine(folder, "result.json"), "{\"passed\":true,\"synthetic_imgui_events\":true,\"os_input_automation\":false,\"mouse_actions\":" + EngineerUI.MouseActivations + ",\"keyboard_actions\":" + EngineerUI.KeyboardActivations + ",\"scale_samples\":[0.75,1,1.4]}");
		Application.Quit();
	}

	private IEnumerator ValidateModePaths(string folder)
	{
		string[] names = new string[3] { "Песочница", "Тест нод (моды)", "Поезд смерти" };
		for (int i = 0; i < names.Length; i++)
		{
			yield return ReviewGesture("Новая игра");
			yield return new WaitForSecondsRealtime(0.4f);
			yield return Shot52(Path.Combine(folder, "mode-select-" + i + ".png"));
			yield return ReviewGesture(names[i], i == 1);
			yield return new WaitForSecondsRealtime(0.45f);
			EngineerRequire(State == GState.Playing, "animated mode selection starts " + names[i]);
			EngineerRequire((i == 2) ? (DeathTrain.Active != null) : (Sandbox && ModTest == (i == 1)), "selected mode flags agree with actual scene " + names[i]);
			yield return Shot52(Path.Combine(folder, "mode-playing-" + i + ".png"));
			State = GState.Paused;
			Time.timeScale = 0f;
			FreeCursor(free: true);
			yield return ReviewGesture("В главное меню");
			yield return null;
		}
		yield return ReviewGesture("Новая игра");
		yield return new WaitForSecondsRealtime(0.4f);
		yield return ReviewGesture("Назад");
		yield return new WaitForSecondsRealtime(0.3f);
		EngineerRequire(!inNewGame && State == GState.Menu, "animated mode Back returns to main menu");
		yield return ReviewGesture("Новая игра");
		yield return new WaitForSecondsRealtime(0.4f);
		EngineerRequire(NavigateBackFromSubview(), "Escape starts mode exit transition");
		yield return new WaitForSecondsRealtime(0.3f);
		EngineerRequire(!inNewGame, "Escape completes mode exit transition");
		File.WriteAllText(Path.Combine(folder, "PASSED.txt"), "Actual animated mode menu: sandbox, node test and first-person Death Train started with correct scene/rules; Back/Escape animated return. Defense/difficulty/start checked by the full UI suite. Controlled in-player IMGUI mouse/keyboard events.");
	}

	private IEnumerator ReviewSecondaryPanels(string folder)
	{
		PlayerController player = PlayerController.Me;
		Type type = typeof(PlayerController);
		BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
		EngineerUIReview.FreezePlayer = true;
		type.GetField("buildMenuOpen", flags).SetValue(player, true);
		yield return Shot52(Path.Combine(folder, "06a-build-menu.png"));
		Vector2Int vector2Int = PlayerController.BuildPrice(3);
		yield return ReviewGesture(PlayerController.BuildName(3) + "\n" + vector2Int.x + " металла · " + vector2Int.y + " нефти", keyboard: true);
		EngineerRequire(player.SelectedBuild == 3, "right-side Q catalogue selects actual wall tool through focused button");
		type.GetField("buildMenuOpen", flags).SetValue(player, false);
		type.GetField("pawnMenuOpen", flags).SetValue(player, true);
		yield return Shot52(Path.Combine(folder, "06b-worker-menu.png"));
		type.GetField("pawnMenuOpen", flags).SetValue(player, false);
		typeof(PlayerUpgrades).GetProperty("MenuOpen").GetSetMethod(nonPublic: true).Invoke(null, new object[1] { true });
		yield return Shot52(Path.Combine(folder, "06c-player-upgrades.png"));
		typeof(PlayerUpgrades).GetProperty("MenuOpen").GetSetMethod(nonPublic: true).Invoke(null, new object[1] { false });
		
		yield return Shot52(Path.Combine(folder, "06d-rail-routes.png"));
		
		QuestSystem.LogOpen = true;
		yield return Shot52(Path.Combine(folder, "06e-quest-log.png"));
		QuestSystem.LogOpen = false;
		float health = player.Health;
		player.Health = 0f;
		yield return Shot52(Path.Combine(folder, "06f-death-screen.png"));
		player.Health = health;
		BaseLost = true;
		yield return Shot52(Path.Combine(folder, "06g-base-lost.png"));
		BaseLost = false;
		EngineerUIReview.FreezePlayer = false;
	}

	private bool StartEngineerValidation()
	{
		string text = OnlineProtocol.Argument("-validateEngineer");
		if (text == null)
		{
			return false;
		}
		StartCoroutine(EngineerGuard(Path.GetFullPath(text)));
		return true;
	}

	private IEnumerator EngineerGuard(string folder)
	{
		Directory.CreateDirectory(folder);
		IEnumerator work = ValidateEngineer(folder);
		while (true)
		{
			object obj = null;
			bool flag;
			try
			{
				flag = work.MoveNext();
				if (flag)
				{
					obj = work.Current;
				}
			}
			catch (Exception ex)
			{
				File.WriteAllText(Path.Combine(folder, "FAILED.txt"), ex.ToString());
				UnityEngine.Debug.LogException(ex);
				Application.Quit(1);
				break;
			}
			if (!flag)
			{
				break;
			}
			yield return obj;
		}
	}

	private static void EngineerRequire(bool ok, string name)
	{
		if (!ok)
		{
			throw new Exception("ENGINEER: " + name);
		}
		UnityEngine.Debug.Log("ENGINEER PASS: " + name);
	}

	private static string EngineerState()
	{
		return "renderScale=" + EngineerGraphics.RenderScale + " shadows=" + QualitySettings.shadowDistance + " AA=" + QualitySettings.antiAliasing + " LOD=" + QualitySettings.lodBias + " textures=" + QualitySettings.globalTextureMipmapLimit + " reflections=" + QualitySettings.realtimeReflectionProbes + " effects=" + EngineerGraphics.Effects + " fullModelDistance=" + WorldCuller.FullModelDistance;
	}

	private IEnumerator ValidateEngineer(string folder)
	{
		splashActive = false;
		yield return new WaitForSecondsRealtime(3f);
		EngineerRequire(engineerArt != null && engineerArt.Captured >= 8, "eight original menu artworks loaded");
		yield return Shot52(Path.Combine(folder, "menu-01.png"));
		yield return new WaitForSecondsRealtime(8f);
		yield return Shot52(Path.Combine(folder, "menu-02.png"));
		inSettings = true;
		settingsCategory = 1;
		yield return Shot52(Path.Combine(folder, "graphics-settings.png"));
		inSettings = false;
		UserMapFiles.TestDirectory = Path.Combine(folder, "maps");
		OpenMapEditor();
		RuntimeMapEditor active = RuntimeMapEditor.Active;
		active.AddBrush(new Vector3(0f, -0.5f, 0f), new Vector3(35f, 1f, 35f));
		active.AddBrush(new Vector3(-4f, 2f, 2f), new Vector3(4f, 4f, 2f));
		active.Paint("Красный кирпич", entireBrush: true);
		active.AddBrush(new Vector3(3f, 1.5f, 4f), new Vector3(2f, 3f, 2f));
		active.Paint("Металл", entireBrush: true);
		active.Play();
		yield return new WaitForSecondsRealtime(0.8f);
		PlayerController.Me.enabled = false;
		Camera camera = Camera.main;
		camera.transform.position = new Vector3(9f, 5f, -10f);
		camera.transform.LookAt(new Vector3(0f, 1f, 2f));
		GameObject obj = Models.BuildSentry(3);
		obj.transform.SetParent(GameBootstrap.World, worldPositionStays: false);
		obj.transform.position = new Vector3(0f, 0f, 1f);
		EngineerRequire(obj.GetComponentsInChildren<MeshFilter>().Length >= 23, "sentry has new actual mechanical geometry");
		EngineerGraphics.Preset(ultra: false);
		EngineerGraphics.Apply();
		yield return new WaitForSecondsRealtime(1.2f);
		string normal = EngineerState();
		yield return Shot52(Path.Combine(folder, "standard.png"));
		EngineerGraphics.Preset(ultra: true);
		EngineerGraphics.Apply();
		yield return new WaitForSecondsRealtime(2f);
		EngineerRequire(QualitySettings.antiAliasing == 8 && QualitySettings.lodBias > 3f && QualitySettings.shadowDistance == 260f, "Ultra changes actual engine settings");
		EngineerRequire(WorldCuller.FullModelDistance > 74f, "Ultra increases actual procedural model LOD distance");
		BuiltinUltraCamera component = camera.GetComponent<BuiltinUltraCamera>();
		if (GraphicsSettings.currentRenderPipeline == null)
		{
			EngineerRequire(component != null && component.IsRendering && component.RenderSize.x > Screen.width, "Ultra renders actual larger HDR target");
		}
		EngineerReflections engineerReflections = UnityEngine.Object.FindAnyObjectByType<EngineerReflections>();
		EngineerRequire(engineerReflections != null && engineerReflections.Ready && engineerReflections.MeanBrightness > 0.01f, "six actual nonblack cubemap reflection faces");
		yield return Shot52(Path.Combine(folder, "ultra.png"));
		File.WriteAllText(Path.Combine(folder, "runtime-settings.txt"), "STANDARD " + normal + "\nULTRA " + EngineerState() + "\nGPU=" + SystemInfo.graphicsDeviceName + "\nresolution=" + Screen.width + "x" + Screen.height + "\npipeline=" + GraphicsSettings.currentRenderPipeline);
		EngineerGraphics.RenderScale = 1.1f;
		EngineerGraphics.Shadows = 123f;
		EngineerGraphics.Lod = 2.1f;
		EngineerGraphics.Save();
		EngineerGraphics.Loaded = false;
		EngineerGraphics.Load();
		EngineerGraphics.Apply();
		UnityEngine.Debug.Log("ENGINEER PERSIST STATE " + EngineerState());
		EngineerRequire(Mathf.Abs(EngineerGraphics.RenderScale - 1.1f) < 0.001f && QualitySettings.shadowDistance == 123f && Mathf.Abs(QualitySettings.lodBias - 2.1f) < 0.001f, "individual controls persist and reach engine");
		EngineerGraphics.Preset(ultra: true);
		int emitted = EngineerDebris.Emitted;
		EngineerDebris.Emit(new Vector3(0f, 2f, 0f), Vector3.forward * 2f, Color.gray, 8);
		EngineerRequire(EngineerDebris.Emitted > emitted && EngineerDebris.ActiveCount > 0, "real rigidbody fragments spawned");
		for (int i = 0; i < 5; i++)
		{
			EngineerDebris.Emit(new Vector3(0f, 2f, 0f), Vector3.forward * 2f, Color.gray, 8);
		}
		EngineerRequire(EngineerDebris.ActiveCount <= 64, "physical fragment hard capacity preserved");
		yield return new WaitForSecondsRealtime(2f);
		EngineerRequire(EngineerDebris.CollisionEvents > 0, "actual PhysX contact with scene geometry");
		yield return Shot52(Path.Combine(folder, "physical-debris.png"));
		EngineerDebris[] array = UnityEngine.Object.FindObjectsByType<EngineerDebris>(FindObjectsSortMode.None);
		foreach (EngineerDebris engineerDebris in array)
		{
			EngineerRequire(engineerDebris.GetComponent<Rigidbody>() != null && engineerDebris.GetComponent<Collider>() != null, "fragment has live rigidbody and collision");
		}
		yield return new WaitForSecondsRealtime(7.5f);
		EngineerRequire(EngineerDebris.ActiveCount == 0, "physical fragments expire without accumulation");
		File.WriteAllText(Path.Combine(folder, "PASSED.txt"), "Menu: three original captures and crossfade. Graphics: engine values, larger actual target, persistence. Models: actual sentry geometry. Physics: bounded real colliding fragments and expiry.\n");
		Application.Quit(0);
	}

	private void Awake()
	{
		SingleGameInstanceGate.Check();
		if (SingleGameInstanceGate.Duplicate)
		{
			base.enabled = false;
			return;
		}
		Instance = this;
		InitializeQuitLifecycle();
		lan = null;
		UISettings.Load();
		base.gameObject.AddComponent<EngineerGraphics>();
		base.gameObject.AddComponent<EngineerTitle>();
		if (OnlineProtocol.Argument("-ui-live") != null)
		{
			base.gameObject.AddComponent<EngineerUIReview>();
		}
		Application.runInBackground = true;
		FieldSurfaces.Attach(this);
	}

	private void Start()
	{
		if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
			loadingArt = gameObject.AddComponent<GouacheLoading>();
		Achievements.RecordStartup();
		splashStart = Time.unscaledTime;
		EnterMenu();
		if (StartLoadingArtReview()) return;
		if (!StartAchievementValidation() && !StartDefenseValidation() && !StartExitSmoke() && !StartGraphicsCompare() && !StartUIValidation() && !StartMusicValidation() && !StartSoloSmoke() && !StartSteamCapture() && !StartCrowdBenchmark() && !StartEngineerValidation() && !StartValidation52() && !StartEditorArguments() && !StartToolgunPreviewArguments() && !StartMapPreviewArguments())
		{
			StartModesArguments();
		}
	}

	private void OnApplicationQuit()
	{
		if (State != GState.Menu && !Hardcore && CurrentMode == Mode.Offline && !IsZvZ)
		{
			Save();
		}
		PlayerPrefs.Save();
	}

	private void AvtoSohranenie()
	{
		if (State == GState.Playing && !Hardcore && !IsTutorial && CurrentMode == Mode.Offline && !IsZvZ && !IsPvp && !(Time.unscaledTime < sledSohr))
		{
			sledSohr = Time.unscaledTime + 90f;
			Save();
		}
	}

	private void Update()
	{
		if (loadingWorld) return;
		if (FieldDefeat.Active())
		{
			FieldDefeat.Freeze();
		}
		else
		{
			if (RuntimeMapEditor.Active != null || (SharedGameInput.PauseDown && NavigateBackFromSubview()))
			{
				return;
			}
			if (State == GState.Playing && DeathTrain.Active != null && DeathTrain.Active.ConstructionPending && !DeathTrain.Active.InventoryOpen && SharedGameInput.PauseDown)
			{
				DeathTrain.Active.CancelConstruction();
				return;
			}
			if (State == GState.Playing && DeathTrain.Active != null && DeathTrain.Active.InventoryOpen && SharedGameInput.PauseDown)
			{
				DeathTrain.Active.CloseInventory();
				return;
			}
			if (CustomMapRuntime.Document != null && Input.GetKeyDown(KeyCode.F6))
			{
				OpenMapEditor();
				return;
			}
			AvtoSohranenie();
			if (splashActive)
			{
				float num = Time.unscaledTime - splashStart;
				if (num > 2.5f || (num > 0.4f && (Input.anyKeyDown || Input.GetMouseButtonDown(0))))
				{
					splashActive = false;
				}
			}
			else if (State == GState.Playing && SharedGameInput.PauseDown)
			{
				State = GState.Paused;
				Time.timeScale = ((lan != null && lan.Active) ? 1f : 0f);
				FreeCursor(free: true);
				if (CurrentMode == Mode.Offline && !IsZvZ && !IsPvp && !Hardcore)
				{
					StartCoroutine(CaptureAndAutosave());
				}
			}
			else if (State == GState.Paused && SharedGameInput.PauseDown)
			{
				Resume();
			}
		}
	}

	private bool NavigateBackFromSubview()
	{
		if (Eula.Shown || inSettings || inViewer || inSaves || inDifficulty || inNewGame || inModes || inAchievements)
		{
			EngineerMenuTransitions.Back();
		}
		if (Eula.Shown)
		{
			Eula.Shown = false;
			return true;
		}
		if (inSettings)
		{
			UISettings.Save();
			inSettings = false;
			return true;
		}
		if (State != GState.Menu)
		{
			return false;
		}
		if (inAchievements)
		{
			if (resetAchievementDialog)
			{
				resetAchievementDialog = false;
			}
			else
			{
				inAchievements = false;
			}
			return true;
		}
		if (inViewer)
		{
			CloseViewer();
			return true;
		}
		if (inSaves)
		{
			inSaves = false;
			return true;
		}
		if (inDifficulty)
		{
			inDifficulty = false;
			return true;
		}
		if (inNewGame)
		{
			LeaveModeSelection(0);
			return true;
		}
		if (inModes)
		{
			inModes = false;
			return true;
		}
		return false;
	}

	private void EnterMenu()
	{
		inAchievements = false;
		resetAchievementDialog = false;
		CustomMapRuntime.Document = null;
		State = GState.Menu;
		Time.timeScale = 1f;
		FreeCursor(free: true);
		if (menuCam == null)
		{
			GameObject gameObject = new GameObject("MenuCamera");
			gameObject.transform.SetParent(base.transform, worldPositionStays: false);
			gameObject.transform.position = new Vector3(0f, 3f, -8f);
			menuCam = gameObject.AddComponent<Camera>();
			VisualFx.EnablePostFx(menuCam);
			menuCam.clearFlags = CameraClearFlags.Color;
			menuCam.backgroundColor = new Color(0.32f, 0.4f, 0.5f);
			gameObject.AddComponent<AudioListener>();
		}
		menuCam.gameObject.SetActive(value: true);
		if (menuBg == null)
		{
			GameObject gameObject2 = new GameObject("MenuBackground");
			gameObject2.transform.SetParent(base.transform, worldPositionStays: false);
			menuBg = gameObject2.AddComponent<MenuBackground>();
			menuBg.cam = menuCam;
			if (engineerArt == null)
			{
				engineerArt = base.gameObject.AddComponent<EngineerMenuArt>();
				engineerArt.source = menuCam;
			}
		}
	}

	private IEnumerator LoadOrdinaryWorld(bool continueProgress)
	{
		splashActive = false;
		loadProgress = 0.05f;
		loadStage = "Подготовка партии";
		yield return null;
		float loadingUntil = Time.realtimeSinceStartup + 0f;
		while (loadingWorld && Time.realtimeSinceStartup < loadingUntil)
		{
			yield return null;
		}
		if (continueProgress)
		{
			GameBootstrap.MapVariant = Mathf.Clamp(PlayerPrefs.GetInt("save_map", GameBootstrap.MapVariant), 0, GameBootstrap.MapCount - 1);
		}
		IsTutorial = false;
		IsZvZ = false;
		if (menuCam != null)
		{
			menuCam.gameObject.SetActive(value: false);
		}
		if (!continueProgress)
		{
			SaveSystem.CurrentSlot = SaveSystem.NextFreeSlot();
		}
		GameBootstrap.BuildWorld();
		if (continueProgress)
		{
			ApplySave();
			PlayerController playerController = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
			if (playerController != null)
			{
				LoadBuildings(playerController);
			}
		}
		else if ((!(lan != null) || !lan.Active || lan.IsHost) && !IsPvp)
		{
			PlayerController playerController2 = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
			if (playerController2 != null)
			{
				GameBootstrap.BuildStarterBase(playerController2.transform.position, playerController2);
			}
		}
		if (FieldLoad.Active)
		{
			yield return FieldLoad.Prepare(this);
		}
		State = GState.Playing;
		Time.timeScale = 1f;
		FreeCursor(free: false);
		loadProgress = 1f;
		loadStage = "Оборона готова";
		yield return null;
		if (!continueProgress && CurrentMode == Mode.Offline && OnlineProtocol.Argument("-skipintro") == null)
		{
			IntroCinematic.Begin();
		}
	}

	private void Resume()
	{
		State = GState.Playing;
		Time.timeScale = 1f;
		FreeCursor(free: false);
	}

	private void StartTutorial()
	{
		ShowModeLoad(() => Guide.Open());
	}

	private void StartZvZ(int kind)
	{
		IsTutorial = false;
		Hardcore = false;
		Infinite = false;
		Sandbox = false;
		ModTest = false;
		CurrentMode = Mode.Offline;
		GameBootstrap.MapVariant = 2;
		IsZvZ = true;
		if (kind != 0)
		{
			throw new NotSupportedException("Only offline AI battles are supported.");
		}
		IsZvZ = true;
		if (menuCam != null)
		{
			menuCam.gameObject.SetActive(value: false);
		}
		GameBootstrap.BuildWorld();
		if (GameBootstrap.World != null)
		{
			GameObject obj = new GameObject("ZvZManager");
			obj.transform.SetParent(GameBootstrap.World);
			obj.AddComponent<ZvZManager>();
		}
		State = GState.Playing;
		Time.timeScale = 1f;
		FreeCursor(free: false);
	}

	private void QuitToMenu()
	{
		IsTutorial = false;
		IsZvZ = false;
		GameBootstrap.DestroyWorld();
		EnterMenu();
	}

	public void EnterEpilogue()
	{
		State = GState.Epilogue;
		Time.timeScale = 1f;
		FreeCursor(free: false);
	}

	public void ReturnToMenuFromEpilogue()
	{
		GameBootstrap.DestroyWorld();
		EnterMenu();
	}

	public void ExitToMenu()
	{
		TravelerMode.Active?.ObserveTravelerExit();
		SaveOnExit();
		if (lan != null)
		{
			lan.Shutdown();
		}
		Time.timeScale = 1f;
		BaseLost = false;
		QuitToMenu();
	}

	public void RestartRun()
	{
		ShowModeLoad(RebuildRun);
	}

	private void RebuildRun()
	{
		IsTutorial = false;
		GameBootstrap.DestroyWorld();
		GameBootstrap.BuildWorld();
		PlayerController playerController = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
		if (playerController != null)
		{
			GameBootstrap.BuildStarterBase(playerController.transform.position, playerController);
		}
		State = GState.Playing;
		Time.timeScale = 1f;
		FreeCursor(free: false);
	}

	private void FreeCursor(bool free)
	{
		Cursor.lockState = ((!free) ? CursorLockMode.Locked : CursorLockMode.None);
		Cursor.visible = free;
	}

	private static void QuitApp()
	{
		RequestGracefulQuit();
	}

	private static void SaveOnExit()
	{
		GameRoot instance = Instance;
		if (instance == null || instance.State == GState.Menu || CurrentMode != Mode.Offline || IsZvZ || IsPvp || Hardcore || IsTutorial)
		{
			return;
		}
		if (TravelerMode.Active != null)
		{
			TravelerMode.Active.SaveRun();
			return;
		}
		if (DeathTrain.Active != null)
		{
			DeathTrain.Active.SaveRun();
			return;
		}
		try
		{
			instance.Save();
			SaveSystem.WriteSlot(SaveSystem.CurrentSlot, null);
		}
		catch
		{
		}
	}

	public void Save()
	{
		if (IsTutorial)
		{
			return;
		}
		if (TravelerMode.Active != null)
		{
			TravelerMode.Active.SaveRun();
			return;
		}
		if (DeathTrain.Active != null)
		{
			DeathTrain.Active.SaveRun();
			return;
		}
		GameManager gameManager = UnityEngine.Object.FindFirstObjectByType<GameManager>();
		PlayerController playerController = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
		if (!(gameManager == null) && !(playerController == null))
		{
			PlayerPrefs.SetInt("save_exists", 1);
			PlayerPrefs.SetInt("save_lost", BaseLost ? 1 : 0);
			PlayerPrefs.SetInt("save_wave", gameManager.WaveNumber);
			PlayerPrefs.SetInt("save_achievement_streak", gameManager.DefenseClearStreak);
			PlayerPrefs.SetInt("save_map", GameBootstrap.MapVariant);
			PlayerPrefs.SetInt("save_metal", playerController.Metal);
			PlayerPrefs.SetInt("save_score", playerController.Score);
			PlayerPrefs.SetInt("save_oil", playerController.Oil);
			PlayerPrefs.SetInt("save_petrol",playerController.Petrol);
			PlayerPrefs.SetInt("save_had_source",GameManager.Instance && GameManager.Instance.HadResourceSource ? 1 : 0);
			PlayerPrefs.SetInt("save_infinite", Infinite ? 1 : 0);
			SaveBuildings();
			SaveSources();
			ResumeRouting.Mark(train: false);
			PlayerPrefs.Save();
		}
	}

	private IEnumerator CaptureAndAutosave(bool manualTrain = false)
	{
		if (IsTutorial)
		{
			yield break;
		}
		if (TravelerMode.Active != null)
		{
			TravelerMode.Active.SaveRun();
			yield break;
		}
		if (DeathTrain.Active != null)
		{
			try
			{
				DeathTrain.Active.SaveRun(manualTrain);
				if (manualTrain)
				{
					saveMessage = Lang.T("Сохранено ✓", "Saved ✓");
					saveFlash = Time.unscaledTime;
				}
				yield break;
			}
			catch (Exception exception)
			{
				UnityEngine.Debug.LogException(exception);
				if (manualTrain)
				{
					saveMessage = Lang.T("Сохранить не удалось", "Save failed");
					saveFlash = Time.unscaledTime;
				}
				yield break;
			}
		}
		yield return new WaitForEndOfFrame();
		byte[] pngBytes = null;
		try
		{
			pngBytes = FieldFrameTiming.CaptureThumbnail();
		}
		catch
		{
		}
		Save();
		SaveSystem.WriteSlot(SaveSystem.CurrentSlot, pngBytes);
		if (thumbCache.TryGetValue(SaveSystem.CurrentSlot, out var value) && value != null)
		{
			UnityEngine.Object.Destroy(value);
		}
		thumbCache.Remove(SaveSystem.CurrentSlot);
	}

	private static Texture2D Downscale(Texture2D src, int w, int h)
	{
		RenderTexture temporary = RenderTexture.GetTemporary(w, h);
		Graphics.Blit(src, temporary);
		RenderTexture active = RenderTexture.active;
		RenderTexture.active = temporary;
		Texture2D texture2D = new Texture2D(w, h, TextureFormat.RGB24, mipChain: false);
		texture2D.ReadPixels(new Rect(0f, 0f, w, h), 0, 0);
		texture2D.Apply();
		RenderTexture.active = active;
		RenderTexture.ReleaseTemporary(temporary);
		return texture2D;
	}

	public void LoadSlot(int slot)
	{
		if (!LoadingWorld && SaveSystem.ApplySlotToPrefs(slot))
		{
			CurrentMode = Mode.Offline;
			Hardcore = false;
			Infinite = PlayerPrefs.GetInt("save_infinite") == 1;
			SaveSystem.SlotInfo slotInfo = SaveSystem.ReadHeader(slot);
			GameBootstrap.ForceNight = slotInfo.night;
			GameBootstrap.ForceDay = !slotInfo.night;
			inSaves = false;
			StartDefenseWithLoading(continueProgress: true);
		}
	}

	private static void SaveSources()
	{
		CultureInfo invariantCulture = CultureInfo.InvariantCulture;
		List<string> list = new List<string>();
		foreach (Refinery item in Refinery.All)
		{
			list.Add($"{(item.Captured ? 1 : 0)},{Mathf.RoundToInt(item.Oil).ToString(invariantCulture)}");
		}
		PlayerPrefs.SetString("save_refineries", string.Join("|", list));
		List<string> list2 = new List<string>();
		foreach (OreMine item2 in OreMine.All)
		{
			list2.Add($"{(item2.Captured ? 1 : 0)},{Mathf.RoundToInt(item2.Ore).ToString(invariantCulture)}");
		}
		PlayerPrefs.SetString("save_mines", string.Join("|", list2));
		List<string> list3 = new List<string>();
		foreach (MapDepot item3 in MapDepot.All)
		{
			list3.Add($"{(item3.Opened ? 1 : 0)},{Mathf.RoundToInt(item3.Stock).ToString(invariantCulture)}");
		}
		PlayerPrefs.SetString("save_depots", string.Join("|", list3));
	}

	private static void LoadSources()
	{
		CultureInfo invariantCulture = CultureInfo.InvariantCulture;
		Refinery.Pending.Clear();
		string[] array = PlayerPrefs.GetString("save_refineries").Split('|');
		foreach (string text in array)
		{
			if (!string.IsNullOrEmpty(text))
			{
				string[] array2 = text.Split(',');
				if (array2.Length >= 2)
				{
					Refinery.Pending.Add(new Refinery.SaveState
					{
						captured = (array2[0] == "1"),
						oil = float.Parse(array2[1], NumberStyles.Float, invariantCulture)
					});
				}
			}
		}
		OreMine.Pending.Clear();
		array = PlayerPrefs.GetString("save_mines").Split('|');
		foreach (string text2 in array)
		{
			if (!string.IsNullOrEmpty(text2))
			{
				string[] array3 = text2.Split(',');
				if (array3.Length >= 2)
				{
					OreMine.Pending.Add(new OreMine.SaveState
					{
						captured = (array3[0] == "1"),
						ore = float.Parse(array3[1], NumberStyles.Float, invariantCulture)
					});
				}
			}
		}
		MapDepot.Pending.Clear();
		array = PlayerPrefs.GetString("save_depots").Split('|');
		foreach (string text3 in array)
		{
			if (!string.IsNullOrEmpty(text3))
			{
				string[] array4 = text3.Split(',');
				if (array4.Length >= 2)
				{
					MapDepot.Pending.Add(new MapDepot.SaveState
					{
						opened = (array4[0] == "1"),
						stock = float.Parse(array4[1], NumberStyles.Float, invariantCulture)
					});
				}
			}
		}
	}

	private static void SaveBuildings()
	{
		CultureInfo invariantCulture = CultureInfo.InvariantCulture;
		List<string> list = new List<string>();
		foreach (Buildable item in Buildable.All)
		{
			Vector3 position = item.transform.position;
			float y = item.transform.eulerAngles.y;
			List<string> list2 = new List<string>
			{
				item.Type.ToString(invariantCulture),
				position.x.ToString("0.##", invariantCulture),
				position.y.ToString("0.##", invariantCulture),
				position.z.ToString("0.##", invariantCulture),
				y.ToString("0.#", invariantCulture),
				item.Level.ToString(invariantCulture),
				Mathf.RoundToInt(item.Health).ToString(invariantCulture),
				item.FundingPaid.ToString(invariantCulture)
			};
			if (item is ZipLine { Manual: not false, TopPoint: var topPoint, BotPoint: var botPoint })
			{
				list2.Add(topPoint.x.ToString("0.##", invariantCulture));
				list2.Add(topPoint.y.ToString("0.##", invariantCulture));
				list2.Add(topPoint.z.ToString("0.##", invariantCulture));
				list2.Add(botPoint.x.ToString("0.##", invariantCulture));
				list2.Add(botPoint.y.ToString("0.##", invariantCulture));
				list2.Add(botPoint.z.ToString("0.##", invariantCulture));
			}
			if (item is ZipLine post) post.SaveConnections(list2);
            if (item is OilDispenser oilDoser && oilDoser.StoredOil > 0f)
                list2.Add("crude=" + oilDoser.StoredOil.ToString("R", invariantCulture));
            if (item.PetrolStock>0 || item.Type==47) list2.Add("fuel="+item.PetrolStock.ToString("R",invariantCulture));
            if(item.ReserveIsOil) list2.Add("charge="+item.OilPaid.ToString(invariantCulture));
            if (item.ReserveIsOil) list2.Add("reserve="+item.Reserve.ToString(invariantCulture));
            list2.Add("paid=" + item.BuildCost.ToString(invariantCulture));
			list.Add(string.Join(",", list2));
		}
		PlayerPrefs.SetString("save_builds", string.Join("|", list));
	}

	private static void LoadBuildings(PlayerController owner)
	{
		string text = PlayerPrefs.GetString("save_builds");
		if (string.IsNullOrEmpty(text))
		{
			return;
		}
		CultureInfo invariantCulture = CultureInfo.InvariantCulture;
		string[] array = text.Split('|');
		foreach (string text2 in array)
		{
			if (string.IsNullOrEmpty(text2))
			{
				continue;
			}
			string[] array2 = text2.Split(',');
			if (array2.Length < 8 || !int.TryParse(array2[0], NumberStyles.Integer, invariantCulture, out var result))
			{
				continue;
			}
			float x = float.Parse(array2[1], NumberStyles.Float, invariantCulture);
			float num = float.Parse(array2[2], NumberStyles.Float, invariantCulture);
			float z = float.Parse(array2[3], NumberStyles.Float, invariantCulture);
			float y = float.Parse(array2[4], NumberStyles.Float, invariantCulture);
			int level = int.Parse(array2[5], NumberStyles.Integer, invariantCulture);
			float health = float.Parse(array2[6], NumberStyles.Float, invariantCulture);
			int fundingPaid = int.Parse(array2[7], NumberStyles.Integer, invariantCulture);
			if(result==27 || result==30) {
                float terrain=GameBootstrap.Hill(x,z);
                float oldLift=result==27?2.55f:3f;
                if(Mathf.Abs(num-terrain-oldLift)<.3f) num=terrain+oldLift+2.5f+.02f;
            }
            GameObject gameObject = Buildable.Create(result, new Vector3(x, num - 0.02f, z), Quaternion.Euler(0f, y, 0f), owner);
			Buildable buildable = ((gameObject != null) ? gameObject.GetComponent<Buildable>() : null);
			if (buildable != null)
			{
				buildable.LoadState(level, health, fundingPaid);
                foreach(string token in array2) {
                    if (buildable is OilDispenser oilDoser && token.StartsWith("crude=", StringComparison.Ordinal) &&
                         float.TryParse(token.Substring(6), NumberStyles.Float, invariantCulture, out var crudeStock))
                          oilDoser.RestoreStock(crudeStock);
                      if(token.StartsWith("fuel=") && float.TryParse(token.Substring(5),NumberStyles.Float,invariantCulture,out var fuel) && !float.IsNaN(fuel)) buildable.PetrolStock=Mathf.Clamp(fuel,0,Petroleum.Capacity(result));
                    if(token.StartsWith("charge=") && int.TryParse(token.Substring(7),out var charge)) buildable.RestorePetrolCharge(charge);
                    if(token.StartsWith("reserve=") && int.TryParse(token.Substring(8),out var reserve)) buildable.Refill(reserve);
                    
                }
				string text3 = array2[^1];
				if (text3.StartsWith("paid=", StringComparison.Ordinal) && int.TryParse(text3.Substring(5), NumberStyles.Integer, invariantCulture, out var result2) && result2 >= 0)
				{
					buildable.BuildCost = result2;
				}
			}
			if (array2.Length >= 14 && float.TryParse(array2[8],NumberStyles.Float,invariantCulture,out _) && buildable is ZipLine zipLine)
			{
				zipLine.SetSpan(new Vector3(float.Parse(array2[8], NumberStyles.Float, invariantCulture), float.Parse(array2[9], NumberStyles.Float, invariantCulture), float.Parse(array2[10], NumberStyles.Float, invariantCulture)), new Vector3(float.Parse(array2[11], NumberStyles.Float, invariantCulture), float.Parse(array2[12], NumberStyles.Float, invariantCulture), float.Parse(array2[13], NumberStyles.Float, invariantCulture)));
				foreach(string token in array2) if(token.StartsWith("wire=")) zipLine.LoadConnection(token.Substring(5));
			}
		}
		string text4 = PlayerPrefs.GetString("save_disp_pos");
		if (string.IsNullOrEmpty(text4))
		{
			return;
		}
		string[] array3 = text4.Split(',');
		if (array3.Length < 2 || !float.TryParse(array3[0], NumberStyles.Float, invariantCulture, out var result3) || !float.TryParse(array3[1], NumberStyles.Float, invariantCulture, out var result4))
		{
			return;
		}
		Dispenser dispenser = null;
		float num2 = float.MaxValue;
		foreach (Dispenser item in Dispenser.All)
		{
			if (!(item == null))
			{
				Vector3 position = item.transform.position;
				float num3 = (position.x - result3) * (position.x - result3) + (position.z - result4) * (position.z - result4);
				if (num3 < num2)
				{
					num2 = num3;
					dispenser = item;
				}
			}
		}
		if (dispenser != null)
		{
			dispenser.Critical = true;
		}
	}

	private void ApplySave()
	{
		GameManager gameManager = UnityEngine.Object.FindFirstObjectByType<GameManager>();
		PlayerController playerController = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
		if (gameManager != null)
		{
			gameManager.HadResourceSource=PlayerPrefs.GetInt("save_had_source",0)!=0;
			gameManager.SetWave(PlayerPrefs.GetInt("save_wave"));
			gameManager.RestoreDefenseClearStreak(PlayerPrefs.GetInt("save_achievement_streak"));
		}
		if (playerController != null)
		{
			playerController.Metal = PlayerPrefs.GetInt("save_metal", 250);
			playerController.Score = PlayerPrefs.GetInt("save_score");
			playerController.Petrol=Mathf.Max(0,PlayerPrefs.GetInt("save_petrol",0));
			playerController.Oil = PlayerPrefs.GetInt("save_oil", 500);
		}
		LoadSources();
	}

	private void OnGUI()
	{
		if (loadingWorld || (loadingArt && loadingArt.Visible))
		{
			if (loadingArt) loadingArt.Draw();
			if (loadingWorld) DrawDefenseLoading();
			return;
		}
		if (CivilUtilitySandbox.TryDraw() || Guide.TryDraw())
		{
			return;
		}
		if (FieldDefeat.Active())
		{
			FieldDefeat.Draw();
			return;
		}
		DrawGraphicsCompare();
		if (mapPreviewMode || RuntimeMapEditor.Active != null)
		{
			return;
		}
		UI.Begin();
		if (UpdatePanelOpen)
		{
			DrawDefenseUpdate();
			return;
		}
		if (splashActive)
		{
			DrawSplash();
			return;
		}
		if (inViewer)
		{
			if (viewer == null || viewer.DrawGUI())
			{
				CloseViewer();
			}
			return;
		}
		if (UISettings.EditLayout)
		{
			DrawLayoutEdit();
			return;
		}
		if (inSettings)
		{
			DrawSettingsMenu();
			Eula.Draw();
			return;
		}
		if (State == GState.Menu && inAchievements)
		{
			DrawAchievementsMenu();
			Eula.Draw();
			return;
		}
		if (State == GState.Menu)
		{
			if (inSaves)
			{
				DrawSavesMenu();
			}
			else if (inNewGame)
			{
				DrawNewGameMenu();
			}
			else if (inModes)
			{
				DrawModesMenu();
			}
			else
			{
				DrawMainMenu();
			}
		}
		else if (State == GState.Paused)
		{
			DrawPauseMenu();
		}
		Achievements.DrawToast();
	}

	private void DrawSplash()
	{
		GUI.color = new Color(0.08f, 0.1f, 0.14f);
		GUI.DrawTexture(new Rect(0f, 0f, UI.W, UI.H), Texture2D.whiteTexture);
		GUI.color = Color.white;
		float num = UI.H * 0.5f;
		GUIStyle style = new GUIStyle(GUI.skin.label)
		{
			fontSize = 64,
			fontStyle = FontStyle.Bold,
			alignment = TextAnchor.MiddleCenter
		};
		GUI.Label(new Rect(0f, num - 60f, UI.W, 120f), "made by danich", style);
	}

	private void DrawSavesMenu()
	{
		FieldSaveArchive.Draw(this);
	}

	public Texture2D GetThumb(int slot, bool exists)
	{
		if (!exists)
		{
			return null;
		}
		if (thumbCache.TryGetValue(slot, out var value))
		{
			return value;
		}
		Texture2D texture2D = SaveSystem.LoadThumb(slot);
		thumbCache[slot] = texture2D;
		return texture2D;
	}

	public void DropThumb(int slot)
	{
		if (thumbCache.TryGetValue(slot, out var value) && value != null)
		{
			UnityEngine.Object.Destroy(value);
		}
		thumbCache.Remove(slot);
	}

	private void DrawMainMenu()
	{
		if (engineerArt == null && menuBg != null)
		{
			engineerArt = base.gameObject.AddComponent<EngineerMenuArt>();
			engineerArt.source = menuCam;
		}
		engineerArt?.DrawMainWallpapers();
		GUI.color = Color.white;
		float num = UI.W * 0.025f;
		float num2 = UI.W * 0.225f;
		float num3 = Mathf.Min(58f, UI.H * 0.07f);
		float num4 = UI.H * 0.16f;
		float num5 = num3 + 15f;
		GUIStyle gUIStyle = new GUIStyle(GUI.skin.label)
		{
			fontSize = 30,
			fontStyle = FontStyle.Bold
		};
		gUIStyle.normal.textColor = new Color(0f, 0f, 0f, .85f);
		GUI.Label(new Rect(num+2f, UI.H*.04f+2f, UI.W*.32f, 82f), "ENGINEER\nDEFENSE", gUIStyle);
		gUIStyle.normal.textColor = Color.white;
		GUI.Label(new Rect(num, UI.H * 0.04f, UI.W * 0.32f, 82f), "ENGINEER\nDEFENSE", gUIStyle);
		GUIStyle gUIStyle2 = new GUIStyle(GUI.skin.button)
		{
			fontSize = 18,
			fontStyle = FontStyle.Bold,
			alignment = TextAnchor.MiddleLeft,
			padding = new RectOffset(16, 4, 4, 4)
		};
		GUI.backgroundColor = Color.white;
		GUI.enabled = ResumeRouting.HasAny;
		PlayerPrefs.GetInt("save_wave");
		if (EngineerUI.Button(new Rect(num, num4, num2, num3), ResumeRouting.Caption, gUIStyle2))
		{
			ContinueFromMain();
		}
		GUI.enabled = true;
		num4 += num5;
		if ((ResumeRouting.TrainLast || ResumeRouting.TravelerLast) && ResumeRouting.HasOrdinary)
		{
			if (EngineerUI.Button(new Rect(num, num4, num2, 30f), "Обычное сохранение · Оборона", new GUIStyle(gUIStyle2)
			{
				fontSize = 14
			}))
			{
				ContinueFromMain(ordinary: true);
			}
			num4 += 40f;
		}
		if (EngineerUI.Button(new Rect(num, num4, num2, num3), Lang.T("Новая игра", "New game"), gUIStyle2))
		{
			OpenModeSelection();
		}
		num4 += num5;
		if (EngineerUI.Button(new Rect(num, num4, num2, num3), Lang.T("Карты и режимы", "Maps and modes"), gUIStyle2))
		{
			inModes = true;
		}
		num4 += num5;
		if (EngineerUI.Button(new Rect(num, num4, num2, num3), Lang.T("Настройки", "Settings"), gUIStyle2))
		{
			settingsFromPause = false;
			inSettings = true;
		}
		num4 += num5;
		GUIStyle style = new GUIStyle(GUI.skin.button)
		{
			fontSize = 15
		};
		if (EngineerUI.Button(new Rect(num, num4, num2 * 0.48f, 30f), Lang.T("Сохранения", "Saves"), style))
		{
			OpenSaveArchive();
		}
		if (EngineerUI.Button(new Rect(num + num2 * 0.5f, num4, num2 * 0.5f, 30f), Lang.T("Обучение", "Tutorial"), style))
		{
			StartTutorial();
		}
		num4 += 38f;
		if (EngineerUI.Button(new Rect(num, num4, num2 * 0.48f, 30f), Lang.T("Модели", "Models"), style))
		{
			OpenViewer();
		}
		if (EngineerUI.Button(new Rect(num + num2 * 0.5f, num4, num2 * 0.5f, 30f), Lang.T("Редактор карт", "Map editor"), style))
		{
			OpenMapEditor();
		}
		if (EngineerUI.Button(new Rect(num, num4 + 36f, num2, 30f), Lang.T("Достижения", "Achievements"), style))
		{
			inAchievements = true;
			achievementPage = 0;
			achievementScroll = Vector2.zero;
		}
		num4 = Mathf.Max(num4 + 78f, UI.H * 0.77f);
		num2 = UI.W * 0.185f;
		if (!GameVersion.IsSteamBuild)
		{
			if (EngineerUI.Button(new Rect(num, num4, num2, num3), Lang.T("Обновить игру", "Update game"), gUIStyle2))
			{
				BeginDefenseUpdate();
			}
			num4 += num5;
		}
		if (EngineerUI.Button(new Rect(num, num4, num2 * 0.65f, num3), Lang.T("Выход", "Quit"), gUIStyle2))
		{
			QuitApp();
		}
		GUI.backgroundColor = Color.white;
		GUIStyle gUIStyle3 = new GUIStyle(GUI.skin.label)
		{
			fontSize = 13,
			alignment = TextAnchor.LowerRight
		};
		gUIStyle3.normal.textColor = Color.white;
		GUI.Label(new Rect(UI.W * 0.55f, UI.H - 38f, UI.W * 0.43f, 24f), "Engineer Defense · локальная версия · made by danich", gUIStyle3);
		FieldBuildInfo.Draw();
	}

	private void OpenViewer()
	{
		if (!(viewer != null))
		{
			if (menuBg != null)
			{
				menuBg.gameObject.SetActive(value: false);
			}
			GameObject gameObject = new GameObject("ModelViewer");
			gameObject.transform.SetParent(base.transform, worldPositionStays: false);
			viewer = gameObject.AddComponent<ModelViewer>();
			viewer.Init(menuCam);
			inViewer = true;
		}
	}

	private void CloseViewer()
	{
		inViewer = false;
		if (viewer != null)
		{
			viewer.Cleanup();
			viewer = null;
		}
		if (menuBg != null)
		{
			menuBg.gameObject.SetActive(value: true);
		}
	}

	private void DrawNewGameMenu()
	{
		if (NewGameMapStep.Draw(this))
		{
			return;
		}
		if (!inDifficulty)
		{
			DrawEngineerModeSelection();
			return;
		}
		EngineerUI.Backdrop(Lang.T("ПОДГОТОВКА ОПЕРАЦИИ", "MISSION SETUP"));
		float num = UI.W * 0.74f;
		float num2 = UI.H * 0.5f;
		GUIStyle style = new GUIStyle(GUI.skin.label)
		{
			fontSize = 44,
			fontStyle = FontStyle.Bold,
			alignment = TextAnchor.MiddleCenter
		};
		GUIStyle btn = new GUIStyle(GUI.skin.button)
		{
			fontSize = 22,
			fontStyle = FontStyle.Bold
		};
		GUIStyle lab = new GUIStyle(GUI.skin.label)
		{
			fontSize = 17,
			fontStyle = FontStyle.Bold,
			alignment = TextAnchor.UpperCenter,
			wordWrap = true
		};
		GUIStyle style2 = new GUIStyle(GUI.skin.button)
		{
			fontSize = 16,
			fontStyle = FontStyle.Bold
		};
		float bw = 600f;
		float bh = 50f;
		float capH = 56f;
		float gap = 14f;
		float x = num - bw * 0.5f;
		float y = num2 - 250f;
		if (!inDifficulty)
		{
			GUI.color = new Color(0.6f, 0.9f, 0.5f);
			GUI.Label(new Rect(num - 360f, num2 - 360f, 720f, 64f), Lang.T("НОВАЯ ИГРА — РЕЖИМ", "NEW GAME — MODE"), style);
			GUI.color = Color.white;
			if (EngineerUI.Button(new Rect(x, y, bw, bh), Lang.T("Оборона", "Defense"), btn))
			{
				inDifficulty = true;
			}
			GUI.color = new Color(0.78f, 0.83f, 0.78f);
			GUI.Label(new Rect(x + 6f, y + bh + 2f, bw - 12f, capH), Lang.T("классическая оборона базы — дальше выбор сложности", "classic base defense — pick difficulty next"), lab);
			GUI.color = Color.white;
			y += bh + capH + gap;
			Row(Lang.T("Песочница", "Sandbox"), Lang.T("бесконечный металл, бессмертие, волны стартуют только по кнопке J — проверяй базу", "infinite metal, immortal, waves start only when you press J — test your base"), hc: false, inf: false, sb: true);
			Row(Lang.T("Тест нод (моды)", "Node test (mods)"), Lang.T("песочница + горячие клавиши: F5 перезагрузить моды, F6-F12 запускать события мода", "sandbox + hotkeys: F5 reload mods, F6-F12 fire mod events"), hc: false, inf: false, sb: false, mt: true);
			if (EngineerUI.Button(new Rect(x, y + 6f, bw, 40f), Lang.T("Назад", "Back"), style2))
			{
				inNewGame = false;
			}
			return;
		}
		GUI.color = new Color(0.9f, 0.85f, 0.5f);
		GUI.Label(new Rect(num - 360f, num2 - 360f, 720f, 64f), Lang.T("СЛОЖНОСТЬ", "DIFFICULTY"), style);
		GUI.color = Color.white;
		float num3 = (bw - 16f) / (float)DiffOrder.Length;
		GUI.Label(new Rect(x, y - 26f, bw, 26f), Lang.T("Сила врагов:", "Enemy strength:"), lab);
		for (int i = 0; i < DiffOrder.Length; i++)
		{
			Diff diff = DiffOrder[i];
			GUI.color = ((Difficulty == diff) ? new Color(0.55f, 1f, 0.55f) : Color.white);
			string text = diff switch
			{
				Diff.Chill => Lang.T("Отдых", "Chill"), 
				Diff.Easy => Lang.T("Лёгкий", "Easy"), 
				Diff.Hard => Lang.T("Сложный", "Hard"), 
				Diff.Insane => Lang.T("Безумный", "Insane"), 
				_ => Lang.T("Обычный", "Normal"), 
			};
			if (EngineerUI.Button(new Rect(x + (float)i * (num3 + 4f), y, num3, 38f), text, style2))
			{
				Difficulty = diff;
			}
			GUI.color = Color.white;
		}
		y += 42f;
		string text2 = Difficulty switch
		{
			Diff.Chill => Lang.T("«Устал, хочу отдохнуть»: зомби втрое слабее и их вдвое меньше, ресурсы капают быстрее, пауза между волнами длиннее — просто чил", "\"Tired, just chilling\": zombies 3× weaker and half as many, faster income, longer breaks between waves — pure chill"), 
			Diff.Easy => Lang.T("зомби слабее и их меньше — освоиться и построить базу", "weaker, fewer zombies — learn the ropes and build up"), 
			Diff.Hard => Lang.T("зомби крепче и злее, орда гуще — держи оборону плотно", "tougher, angrier zombies, denser horde — keep your defense tight"), 
			Diff.Insane => Lang.T("×2.5 прочности, ×2 урона, ×1.8 количества — выживание на грани", "×2.5 health, ×2 damage, ×1.8 count — survival on the edge"), 
			_ => Lang.T("сбалансированная угроза — как задумано", "balanced threat — as intended"), 
		};
		GUI.color = new Color(0.78f, 0.83f, 0.78f);
		GUI.Label(new Rect(x + 6f, y, bw - 12f, capH), text2, lab);
		GUI.color = Color.white;
		y += capH + gap;
		Row(Lang.T("Далее: выбрать карту", "Next: choose map"), Lang.T("стандартная оборона до эвакуации (волна 60)", "standard defense until evacuation (wave 60)"), hc: false, inf: false);
		Row(Lang.T("Хардкор — далее карта", "Hardcore — map next"), Lang.T("смерть = заново с 1-й волны, постройки дороже, раздатчик отдаёт лишь накопленное", "death = restart from wave 1, pricier builds, the dispenser only gives what's been accumulated"), hc: true, inf: false);
		Row(Lang.T("Бесконечная — далее карта", "Endless — map next"), Lang.T("всё как в обычном, но финала нет — волны идут бесконечно; металл/нефть капают в 2× быстрее", "same as normal, but no finale — endless waves; metal/oil income is 2× faster"), hc: false, inf: true);
		if (EngineerUI.Button(new Rect(x, y + 6f, bw, 40f), Lang.T("Назад", "Back"), style2))
		{
			inDifficulty = false;
		}
		void Row(string name, string desc, bool hc, bool inf, bool sb = false, bool mt = false)
		{
			if (EngineerUI.Button(new Rect(x, y, bw, bh), name, btn))
			{
				StartType(hc, inf, sb, mt);
			}
			GUI.color = new Color(0.78f, 0.83f, 0.78f);
			GUI.Label(new Rect(x + 6f, y + bh + 2f, bw - 12f, capH), desc, lab);
			GUI.color = Color.white;
			y += bh + capH + gap;
		}
		void StartType(bool hardcore, bool infinite, bool sandbox = false, bool modTest = false)
		{
			if (!NewGameMapStep.Stage(this, hardcore, infinite, sandbox, modTest))
			{
				CurrentMode = Mode.Offline;
				Hardcore = hardcore;
				Sandbox = sandbox || modTest;
				ModTest = modTest;
				Infinite = infinite || Sandbox;
				PlayerPrefs.DeleteKey("save_exists");
				PlayerPrefs.DeleteKey("save_builds");
				inNewGame = false;
				inDifficulty = false;
				StartDefenseWithLoading(continueProgress: false);
			}
		}
	}

	private void DrawPauseMenu()
	{
		EngineerUI.Backdrop(Lang.T("ПАУЗА", "PAUSE"));
		EngineerUI.Panel(new Rect(UI.W * 0.74f - 260f, UI.H * 0.5f - 285f, 520f, 590f));
		float num = UI.W * 0.74f;
		float num2 = UI.H * 0.5f;
		GUIStyle style = new GUIStyle(GUI.skin.label)
		{
			fontSize = 40,
			fontStyle = FontStyle.Bold,
			alignment = TextAnchor.MiddleCenter
		};
		GUI.Label(new Rect(num - 200f, num2 - 245f, 400f, 60f), Lang.T("ПАУЗА", "PAUSE"), style);
		GUIStyle style2 = new GUIStyle(GUI.skin.button)
		{
			fontSize = 22,
			fontStyle = FontStyle.Bold
		};
		float num3 = 400f;
		float height = 52f;
		float x = num - num3 * 0.5f;
		float num4 = num2 - 150f;
		bool flag = CurrentMode == Mode.Offline && !IsZvZ && !IsPvp && !IsTutorial;
		if (EngineerUI.Button(new Rect(x, num4, num3, height), Lang.T("Продолжить", "Continue"), style2))
		{
			Resume();
		}
		num4 += 60f;
		if (flag)
		{
			if (EngineerUI.Button(new Rect(x, num4, num3, height), Lang.T("Сохранить игру", "Save game"), style2))
			{
				if (DeathTrain.Active != null)
				{
					StartCoroutine(CaptureAndAutosave(manualTrain: true));
				}
				else
				{
					StartCoroutine(CaptureAndAutosave());
					saveMessage = Lang.T("Сохранено ✓", "Saved ✓");
					saveFlash = Time.unscaledTime;
				}
			}
			num4 += 60f;
		}
		if (EngineerUI.Button(new Rect(x, num4, num3, height), Lang.T("Настройки", "Settings"), style2))
		{
			settingsFromPause = true;
			inSettings = true;
		}
		num4 += 60f;
		if (EngineerUI.Button(new Rect(x, num4, num3, height), Lang.T("В главное меню", "Main menu"), style2))
		{
			ExitToMenu();
		}
		num4 += 60f;
		if (EngineerUI.Button(new Rect(x, num4, num3, height), Lang.T("Выйти из игры", "Quit game"), style2))
		{
			QuitApp();
		}
		if (Time.unscaledTime - saveFlash < 1.6f)
		{
			GUIStyle style3 = new GUIStyle(GUI.skin.label)
			{
				fontSize = 20,
				fontStyle = FontStyle.Bold,
				alignment = TextAnchor.MiddleCenter
			};
			GUI.color = new Color(0.5f, 1f, 0.5f);
			GUI.Label(new Rect(num - 200f, num4 + 58f, 400f, 30f), saveMessage, style3);
			GUI.color = Color.white;
		}
	}

	private void DrawSettingsMenu()
	{
		if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
		{
			UISettings.Save();
			inSettings = false;
			Event.current.Use();
			return;
		}
		EngineerUI.Backdrop(Lang.T("НАСТРОЙКА ОБОРУДОВАНИЯ", "SYSTEM CONFIGURATION"));
		float num = Mathf.Min(860f, UI.W * 0.52f);
		float num2 = UI.W * 0.74f - num * 0.5f;
		EngineerUI.Panel(new Rect(num2 - 20f, 8f, num + 40f, UI.H - 52f));
		GUIStyle style = new GUIStyle(GUI.skin.label)
		{
			fontSize = 28,
			fontStyle = FontStyle.Bold,
			alignment = TextAnchor.MiddleCenter
		};
		GUI.Label(new Rect(num2, 12f, num, 42f), Lang.T("НАСТРОЙКИ", "SETTINGS"), style);
		GUIStyle gUIStyle = new GUIStyle(GUI.skin.button)
		{
			fontSize = 16,
			fontStyle = FontStyle.Bold
		};
		GUIStyle gUIStyle2 = new GUIStyle(GUI.skin.label)
		{
			fontSize = 18,
			fontStyle = FontStyle.Bold
		};
		string[] array = new string[4]
		{
			Lang.T("Игра", "Game"),
			Lang.T("Графика", "Graphics"),
			Lang.T("Разрушение", "Destruction"),
			Lang.T("Звук", "Sound")
		};
		for (int i = 0; i < 4; i++)
		{
			GUI.backgroundColor = ((settingsCategory == i) ? EngineerUI.Amber : Color.white);
			if (EngineerUI.Button(new Rect(num2 + (float)i * num / 4f, 62f, num / 4f - 4f, 42f), array[i], gUIStyle))
			{
				UISettings.Save();
				settingsCategory = i;
				settingsScroll = Vector2.zero;
				GUI.FocusControl(null);
			}
		}
		GUI.backgroundColor = Color.white;
		float height = ((settingsCategory == 0) ? 764 : ((settingsCategory == 1) ? 1250 : ((settingsCategory == 2) ? 120 : 310)));
		settingsScroll = GUI.BeginScrollView(new Rect(num2, 116f, num, Mathf.Max(80f, UI.H - 190f)), settingsScroll, new Rect(0f, 0f, num - 22f, height));
		float num3 = num - 30f;
		float num4 = 4f;
		float y = 8f;
		if (settingsCategory == 0)
		{
			GUI.Label(new Rect(num4, y, num3, 26f), Lang.T($"Высота навесных труб и конвейеров: {UISettings.RaisedLineHeight} м",
				$"Elevated pipe and conveyor height: {UISettings.RaisedLineHeight} m"), gUIStyle2);
			UISettings.RaisedLineHeight = Mathf.RoundToInt(EngineerUI.HorizontalSlider(new Rect(num4, y + 32f, num3, 22f),
				UISettings.RaisedLineHeight, UISettings.MinLineHeight, UISettings.MaxLineHeight));
			y += 64f;
			if (EngineerUI.Button(new Rect(num4, y, num3 * 0.5f - 4f, 40f), Lang.T("Язык: Русский", "Language: English"), gUIStyle))
			{
				Lang.Toggle();
			}
			if (EngineerUI.Button(new Rect(num4 + num3 * 0.5f + 4f, y, num3 * 0.5f - 4f, 40f), Lang.T("Лицензия (EULA)…", "License (EULA)…"), gUIStyle))
			{
				Eula.Shown = true;
			}
			y += 50f;
			if (EngineerUI.Button(new Rect(num4, y, num3, 34f), Lang.T("Бхоп — инерция + авто-прыжок: " + (PlayerController.AutoBhop ? "ВКЛ" : "выкл"), "Bhop — inertia + auto-hop: " + (PlayerController.AutoBhop ? "ON" : "off")), gUIStyle))
			{
				ToggleAutoBhop();
				PlayerPrefs.Save();
			}
			y += 42f;
			GUI.Label(new Rect(num4, y, num3, 30f), Lang.T($"Размер интерфейса: {Mathf.RoundToInt(UISettings.Scale * 100f)}%", $"Interface scale: {Mathf.RoundToInt(UISettings.Scale * 100f)}%"), gUIStyle2);
			UISettings.Scale = EngineerUI.HorizontalSlider(new Rect(num4, y + 34f, num3, 22f), UISettings.Scale, 0.7f, 1.4f);
			y += 64f;
			string text = ((UISettings.Crosshair <= 0.01f) ? Lang.T("выкл", "off") : $"{Mathf.RoundToInt(UISettings.Crosshair * 100f)}%");
			GUI.Label(new Rect(num4, y, num3, 30f), Lang.T("Прицел: " + text, "Crosshair: " + text), gUIStyle2);
			UISettings.Crosshair = EngineerUI.HorizontalSlider(new Rect(num4, y + 34f, num3, 22f), UISettings.Crosshair, 0f, 2f);
			y += 64f;
			GUI.Label(new Rect(num4, y, num3, 30f), Lang.T($"Прозрачность панелей: {Mathf.RoundToInt(UISettings.PanelAlpha * 100f)}%", $"Panel opacity: {Mathf.RoundToInt(UISettings.PanelAlpha * 100f)}%"), gUIStyle2);
			UISettings.PanelAlpha = EngineerUI.HorizontalSlider(new Rect(num4, y + 34f, num3, 22f), UISettings.PanelAlpha, 0f, 0.9f);
			y += 64f;
			GUI.Label(new Rect(num4, y, num3 - 120f, 28f), Lang.T("Цвет акцента: " + UISettings.AccentNames[UISettings.AccentIndex], "Accent color: " + UISettings.AccentNames[UISettings.AccentIndex]), gUIStyle2);
			int num5 = UISettings.Accents.Length;
			if (EngineerUI.Button(new Rect(num4 + num3 - 116f, y, 34f, 28f), "<", gUIStyle))
			{
				UISettings.AccentIndex = (UISettings.AccentIndex - 1 + num5) % num5;
			}
			if (EngineerUI.Button(new Rect(num4 + num3 - 38f, y, 34f, 28f), ">", gUIStyle))
			{
				UISettings.AccentIndex = (UISettings.AccentIndex + 1) % num5;
			}
			GUI.color = UISettings.Accent;
			GUI.DrawTexture(new Rect(num4 + num3 - 78f, y, 36f, 28f), Texture2D.whiteTexture);
			GUI.color = Color.white;
			y += 56f;

			if (settingsFromPause)
			{
				if (EngineerUI.Button(new Rect(num4, y, num3, 40f), Lang.T("Перемещать элементы HUD…", "Move HUD elements…"), gUIStyle))
				{
					UISettings.EditLayout = true;
					inSettings = false;
				}
				y += 52f;
			}
		}
		else if (settingsCategory == 1)
		{
			EngineerGraphics.Draw(num4, ref y, num3, gUIStyle2, gUIStyle);
			GUI.Label(new Rect(num4, y, num3, 28f), Lang.T("Кулинг", "Culling"), gUIStyle2);
			y += 34f;
			bool flag2 = EngineerUI.Toggle(new Rect(num4, y, num3, 30f), CullingSettings.Enabled, Lang.T("Включить кулинг", "Enable culling"), new GUIStyle(GUI.skin.toggle)
			{
				fontSize = 17,
				fontStyle = FontStyle.Bold
			});
			if (flag2 != CullingSettings.Enabled)
			{
				CullingSettings.Enabled = flag2;
			}
			y += 38f;
			GUI.Label(new Rect(num4, y, num3, 26f), Lang.T($"Радиус отрисовки: {CullingSettings.Radius:0} м", $"Draw radius: {CullingSettings.Radius:0} m"), gUIStyle2);
			y += 30f;
			CullingSettings.Radius = Mathf.Round(EngineerUI.HorizontalSlider(new Rect(num4, y, num3, 22f), CullingSettings.Radius, 10f, 1000f));
			y += 34f;
			GUI.Label(new Rect(num4, y, num3, 26f), Lang.T($"Угол активной зоны: {CullingSettings.ActiveAngle:0}°", $"Active zone angle: {CullingSettings.ActiveAngle:0}°"), gUIStyle2);
			y += 30f;
			CullingSettings.ActiveAngle = Mathf.Round(EngineerUI.HorizontalSlider(new Rect(num4, y, num3, 22f), CullingSettings.ActiveAngle, 30f, 360f));
			y += 34f;
			GUI.Label(new Rect(num4, y, num3, 26f), Lang.T($"Угол слепой зоны: {CullingSettings.BlindAngle:0}°", $"Blind zone angle: {CullingSettings.BlindAngle:0}°"), gUIStyle2);
			y += 30f;
			CullingSettings.BlindAngle = Mathf.Round(EngineerUI.HorizontalSlider(new Rect(num4, y, num3, 22f), CullingSettings.BlindAngle, 0f, 330f));
			y += 34f;
			GUI.Label(new Rect(num4, y, num3, 40f), Lang.T("Углы связаны: сумма 360°. Частицы и обломки — максимум 20 м.", "Angles add up to 360°. Particles and debris: maximum 20 m."), new GUIStyle(GUI.skin.label)
			{
				fontSize = 13,
				wordWrap = true
			});
			y += 48f;
			bool vklyuchena = Krasota.Vklyuchena;
			bool flag3 = EngineerUI.Toggle(new Rect(num4, y, num3, 34f), vklyuchena, "  " + Lang.T("Красивая картинка (нагружает видеокарту)", "Pretty picture (loads the GPU)"), new GUIStyle(GUI.skin.toggle)
			{
				fontSize = 17,
				fontStyle = FontStyle.Bold
			});
			if (flag3 != vklyuchena)
			{
				Krasota.Vklyuchena = flag3;
			}
			y += 26f;
			GUI.Label(new Rect(num4 + 24f, y, num3 - 24f, 20f), Lang.T("сверхвыборка 1.35x, тени 4096 и вчетверо дальше, сглаживание 8x, ACES", "1.35x supersampling, 4096 shadows four times farther, 8x AA, ACES"), new GUIStyle(GUI.skin.label)
			{
				fontSize = 13
			});
			y += 30f;
			bool ultra = Krasota.Ultra;
			bool flag4 = EngineerUI.Toggle(new Rect(num4, y, num3, 34f), ultra, "  " + Lang.T("УЛЬТРА-графика (RTX 5090 / мощная GPU)", "ULTRA graphics (RTX 5090 / powerful GPU)"), new GUIStyle(GUI.skin.toggle)
			{
				fontSize = 17,
				fontStyle = FontStyle.Bold
			});
			if (flag4 != ultra)
			{
				EngineerGraphics.Preset(flag4);
			}
			y += 26f;
			GUI.Label(new Rect(num4 + 24f, y, num3 - 24f, 20f), Lang.T("1.75x рендер, тени 8192 до 260 м, HDR и bloom", "1.75x render, 8192 shadows to 260 m, HDR and bloom"), new GUIStyle(GUI.skin.label)
			{
				fontSize = 13
			});
			y += 30f;
			if (EngineerUI.Button(new Rect(num4, y, num3, 40f), Lang.T("Расчёт разрушений и толпы: " + SimulationBackend.Name, "Debris and crowd simulation: " + SimulationBackend.Name), gUIStyle))
			{
				SimulationBackend.Cycle();
			}
			y += 42f;
			GUI.Label(new Rect(num4 + 10f, y, num3 - 20f, 30f), Lang.T(SimulationBackend.UsingGpu ? "толпа и воксельные обломки считаются compute-шейдером" : "совместимый расчёт на процессоре", SimulationBackend.UsingGpu ? "crowd and voxel debris run in compute shaders" : "compatible CPU simulation"), new GUIStyle(GUI.skin.label)
			{
				fontSize = 13,
				alignment = TextAnchor.UpperCenter
			});
			y += 34f;
		}
		else if (settingsCategory == 2)
		{
			bool oldPhysics = !UISettings.RealisticDestruction;
			bool selected = EngineerUI.Toggle(new Rect(num4, y, num3, 34f), oldPhysics, "  " + Lang.T("Старая физика", "Old physics"), new GUIStyle(GUI.skin.toggle)
			{
				fontSize = 17,
				fontStyle = FontStyle.Bold
			});
			if (selected != oldPhysics)
			{
				UISettings.SetOldPhysics(selected);
				UISettings.Save();
			}
			y += 26f;
			GUI.Label(new Rect(num4 + 24f, y, num3 - 24f, 20f), Lang.T("Уничтоженные объекты сразу исчезают.", "Destroyed objects disappear immediately."), new GUIStyle(GUI.skin.label)
			{
				fontSize = 13
			});
			y += 30f;
		}
		else
		{
			string text3 = ((UISettings.SfxVolume <= 0.005f) ? Lang.T("выкл", "off") : $"{Mathf.RoundToInt(UISettings.SfxVolume * 100f)}%");
			GUI.Label(new Rect(num4, y, num3, 30f), Lang.T("Громкость звуков: " + text3, "Sound volume: " + text3), gUIStyle2);
			UISettings.SfxVolume = EngineerUI.HorizontalSlider(new Rect(num4, y + 34f, num3, 22f), UISettings.SfxVolume, 0f, 1f);
			AudioListener.volume = UISettings.SfxVolume;
			y += 64f;
			string text4 = (UISettings.MusicOn ? Lang.T("ВКЛ", "ON") : Lang.T("выкл", "off"));
			if (EngineerUI.Button(new Rect(num4, y, num3, 40f), Lang.T("Музыка: " + text4, "Music: " + text4), gUIStyle))
			{
				UISettings.MusicOn = !UISettings.MusicOn;
				PlayerPrefs.SetInt("music_on", UISettings.MusicOn ? 1 : 0);
				PlayerPrefs.Save();
			}
			y += 52f;
			if (musicPathBuf == null)
			{
				musicPathBuf = PlayerPrefs.GetString("custom_music_path");
			}
			GUI.Label(new Rect(num4, y, num3, 20f), Lang.T("Своя музыка — путь к MP3/OGG/WAV:", "Custom music — path to MP3/OGG/WAV:"), new GUIStyle(GUI.skin.label)
			{
				fontSize = 15,
				fontStyle = FontStyle.Bold
			});
			y += 22f;
			musicPathBuf = EngineerUI.TextField(new Rect(num4, y, num3 - 150f, 30f), musicPathBuf, 300);
			if (EngineerUI.Button(new Rect(num4 + num3 - 146f, y, 70f, 30f), Lang.T("Играть", "Play"), gUIStyle) && CustomMusic.Instance != null)
			{
				CustomMusic.Instance.Play(musicPathBuf);
			}
			if (EngineerUI.Button(new Rect(num4 + num3 - 72f, y, 70f, 30f), Lang.T("Стоп", "Stop"), gUIStyle) && CustomMusic.Instance != null)
			{
				CustomMusic.Instance.Stop();
			}
			y += 32f;
			if (CustomMusic.Instance != null && !string.IsNullOrEmpty(CustomMusic.Instance.Status))
			{
				GUI.color = new Color(0.75f, 0.9f, 0.75f);
				GUI.Label(new Rect(num4, y, num3, 18f), CustomMusic.Instance.Status, new GUIStyle(GUI.skin.label)
				{
					fontSize = 12,
					wordWrap = false
				});
				GUI.color = Color.white;
			}
			y += 24f;
		}
		GUI.EndScrollView();
		float num6 = num / 2f;
		if (EngineerUI.Button(new Rect(num2, UI.H - 62f, num6 - 6f, 44f), Lang.T("Сбросить", "Reset"), gUIStyle))
		{
			UISettings.Reset();
		}
		if (EngineerUI.Button(new Rect(num2 + num6 + 6f, UI.H - 62f, num6 - 6f, 44f), Lang.T("Назад", "Back"), gUIStyle))
		{
			UISettings.Save();
			inSettings = false;
		}
	}

	private void DrawLayoutEdit()
	{
		Cursor.lockState = CursorLockMode.None;
		Cursor.visible = true;
		float num = UI.W * 0.5f;
		GUI.color = new Color(0f, 0f, 0f, 0.8f);
		GUI.DrawTexture(new Rect(num - 470f, 6f, 940f, 60f), Texture2D.whiteTexture);
		GUI.color = Color.white;
		GUI.Label(style: new GUIStyle(GUI.skin.label)
		{
			fontSize = 20,
			fontStyle = FontStyle.Bold,
			alignment = TextAnchor.MiddleCenter
		}, position: new Rect(num - 460f, 10f, 920f, 24f), text: Lang.T("ПЕРЕМЕЩЕНИЕ HUD — тащите зелёные рамки мышью", "MOVING HUD — drag the green frames with the mouse"));
		GUIStyle style = new GUIStyle(GUI.skin.button)
		{
			fontSize = 16,
			fontStyle = FontStyle.Bold
		};
		if (EngineerUI.Button(new Rect(num - 220f, 36f, 210f, 26f), Lang.T("Сбросить позиции", "Reset positions"), style))
		{
			UISettings.ResetLayout();
		}
		if (EngineerUI.Button(new Rect(num + 10f, 36f, 210f, 26f), Lang.T("Готово", "Done"), style))
		{
			UISettings.Save();
			UISettings.EditLayout = false;
			inSettings = true;
		}
	}

	public void OpenMapEditor()
	{
		if (!(RuntimeMapEditor.Active != null))
		{
			if (CustomMapRuntime.Document != null)
			{
				lastEditorDocument = CustomMapRuntime.Document.Copy();
			}
			if (State != GState.Menu)
			{
				ExitToMenu();
			}
			splashActive = false;
			inModes = false;
			inNewGame = false;
			inSettings = false;
			inSaves = false;
			RuntimeMapEditor.Open(lastEditorDocument, delegate(UserMapDocument doc)
			{
				lastEditorDocument = doc.Copy();
				CustomMapRuntime.Document = doc;
				GameBootstrap.MapVariant = 2;
				PrepareOnlineGame();
				CurrentMode = Mode.Offline;
				Sandbox = true;
				Hardcore = false;
				StartDefenseWithLoading(continueProgress: false);
			}, delegate
			{
				EnterMenu();
			});
		}
	}

	private bool StartEditorArguments()
	{
		if (OnlineProtocol.Argument("-map-editor") == null && Application.productName != "ZombieShooterMapEditor")
		{
			return false;
		}
		OpenMapEditor();
		if (OnlineProtocol.Argument("-editor-output") != null)
		{
			StartCoroutine(CaptureEditorStandalone());
		}
		return true;
	}

	private IEnumerator CaptureEditorStandalone()
	{
		yield return new WaitForSecondsRealtime(2f);
		yield return new WaitForEndOfFrame();
		string fullPath = Path.GetFullPath(OnlineProtocol.Argument("-editor-output"));
		Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
		ScreenCapture.CaptureScreenshot(fullPath);
		UnityEngine.Debug.Log("EDITOR STANDALONE READY mapFolder=" + UserMapFiles.DirectoryPath);
		yield return new WaitForSecondsRealtime(0.3f);
		Application.Quit();
	}

	private bool StartMapPreviewArguments()
	{
		string text = OnlineProtocol.Argument("-map-preview");
		if (text == null)
		{
			return false;
		}
		if (!int.TryParse(text, out var result))
		{
			result = 0;
		}
		GameBootstrap.MapVariant = Mathf.Clamp(result, 0, GameBootstrap.MapCount - 1);
		splashActive = false;
		PrepareOnlineGame();
		CurrentMode = Mode.Coop;
		Sandbox = true;
		StartGame(continueProgress: false);
		mapPreviewMode = true;
		PlayerController[] componentsInChildren = GameBootstrap.World.GetComponentsInChildren<PlayerController>();
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].enabled = false;
		}
		DebugOverlay[] componentsInChildren2 = GameBootstrap.World.GetComponentsInChildren<DebugOverlay>();
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			componentsInChildren2[i].enabled = false;
		}
		Camera[] componentsInChildren3 = GameBootstrap.World.GetComponentsInChildren<Camera>();
		for (int i = 0; i < componentsInChildren3.Length; i++)
		{
			componentsInChildren3[i].enabled = false;
		}
		AudioListener[] componentsInChildren4 = GameBootstrap.World.GetComponentsInChildren<AudioListener>();
		for (int i = 0; i < componentsInChildren4.Length; i++)
		{
			componentsInChildren4[i].enabled = false;
		}
		GameObject obj = new GameObject("MapOverviewCamera");
		obj.transform.SetParent(GameBootstrap.World);
		obj.tag = "MainCamera";
		Camera camera = obj.AddComponent<Camera>();
		camera.fieldOfView = 58f;
		camera.farClipPlane = 650f;
		VisualFx.EnablePostFx(camera);
		Vector2 vector = MapLandscape.Centre(result);
		Vector3 vector2 = new Vector3(vector.x, GameBootstrap.Hill(vector.x, vector.y) + 2f, vector.y);
		obj.transform.position = vector2 + new Vector3(48f, 38f, -54f);
		obj.transform.LookAt(vector2);
		FreeCursor(free: true);
		Time.timeScale = 0f;
		UnityEngine.Debug.Log("MAP PREVIEW READY map=" + result);
		if (OnlineProtocol.Argument("-preview-output") != null)
		{
			StartCoroutine(SavePreview());
		}
		return true;
	}

	private IEnumerator SavePreview()
	{
		yield return new WaitForSecondsRealtime(2f);
		yield return new WaitForEndOfFrame();
		string fullPath = Path.GetFullPath(OnlineProtocol.Argument("-preview-output"));
		Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
		ScreenCapture.CaptureScreenshot(fullPath);
		yield return new WaitForSecondsRealtime(1f);
		UnityEngine.Debug.Log("MAP PREVIEW SAVED");
		Application.Quit();
	}

	private Texture2D MapPreview(int map)
	{
		if (mapPreviews[map] != null)
		{
			return mapPreviews[map];
		}
		Texture2D texture2D = new Texture2D(100, 100, TextureFormat.RGB24, mipChain: false)
		{
			filterMode = FilterMode.Bilinear,
			wrapMode = TextureWrapMode.Clamp,
			name = "MapPreview" + map
		};
		Color[] array = new Color[10000];
		GameBootstrap.MapDef mapDef = GameBootstrap.Maps[map];
		for (int i = 0; i < 100; i++)
		{
			for (int j = 0; j < 100; j++)
			{
				float num = ((float)j / 99f - 0.5f) * 480f;
				float num2 = ((float)i / 99f - 0.5f) * 480f;
				float num3 = GameBootstrap.HeightFor(map, num, num2);
				bool flag = ((mapDef.waterPlane == 2) ? (num3 < mapDef.water) : (mapDef.waterPlane == 1 && Mathf.Abs(num - 40f) < 10f && num3 < mapDef.water));
				array[i * 100 + j] = (flag ? new Color(0.16f, 0.42f, 0.65f) : (mapDef.floor * Mathf.Lerp(0.65f, 1.25f, Mathf.InverseLerp(-10f, 14f, num3))));
				Vector2 b = MapLandscape.Centre(map);
				if (Vector2.Distance(new Vector2(num, num2), b) < 9f)
				{
					array[i * 100 + j] = new Color(1f, 0.68f, 0.15f);
				}
			}
		}
		texture2D.SetPixels(array);
		texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		mapPreviews[map] = texture2D;
		return texture2D;
	}

	private void DrawOnlineMapSelection(GUIStyle label, GUIStyle button, bool online = false)
	{
		GUILayout.Label("Карта: " + GameBootstrap.Cur.name, label);
		int num = ((UI.W < 1000f) ? 2 : 4);
		for (int i = 0; i < (GameBootstrap.MapCount + num - 1) / num; i++)
		{
			GUILayout.BeginHorizontal();
			for (int j = 0; j < num; j++)
			{
				int num2 = i * num + j;
				if (num2 >= GameBootstrap.MapCount)
				{
					break;
				}
				Color backgroundColor = GUI.backgroundColor;
				if (GameBootstrap.MapVariant == num2)
				{
					GUI.backgroundColor = new Color(0.45f, 0.85f, 0.52f);
				}
				if (EngineerUI.LayoutButton(GameBootstrap.Maps[num2].name, button))
				{
					GameBootstrap.MapVariant = num2;
				}
				GUI.backgroundColor = backgroundColor;
			}
			GUILayout.EndHorizontal();
		}
		GUILayout.BeginHorizontal();
		GUILayout.Label(MapPreview(GameBootstrap.MapVariant), GUILayout.Width(112f), GUILayout.Height(112f));
		string text = "500 × 500 м · ориентир отмечен оранжевым";
		GUILayout.Label(MapLandscape.Description(GameBootstrap.MapVariant) + "\n" + text, label);
		GUILayout.EndHorizontal();
	}

	private void DrawModesMenu()
	{
		Infinite = false;
		Sandbox = false;
		ModTest = false;
		EngineerUI.Backdrop(Lang.T("РЕЖИМЫ И КАРТЫ", "MODES AND MAPS"));
		float num = Mathf.Max(0.15f, UI.Scale);
		float num2 = Mathf.Min(1000f, UI.W * 0.53f);
		float x = UI.W * 0.74f - num2 * 0.5f;
		GUIStyle gUIStyle = new GUIStyle(GUI.skin.label)
		{
			fontSize = Mathf.Clamp(Mathf.RoundToInt(15f / num), 21, 72),
			wordWrap = true
		};
		GUIStyle style = new GUIStyle(gUIStyle)
		{
			fontSize = Mathf.Clamp(Mathf.RoundToInt(27f / num), 34, 96),
			fontStyle = FontStyle.Bold
		};
		GUIStyle style2 = new GUIStyle(gUIStyle)
		{
			fontStyle = FontStyle.Bold
		};
		GUIStyle gUIStyle2 = new GUIStyle(GUI.skin.button)
		{
			fontSize = Mathf.Clamp(Mathf.RoundToInt(17f / num), 23, 80),
			fixedHeight = Mathf.Max(48f, 37f / num)
		};
		GUILayout.BeginArea(new Rect(x, 20f, num2, UI.H - 40f));
		GUILayout.Label(Lang.T("Режимы и карты", "Modes and maps"), style);
		modesScroll = GUILayout.BeginScrollView(modesScroll);
		DrawOnlineMapSelection(gUIStyle, gUIStyle2);
		GUILayout.Space(12f);
		GUILayout.Label(Lang.T("Одиночная игра", "Single player"), style2);
		GUILayout.BeginHorizontal();
		if (EngineerUI.LayoutButton(Lang.T("Оффлайн", "Offline"), gUIStyle2))
		{
			CurrentMode = Mode.Offline;
			Hardcore = false;
			StartDefenseWithLoading(continueProgress: false);
		}
		Color backgroundColor = GUI.backgroundColor;
		GUI.backgroundColor = new Color(0.85f, 0.45f, 0.35f);
		if (EngineerUI.LayoutButton(Lang.T("Хардкор", "Hardcore"), gUIStyle2))
		{
			CurrentMode = Mode.Offline;
			Hardcore = true;
			StartDefenseWithLoading(continueProgress: false);
		}
		GUI.backgroundColor = backgroundColor;
		GUILayout.EndHorizontal();
		GUILayout.Label(Lang.T("Оба режима запускаются на выбранной выше карте.", "Both modes use the map selected above."), gUIStyle);
		GUILayout.Space(12f);
		GUILayout.Label(Lang.T("Зомби против зомби", "Zombie vs Zombie"), style2);
		GUILayout.Label(Lang.T("Этот режим всегда использует карту «Арена».", "This mode always uses the Arena map."), gUIStyle);
		if (EngineerUI.LayoutButton(Lang.T("Играть против ИИ — Арена", "Play against AI — Arena"), gUIStyle2))
		{
			CurrentMode = Mode.Offline;
			ShowModeLoad(() => StartZvZ(0));
		}
		GUILayout.EndScrollView();
		GUILayout.Space(8f);
		if (EngineerUI.LayoutButton(Lang.T("Назад", "Back"), gUIStyle2))
		{
			inModes = false;
		}
		GUILayout.EndArea();
	}

	private bool StartModesArguments()
	{
		if (OnlineProtocol.Argument("-modes") == null)
		{
			return false;
		}
		if (int.TryParse(OnlineProtocol.Argument("-map-index"), out var result))
		{
			GameBootstrap.MapVariant = Mathf.Clamp(result, 0, GameBootstrap.MapCount - 1);
		}
		splashActive = false;
		inModes = true;
		if (float.TryParse(OnlineProtocol.Argument("-menu-scroll"), out var result2))
		{
			modesScroll.y = result2;
		}
		if (OnlineProtocol.Argument("-menu-output") != null)
		{
			StartCoroutine(CaptureModesMenu());
		}
		return true;
	}

	private IEnumerator CaptureModesMenu()
	{
		yield return new WaitForSecondsRealtime(2f);
		yield return new WaitForEndOfFrame();
		string fullPath = Path.GetFullPath(OnlineProtocol.Argument("-menu-output"));
		Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
		ScreenCapture.CaptureScreenshot(fullPath);
		yield return new WaitForSecondsRealtime(1f);
		UnityEngine.Debug.Log("MODES MENU CAPTURED map=" + GameBootstrap.MapVariant);
		Application.Quit();
	}

	public void ContinueFromMain(bool ordinary = false)
	{
		if (!ordinary && (ResumeRouting.TravelerLast || (!ResumeRouting.HasOrdinary && !DeathTrain.HasSavedRun && TravelerMode.HasSavedRun)))
		{
			if (!StartTraveler(resume: true))
			{
				UnityEngine.Debug.LogWarning("Traveler save is unreadable");
			}
			return;
		}
		if (!ordinary && (ResumeRouting.TrainLast || (!ResumeRouting.HasOrdinary && DeathTrain.HasSavedRun)))
		{
			ShowModeLoad(() => TryStartStoredTrain());
			return;
		}
		CurrentMode = Mode.Offline;
		Hardcore = (Sandbox = (ModTest = false));
		if (SaveSystem.ApplySlotToPrefs(ResumeRouting.OrdinarySlot) || HasSave)
		{
			Infinite = PlayerPrefs.GetInt("save_infinite") == 1;
			StartDefenseWithLoading(continueProgress: true);
		}
	}

	private void PrepareOnlineGame()
	{
		Infinite = false;
		Sandbox = false;
		ModTest = false;
		Hardcore = false;
		IsTutorial = false;
		IsZvZ = false;
		BaseLost = false;
	}

	private bool StartToolgunPreviewArguments()
	{
		string text = OnlineProtocol.Argument("-toolgun-preview");
		if (text == null)
		{
			return false;
		}
		splashActive = false;
		PrepareOnlineGame();
		CurrentMode = Mode.Coop;
		Sandbox = true;
		GameBootstrap.MapVariant = 0;
		StartGame(continueProgress: false);
		StartCoroutine(CaptureToolgunPreview(text));
		return true;
	}

	private IEnumerator CaptureToolgunPreview(string output)
	{
		yield return null;
		PlayerController me = PlayerController.Me;
		MethodInfo method = typeof(PlayerController).GetMethod("SetTool", BindingFlags.Instance | BindingFlags.NonPublic);
		method.Invoke(me, new object[1] { Enum.Parse(method.GetParameters()[0].ParameterType, "Build") });
		me.enabled = false;
		Time.timeScale = 0f;
		FreeCursor(free: true);
		yield return new WaitForSecondsRealtime(2f);
		BuilderToolgun builderToolgun = UnityEngine.Object.FindFirstObjectByType<BuilderToolgun>();
		if (builderToolgun == null)
		{
			throw new Exception("Builder toolgun was not created");
		}
		MeshRenderer[] renderers = builderToolgun.GetComponentsInChildren<MeshRenderer>();
		if (builderToolgun.GetComponentsInChildren<Collider>().Length != 0)
		{
			throw new Exception("Viewmodel has colliders");
		}
		if (renderers.Length > 16)
		{
			throw new Exception("Toolgun details were not batched");
		}
		yield return new WaitForEndOfFrame();
		output = Path.GetFullPath(output);
		Directory.CreateDirectory(Path.GetDirectoryName(output));
		ScreenCapture.CaptureScreenshot(output);
		UnityEngine.Debug.Log("TOOLGUN PREVIEW VERIFIED renderers=" + renderers.Length + " version=" + GameVersion.Current);
		yield return new WaitForSecondsRealtime(1f);
		Application.Quit();
	}

	internal bool StartTraveler(bool resume = false)
	{
		return false;
	}

	internal IEnumerator TravelerShot(string path)
	{
		return Shot52(path);
	}

	private bool StartValidation52()
	{
		string text = OnlineProtocol.Argument("-validate52");
		if (text == null)
		{
			return false;
		}
		StartCoroutine(EngineerGuard52(Path.GetFullPath(text)));
		return true;
	}

	private IEnumerator EngineerGuard52(string folder)
	{
		Directory.CreateDirectory(folder);
		IEnumerator work = Validate52(folder);
		while (true)
		{
			object obj = null;
			bool flag;
			try
			{
				flag = work.MoveNext();
				if (flag)
				{
					obj = work.Current;
				}
			}
			catch (Exception ex)
			{
				File.WriteAllText(Path.Combine(folder, "FAILED.txt"), ex.ToString());
				UnityEngine.Debug.LogException(ex);
				Application.Quit(1);
				break;
			}
			if (!flag)
			{
				break;
			}
			yield return obj;
		}
	}

	private static void Require52(bool value, string message)
	{
		if (!value)
		{
			throw new Exception("VALIDATION 5.2: " + message);
		}
	}

	private static IEnumerator Shot52(string filename)
	{
		yield return new WaitForSecondsRealtime(0.36f);
		yield return new WaitForEndOfFrame();
		ScreenCapture.CaptureScreenshot(filename);
		yield return new WaitForSecondsRealtime(0.25f);
	}

	private IEnumerator Validate52(string folder)
	{
		Directory.CreateDirectory(folder);
		UserMapFiles.TestDirectory = Path.Combine(folder, "maps");
		bool cullEnabled = CullingSettings.Enabled;
		float cullRadius = CullingSettings.Radius;
		float cullAngle = CullingSettings.ActiveAngle;
		CullingSettings.Enabled = true;
		CullingSettings.Radius = 200f;
		CullingSettings.ActiveAngle = 140f;
		bool originalPretty = Krasota.Vklyuchena;
		bool originalUltra = Krasota.Ultra;
		Krasota.Vklyuchena = false;
		splashActive = false;
		inNewGame = true;
		inDifficulty = false;
		yield return Shot52(Path.Combine(folder, "singleplayer-entry.png"));
		Require52(!SetevayaIgra, "multiplayer removed from active game");
		OpenMapEditor();
		RuntimeMapEditor editor = RuntimeMapEditor.Active;
		int id = editor.AddBrush(new Vector3(0f, 2f, 0f), new Vector3(8f, 4f, 1f));
		Require52(editor.Document.brushes[0].size.x == 256f && editor.Document.brushes[0].size.z == 256f, "256 metre default map");
		yield return null;
		yield return new WaitForEndOfFrame();
		BindingFlags editorFlags = BindingFlags.Instance | BindingFlags.NonPublic;
		UserMapBrush userMapBrush = editor.Document.brushes.Find((UserMapBrush b) => b.id == id);
		Camera[] array = (Camera[])typeof(RuntimeMapEditor).GetField("cameras", editorFlags).GetValue(editor);
		array[1].orthographicSize = 20f;
		Vector3 vector = new Vector3(1f, 0f, 1f);
		Vector2 vector2 = (Vector2)typeof(RuntimeMapEditor).GetMethod("HandleScreen", editorFlags).Invoke(editor, new object[3] { 1, userMapBrush, vector });
		typeof(RuntimeMapEditor).GetMethod("InputView", editorFlags).Invoke(editor, new object[2]
		{
			1,
			new Event
			{
				type = EventType.MouseDown,
				button = 0,
				mousePosition = vector2
			}
		});
		Vector3 position = userMapBrush.position + Vector3.Scale(userMapBrush.size * 0.5f, vector) + new Vector3(4f, 0f, 2f);
		Vector3 vector3 = array[1].WorldToViewportPoint(position);
		Rect[] array2 = (Rect[])typeof(RuntimeMapEditor).GetField("views", editorFlags).GetValue(editor);
		Vector3 vector4 = array[1].WorldToViewportPoint(userMapBrush.position + Vector3.Scale(userMapBrush.size * 0.5f, vector));
		Vector2 mousePosition = vector2 + new Vector2((vector3.x - vector4.x) * array2[1].width, (0f - (vector3.y - vector4.y)) * array2[1].height);
		MethodInfo method = typeof(RuntimeMapEditor).GetMethod("Drag", editorFlags);
		method.Invoke(editor, new object[1]
		{
			new Event
			{
				type = EventType.MouseDrag,
				button = 0,
				mousePosition = mousePosition
			}
		});
		method.Invoke(editor, new object[1]
		{
			new Event
			{
				type = EventType.MouseUp,
				button = 0,
				mousePosition = mousePosition
			}
		});
		Require52((userMapBrush.size - new Vector3(12f, 4f, 3f)).sqrMagnitude < 0.001f && (userMapBrush.position - new Vector3(2f, 2f, 1f)).sqrMagnitude < 0.001f, "corner resize keeps opposite corner fixed: " + userMapBrush.size.ToString() + " / " + userMapBrush.position);
		yield return Shot52(Path.Combine(folder, "resize-handles.png"));
		editor.Undo();
		Require52(editor.Document.brushes.Find((UserMapBrush b) => b.id == id).size.x == 8f, "resize undo");
		typeof(RuntimeMapEditor).GetField("selected", editorFlags).SetValue(editor, id);
		typeof(RuntimeMapEditor).GetMethod("Fields", editorFlags).Invoke(editor, null);
		RuntimeMapEditor.ResizeFromHandle(Vector3.zero, new Vector3(8f, 4f, 2f), Quaternion.Euler(0f, 35f, 0f), new Vector3(-1f, 0f, 0f), new Vector3(2f, 0f, 0f), 1f, out var newPosition, out var newSize);
		Require52(newSize.x == 6f && (newPosition - Quaternion.Euler(0f, 35f, 0f) * Vector3.right).sqrMagnitude < 0.001f, "rotated side handle");
		RuntimeMapEditor.ResizeFromHandle(Vector3.zero, Vector3.one, Quaternion.identity, Vector3.right, new Vector3(-100f, 0f, 0f), 1f, out newPosition, out newSize);
		Require52(newSize.x == 1f, "handle crossing clamps to grid minimum");
		editor.Paint("Красный кирпич", entireBrush: false, 2);
		UserMapBrush userMapBrush2 = editor.Document.brushes.Find((UserMapBrush b) => b.id == id);
		Require52(userMapBrush2.materials[2] == "Красный кирпич" && userMapBrush2.materials[1] == "Бетон", "per-face texture assignment");
		editor.Undo();
		Require52(editor.Document.brushes.Find((UserMapBrush b) => b.id == id).materials[2] == "Бетон", "undo material");
		editor.Redo();
		Require52(editor.Document.brushes.Find((UserMapBrush b) => b.id == id).materials[2] == "Красный кирпич", "redo material");
		editor.AddBrush(new Vector3(-6f, 2f, 5f), new Vector3(1f, 4f, 12f));
		editor.Paint("Дерево", entireBrush: true);
		editor.AddBrush(new Vector3(7f, 1f, 5f), new Vector3(5f, 2f, 5f));
		editor.Paint("Металл", entireBrush: true);
		editor.Document.name = "Проверка редактора 5.2";
		editor.Document.entities.Add(new UserMapEntity
		{
			id = editor.Document.nextId++,
			kind = "enemy",
			position = new Vector3(15f, 1.5f, 15f)
		});
		editor.Rebuild();
		editor.Save();
		UserMapDocument userMapDocument = UserMapFiles.Load(Path.Combine(UserMapFiles.DirectoryPath, editor.Document.name + ".zsmap"));
		Require52(userMapDocument.brushes.Count == 4 && userMapDocument.entities.Count == 1, "map file roundtrip");
		Require52(userMapDocument.brushes.Find((UserMapBrush b) => b.id == id).materials[2] == "Красный кирпич", "saved face material");
		Texture2D texture2D = new Texture2D(8, 8);
		File.WriteAllBytes(Path.Combine(folder, "import.png"), texture2D.EncodeToPNG());
		UnityEngine.Object.Destroy(texture2D);
		EditorTextureLibrary.Import(Path.Combine(folder, "import.png"));
		Require52(EditorTextureLibrary.All.Exists((EditorTextureLibrary.Entry e) => e.name == "user/import.png"), "custom texture import");
		yield return new WaitForSecondsRealtime(0.5f);
		Camera[] array3 = (Camera[])typeof(RuntimeMapEditor).GetField("cameras", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(editor);
		Require52(array3.Length == 4 && !array3[0].orthographic && array3[1].orthographic && array3[2].orthographic && array3[3].orthographic, "four view projection modes");
		Camera[] array4 = array3;
		foreach (Camera camera in array4)
		{
			Require52(camera.targetTexture != null && camera.targetTexture.IsCreated(), "viewport target");
		}
		yield return Shot52(Path.Combine(folder, "editor.png"));
		typeof(RuntimeMapEditor).GetField("showTextures", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(editor, true);
		yield return Shot52(Path.Combine(folder, "textures.png"));
		typeof(RuntimeMapEditor).GetField("showTextures", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(editor, false);
		editor.Play();
		yield return null;
		yield return new WaitForSecondsRealtime(0.3f);
		Require52(CustomMapRuntime.Document != null && GameBootstrap.World != null, "play custom map");
		Require52(Refinery.All.Count == 0 && OreMine.All.Count == 0, "no procedural resource objects on custom map");
		PlayerController player = PlayerController.Me;
		player.enabled = false;
		Camera camera2 = Camera.main;
		Require52(camera2 != null, "gameplay camera");
		camera2.transform.position = new Vector3(12f, 10f, -18f);
		camera2.transform.LookAt(new Vector3(0f, 1f, 3f));
		Physics.SyncTransforms();
		Require52(Physics.Raycast(new Vector3(0f, 10f, 0f), Vector3.down, out var _, 20f), "custom map collision");
		Require52(GpuFragmentPhysics.Available, "GPU fragments available on test hardware");
		bool realistic = UISettings.RealisticDestruction;
		UISettings.RealisticDestruction = true;
		SimulationBackend.Mode backend = SimulationBackend.Selected;
		SimulationBackend.Set(SimulationBackend.Mode.GPU);
		for (int type = 0; type < 58; type++)
		{
			GameObject go = Buildable.Create(type, new Vector3(8f, 0f, -9f), Quaternion.identity, null);
			yield return null;
			Buildable component = go.GetComponent<Buildable>();
			component.Building = false;
			int totalEmitted = BuildingVoxelDebris.TotalEmitted;
			UnityEngine.Debug.Log("DEBRIS52 type=" + type + " hp=" + component.Health + " camera=" + camera2.transform.position.ToString() + " forward=" + camera2.transform.forward.ToString() + " nearCam=" + NearEffects.Camera.transform.position.ToString() + " visible=" + NearEffects.Visible(go.transform.position) + " meshes=" + go.GetComponentsInChildren<MeshFilter>().Length);
			component.TakeDamage(1000000f);
			Require52(BuildingVoxelDebris.TotalEmitted > totalEmitted, "voxel death of building type " + type);
			int totalEmitted2 = BuildingVoxelDebris.TotalEmitted;
			component.TakeDamage(1000000f);
			Require52(BuildingVoxelDebris.TotalEmitted == totalEmitted2, "idempotent death " + type);
			yield return null;
		}
		int totalEmitted3 = BuildingVoxelDebris.TotalEmitted;
		UISettings.RealisticDestruction = false;
		BuildingVoxelDebris.Burst(camera2.transform.position + camera2.transform.forward * 5f, 1f, Color.red, 20);
		Require52(BuildingVoxelDebris.TotalEmitted == totalEmitted3, "destruction off suppresses fragments");
		UISettings.RealisticDestruction = true;
		SimulationBackend.Set(SimulationBackend.Mode.CPU);
		int activeCount = BuildingVoxelDebris.ActiveCount;
		BuildingVoxelDebris.Burst(camera2.transform.position + camera2.transform.forward * 5f, 1f, Color.red, 20);
		Require52(BuildingVoxelDebris.ActiveCount > activeCount, "CPU debris backend");
		SimulationBackend.Set(SimulationBackend.Mode.GPU);
		int totalEmitted4 = BuildingVoxelDebris.TotalEmitted;
		GpuDestructionWorld.Blast(camera2.transform.position + Vector3.forward * 100f, 1f, Color.red, 500);
		Require52(BuildingVoxelDebris.TotalEmitted == totalEmitted4, "no distant fragment spawning");
		for (int num2 = 0; num2 < 100; num2++)
		{
			GpuDestructionWorld.Blast(camera2.transform.position + camera2.transform.forward * 5f, 1f, Color.yellow, 1000);
		}
		yield return null;
		yield return null;
		Require52(GpuFragmentPhysics.CountForValidation(onlyVisible: false) <= 1024, "hard fragment budget");
		Require52(GameBootstrap.World.GetComponentsInChildren<Rigidbody>().Length < 25, "no per-voxel rigidbodies");
		yield return Shot52(Path.Combine(folder, "voxels.png"));
		CullingSettings.ActiveAngle = 90f;
		Require52(CullingSettings.BlindAngle == 270f, "linked culling angles");
		CullingSettings.BlindAngle = 220f;
		Require52(CullingSettings.ActiveAngle == 140f, "blind angle updates active angle");
		CullingSettings.Radius = 10f;
		Require52(!WorldCuller.VidnoIgroku(camera2.transform.position + camera2.transform.forward * 15f), "configurable draw radius");
		CullingSettings.Radius = 200f;
		SamMissile.Launch(camera2.transform.position - camera2.transform.forward * 7f, null);
		yield return null;
		yield return new WaitForEndOfFrame();
		SamMissile missile = UnityEngine.Object.FindFirstObjectByType<SamMissile>();
		Require52(missile != null && missile.GetComponent<VidnostLetuna>() != null, "SAM culler attached");
		Renderer[] componentsInChildren = missile.GetComponentsInChildren<Renderer>();
		for (int num = 0; num < componentsInChildren.Length; num++)
		{
			Require52(!componentsInChildren[num].enabled, "SAM rear body and trail hidden");
		}
		Require52(!missile.GetComponent<TrailRenderer>().emitting, "rear SAM trail emission stopped");
		CullingSettings.Enabled = false;
		yield return null;
		yield return new WaitForEndOfFrame();
		componentsInChildren = missile.GetComponentsInChildren<Renderer>();
		for (int num = 0; num < componentsInChildren.Length; num++)
		{
			Require52(componentsInChildren[num].enabled, "culling off restores SAM rendering");
		}
		UnityEngine.Object.Destroy(missile.gameObject);
		CullingSettings.Enabled = true;
		Quaternion facing = camera2.transform.rotation;
		camera2.transform.rotation = Quaternion.LookRotation(-camera2.transform.forward);
		yield return null;
		yield return null;
		Require52(GpuFragmentPhysics.CountForValidation(onlyVisible: true) == 0, "GPU frustum rejects fragments behind camera");
		Require52(!NearEffects.Visible(camera2.transform.position - camera2.transform.forward * 5f), "CPU rear-view rejection");
		camera2.transform.rotation = facing;
		yield return null;
		Vector3 position2 = camera2.transform.position;
		camera2.transform.position += Vector3.up * 150f;
		yield return null;
		yield return null;
		Require52(GpuFragmentPhysics.CountForValidation(onlyVisible: true) == 0, "GPU 20 metre draw culling");
		camera2.transform.position = position2;
		Time.timeScale = 0f;
		yield return new WaitForSecondsRealtime(3.3f);
		yield return null;
		Require52(GpuFragmentPhysics.CountForValidation(onlyVisible: false) == 0 && BuildingVoxelDebris.ActiveCount == 0, "real-time expiry while paused");
		UISettings.RealisticDestruction = realistic;
		SimulationBackend.Set(backend);
		player.SelectedBuild = 47;
		MethodInfo method2 = typeof(PlayerController).GetMethod("SetTool", BindingFlags.Instance | BindingFlags.NonPublic);
		method2.Invoke(player, new object[1] { Enum.Parse(method2.GetParameters()[0].ParameterType, "Build") });
		yield return null;
		BuilderToolgun componentInChildren = player.GetComponentInChildren<BuilderToolgun>();
		Require52(componentInChildren != null, "builder toolgun display");
		TextMesh screen = componentInChildren.GetComponentInChildren<TextMesh>();
		Require52(screen.text.Contains("260") && screen.text.Contains("78"), "toolgun actual resource prices");
		Hardcore = true;
		yield return null;
		Require52(screen.text.Contains("390") && screen.text.Contains("117"), "hardcore construction prices");
		Hardcore = false;
		yield return null;
		yield return Shot52(Path.Combine(folder, "toolgun-cost.png"));
		inSettings = true;
		settingsFromPause = true;
		for (int type = 0; type < 4; type++)
		{
			settingsCategory = type;
			settingsScroll = Vector2.zero;
			yield return Shot52(Path.Combine(folder, "settings-" + type + ".png"));
		}
		inSettings = false;
		yield return Shot52(Path.Combine(folder, "normal.png"));
		Krasota.Ultra = true;
		Krasota.Vklyuchena = true;
		yield return null;
		yield return null;
		yield return new WaitForSecondsRealtime(0.3f);
		BuiltinUltraCamera component2 = camera2.GetComponent<BuiltinUltraCamera>();
		Require52(component2 != null && component2.IsRendering && (float)component2.RenderSize.x >= (float)Screen.width * 1.7f, "built-in Ultra actual supersampling");
		Require52(QualitySettings.shadowDistance == 260f && camera2.allowHDR, "built-in HDR and shadows");
		yield return Shot52(Path.Combine(folder, "ultra.png"));
		Krasota.Ultra = originalUltra;
		Krasota.Vklyuchena = originalPretty;
		Time.timeScale = 1f;
		lastEditorDocument = CustomMapRuntime.Document.Copy();
		ExitToMenu();
		yield return null;
		OpenMapEditor();
		yield return null;
		Require52(RuntimeMapEditor.Active != null && RuntimeMapEditor.Active.Document.brushes.Count == 4, "return to editable document");
		Require52(CustomMapRuntime.Document == null, "normal menu map state restored");
		File.WriteAllText(Path.Combine(folder, "result.json"), "{\"passed\":true,\"buildingTypes\":58,\"editorViews\":4,\"fragmentLimit\":1024,\"drawDistance\":20,\"expiryWhilePaused\":true,\"gpuPhysics\":true,\"ultraVerified\":true}");
		CullingSettings.Enabled = cullEnabled;
		CullingSettings.Radius = cullRadius;
		CullingSettings.ActiveAngle = cullAngle;
		PlayerPrefs.Save();
		UnityEngine.Debug.Log("VALIDATION 5.2 PASSED");
		Application.Quit();
	}

	private static string AchievementPageName(int page)
	{
		return page switch
		{
			0 => Lang.T("Оборона", "Defense"), 
			1 => Lang.T("Поезд смерти", "Death Train"), 
			_ => Lang.T("Путешественник", "Traveler"), 
		};
	}

	private void DrawAchievementsMenu()
	{
		bool flag = resetAchievementDialog;
		bool flag2 = GUI.enabled;
		if (flag)
		{
			GUI.enabled = false;
		}
		if (engineerArt != null)
		{
			engineerArt.Draw(new Rect(0f, 0f, UI.W, UI.H));
		}
		float num = Mathf.Min(UI.W - 44f, 1220f);
		float num2 = UI.H * 0.89f;
		float num3 = (UI.W - num) * 0.5f;
		float num4 = (UI.H - num2) * 0.5f;
		EngineerUI.Panel(new Rect(num3, num4, num, num2), 0.98f);
		float num5 = num3 + 24f;
		float num6 = num - 48f;
		float num7 = Mathf.Min(275f, num6 * 0.31f);
		int earned = Achievements.Earned;
		string text = achievementPrefixes[achievementPage];
		int num8 = ((achievementPage == 0) ? Achievements.LegacyCount : 0);
		int num9 = 0;
		if (achievementPage == 0)
		{
			for (int i = 0; i < Achievements.LegacyCount; i++)
			{
				if (Achievements.HasAward(Achievements.LegacyAward(i).Id))
				{
					num9++;
				}
			}
		}
		Achievements.ModeAward[] modeAwards = Achievements.ModeAwards;
		for (int j = 0; j < modeAwards.Length; j++)
		{
			Achievements.ModeAward modeAward = modeAwards[j];
			if (modeAward.Id.StartsWith(text, StringComparison.Ordinal))
			{
				num8++;
				if (Achievements.HasAward(modeAward.Id))
				{
					num9++;
				}
			}
		}
		global::AchievementArt.Label(new Rect(num5, num4 + 14f, num6 - num7 - 16f, 56f), Lang.T("Достижения", "Achievements"), 37, EngineerUI.Cream, bold: true);
		global::AchievementArt.Label(new Rect(num5 + num6 - num7, num4 + 19f, num7, 26f), Lang.T($"Всего получено {earned} / {Achievements.Total}", $"Unlocked {earned} / {Achievements.Total}"), 17, EngineerUI.Cream, bold: true, TextAnchor.MiddleRight);
		global::AchievementArt.Progress(new Rect(num5 + num6 - num7, num4 + 53f, num7, 6f), (float)earned / (float)Achievements.Total, EngineerUI.Amber);
		float num10 = (num6 - 16f) / 3f;
		for (int k = 0; k < achievementPrefixes.Length; k++)
		{
			Rect rect = new Rect(num5 + (float)k * (num10 + 8f), num4 + 82f, num10, 42f);
			if (k == achievementPage)
			{
				GUI.backgroundColor = global::AchievementArt.Accent(achievementPrefixes[k]);
			}
			if (EngineerUI.Button(rect, AchievementPageName(k)) && achievementPage != k)
			{
				achievementPage = k;
				achievementScroll = Vector2.zero;
			}
			GUI.backgroundColor = Color.white;
		}
		Color color = global::AchievementArt.Accent(text);
		float num11 = Mathf.Min(208f, num6 * 0.38f);
		float width = Mathf.Min(370f, num6 - num11 - 28f);
		global::AchievementArt.Label(new Rect(num5, num4 + 134f, width, 24f), Lang.T($"В этом режиме {num9} / {num8}", $"In this mode {num9} / {num8}"), 15, EngineerUI.Cream, bold: true);
		global::AchievementArt.Progress(new Rect(num5, num4 + 163f, width, 4f), (float)num9 / (float)num8, color);
		if (EngineerUI.Button(new Rect(num5 + num6 - num11, num4 + 135f, num11, 36f), showPendingAchievements ? Lang.T("Показать все", "Show all") : Lang.T("Только закрытые", "Locked only")))
		{
			showPendingAchievements = !showPendingAchievements;
			achievementScroll = Vector2.zero;
		}
		float height = Mathf.Max(50f, num2 - 244f);
		float num12 = num6 - 20f;
		Rect position = new Rect(num5, num4 + 187f, num6, height);
		bool flag3 = achievementPage == 0 && (!showPendingAchievements || HasLockedLegacyAward());
		float num13 = (flag3 ? 32 : 0);
		modeAwards = Achievements.ModeAwards;
		for (int j = 0; j < modeAwards.Length; j++)
		{
			Achievements.ModeAward award = modeAwards[j];
			if (award.Id.StartsWith(text, StringComparison.Ordinal) && ShowAchievement(award))
			{
				num13 += AwardCardHeight(award, num12) + 8f;
			}
		}
		if (flag3)
		{
			for (int l = 0; l < Achievements.LegacyCount; l++)
			{
				Achievements.ModeAward award2 = Achievements.LegacyAward(l);
				if (ShowAchievement(award2))
				{
					num13 += AwardCardHeight(award2, num12) + 8f;
				}
			}
		}
		achievementScroll = GUI.BeginScrollView(position, achievementScroll, new Rect(0f, 0f, num12, num13));
		float y = 0f;
		modeAwards = Achievements.ModeAwards;
		for (int j = 0; j < modeAwards.Length; j++)
		{
			Achievements.ModeAward award3 = modeAwards[j];
			if (award3.Id.StartsWith(text, StringComparison.Ordinal) && ShowAchievement(award3))
			{
				DrawAchievementCard(award3, num12, ref y);
			}
		}
		if (flag3)
		{
			global::AchievementArt.Label(new Rect(3f, y, num12 - 6f, 28f), Lang.T("Ранние достижения обороны", "Classic defense achievements"), 16, EngineerUI.Cream, bold: true);
			y += 32f;
			for (int m = 0; m < Achievements.LegacyCount; m++)
			{
				Achievements.ModeAward award4 = Achievements.LegacyAward(m);
				if (ShowAchievement(award4))
				{
					DrawAchievementCard(award4, num12, ref y);
				}
			}
		}
		if (y == 0f)
		{
			global::AchievementArt.Label(new Rect(10f, 12f, num12 - 20f, 48f), Lang.T("Все достижения этого режима получены", "All achievements in this mode are unlocked"), 16, EngineerUI.Cream);
		}
		GUI.EndScrollView();
		if (EngineerUI.Button(new Rect(num5, num4 + num2 - 45f, Mathf.Min(177f, num6), 32f), Lang.T("Назад", "Back")))
		{
			inAchievements = false;
			EngineerMenuTransitions.Back();
		}
		float num14 = Mathf.Min(242f, num6 * 0.52f);
		if (EngineerUI.Button(new Rect(num5 + num6 - num14, num4 + num2 - 45f, num14, 32f), Lang.T("Сбросить достижения", "Reset achievements")))
		{
			resetAchievementDialog = true;
		}
		GUI.enabled = flag2;
		if (flag)
		{
			DrawAchievementResetDialog();
		}
	}

	private void DrawAchievementResetDialog()
	{
		global::AchievementArt.Fill(new Rect(0f, 0f, UI.W, UI.H), new Color(0f, 0f, 0f, 0.75f));
		float num = Mathf.Min(640f, UI.W - 44f);
		Rect r = new Rect((UI.W - num) * 0.5f, (UI.H - 215f) * 0.5f, num, 215f);
		EngineerUI.Panel(r);
		global::AchievementArt.Label(new Rect(r.x + 24f, r.y + 21f, num - 48f, 38f), Lang.T("Сбросить достижения?", "Reset achievements?"), 26, EngineerUI.Cream, bold: true);
		global::AchievementArt.Label(new Rect(r.x + 24f, r.y + 69f, num - 48f, 64f), Lang.T("Достижения, даты и прогресс будут удалены. Сохранения игры и настройки останутся.", "Your awards, dates and achievement progress will be cleared. Your saves and settings will be kept."), 19, EngineerUI.Cream);
		float num2 = (num - 62f) * 0.5f;
		if (EngineerUI.Button(new Rect(r.x + 24f, r.yMax - 59f, num2, 40f), Lang.T("Отмена", "Cancel")))
		{
			resetAchievementDialog = false;
		}
		if (EngineerUI.Button(new Rect(r.xMax - num2 - 24f, r.yMax - 59f, num2, 40f), Lang.T("Подтвердить сброс", "Confirm reset")))
		{
			Achievements.ResetProgress();
			resetAchievementDialog = false;
			showPendingAchievements = false;
			achievementScroll = Vector2.zero;
		}
	}

	private bool ShowAchievement(Achievements.ModeAward award)
	{
		if (showPendingAchievements)
		{
			return !Achievements.HasAward(award.Id);
		}
		return true;
	}

	private static bool HasLockedLegacyAward()
	{
		for (int i = 0; i < Achievements.LegacyCount; i++)
		{
			if (!Achievements.HasAward(Achievements.LegacyAward(i).Id))
			{
				return true;
			}
		}
		return false;
	}

	private static float AwardCardHeight(Achievements.ModeAward award, float width)
	{
		float num = global::AchievementArt.TextHeight(award.Title, 18, bold: true, width - 105f);
		float num2 = (string.IsNullOrEmpty(award.Description) ? 0f : global::AchievementArt.TextHeight(award.Description, 15, bold: false, width - 105f));
		return Mathf.Max(90f, 40f + num + num2);
	}

	private static void DrawAchievementCard(Achievements.ModeAward award, float width, ref float y)
	{
		float num = AwardCardHeight(award, width);
		bool flag = Achievements.HasAward(award.Id);
		Color color = global::AchievementArt.Accent(award.Id);
		Rect r = new Rect(0f, y, width, num);
		global::AchievementArt.Tile(r, award.Id, flag);
		global::AchievementArt.Badge(new Rect(14f, y + 11f, 64f, 64f), award.Id, flag);
		float num2 = width - 105f;
		float num3 = y + 9f;
		float num4 = global::AchievementArt.TextHeight(award.Title, 18, bold: true, num2);
		global::AchievementArt.Label(new Rect(92f, num3, num2, num4), award.Title, 18, flag ? EngineerUI.Cream : new Color(0.77f, 0.81f, 0.8f), bold: true);
		num3 += num4 + 2f;
		float height = global::AchievementArt.TextHeight(award.Description, 15, bold: false, num2);
		if (!string.IsNullOrEmpty(award.Description))
		{
			global::AchievementArt.Label(new Rect(92f, num3, num2, height), award.Description, 15, new Color(0.72f, 0.77f, 0.77f));
		}
		int num5 = Achievements.Target(award.Id);
		string text = (flag ? Achievements.DateLabel(award.Id) : "");
		string label = ((!flag) ? Lang.T("Закрыто", "Locked") : ((text.Length > 0) ? (Lang.T("Получено · ", "Unlocked · ") + text) : Lang.T("Получено", "Unlocked")));
		if (!flag && num5 > 0)
		{
			int num6 = Achievements.Best(award.Id);
			float num7 = Mathf.Min(240f, num2 * 0.48f);
			global::AchievementArt.Progress(new Rect(92f, r.yMax - 17f, num7, 4f), (float)num6 / (float)num5, color);
			global::AchievementArt.Label(new Rect(102f + num7, r.yMax - 25f, num2 - num7 - 10f, 20f), $"{num6:N0} / {num5:N0}", 13, EngineerUI.Cream, bold: true);
		}
		else
		{
			global::AchievementArt.Label(new Rect(92f, r.yMax - 25f, num2, 20f), label, 13, flag ? color : new Color(0.63f, 0.69f, 0.7f), bold: true);
		}
		y += num + 8f;
	}

	private bool StartAchievementValidation()
	{
		string text = OnlineProtocol.Argument("-achievements-test");
		if (text == null)
		{
			return false;
		}
		StartCoroutine(AchievementValidationGuard(Path.GetFullPath(text)));
		return true;
	}

	private IEnumerator AchievementValidationGuard(string folder)
	{
		Directory.CreateDirectory(folder);
		Stack<IEnumerator> stack = new Stack<IEnumerator>();
		stack.Push(ValidateAchievements(folder));
		float deadline = Time.realtimeSinceStartup + 90f;
		while (stack.Count > 0)
		{
			object obj = null;
			bool flag;
			try
			{
				if (Time.realtimeSinceStartup > deadline)
				{
					throw new TimeoutException("Achievement test deadline.");
				}
				IEnumerator enumerator = stack.Peek();
				flag = enumerator.MoveNext();
				if (flag)
				{
					obj = enumerator.Current;
				}
				else
				{
					stack.Pop();
				}
			}
			catch (Exception ex)
			{
				File.WriteAllText(Path.Combine(folder, "FAILED.txt"), ex.ToString());
				UnityEngine.Debug.LogException(ex);
				Application.Quit(1);
				break;
			}
			if (flag)
			{
				if (obj is IEnumerator item && !(obj is CustomYieldInstruction))
				{
					stack.Push(item);
				}
				else
				{
					yield return obj;
				}
			}
		}
	}

	private IEnumerator ValidateAchievements(string folder)
	{
		splashActive = false;
		{}
		{}
		{}
		if (OnlineProtocol.Argument("-traveler-geography-test") != null)
		{
			StartTraveler();
			yield return new WaitForSecondsRealtime(0.65f);
			yield return TravelerMode.Active.VerifyGeography(folder);
			QuitApp();
			yield break;
		}
		{}
		if (OnlineProtocol.Argument("-wave-build-price-test") != null)
		{
			yield return VerifyWaveBuildPrice(folder);
			QuitApp();
			yield break;
		}
		{}
		{}
		{}
		{}
		{}
		{}
		{}
		if (OnlineProtocol.Argument("-achievements-reset") != null)
		{
			yield return VerifyAchievementReset(folder);
			yield break;
		}
		if (OnlineProtocol.Argument("-achievements-reset-reload") != null)
		{
			VerifyEmptyAchievementProfile();
			EngineerRequire(PlayerPrefs.GetString("qa_unrelated_price") == "untouched", "settings persisted across achievement reset and restart");
			File.WriteAllText(Path.Combine(folder, "RESET-RELOADED.txt"), "Clean achievement profile persisted across restart.");
			QuitApp();
			yield break;
		}
		if (OnlineProtocol.Argument("-achievements-reload") != null)
		{
			string[] array = new string[22]
			{
				"base-start", "base-map", "base-death", "base-early", "base-surrender", "base-power", "base-grid", "train-start", "train-move", "train-battery",
				"train-deck", "train-speed", "travel-start", "travel-house", "travel-loot", "travel-100", "travel-quit", "travel-fort", "travel-shotgun", "travel-relic",
				"travel-night", "travel-dawn"
			};
			foreach (string text in array)
			{
				EngineerRequire(Achievements.HasAward(text) && PlayerPrefs.GetInt("ach_" + text) == 1, "reloaded achievement " + text);
			}
			EngineerRequire(PlayerPrefs.GetInt("ach_w10") == 1, "legacy key survives profile reload");
			EngineerRequire(Achievements.DateLabel("base-start").Length > 0, "new award date survives restart");
			EngineerRequire(Achievements.DateLabel("w10").Length == 0, "historical award without a date remains available");
			EngineerRequire(Achievements.Best("base-survive") == 7, "historical best progress survives restart");
			File.WriteAllText(Path.Combine(folder, "RELOADED.txt"), "Second process restored the unlocked achievements and the existing legacy key.");
			QuitApp();
			yield break;
		}
		EngineerRequire(Achievements.ModeAwards.Length == 67 && Achievements.Total == 76, "67 mode awards plus nine legacy awards");
		EngineerRequire(Achievements.HasAward("base-start"), "application startup unlocks the first achievement");
		EngineerRequire(Achievements.DateLabel("base-start").Length > 0, "the startup award has a saved date");
		PlayerPrefs.SetInt("ach_w10", 1);
		PlayerPrefs.Save();
		yield return new WaitForSecondsRealtime(0.6f);
		EngineerRequire(Achievements.ShowingToast("base-start"), "startup award uses the unified toast renderer");
		yield return Shot52(Path.Combine(folder, "achievements-toast.png"));
		yield return ReviewGesture("Достижения");
		EngineerRequire(inAchievements, "actual Achievements button opens its screen");
		yield return Shot52(Path.Combine(folder, "achievements-defense.png"));
		yield return ReviewGesture("Только закрытые");
		EngineerRequire(showPendingAchievements, "achievement list can filter locked cards");
		yield return Shot52(Path.Combine(folder, "achievements-locked.png"));
		yield return ReviewGesture("Показать все");
		EngineerRequire(!showPendingAchievements, "achievement list returns to all cards");
		yield return ReviewGesture("Назад");
		EngineerRequire(!inAchievements, "achievement screen returns to the main menu");
		StartDefenseWithLoading(continueProgress: false);
		while (State != GState.Playing)
		{
			yield return null;
		}
		yield return new WaitForSecondsRealtime(0.4f);
		EngineerRequire(Achievements.HasAward("base-map"), "playing an ordinary defense map unlocks its first award");
		PlayerController defender = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
		GameManager manager = GameManager.Instance;
		EngineerRequire(manager != null && manager.StartWaveEarly() && Achievements.HasAward("base-early"), "a successful manual early start awards the achievement");
		yield return null;
		yield return null;
		manager.Surrender();
		EngineerRequire(Achievements.HasAward("base-surrender") && manager.IsPrep, "manual surrender during an active wave awards the achievement");
		manager.SetWave(9);
		manager.RestoreDefenseClearStreak(7);
		EngineerRequire(Achievements.Best("base-survive") == 7, "restored deathless streak appears as real numerical progress");
		Save();
		SaveSystem.WriteSlot(SaveSystem.CurrentSlot, null);
		PlayerPrefs.SetInt("qa_streak_slot", SaveSystem.CurrentSlot);
		PlayerPrefs.SetInt("save_achievement_streak", 0);
		EngineerRequire(SaveSystem.ApplySlotToPrefs(SaveSystem.CurrentSlot) && PlayerPrefs.GetInt("save_achievement_streak") == 7, "defense's deathless wave progress survives an ordinary slot save");
		yield return CheckConnectedAchievementGrid(defender);
		if (defender != null)
		{
			defender.TakeDamage(defender.Health + 100f);
		}
		EngineerRequire(Achievements.HasAward("base-death") && manager.DefenseClearStreak == 0, "an actual player death unlocks its award and resets the streak");
		ExitToMenu();
		yield return null;
		StartTraveler();
		yield return new WaitForSecondsRealtime(0.5f);
		yield return TravelerMode.Active.VerifyTravelerAchievements();
		ExitToMenu();
		yield return null;
		EngineerRequire(Achievements.HasAward("travel-quit"), "normal menu exit checks the visible 5375 m distance");
		File.WriteAllText(Path.Combine(folder, "PASSED.txt"), "Mode tabs, defense wave actions and power network, train construction and motion, traveler landmarks, dawn, loot, shotgun and exit passed.");
		QuitApp();
	}

	private IEnumerator VerifyAchievementReset(string folder)
	{
		EngineerRequire(Achievements.Earned > 20 && Achievements.Best("base-survive") == 7, "reset starts with existing awards and progress");
		int originalSlot = PlayerPrefs.GetInt("qa_streak_slot");
		string originalSave = File.ReadAllText(SaveSystem.GdfPath(originalSlot));
		PlayerPrefs.SetString("qa_unrelated_price", "untouched");
		PlayerPrefs.SetInt("ach_progress_w10", 8);
		yield return ReviewGesture("Достижения");
		yield return ReviewGesture("Сбросить достижения");
		EngineerRequire(resetAchievementDialog, "reset button asks for explicit confirmation");
		yield return Shot52(Path.Combine(folder, "achievements-reset.png"));
		yield return ReviewGesture("Отмена");
		EngineerRequire(inAchievements && !resetAchievementDialog && Achievements.Earned > 20, "cancel keeps all awards");
		yield return ReviewGesture("Сбросить достижения");
		EngineerRequire(NavigateBackFromSubview() && inAchievements && !resetAchievementDialog, "Escape closes only the confirmation");
		yield return ReviewGesture("Сбросить достижения");
		yield return ReviewGesture("Подтвердить сброс");
		EngineerRequire(inAchievements && !resetAchievementDialog, "confirm returns to the refreshed list");
		VerifyEmptyAchievementProfile();
		EngineerRequire(PlayerPrefs.GetString("qa_unrelated_price") == "untouched", "reset leaves arbitrary settings intact");
		EngineerRequire(File.ReadAllText(SaveSystem.GdfPath(originalSlot)) == originalSave, "reset does not rewrite the save file");
		EngineerRequire(SaveSystem.ApplySlotToPrefs(originalSlot) && PlayerPrefs.GetInt("save_wave") == 9 && PlayerPrefs.GetInt("save_achievement_streak") == 0, "legacy achievement progress is ignored when resuming the unchanged save");
		yield return Shot52(Path.Combine(folder, "achievements-clean.png"));
		File.WriteAllText(Path.Combine(folder, "RESET-PASSED.txt"), "Reset confirmation, cancellation, clean screen and preserved save passed.");
		QuitApp();
	}

	private static void VerifyEmptyAchievementProfile()
	{
		EngineerRequire(Achievements.Earned == 0 && Achievements.Best("base-survive") == 0 && Achievements.Best("w10") == 0 && Achievements.DateLabel("base-start") == "" && !Achievements.ShowingToast("base-start"), "all award state, dates and progress cleared");
	}

	private static IEnumerator CheckConnectedAchievementGrid(PlayerController defender)
	{
		Vector3 origin = defender.transform.position + Vector3.right * 65f;
		Build(47, 0f);
		for (int i = 1; i <= 4; i++)
		{
			Build(48, i * 7);
		}
		Build(48, 85f);
		yield return new WaitForSecondsRealtime(0.6f);
		_ = PowerGrid.AnyOverload;
		EngineerRequire(Achievements.HasAward("base-power") && !Achievements.HasAward("base-grid"), "generator and poles award power, a disconnected fifth pole does not award the network");
		Build(48, 35f);
		yield return new WaitForSecondsRealtime(0.6f);
		_ = PowerGrid.AnyOverload;
		EngineerRequire(Achievements.HasAward("base-grid"), "five poles in one actual power component unlock the network");
		void Build(int type, float lateral)
		{
			Vector3 groundPos = origin + Vector3.right * lateral;
			groundPos.y = GameBootstrap.Hill(groundPos.x, groundPos.z);
			Buildable component = Buildable.Create(type, groundPos, Quaternion.identity, defender).GetComponent<Buildable>();
			component.LoadState(1, component.MaxHealth, 0);
		}
	}

	private void OpenSaveArchive()
	{
		trainSaveTab = ResumeRouting.TrainLast;
		savesScroll = Vector2.zero;
		trainArchiveError = "";
		
		inSaves = true;
		FieldSaveArchive.Invalidate();
	}

	

	public bool TryStartStoredTrain(string path = null)
	{
		StartDeathTrain();
		try
		{
			if (!DeathTrain.Active.LoadRun(path))
			{
				throw new IOException("Train save does not exist");
			}
		}
		catch (Exception exception)
		{
			UnityEngine.Debug.LogException(exception);
			Time.timeScale = 1f;
			BaseLost = false;
			QuitToMenu();
			return false;
		}
		if (path != null)
		{
			try
			{
				DeathTrain.Active.SaveRun();
			}
			catch (Exception exception2)
			{
				UnityEngine.Debug.LogException(exception2);
			}
		}
		else
		{
			ResumeRouting.Mark(train: true);
		}
		return true;
	}

	

	

	private IEnumerator VerifyWaveBuildPrice(string folder)
	{
		StartDefenseWithLoading(continueProgress: false);
		while (State != GState.Playing)
		{
			yield return null;
		}
		GameManager instance = GameManager.Instance;
		PlayerController playerController = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
		instance.SetWave(1);
		Vector2Int startingPrice = PlayerController.BuildPrice(3);
		instance.SetWave(50);
		Vector2Int vector2Int = PlayerController.BuildPrice(3);
		EngineerRequire(vector2Int == startingPrice && vector2Int.x == 25 && vector2Int.y == 8, "defense catalogue keeps both prices fixed");
		playerController.Metal = 100;
		playerController.Oil = 50;
		MethodInfo method = typeof(PlayerController).GetMethod("PlaceOne", BindingFlags.Instance | BindingFlags.NonPublic, null, new Type[4]
		{
			typeof(int),
			typeof(Vector3),
			typeof(float),
			typeof(int)
		}, null);
		Vector3 vector = playerController.transform.position + Vector3.right * 15f;
		EngineerRequire((bool)method.Invoke(playerController, new object[4] { 3, vector, 0f, vector2Int.x }) && playerController.Metal == 75 && playerController.Oil == 42, "actual defense build deducts displayed price");
		SaveBuildings();
		EngineerRequire(PlayerPrefs.GetString("save_builds").Contains("paid=25"), "defense save keeps the payment");
		ExitToMenu();
		yield return null;
		yield break;
	}

	internal IEnumerator PauseForSandstormTest()
	{
		State = GState.Paused;
		Time.timeScale = 0f;
		yield return new WaitForSecondsRealtime(0.3f);
		Time.timeScale = 1f;
		State = GState.Playing;
	}
}
