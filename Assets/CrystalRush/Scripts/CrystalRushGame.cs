using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// CRYSTAL RUSH 3D
/// Starts itself in any scene of this project: builds the island, the player,
/// hazards, crystals and HUD from code, then runs the game loop.
/// Goal: collect every crystal before time runs out. Gold crystals add time.
/// </summary>
public class CrystalRushGame : MonoBehaviour
{
    enum State { Title, Playing, Paused, Won, Lost }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (FindAnyObjectByType<CrystalRushGame>() == null)
            new GameObject("CrystalRush").AddComponent<CrystalRushGame>();
    }

    // Tuning
    const float TimeLimit = 180f;
    const float GoldTimeBonus = 10f;
    const int StartLives = 3;
    const float IslandRadius = 38f;
    static readonly Vector3 Spawn = new Vector3(0f, 0.2f, -30f);

    State state = State.Title;
    Transform world;
    CRPlayer player;
    CROrbitCamera cam;
    readonly List<CRCrystal> crystals = new List<CRCrystal>();
    readonly List<CRDrone> drones = new List<CRDrone>();
    readonly List<CRSpinner> spinners = new List<CRSpinner>();
    readonly List<CRPad> pads = new List<CRPad>();
    int total, collected, lives, score;
    float timeLeft, playTime;
    Vector3 checkpoint;

    // UI
    Text crystalText, timeText, livesText, scoreText, centerTitle, centerBody, hintText, toastText;
    GameObject centerPanel;
    float toastUntil;

    void Awake()
    {
        gameObject.AddComponent<CRSfx>();
        SetupCameraAndLight();
        BuildUI();
        BuildWorld();
        ShowTitle();
    }

    // ---------------------------------------------------------------- setup

    void SetupCameraAndLight()
    {
        var c = Camera.main;
        if (c == null)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            c = go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
        }
        c.nearClipPlane = 0.1f; c.farClipPlane = 400f;
        c.fieldOfView = 60f;
        cam = c.GetComponent<CROrbitCamera>();
        if (cam == null) cam = c.gameObject.AddComponent<CROrbitCamera>();

        Light sun = null;
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional) { sun = l; break; }
        if (sun == null) sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
        sun.color = new Color(1f, 0.95f, 0.86f);
        sun.intensity = 1.25f;
        sun.shadows = LightShadows.Soft;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.68f, 0.82f, 0.95f);
        RenderSettings.fogStartDistance = 60f;
        RenderSettings.fogEndDistance = 220f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.74f, 0.92f);
        RenderSettings.ambientEquatorColor = new Color(0.55f, 0.62f, 0.62f);
        RenderSettings.ambientGroundColor = new Color(0.30f, 0.32f, 0.28f);
    }

    void BuildWorld()
    {
        if (world != null) Destroy(world.gameObject);
        crystals.Clear(); drones.Clear(); spinners.Clear(); pads.Clear();
        world = new GameObject("World").transform;
        world.SetParent(transform, false);
        var rng = new System.Random(2026);
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        // Sea + island
        var sea = CRArt.Shape(PrimitiveType.Cylinder, "Sea", world, new Vector3(0, -3f, 0), new Vector3(400f, 0.05f, 400f), CRArt.Mat(CRArt.Water, 0.92f, null, 0.1f), false);
        sea.layer = 2;
        CRArt.Shape(PrimitiveType.Cylinder, "Cliff", world, new Vector3(0, -2.2f, 0), new Vector3(IslandRadius * 2f + 1.5f, 2.2f, IslandRadius * 2f + 1.5f), CRArt.Mat(CRArt.Dirt, 0.15f), true);
        CRArt.Shape(PrimitiveType.Cylinder, "Ground", world, new Vector3(0, -0.5f, 0), new Vector3(IslandRadius * 2f, 0.5f, IslandRadius * 2f), CRArt.Mat(CRArt.Grass, 0.2f), true);
        // Grass patches for variety
        for (int i = 0; i < 18; i++)
        {
            float a = R(0, Mathf.PI * 2), r = R(6, IslandRadius - 6), s = R(4, 9);
            CRArt.Shape(PrimitiveType.Cylinder, "Patch", world, new Vector3(Mathf.Cos(a) * r, 0.005f, Mathf.Sin(a) * r), new Vector3(s, 0.01f, s), CRArt.Mat(CRArt.GrassDark, 0.2f), false);
        }

        // Start platform
        CRArt.Shape(PrimitiveType.Cylinder, "StartPad", world, new Vector3(Spawn.x, 0.1f, Spawn.z), new Vector3(4f, 0.1f, 4f), CRArt.Mat(CRArt.Stone, 0.35f), true);

        // Spiral stair around the central tower
        var stone = CRArt.Mat(CRArt.Stone, 0.3f);
        var stoneDark = CRArt.Mat(CRArt.StoneDark, 0.3f);
        const int steps = 10;
        for (int i = 0; i < steps; i++)
        {
            float a = Mathf.Deg2Rad * (-90f + i * 36f);
            float h = 1.1f + i * 1.15f;
            Vector3 p = new Vector3(Mathf.Cos(a) * 6.5f, h * 0.5f, Mathf.Sin(a) * 6.5f);
            var step = CRArt.Shape(PrimitiveType.Cube, "Step" + i, world, p, new Vector3(3f, h, 3f), i % 2 == 0 ? stone : stoneDark, true);
            step.transform.rotation = Quaternion.Euler(0, -i * 36f, 0);
            if (i % 2 == 1) AddCrystal(new Vector3(p.x, h + 1f, p.z), false);
        }
        const float towerTop = 13f;
        CRArt.Shape(PrimitiveType.Cube, "Tower", world, new Vector3(0, towerTop * 0.5f, 0), new Vector3(4.5f, towerTop, 4.5f), stoneDark, true);
        CRArt.Shape(PrimitiveType.Cube, "TowerCap", world, new Vector3(0, towerTop + 0.15f, 0), new Vector3(5.2f, 0.3f, 5.2f), stone, true);
        AddCrystal(new Vector3(0, towerTop + 1.4f, 0), true);
        AddCrystal(new Vector3(1.6f, towerTop + 1f, 1.6f), false);
        AddCrystal(new Vector3(-1.6f, towerTop + 1f, -1.6f), false);

        // Bounce pads + floating sky platforms
        for (int q = 0; q < 4; q++)
        {
            float a = Mathf.Deg2Rad * (45f + q * 90f);
            Vector3 dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            Vector3 padPos = dir * 23f;
            pads.Add(CRPad.Create(world, padPos));
            Vector3 plat = dir * 18.5f + Vector3.up * 8f;
            CRArt.Shape(PrimitiveType.Cube, "SkyPlatform", world, plat, new Vector3(4.5f, 0.6f, 4.5f), CRArt.Mat(CRArt.Wood, 0.25f), true);
            CRArt.Shape(PrimitiveType.Cube, "SkyGrass", world, plat + Vector3.up * 0.32f, new Vector3(4.3f, 0.06f, 4.3f), CRArt.Mat(CRArt.Grass, 0.2f), false);
            AddCrystal(plat + new Vector3(0, 1.4f, 0), true);
            AddCrystal(plat + new Vector3(1.3f, 1f, 0), false);
            AddCrystal(plat + new Vector3(-1.3f, 1f, 0), false);
        }

        // Ground crystals: inner ring and outer ring
        for (int i = 0; i < 6; i++)
        {
            float a = Mathf.Deg2Rad * (i * 60f + 30f);
            AddCrystal(new Vector3(Mathf.Cos(a) * 13.5f, 1f, Mathf.Sin(a) * 13.5f), false);
        }
        for (int i = 0; i < 9; i++)
        {
            float a = Mathf.Deg2Rad * (i * 40f + 10f);
            AddCrystal(new Vector3(Mathf.Cos(a) * 30f, 1f, Mathf.Sin(a) * 30f), false);
        }

        // Rock arches with a crystal underneath
        for (int i = 0; i < 3; i++)
        {
            float a = Mathf.Deg2Rad * (100f + i * 120f);
            Vector3 c = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 33f;
            Quaternion rot = Quaternion.LookRotation(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)));
            var arch = new GameObject("Arch").transform; arch.SetParent(world, false); arch.position = c; arch.rotation = rot;
            CRArt.Shape(PrimitiveType.Cube, "PillarL", arch, new Vector3(-2.2f, 2f, 0), new Vector3(1.2f, 4f, 1.2f), stoneDark, true);
            CRArt.Shape(PrimitiveType.Cube, "PillarR", arch, new Vector3(2.2f, 2f, 0), new Vector3(1.2f, 4f, 1.2f), stoneDark, true);
            CRArt.Shape(PrimitiveType.Cube, "Lintel", arch, new Vector3(0, 4.4f, 0), new Vector3(5.8f, 0.9f, 1.4f), stone, true);
            AddCrystal(c + Vector3.up * 1f, false);
        }

        // Trees and rocks (kept away from paths)
        var trunk = CRArt.Mat(CRArt.Wood, 0.2f);
        var leaf = CRArt.Mat(CRArt.Leaf, 0.25f);
        var leaf2 = CRArt.Mat(CRArt.GrassDark, 0.25f);
        int trees = 0, guard = 0;
        while (trees < 26 && guard++ < 500)
        {
            float a = R(0, Mathf.PI * 2), r = R(10, IslandRadius - 3);
            Vector3 p = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
            if (Blocked(p, 3.2f)) continue;
            float s = R(0.8f, 1.4f);
            var t = new GameObject("Tree").transform; t.SetParent(world, false); t.position = p;
            CRArt.Shape(PrimitiveType.Cylinder, "Trunk", t, new Vector3(0, 1.4f * s, 0), new Vector3(0.5f * s, 1.4f * s, 0.5f * s), trunk, true);
            CRArt.Shape(PrimitiveType.Sphere, "Crown", t, new Vector3(0, 3.4f * s, 0), new Vector3(2.6f, 2.2f, 2.6f) * s, trees % 2 == 0 ? leaf : leaf2, false);
            CRArt.Shape(PrimitiveType.Sphere, "Crown2", t, new Vector3(0.5f * s, 4.4f * s, 0.2f * s), new Vector3(1.6f, 1.4f, 1.6f) * s, leaf, false);
            trees++;
        }
        var rock = CRArt.Mat(CRArt.Stone, 0.15f);
        int rocks = 0; guard = 0;
        while (rocks < 14 && guard++ < 400)
        {
            float a = R(0, Mathf.PI * 2), r = R(9, IslandRadius - 2);
            Vector3 p = new Vector3(Mathf.Cos(a) * r, 0.2f, Mathf.Sin(a) * r);
            if (Blocked(p, 2.5f)) continue;
            var g = CRArt.Shape(PrimitiveType.Sphere, "Rock", world, p, new Vector3(R(1.2f, 2.4f), R(0.8f, 1.5f), R(1.2f, 2.2f)), rock, true);
            g.transform.rotation = Quaternion.Euler(0, R(0, 360), 0);
            rocks++;
        }

        // Hazards
        spinners.Add(CRSpinner.Create(world, new Vector3(13.5f, 0, -8f), 4.5f, 75f));
        spinners.Add(CRSpinner.Create(world, new Vector3(-13.5f, 0, 8f), 4.5f, -65f));
        drones.Add(CRDrone.Create(world, new Vector3(0, 1.3f, 0), 13.5f, 0f));
        drones.Add(CRDrone.Create(world, new Vector3(0, 1.3f, 0), 13.5f, Mathf.PI));
        drones.Add(CRDrone.Create(world, new Vector3(18f, 1.3f, 18f), 6f, 1f));
        drones.Add(CRDrone.Create(world, new Vector3(-20f, 1.3f, -16f), 6f, 2f));
        drones.Add(CRDrone.Create(world, new Vector3(0, 1.3f, 0), 29f, 1.5f));

        // Player
        player = CRPlayer.Create(world, Spawn);
        player.cam = cam.transform;
        checkpoint = Spawn;
        total = crystals.Count;
    }

    bool Blocked(Vector3 p, float clearance)
    {
        Vector3 flat = new Vector3(p.x, 0, p.z);
        if (flat.magnitude < 10f) return true;                       // tower + stairs
        if (Vector3.Distance(flat, new Vector3(Spawn.x, 0, Spawn.z)) < 5f) return true;
        foreach (var c in crystals) { var cp = c.transform.position; if (Vector2.Distance(new Vector2(cp.x, cp.z), new Vector2(p.x, p.z)) < clearance) return true; }
        foreach (var pd in pads) { var pp = pd.transform.position; if (Vector2.Distance(new Vector2(pp.x, pp.z), new Vector2(p.x, p.z)) < clearance + 2.5f) return true; }
        if (Mathf.Abs(flat.magnitude - 13.5f) < 2.2f) return true;   // spinner / drone ring
        if (Mathf.Abs(flat.magnitude - 33f) < 3f) return true;       // arches
        return false;
    }

    void AddCrystal(Vector3 p, bool gold) => crystals.Add(CRCrystal.Create(world, p, gold));

    // ---------------------------------------------------------------- flow

    void ShowTitle()
    {
        state = State.Title;
        cam.attract = true; cam.userControl = false;
        player.controlsEnabled = false;
        SetCursor(false);
        int best = PlayerPrefs.GetInt("CrystalRush.Best", 0);
        ShowCenter("CRYSTAL RUSH 3D",
            $"Collect all {total} crystals on the island before time runs out.\n" +
            "Gold crystals give +10 seconds. Avoid the red drones and spinning bars.\n\n" +
            "WASD move · Mouse look · Space jump (press again in the air to double-jump)\n" +
            "Shift sprint · Q/E turn camera · Scroll zoom · Esc pause\n\n" +
            (best > 0 ? $"Best score: {best}\n\n" : "") +
            "Press ENTER or click to start");
        hintText.text = "";
        UpdateHud();
    }

    void StartGame()
    {
        state = State.Playing;
        collected = 0; score = 0; lives = StartLives; timeLeft = TimeLimit; playTime = 0f;
        cam.attract = false; cam.userControl = true; cam.target = player.transform;
        player.Teleport(Spawn);
        cam.SnapBehind(0f);
        player.controlsEnabled = true;
        player.GrantInvulnerability(1.5f);
        HideCenter();
        SetCursor(true);
        CRSfx.I?.Start_();
        Toast("Find every crystal!  The tower top and the sky platforms hide gold ones.");
        hintText.text = "Yellow pads launch you up to the sky platforms";
        UpdateHud();
    }

    void Restart()
    {
        BuildWorld();
        StartGame();
    }

    void Update()
    {
        switch (state)
        {
            case State.Title:
                if (CRInput.Down(KeyCode.Return) || CRInput.Down(KeyCode.Space) || CRInput.Click()) StartGame();
                break;
            case State.Playing:
                TickPlaying();
                break;
            case State.Paused:
                if (CRInput.Down(KeyCode.Escape) || CRInput.Click()) Resume();
                else if (CRInput.Down(KeyCode.R)) { Time.timeScale = 1f; Restart(); }
                break;
            case State.Won:
            case State.Lost:
                if (CRInput.Down(KeyCode.Return) || CRInput.Down(KeyCode.R)) Restart();
                break;
        }
        if (toastText != null && Time.unscaledTime > toastUntil) toastText.text = "";
    }

    void TickPlaying()
    {
        if (CRInput.Down(KeyCode.Escape)) { Pause(); return; }
        float dt = Time.deltaTime;
        timeLeft -= dt; playTime += dt;
        if (timeLeft <= 0f) { timeLeft = 0f; Lose("Time's up!"); return; }

        // Crystals
        Vector3 pc = player.Center;
        for (int i = crystals.Count - 1; i >= 0; i--)
        {
            var c = crystals[i];
            if (c == null) { crystals.RemoveAt(i); continue; }
            if (Vector3.Distance(pc, c.transform.position) < (c.gold ? 1.6f : 1.35f))
            {
                collected++;
                score += c.gold ? 500 : 100;
                if (c.gold) { timeLeft += GoldTimeBonus; CRSfx.I?.Gold(); Toast("+10 seconds!"); }
                else CRSfx.I?.Pickup();
                CRFx.Burst(c.transform.position, c.gold ? CRArt.CrystalGold : CRArt.Crystal, c.gold ? 16 : 9, c.gold ? 7f : 5f);
                Destroy(c.gameObject);
                crystals.RemoveAt(i);
                if (collected == total / 2) Toast("Halfway there!");
                if (crystals.Count == 0) { Win(); return; }
            }
        }

        // Pads
        foreach (var p in pads) if (p.TryBounce(player)) { CRSfx.I?.Bounce(); cam.Shake(0.3f); }

        // Hazards
        foreach (var d in drones)
        {
            d.Tick(player, true);
            if (!player.Invulnerable && d.Touches(player)) Hurt(d.transform.position, "Zapped by a drone!");
        }
        foreach (var s in spinners)
            if (!player.Invulnerable && s.Touches(player)) Hurt(s.transform.position, "Watch the spinner!");

        // Checkpoint: last safe ground spot
        if (player.Grounded && player.transform.position.y > -0.5f) checkpoint = player.transform.position;

        // Fell into the sea
        if (player.transform.position.y < -4f)
        {
            CRFx.Burst(new Vector3(player.transform.position.x, -3f, player.transform.position.z), new Color(0.7f, 0.85f, 1f), 14, 6f);
            LoseLife("Splash! You fell in the sea.");
            if (state == State.Playing)
            {
                Vector3 back = checkpoint; Vector3 flat = new Vector3(back.x, 0, back.z);
                if (flat.magnitude > IslandRadius - 3f) back = flat.normalized * (IslandRadius - 4f) + Vector3.up * 0.2f;
                player.Teleport(back + Vector3.up * 0.5f);
                player.GrantInvulnerability(1.5f);
            }
        }
        UpdateHud();
    }

    void Hurt(Vector3 from, string msg)
    {
        player.Hit(from);
        cam.Shake(0.8f);
        CRFx.Burst(player.Center, CRArt.Enemy, 10, 5f);
        LoseLife(msg);
    }

    void LoseLife(string msg)
    {
        lives--;
        CRSfx.I?.Hurt();
        if (lives <= 0) { Lose(msg + "\nNo lives left."); return; }
        Toast(msg + $"  {lives} {(lives == 1 ? "life" : "lives")} left.");
    }

    void Win()
    {
        state = State.Won;
        player.controlsEnabled = false; cam.userControl = false;
        int timeBonus = Mathf.CeilToInt(timeLeft) * 20;
        int lifeBonus = lives * 1000;
        score += timeBonus + lifeBonus;
        int best = PlayerPrefs.GetInt("CrystalRush.Best", 0);
        bool record = score > best;
        if (record) { PlayerPrefs.SetInt("CrystalRush.Best", score); PlayerPrefs.Save(); }
        CRSfx.I?.Win();
        SetCursor(false);
        ShowCenter("ISLAND CLEARED!",
            $"All {total} crystals in {FormatTime(playTime)}\n\n" +
            $"Crystals {score - timeBonus - lifeBonus}  +  Time bonus {timeBonus}  +  Lives bonus {lifeBonus}\n" +
            $"SCORE  {score}" + (record ? "   NEW BEST!" : $"   (best {best})") +
            "\n\nPress ENTER or R to play again");
        UpdateHud();
    }

    void Lose(string why)
    {
        state = State.Lost;
        player.controlsEnabled = false; cam.userControl = false;
        CRSfx.I?.Lose();
        SetCursor(false);
        ShowCenter("GAME OVER", $"{why}\n\nCrystals: {collected} / {total}   ·   Score: {score}\n\nPress ENTER or R to try again");
        UpdateHud();
    }

    void Pause()
    {
        state = State.Paused;
        Time.timeScale = 0f;
        SetCursor(false);
        ShowCenter("PAUSED", "Esc or click to resume  ·  R to restart");
    }

    void Resume()
    {
        Time.timeScale = 1f;
        state = State.Playing;
        HideCenter();
        SetCursor(true);
    }

    void OnApplicationFocus(bool focus)
    {
        if (focus && state == State.Playing) SetCursor(true);
    }

    static void SetCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    static string FormatTime(float t) => $"{Mathf.FloorToInt(t / 60f)}:{Mathf.FloorToInt(t % 60f):00}";

    // ---------------------------------------------------------------- UI

    void BuildUI()
    {
        var canvasGo = new GameObject("HUD");
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        crystalText = MakeText(canvasGo.transform, "Crystals", new Vector2(0, 1), new Vector2(40, -30), 46, TextAnchor.UpperLeft, CRArt.Crystal);
        scoreText = MakeText(canvasGo.transform, "Score", new Vector2(0, 1), new Vector2(40, -92), 30, TextAnchor.UpperLeft, Color.white);
        timeText = MakeText(canvasGo.transform, "Time", new Vector2(0.5f, 1), new Vector2(0, -30), 54, TextAnchor.UpperCenter, Color.white);
        livesText = MakeText(canvasGo.transform, "Lives", new Vector2(1, 1), new Vector2(-40, -30), 46, TextAnchor.UpperRight, new Color(1f, 0.45f, 0.5f));
        toastText = MakeText(canvasGo.transform, "Toast", new Vector2(0.5f, 1), new Vector2(0, -120), 34, TextAnchor.UpperCenter, CRArt.HeroAccent);
        hintText = MakeText(canvasGo.transform, "Hint", new Vector2(0.5f, 0), new Vector2(0, 40), 26, TextAnchor.LowerCenter, new Color(1, 1, 1, 0.8f));

        centerPanel = new GameObject("Panel");
        centerPanel.transform.SetParent(canvasGo.transform, false);
        var img = centerPanel.AddComponent<Image>();
        img.color = new Color(0.04f, 0.07f, 0.14f, 0.72f);
        var rt = centerPanel.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(1240, 620);
        centerTitle = MakeText(centerPanel.transform, "Title", new Vector2(0.5f, 1), new Vector2(0, -50), 92, TextAnchor.UpperCenter, CRArt.Crystal);
        centerTitle.fontStyle = FontStyle.Bold;
        centerBody = MakeText(centerPanel.transform, "Body", new Vector2(0.5f, 1), new Vector2(0, -190), 32, TextAnchor.UpperCenter, Color.white);
        centerBody.rectTransform.sizeDelta = new Vector2(1160, 420);
    }

    Text MakeText(Transform parent, string name, Vector2 anchor, Vector2 pos, int size, TextAnchor align, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = size;
        t.alignment = align;
        t.color = color;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        var sh = go.AddComponent<Shadow>();
        sh.effectColor = new Color(0, 0, 0, 0.7f);
        sh.effectDistance = new Vector2(2, -2);
        var rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(1100, size * 1.4f);
        return t;
    }

    void ShowCenter(string title, string body)
    {
        centerPanel.SetActive(true);
        centerTitle.text = title;
        centerBody.text = body;
    }

    void HideCenter() => centerPanel.SetActive(false);

    void Toast(string msg)
    {
        toastText.text = msg;
        toastUntil = Time.unscaledTime + 2.8f;
    }

    void UpdateHud()
    {
        bool inGame = state != State.Title;
        crystalText.text = inGame ? $"Crystals {collected} / {total}" : "";
        scoreText.text = inGame ? $"Score {score}" : "";
        livesText.text = inGame ? $"Lives {Mathf.Max(lives, 0)}" : "";
        timeText.text = inGame ? FormatTime(Mathf.Max(timeLeft, 0f)) : "";
        timeText.color = timeLeft < 20f && inGame ? new Color(1f, 0.4f, 0.35f) : Color.white;
        if (!inGame) hintText.text = "";
    }
}
