using System.Collections.Generic;
using UnityEngine;

public class WeatherHazardSystem : MonoBehaviour
{
    [Header("Weather Timing")]
    [SerializeField] private float calmDuration = 12f;
    [SerializeField] private float weatherDuration = 10f;

    [Header("Wind Settings")]
    [SerializeField] private float windForceHelicopter = 650f;
    [SerializeField] private float windForceChain = 18f;
    [SerializeField] private float windForceBlock = 22f;

    [Header("Rain Settings")]
    [SerializeField] private float dryFriction = 0.72f;
    [SerializeField] private float rainFriction = 0.16f;

    [Header("Targets")]
    [SerializeField] private Rigidbody2D helicopterRb;
    [SerializeField] private Transform chainRoot;

    public bool WeatherEnabled { get; set; } = false;
    public float CurrentWindDirection { get; private set; } // -1 left, 0 calm, +1 right
    public bool IsRaining { get; private set; }

    public string WeatherLabel
    {
        get
        {
            bool windy = Mathf.Abs(CurrentWindDirection) > 0.1f;
            if (windy && IsRaining)
                return CurrentWindDirection > 0 ? "STORM: WIND >>> + RAIN (SLIPPERY)" : "STORM: <<< WIND + RAIN (SLIPPERY)";
            if (windy)
                return CurrentWindDirection > 0 ? "WIND GUST >>>" : "<<< WIND GUST";
            if (IsRaining)
                return "RAINING (SLIPPERY FLOORS)";
            return "CLEAR";
        }
    }

    private readonly List<Rigidbody2D> chainBodies = new List<Rigidbody2D>();
    private readonly HashSet<FloorBlock> blocks = new HashSet<FloorBlock>();
    private float stateTimer;
    private bool inHazardState;

    void OnEnable()
    {
        FloorBlock.OnBlockSpawned += OnBlockSpawned;
        FloorBlock.OnBlockDestroyed += OnBlockDestroyed;
    }

    void OnDisable()
    {
        FloorBlock.OnBlockSpawned -= OnBlockSpawned;
        FloorBlock.OnBlockDestroyed -= OnBlockDestroyed;
    }

    private void OnBlockSpawned(FloorBlock b)
    {
        blocks.Add(b);
        b.SetFriction(IsRaining ? rainFriction : dryFriction);
    }

    private void OnBlockDestroyed(FloorBlock b)
    {
        blocks.Remove(b);
    }

    void Start()
    {
        if (chainRoot != null)
        {
            chainBodies.AddRange(chainRoot.GetComponentsInChildren<Rigidbody2D>());
        }
        stateTimer = calmDuration;
    }

    void Update()
    {
        if (!WeatherEnabled) return;

        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f)
        {
            if (inHazardState)
            {
                SetCalm();
                inHazardState = false;
                stateTimer = calmDuration;
            }
            else
            {
                TriggerRandomWeather();
                inHazardState = true;
                stateTimer = weatherDuration;
            }
        }
    }

    void FixedUpdate()
    {
        if (!WeatherEnabled || Mathf.Abs(CurrentWindDirection) < 0.05f) return;

        // Subtle gust oscillation
        float gustMultiplier = 0.75f + 0.35f * Mathf.Sin(Time.time * 2.8f);
        float dir = CurrentWindDirection * gustMultiplier;

        if (helicopterRb != null)
        {
            helicopterRb.AddForce(Vector2.right * (dir * windForceHelicopter));
        }

        for (int i = 0; i < chainBodies.Count; i++)
        {
            if (chainBodies[i] != null)
            {
                chainBodies[i].AddForce(Vector2.right * (dir * windForceChain));
            }
        }

        foreach (FloorBlock b in blocks)
        {
            if (b == null || b.Rb == null) continue;

            // Never push placed/stacked/resting blocks — only blocks held by the helicopter or falling in mid-air!
            bool inAirOrHeld = b.IsHeld
                || b.IsInitialDropping
                || (!b.WasStacked && !b.IsCompletedTowerBlock && Mathf.Abs(b.Rb.linearVelocity.y) > 0.4f);

            if (inAirOrHeld)
            {
                b.Rb.AddForce(Vector2.right * (dir * windForceBlock));
            }
        }
    }

    public void SetCalm()
    {
        CurrentWindDirection = 0f;
        SetRain(false);
    }

    private void TriggerRandomWeather()
    {
        int roll = Random.Range(0, 3);
        if (roll == 0)
        {
            // Wind only
            CurrentWindDirection = Random.value > 0.5f ? 1f : -1f;
            SetRain(false);
        }
        else if (roll == 1)
        {
            // Rain only
            CurrentWindDirection = 0f;
            SetRain(true);
        }
        else
        {
            // Storm: wind + rain
            CurrentWindDirection = Random.value > 0.5f ? 1f : -1f;
            SetRain(true);
        }
    }

    private void SetRain(bool raining)
    {
        IsRaining = raining;
        float targetFriction = raining ? rainFriction : dryFriction;
        foreach (FloorBlock b in blocks)
        {
            if (b != null)
            {
                b.SetFriction(targetFriction);
            }
        }
    }

    public void Configure(Rigidbody2D heli, Transform chain)
    {
        helicopterRb = heli;
        chainRoot = chain;
    }
}
