using System.Collections.Generic;
using UnityEngine;

public class GameHUD : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;

    private Texture2D whiteTex;
    private Texture2D starTex;
    private GUIStyle panelStyle;
    private GUIStyle titleStyle;
    private GUIStyle headerStyle;
    private GUIStyle bodyStyle;
    private GUIStyle smallCenterStyle;
    private GUIStyle centerStyle;
    private GUIStyle rightStyle;
    private GUIStyle buttonStyle;
    private bool stylesReady;

    private static readonly Color StarGold = new Color(1.0f, 0.84f, 0.18f, 1f);
    private static readonly Color StarEmpty = new Color(0.24f, 0.27f, 0.35f, 0.9f);
    private static readonly Color SuccessGreen = new Color(0.35f, 0.92f, 0.56f, 1f);
    private static readonly Color PenaltyRed = new Color(0.98f, 0.44f, 0.38f, 1f);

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

        starTex = CreateStarTexture(64);

        panelStyle = new GUIStyle(GUI.skin.box);
        panelStyle.normal.background = MakeTex(new Color(0.08f, 0.10f, 0.15f, 0.88f));
        panelStyle.padding = new RectOffset(14, 14, 12, 12);

        titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 30,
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

        smallCenterStyle = new GUIStyle(bodyStyle)
        {
            fontSize = 12,
            alignment = TextAnchor.MiddleCenter
        };

        centerStyle = new GUIStyle(bodyStyle)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 15,
            fontStyle = FontStyle.Bold
        };

        rightStyle = new GUIStyle(bodyStyle)
        {
            alignment = TextAnchor.MiddleRight,
            fontStyle = FontStyle.Bold
        };

        buttonStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 17,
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

    // Crisp procedural 5-pointed star texture (works identically regardless of system fonts)
    private Texture2D CreateStarTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear
        };

        Vector2[] poly = new Vector2[10];
        float outerR = size * 0.46f;
        float innerR = size * 0.20f;
        Vector2 center = new Vector2(size * 0.5f, size * 0.5f);

        for (int i = 0; i < 10; i++)
        {
            float angle = Mathf.Deg2Rad * (90f + i * 36f);
            float r = (i % 2 == 0) ? outerR : innerR;
            poly[i] = center + new Vector2(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r);
        }

        Color clear = new Color(1f, 1f, 1f, 0f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // 2x2 supersampling for crisp edges
                int inside = 0;
                for (int sy = 0; sy < 2; sy++)
                {
                    for (int sx = 0; sx < 2; sx++)
                    {
                        Vector2 p = new Vector2(x + 0.25f + sx * 0.5f, y + 0.25f + sy * 0.5f);
                        if (PointInPolygon(p, poly)) inside++;
                    }
                }
                tex.SetPixel(x, y, inside > 0 ? new Color(1f, 1f, 1f, inside / 4f) : clear);
            }
        }

        tex.Apply();
        return tex;
    }

    private static bool PointInPolygon(Vector2 p, Vector2[] poly)
    {
        bool inside = false;
        int n = poly.Length;
        for (int i = 0, j = n - 1; i < n; j = i++)
        {
            bool intersect = ((poly[i].y > p.y) != (poly[j].y > p.y)) &&
                             (p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y + 1e-6f) + poly[i].x);
            if (intersect) inside = !inside;
        }
        return inside;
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
                DrawShiftSummaryCard();
                break;
        }
    }

    private void DrawGameplayHUD()
    {
        // Top-Left: Overcooked-style Score, Tip Multiplier, 3-Star Progress, Weather, Daylight
        GUILayout.BeginArea(new Rect(16, 16, 305, 206), panelStyle);
        OrderManager orders = gameManager.Orders;
        if (orders != null)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label($"SCORE: {orders.Score}", headerStyle);
            if (orders.TipMultiplier > 1)
            {
                Color prev = GUI.contentColor;
                GUI.contentColor = StarGold;
                GUILayout.Label($"TIP x{orders.TipMultiplier}!", rightStyle);
                GUI.contentColor = prev;
            }
            GUILayout.EndHorizontal();

            // Live 3-Star row + next-star target
            GUILayout.BeginHorizontal();
            int stars = orders.EarnedStars;
            for (int i = 1; i <= 3; i++)
            {
                Rect sr = GUILayoutUtility.GetRect(22, 22, GUILayout.Width(22), GUILayout.Height(22));
                DrawStar(sr, i <= stars ? StarGold : StarEmpty);
                GUILayout.Space(2);
            }
            GUILayout.Space(8);
            string nextLabel = stars >= 3
                ? "MAX STARS!"
                : $"Next Star: {orders.GetNextStarTarget()}";
            GUILayout.Label(nextLabel, bodyStyle);
            GUILayout.EndHorizontal();

            // Progress bar toward next star
            GUILayout.Space(3);
            Rect starBarBg = GUILayoutUtility.GetRect(265, 9);
            DrawSolidRect(starBarBg, new Color(0.15f, 0.17f, 0.25f, 1f));
            DrawSolidRect(
                new Rect(starBarBg.x, starBarBg.y, starBarBg.width * orders.GetProgressToNextStar(), starBarBg.height),
                stars >= 3 ? SuccessGreen : StarGold);

            GUILayout.Space(4);
            string comboText = orders.ComboStreak > 0 ? $"  |  Streak: {orders.ComboStreak}" : "";
            GUILayout.Label($"Orders Done: {orders.CompletedOrders}{comboText}", bodyStyle);
        }

        if (gameManager.Weather != null)
        {
            GUILayout.Space(3);
            GUILayout.Label($"Weather: {gameManager.Weather.WeatherLabel}", bodyStyle);
        }

        if (gameManager.DayNight != null)
        {
            GUILayout.Space(5);
            GUILayout.Label("Daylight", bodyStyle);
            Rect barBg = GUILayoutUtility.GetRect(265, 10);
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
            Rect alertRect = new Rect((Screen.width - 440) * 0.5f, 18, 440, 42);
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
        float w = 480f;
        float h = 400f;
        Rect rect = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);

        GUILayout.BeginArea(rect, panelStyle);
        GUILayout.Space(8);
        GUILayout.Label("DEADLINE CRANE", titleStyle);
        GUILayout.Space(6);
        GUILayout.Label("Grab blocks on the LEFT, build towers going RIGHT!\nFly over your finished towers without toppling them.", centerStyle);
        GUILayout.Space(12);

        DrawColorRow(FloorBlock.GetDisplayColor(BlockColorType.Green), "Green = Standard Floor");
        DrawColorRow(FloorBlock.GetDisplayColor(BlockColorType.Red), "Red = Heavy Floor (pulls helicopter down!)");
        DrawColorRow(FloorBlock.GetDisplayColor(BlockColorType.Yellow), "Yellow = Fragile Floor (shatters if slammed!)");

        OrderManager orders = gameManager.Orders;
        if (orders != null)
        {
            GUILayout.Space(12);
            GUILayout.Label($"Star Targets:   1 Star: {orders.OneStarScore}   |   2 Stars: {orders.TwoStarScore}   |   3 Stars: {orders.ThreeStarScore}", smallCenterStyle);

            if (orders.BestScore > 0)
            {
                GUILayout.Space(6);
                GUILayout.BeginHorizontal();
                GUILayout.FlexibleSpace();
                for (int i = 1; i <= 3; i++)
                {
                    Rect sr = GUILayoutUtility.GetRect(22, 22, GUILayout.Width(22), GUILayout.Height(22));
                    DrawStar(sr, i <= orders.BestStars ? StarGold : StarEmpty);
                    GUILayout.Space(3);
                }
                GUILayout.Space(8);
                GUILayout.Label($"Best Shift: {orders.BestScore} pts", bodyStyle);
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
            }
        }

        GUILayout.Space(16);
        if (GUILayout.Button("START SHIFT", buttonStyle, GUILayout.Height(46)))
        {
            gameManager.StartGame();
        }
        GUILayout.EndArea();
    }

    private void DrawShiftSummaryCard()
    {
        OrderManager orders = gameManager.Orders;
        float w = 480f;
        float h = 445f;
        Rect rect = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);

        GUILayout.BeginArea(rect, panelStyle);
        GUILayout.Space(6);

        // Header colored by success vs failure (Overcooked style)
        Color prevColor = GUI.contentColor;
        GUI.contentColor = gameManager.ShiftSucceeded ? SuccessGreen : PenaltyRed;
        GUILayout.Label(gameManager.ShiftSucceeded ? "SHIFT COMPLETE!" : "SHIFT FAILED", titleStyle);
        GUI.contentColor = prevColor;

        GUILayout.Label(gameManager.GameOverReason, centerStyle);
        GUILayout.Space(10);

        if (orders != null)
        {
            int earnedStars = orders.EarnedStars;
            int[] thresholds = { orders.OneStarScore, orders.TwoStarScore, orders.ThreeStarScore };

            // Overcooked-style 3 big animated stars with score targets underneath
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            for (int i = 0; i < 3; i++)
            {
                GUILayout.BeginVertical(GUILayout.Width(104));
                Rect starSlot = GUILayoutUtility.GetRect(66, 66, GUILayout.Width(66), GUILayout.Height(66));
                starSlot.x += 19f; // center within 104px column

                bool isEarned = (i + 1) <= earnedStars;
                float revealTime = 0.28f + i * 0.42f;
                bool revealed = isEarned && gameManager.GameOverElapsed >= revealTime;

                if (revealed)
                {
                    float animT = Mathf.Clamp01((gameManager.GameOverElapsed - revealTime) / 0.24f);
                    // Punchy overshoot bounce
                    float scale = animT < 0.65f
                        ? Mathf.Lerp(0.2f, 1.24f, animT / 0.65f)
                        : Mathf.Lerp(1.24f, 1.0f, (animT - 0.65f) / 0.35f);
                    DrawStarScaled(starSlot, StarGold, scale);
                }
                else
                {
                    DrawStar(starSlot, StarEmpty);
                }

                GUILayout.Label($"{thresholds[i]}", smallCenterStyle);
                GUILayout.EndVertical();
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            GUILayout.Space(10);
            DrawDivider();
            GUILayout.Space(6);

            // Itemized Overcooked-style Contractor Receipt
            DrawReceiptRow($"Orders Completed (x{orders.CompletedOrders})", $"+{orders.OrdersDeliveredScore}", Color.white);
            DrawReceiptRow("Stacking & Alignment Tips", $"+{orders.TipsAndStackingScore}", StarGold);
            if (orders.BrokenFragileCount > 0)
            {
                DrawReceiptRow($"Fragile Damages (x{orders.BrokenFragileCount})", $"-{orders.PenaltiesScore}", PenaltyRed);
            }

            GUILayout.Space(6);
            DrawDivider();
            GUILayout.Space(6);

            string totalTitle = orders.IsNewBestScore ? "TOTAL SCORE  (NEW BEST!)" : "TOTAL SCORE";
            DrawReceiptRow(totalTitle, $"{orders.Score}", orders.IsNewBestScore ? SuccessGreen : Color.white, true);
        }

        GUILayout.FlexibleSpace();
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("RETRY SHIFT", buttonStyle, GUILayout.Height(42)))
        {
            gameManager.RestartImmediate();
        }
        GUILayout.Space(12);
        if (GUILayout.Button("MAIN MENU", buttonStyle, GUILayout.Height(42)))
        {
            gameManager.ReturnToMainMenu();
        }
        GUILayout.EndHorizontal();
        GUILayout.Space(4);
        GUILayout.EndArea();
    }

    private void DrawReceiptRow(string label, string value, Color valueColor, bool bold = false)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(label, bold ? headerStyle : bodyStyle);
        Color prev = GUI.contentColor;
        GUI.contentColor = valueColor;
        GUILayout.Label(value, bold ? new GUIStyle(headerStyle) { alignment = TextAnchor.MiddleRight } : rightStyle);
        GUI.contentColor = prev;
        GUILayout.EndHorizontal();
    }

    private void DrawDivider()
    {
        Rect r = GUILayoutUtility.GetRect(440, 2);
        DrawSolidRect(r, new Color(1f, 1f, 1f, 0.22f));
    }

    private void DrawStar(Rect rect, Color color)
    {
        Color prev = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, starTex);
        GUI.color = prev;
    }

    private void DrawStarScaled(Rect baseRect, Color color, float scale)
    {
        float w = baseRect.width * scale;
        float h = baseRect.height * scale;
        Rect scaled = new Rect(
            baseRect.center.x - w * 0.5f,
            baseRect.center.y - h * 0.5f,
            w,
            h);
        DrawStar(scaled, color);
    }

    private void DrawSolidRect(Rect rect, Color color)
    {
        Color prev = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, whiteTex);
        GUI.color = prev;
    }
}
