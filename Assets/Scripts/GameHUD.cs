using System.Collections.Generic;
using UnityEngine;

public class GameHUD : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;

    private Texture2D whiteTex;
    private GUIStyle panelStyle;
    private GUIStyle titleStyle;
    private GUIStyle headerStyle;
    private GUIStyle bodyStyle;
    private GUIStyle centerStyle;
    private GUIStyle buttonStyle;
    private bool stylesReady;

    void Awake()
    {
        if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
    }

    private void EnsureStyles()
    {
        if (stylesReady) return;

        whiteTex = new Texture2D(1, 1);
        whiteTex.SetPixel(0, 0, Color.white);
        whiteTex.Apply();

        panelStyle = new GUIStyle(GUI.skin.box);
        panelStyle.normal.background = MakeTex(new Color(0.08f, 0.10f, 0.14f, 0.84f));
        panelStyle.padding = new RectOffset(14, 14, 12, 12);

        titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 32,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        titleStyle.normal.textColor = Color.white;

        headerStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 18,
            fontStyle = FontStyle.Bold
        };
        headerStyle.normal.textColor = Color.white;

        bodyStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 14
        };
        bodyStyle.normal.textColor = new Color(0.92f, 0.94f, 0.98f, 1f);

        centerStyle = new GUIStyle(bodyStyle)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 16,
            fontStyle = FontStyle.Bold
        };

        buttonStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 18,
            fontStyle = FontStyle.Bold
        };

        stylesReady = true;
    }

    private Texture2D MakeTex(Color col)
    {
        Texture2D tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, col);
        tex.Apply();
        return tex;
    }

    void OnGUI()
    {
        if (gameManager == null) return;
        EnsureStyles();

        switch (gameManager.State)
        {
            case GameState.MainMenu:
                DrawMainMenu();
                break;
            case GameState.Playing:
                DrawGameplayHUD();
                break;
            case GameState.GameOver:
                DrawGameplayHUD();
                DrawGameOver();
                break;
        }
    }

    private void DrawGameplayHUD()
    {
        // Top-Left: Score, Combo, Weather, Day-to-Night visual bar
        GUILayout.BeginArea(new Rect(16, 16, 290, 148), panelStyle);
        if (gameManager.Orders != null)
        {
            GUILayout.Label($"SCORE: {gameManager.Orders.Score}", headerStyle);
            string comboText = gameManager.Orders.ComboStreak > 0 ? $"  (x{gameManager.Orders.ComboStreak} Perfect!)" : "";
            GUILayout.Label($"Orders Done: {gameManager.Orders.CompletedOrders}{comboText}", bodyStyle);
        }

        if (gameManager.Weather != null)
        {
            GUILayout.Space(4);
            GUILayout.Label($"Weather: {gameManager.Weather.WeatherLabel}", bodyStyle);
        }

        if (gameManager.DayNight != null)
        {
            GUILayout.Space(6);
            GUILayout.Label("Daylight", bodyStyle);
            Rect barBg = GUILayoutUtility.GetRect(250, 12);
            DrawSolidRect(barBg, new Color(0.15f, 0.17f, 0.25f, 1f));
            float remaining = 1f - gameManager.DayNight.NormalizedTime;
            Color barColor = Color.Lerp(new Color(0.92f, 0.32f, 0.22f, 1f), new Color(0.98f, 0.82f, 0.30f, 1f), remaining);
            DrawSolidRect(new Rect(barBg.x, barBg.y, barBg.width * remaining, barBg.height), barColor);
        }
        GUILayout.EndArea();

        // Top-Right: Contractor Order Card
        DrawContractorOrderCard();

        // Alert Banner (top-center)
        if (!string.IsNullOrEmpty(gameManager.AlertMessage))
        {
            Rect alertRect = new Rect((Screen.width - 420) * 0.5f, 18, 420, 42);
            GUI.Box(alertRect, "", panelStyle);
            GUI.Label(alertRect, gameManager.AlertMessage, centerStyle);
        }

        // Directional edge indicators for Left Supply Drop & Right Build Pad
        Camera cam = Camera.main;
        if (cam != null && gameManager.Zone != null)
        {
            Vector3 padViewport = cam.WorldToViewportPoint(gameManager.Zone.transform.position);
            if (padViewport.x > 0.98f)
            {
                Rect rightHint = new Rect(Screen.width - 210, Screen.height * 0.5f - 20, 195, 36);
                GUI.Box(rightHint, "", panelStyle);
                GUI.Label(rightHint, "BUILD PAD >>>", centerStyle);
            }

            Vector3 dropViewport = cam.WorldToViewportPoint(new Vector3(-7.8f, -4.4f, 0f));
            if (dropViewport.x < 0.02f)
            {
                Rect leftHint = new Rect(15, Screen.height * 0.5f - 20, 195, 36);
                GUI.Box(leftHint, "", panelStyle);
                GUI.Label(leftHint, "<<< SUPPLY DROP", centerStyle);
            }
        }

        // Bottom-Center: Controls hint
        float hintW = Mathf.Min(Screen.width - 24f, 760f);
        Rect hintRect = new Rect((Screen.width - hintW) * 0.5f, Screen.height - 38, hintW, 30);
        GUI.Box(hintRect, "", panelStyle);
        GUIStyle hintStyle = new GUIStyle(centerStyle) { fontSize = 13 };
        GUI.Label(hintRect, "Mouse: Fly  |  Left-Click: Grab / Drop  |  Scroll: Rope Length  |  Space: Supply Drop", hintStyle);
    }

    private void DrawContractorOrderCard()
    {
        if (gameManager.Orders == null || gameManager.Orders.CurrentOrder == null) return;
        BuildingOrder order = gameManager.Orders.CurrentOrder;
        List<FloorBlock> stacked = gameManager.Zone != null ? gameManager.Zone.CurrentStackedBlocks : null;

        float width = 270f;
        float height = order.exactSequence ? Mathf.Min(Screen.height - 80f, 100f + order.requiredBlocks.Count * 22f) : 170f;
        GUILayout.BeginArea(new Rect(Screen.width - width - 16, 16, width, height), panelStyle);

        GUILayout.Label("CONTRACTOR ORDER", headerStyle);
        GUILayout.Label(order.title, bodyStyle);
        GUILayout.Space(6);

        if (order.exactSequence)
        {
            GUILayout.Label("Stack Top -> Bottom:", bodyStyle);
            for (int i = order.requiredBlocks.Count - 1; i >= 0; i--)
            {
                BlockColorType req = order.requiredBlocks[i];
                bool matched = stacked != null && i < stacked.Count && stacked[i].BlockType == req;
                DrawColorRow(FloorBlock.GetDisplayColor(req), $"Floor {i + 1}: {FloorBlock.GetTypeLabel(req)}" + (matched ? "  [OK]" : ""));
            }
        }
        else
        {
            DrawCountRow(BlockColorType.Green, order.requiredBlocks, stacked);
            DrawCountRow(BlockColorType.Red, order.requiredBlocks, stacked);
            DrawCountRow(BlockColorType.Yellow, order.requiredBlocks, stacked);
        }

        if (gameManager.Zone != null && gameManager.Zone.OrderStabilityProgress > 0.01f)
        {
            GUILayout.Space(6);
            Rect progBg = GUILayoutUtility.GetRect(230, 10);
            DrawSolidRect(progBg, new Color(0.2f, 0.2f, 0.25f, 1f));
            DrawSolidRect(new Rect(progBg.x, progBg.y, progBg.width * gameManager.Zone.OrderStabilityProgress, progBg.height), new Color(0.25f, 0.9f, 0.5f, 1f));
        }

        GUILayout.EndArea();
    }

    private void DrawCountRow(BlockColorType type, List<BlockColorType> required, List<FloorBlock> stacked)
    {
        int reqCount = 0;
        foreach (var r in required) if (r == type) reqCount++;
        if (reqCount == 0) return;

        int haveCount = 0;
        if (stacked != null)
        {
            foreach (var b in stacked) if (b.BlockType == type) haveCount++;
        }

        DrawColorRow(FloorBlock.GetDisplayColor(type), $"{FloorBlock.GetTypeLabel(type)}: {haveCount} / {reqCount}");
    }

    private void DrawColorRow(Color swatch, string text)
    {
        GUILayout.BeginHorizontal();
        Rect r = GUILayoutUtility.GetRect(18, 18, GUILayout.Width(18), GUILayout.Height(18));
        DrawSolidRect(r, swatch);
        GUILayout.Space(6);
        GUILayout.Label(text, bodyStyle);
        GUILayout.EndHorizontal();
        GUILayout.Space(2);
    }

    private void DrawMainMenu()
    {
        float w = 460f;
        float h = 340f;
        Rect rect = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);

        GUILayout.BeginArea(rect, panelStyle);
        GUILayout.Space(10);
        GUILayout.Label("DEADLINE CRANE", titleStyle);
        GUILayout.Space(8);
        GUILayout.Label("Grab blocks on the LEFT, build towers going RIGHT!\nFly over your finished towers without toppling them.", centerStyle);
        GUILayout.Space(14);

        DrawColorRow(FloorBlock.GetDisplayColor(BlockColorType.Green), "Green = Standard Floor");
        DrawColorRow(FloorBlock.GetDisplayColor(BlockColorType.Red), "Red = Heavy Floor (pulls helicopter down!)");
        DrawColorRow(FloorBlock.GetDisplayColor(BlockColorType.Yellow), "Yellow = Fragile Floor (shatters if slammed!)");

        GUILayout.Space(16);
        if (GUILayout.Button("START SHIFT", buttonStyle, GUILayout.Height(46)))
        {
            gameManager.StartGame();
        }
        GUILayout.EndArea();
    }

    private void DrawGameOver()
    {
        float w = 440f;
        float h = 260f;
        Rect rect = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);

        GUILayout.BeginArea(rect, panelStyle);
        GUILayout.Space(10);
        GUILayout.Label("SHIFT FAILED", titleStyle);
        GUILayout.Space(8);
        GUILayout.Label(gameManager.GameOverReason, centerStyle);
        GUILayout.Space(12);

        if (gameManager.Orders != null)
        {
            GUILayout.Label($"Final Score: {gameManager.Orders.Score}   |   Orders Completed: {gameManager.Orders.CompletedOrders}", centerStyle);
        }

        GUILayout.Space(22);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("RETRY", buttonStyle, GUILayout.Height(42)))
        {
            gameManager.RestartImmediate();
        }
        GUILayout.Space(12);
        if (GUILayout.Button("MAIN MENU", buttonStyle, GUILayout.Height(42)))
        {
            gameManager.ReturnToMainMenu();
        }
        GUILayout.EndHorizontal();
        GUILayout.EndArea();
    }

    private void DrawSolidRect(Rect rect, Color color)
    {
        Color prev = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, whiteTex);
        GUI.color = prev;
    }
}
