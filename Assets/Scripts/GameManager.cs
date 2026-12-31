using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public enum GameState
{
    MainMenu,
    Playing,
    GameOver
}

public class GameManager : MonoBehaviour
{
    [Header("Core References")]
    [SerializeField] private FollowMouse helicopterControls;
    [SerializeField] private RopeLengthController ropeController;
    [SerializeField] private RopeMagnet ropeMagnet;
    [SerializeField] private HelicopterCrashDetector crashDetector;
    [SerializeField] private OrderManager orderManager;
    [SerializeField] private BuildZone buildZone;
    [SerializeField] private CargoDropSpawner cargoSpawner;
    [SerializeField] private DayNightCycle dayNightCycle;
    [SerializeField] private WeatherHazardSystem weatherSystem;

    public GameState State { get; private set; } = GameState.MainMenu;
    public bool ShiftSucceeded { get; private set; }
    public float GameOverElapsed { get; private set; }
    public string GameOverReason { get; private set; } = "";
    public string AlertMessage { get; private set; } = "";
    public float AlertTimer { get; private set; }

    public OrderManager Orders => orderManager;
    public BuildZone Zone => buildZone;
    public DayNightCycle DayNight => dayNightCycle;
    public WeatherHazardSystem Weather => weatherSystem;

    private static bool skipMenuOnReload;

    void Awake()
    {
        AutoFindReferences();
        Placeholder3DBuilder.ConvertEntireScene();
    }

    void OnEnable()
    {
        if (buildZone != null) buildZone.OnTowerCollapsed += HandleTowerCollapsed;
        if (crashDetector != null) crashDetector.OnCrashed += HandleHelicopterCrashed;
        if (dayNightCycle != null) dayNightCycle.OnDayEnded += HandleDayEnded;
        if (orderManager != null)
        {
            orderManager.OnOrderCompleted += HandleOrderCompleted;
            orderManager.OnStarEarned += HandleStarEarned;
        }
        FloorBlock.OnFragileBlockBroken += HandleFragileBroken;
    }

    void OnDisable()
    {
        if (buildZone != null) buildZone.OnTowerCollapsed -= HandleTowerCollapsed;
        if (crashDetector != null) crashDetector.OnCrashed -= HandleHelicopterCrashed;
        if (dayNightCycle != null) dayNightCycle.OnDayEnded -= HandleDayEnded;
        if (orderManager != null)
        {
            orderManager.OnOrderCompleted -= HandleOrderCompleted;
            orderManager.OnStarEarned -= HandleStarEarned;
        }
        FloorBlock.OnFragileBlockBroken -= HandleFragileBroken;
    }

    void Start()
    {
        if (skipMenuOnReload)
        {
            skipMenuOnReload = false;
            StartGame();
        }
        else
        {
            SetState(GameState.MainMenu);
        }
    }

    void Update()
    {
        if (State == GameState.GameOver)
        {
            GameOverElapsed += Time.unscaledDeltaTime;
        }

        if (AlertTimer > 0f)
        {
            AlertTimer -= Time.deltaTime;
            if (AlertTimer <= 0f) AlertMessage = "";
        }

        if (State == GameState.Playing && Keyboard.current != null)
        {
            if (Keyboard.current.spaceKey.wasPressedThisFrame && cargoSpawner != null)
            {
                cargoSpawner.TriggerImmediateDrop();
                ShowAlert("Cargo Drop Inbound!", 2.2f);
            }
        }
    }

    private void AutoFindReferences()
    {
        if (helicopterControls == null) helicopterControls = FindFirstObjectByType<FollowMouse>();
        if (ropeController == null) ropeController = FindFirstObjectByType<RopeLengthController>();
        if (ropeMagnet == null) ropeMagnet = FindFirstObjectByType<RopeMagnet>();
        if (crashDetector == null) crashDetector = FindFirstObjectByType<HelicopterCrashDetector>();
        if (orderManager == null) orderManager = FindFirstObjectByType<OrderManager>();
        if (buildZone == null) buildZone = FindFirstObjectByType<BuildZone>();
        if (cargoSpawner == null) cargoSpawner = FindFirstObjectByType<CargoDropSpawner>();
        if (dayNightCycle == null) dayNightCycle = FindFirstObjectByType<DayNightCycle>();
        if (weatherSystem == null) weatherSystem = FindFirstObjectByType<WeatherHazardSystem>();
    }

    public void StartGame()
    {
        GameOverReason = "";
        ShiftSucceeded = false;
        GameOverElapsed = 0f;
        SetState(GameState.Playing);
        if (dayNightCycle != null) dayNightCycle.ResetDay();
        if (crashDetector != null) crashDetector.ResetCrashState();
        if (weatherSystem != null) weatherSystem.SetCalm();
        if (cargoSpawner != null) cargoSpawner.TriggerImmediateDrop();
        ShowAlert("Stack orders before nightfall to earn 3 Stars!", 3.5f);
    }

    public void RestartImmediate()
    {
        skipMenuOnReload = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ReturnToMainMenu()
    {
        skipMenuOnReload = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void SetState(GameState newState)
    {
        State = newState;
        bool playing = (newState == GameState.Playing);

        Time.timeScale = playing ? 1f : 0f;

        if (helicopterControls != null) helicopterControls.ControlsEnabled = playing;
        if (ropeController != null) ropeController.ControlsEnabled = playing;
        if (ropeMagnet != null) ropeMagnet.ControlsEnabled = playing;
        if (crashDetector != null) crashDetector.DetectionEnabled = playing;
        if (cargoSpawner != null) cargoSpawner.SpawningEnabled = playing;
        if (dayNightCycle != null) dayNightCycle.IsRunning = playing;
        if (weatherSystem != null) weatherSystem.WeatherEnabled = playing;
    }

    private void EndShift(bool succeeded, string reason)
    {
        if (State != GameState.Playing) return;
        ShiftSucceeded = succeeded;
        GameOverReason = reason;
        GameOverElapsed = 0f;
        if (orderManager != null) orderManager.SaveBestRecord();
        SetState(GameState.GameOver);
    }

    private void HandleTowerCollapsed()
    {
        EndShift(false, "Too many floors collapsed at once!");
    }

    private void HandleHelicopterCrashed(string reason)
    {
        EndShift(false, reason);
    }

    private void HandleDayEnded()
    {
        int stars = orderManager != null ? orderManager.EarnedStars : 0;
        if (stars >= 1)
        {
            EndShift(true, stars == 3 ? "Masterpiece shift — 3 Stars!" : "Day shift finished!");
        }
        else
        {
            int target = orderManager != null ? orderManager.OneStarScore : 1000;
            EndShift(false, $"Night fell! Needed {target} pts for 1 Star.");
        }
    }

    private void HandleOrderCompleted(BuildingOrder order, int reward)
    {
        ShowAlert($"ORDER DELIVERED! +{reward} pts", 3.0f);
    }

    private void HandleStarEarned(int starCount)
    {
        string msg = starCount switch
        {
            1 => "1 STAR EARNED!",
            2 => "2 STARS EARNED!",
            3 => "3 STARS — MASTER CONTRACTOR!",
            _ => $"{starCount} STARS EARNED!"
        };
        ShowAlert(msg, 3.2f);
    }

    private void HandleFragileBroken(FloorBlock block)
    {
        if (State != GameState.Playing) return;
        int pen = 100;
        if (orderManager != null)
        {
            pen = orderManager.FragileBreakPenalty;
            orderManager.RecordFragilePenalty();
        }
        ShowAlert($"FRAGILE FLOOR SHATTERED! -{pen} pts", 2.6f);
    }

    public void ShowAlert(string message, float duration = 2.5f)
    {
        AlertMessage = message;
        AlertTimer = duration;
    }
}
