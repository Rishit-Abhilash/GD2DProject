using System.Collections.Generic;
using UnityEngine;

public class WeatherVisuals3D : MonoBehaviour
{
    [SerializeField] private WeatherHazardSystem weatherSystem;
    [SerializeField] private DayNightCycle dayNightCycle;

    private Transform cloudRoot;
    private Transform rainRoot;
    private Transform windRoot;

    private readonly List<Transform> clouds = new List<Transform>();
    private readonly List<MeshRenderer> cloudRenderers = new List<MeshRenderer>();
    private readonly List<Transform> rainDrops = new List<Transform>();
    private readonly List<Transform> windStreaks = new List<Transform>();

    void Start()
    {
        if (weatherSystem == null) weatherSystem = FindFirstObjectByType<WeatherHazardSystem>();
        if (dayNightCycle == null) dayNightCycle = FindFirstObjectByType<DayNightCycle>();

        BuildClouds();
        BuildRainPool();
        BuildWindPool();
    }

    private void BuildClouds()
    {
        cloudRoot = new GameObject("CartoonClouds3D").transform;
        for (int i = 0; i < 9; i++)
        {
            float x = -14f + i * 7.2f + Random.Range(-1.5f, 1.5f);
            float y = Random.Range(4.8f, 11.5f);
            float z = Random.Range(4.2f, 9.5f);
            float sc = Random.Range(0.95f, 1.65f);

            GameObject c = Placeholder3DBuilder.SpawnCloud3D(cloudRoot, new Vector3(x, y, z), sc);
            if (c != null)
            {
                clouds.Add(c.transform);
                MeshRenderer mr = c.GetComponentInChildren<MeshRenderer>();
                if (mr != null) cloudRenderers.Add(mr);
            }
        }
    }

    private void BuildRainPool()
    {
        rainRoot = new GameObject("CartoonRain3D").transform;
        Color rainColor = new Color(0.76f, 0.93f, 1.0f, 1f);
        for (int i = 0; i < 36; i++)
        {
            GameObject drop = Placeholder3DBuilder.CreatePart(
                rainRoot,
                $"Rain_{i}",
                PrimitiveType.Cube,
                new Vector3(Random.Range(-12f, 12f), Random.Range(-4f, 10f), Random.Range(-1.8f, 1.8f)),
                new Vector3(0.018f, 0.42f, 0.018f),
                rainColor,
                new Vector3(0f, 0f, -12f),
                rainColor * 0.18f,
                0.0f);
            rainDrops.Add(drop.transform);
        }
        rainRoot.gameObject.SetActive(false);
    }

    private void BuildWindPool()
    {
        windRoot = new GameObject("CartoonWind3D").transform;
        Color windColor = new Color(0.95f, 0.98f, 1.0f, 1f);
        for (int i = 0; i < 12; i++)
        {
            GameObject streak = Placeholder3DBuilder.CreatePart(
                windRoot,
                $"Wind_{i}",
                PrimitiveType.Cube,
                new Vector3(Random.Range(-12f, 12f), Random.Range(-3f, 8f), Random.Range(-1.5f, 2.5f)),
                new Vector3(Random.Range(1.2f, 2.2f), 0.024f, 0.024f),
                windColor,
                null,
                windColor * 0.25f,
                0.0f);
            windStreaks.Add(streak.transform);
        }
        windRoot.gameObject.SetActive(false);
    }

    void Update()
    {
        Camera cam = Camera.main;
        Vector3 camPos = cam != null ? cam.transform.position : Vector3.zero;
        float windDir = weatherSystem != null ? weatherSystem.CurrentWindDirection : 0f;
        bool raining = weatherSystem != null && weatherSystem.IsRaining;
        float dayT = dayNightCycle != null ? dayNightCycle.NormalizedTime : 0f;

        // Drift clouds & tint them by weather + day/night
        float cloudSpeed = 0.45f + windDir * 2.2f;
        Color cloudColor = raining
            ? new Color(0.46f, 0.50f, 0.58f, 1f)
            : Color.Lerp(new Color(0.98f, 0.98f, 1.0f, 1f), new Color(0.95f, 0.62f, 0.52f, 1f), Mathf.Clamp01(dayT * 1.4f));

        for (int i = 0; i < clouds.Count; i++)
        {
            Transform c = clouds[i];
            if (c == null) continue;
            c.position += Vector3.right * (cloudSpeed * Time.deltaTime);
            if (c.position.x > 52f) c.position = new Vector3(-18f, c.position.y, c.position.z);
            else if (c.position.x < -20f) c.position = new Vector3(50f, c.position.y, c.position.z);

            if (i < cloudRenderers.Count)
            {
                Placeholder3DBuilder.SetMaterialColor(cloudRenderers[i], cloudColor);
            }
        }

        // Rain streaks
        if (rainRoot != null)
        {
            rainRoot.gameObject.SetActive(raining);
            if (raining)
            {
                float slantX = windDir * 5.5f - 2.2f;
                for (int i = 0; i < rainDrops.Count; i++)
                {
                    Transform d = rainDrops[i];
                    d.position += new Vector3(slantX, -19f, 0f) * Time.deltaTime;
                    if (d.position.y < camPos.y - 6f)
                    {
                        d.position = new Vector3(
                            camPos.x + Random.Range(-11f, 11f),
                            camPos.y + Random.Range(6.5f, 11f),
                            Random.Range(-1.5f, 1.8f));
                    }
                }
            }
        }

        // Wind gust streaks
        if (windRoot != null)
        {
            bool windy = Mathf.Abs(windDir) > 0.1f;
            windRoot.gameObject.SetActive(windy);
            if (windy)
            {
                float speed = windDir * 22f;
                for (int i = 0; i < windStreaks.Count; i++)
                {
                    Transform w = windStreaks[i];
                    w.position += Vector3.right * (speed * Time.deltaTime);
                    if ((windDir > 0 && w.position.x > camPos.x + 13f) ||
                        (windDir < 0 && w.position.x < camPos.x - 13f))
                    {
                        w.position = new Vector3(
                            camPos.x - windDir * Random.Range(11f, 16f),
                            camPos.y + Random.Range(-4f, 6.5f),
                            Random.Range(-1.2f, 2.2f));
                    }
                }
            }
        }
    }
}
