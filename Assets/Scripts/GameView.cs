using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PrisonBreak
{
    /// <summary>
    /// Presents the shared game simulation (Game.cs / World.cs) as a real 3D scene:
    /// level geometry, enemy models, pickups, first-person weapons, lighting and HUD.
    /// Game coordinates (x, y) map to Unity (x, z) with y flipped, scaled by TileSize.
    /// </summary>
    public partial class GameView : MonoBehaviour
    {
        const float T = 2f;          // metres per map tile
        const float WallH = 3f;      // wall height
        const float EyeH = 1.55f;

        Game game;
        readonly PlayerInput inp = new PlayerInput();
        Camera cam;
        Light flashlight, nearLight;
        Models.ViewModel vm;
        Vector3 pistolBase, shotgunBase;

        World viewWorld;
        GameObject levelRoot;
        readonly Dictionary<Enemy, EnemyView> enemyViews = new Dictionary<Enemy, EnemyView>();
        readonly List<ItemView> itemViews = new List<ItemView>();
        readonly List<DoorView> doorViews = new List<DoorView>();

        float pitch;
        int skipMouse = 3;
        bool showMap, shotMode, startedThisFrame;
        Material[] wallMats;
        GUIStyle style;

        sealed class DoorView { public Transform T; public int X, Y; public Vector3 Base, Axis; }
        sealed class ItemView { public Item It; public GameObject Go; public float Phase; }

        sealed class EnemyView
        {
            public Enemy E; public Models.EnemyRig Rig;
            public Vector3 Last; public float Walk, Amp, DeathT; public bool Tinted;
        }

        static Vector3 ToWorld(float x, float y, float h = 0f) => new Vector3(x * T, h, -y * T);

        // ------------------------------------------------------------------ setup
        void Awake()
        {
            Application.targetFrameRate = 120;
            QualitySettings.vSyncCount = 1;
            Tex.Init();
            cam = Camera.main;
            if (cam == null)
            {
                var cg = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = cg.AddComponent<Camera>(); cg.AddComponent<AudioListener>();
            }
            cam.nearClipPlane = 0.04f; cam.farClipPlane = 120f; cam.fieldOfView = 75f;
            cam.clearFlags = CameraClearFlags.SolidColor;

            var src = gameObject.AddComponent<AudioSource>();
            src.spatialBlend = 0f; src.volume = 0.8f;
            Sfx.Init(src);

            flashlight = new GameObject("flashlight").AddComponent<Light>();
            flashlight.transform.SetParent(cam.transform, false);
            flashlight.type = LightType.Spot; flashlight.range = 24f; flashlight.spotAngle = 80f; flashlight.intensity = 1.15f;
            flashlight.color = new Color(1f, 0.96f, 0.85f);
            nearLight = new GameObject("nearLight").AddComponent<Light>();
            nearLight.transform.SetParent(cam.transform, false);
            nearLight.type = LightType.Point; nearLight.range = 10f; nearLight.intensity = 0.45f; nearLight.color = new Color(0.9f, 0.9f, 1f);

            vm = Models.BuildViewModel(cam.transform);
            pistolBase = vm.Pistol.localPosition; shotgunBase = vm.Shotgun.localPosition;

            Game.Diff = Mathf.Clamp(PlayerPrefs.GetInt("difficulty", 1), 0, 2);
            InitName();
            game = new Game();

            string shots = null;
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-shots") shots = args[i + 1];
            if (shots != null) { shotMode = true; StartCoroutine(Shots(shots)); }
        }

        void OnApplicationFocus(bool focus)
        {
            if (!focus && game != null && game.St == GState.Playing && !shotMode) Pause();
        }

        // ------------------------------------------------------------------ state helpers
        void Lock(bool on)
        {
            Cursor.lockState = on ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !on;
            skipMouse = 3;
        }

        void StartGame()
        {
            game.Reset(); game.St = GState.Playing; runSaved = false; lastRank = -1;
            var a = System.Environment.GetCommandLineArgs();          // dev option:  -startlevel N  jumps straight to level N (with both weapons)
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-startlevel" && int.TryParse(a[i + 1], out int sl) && sl > 1)
            {
                for (int l = 1; l < sl; l++) game.NextLevel();
                game.HasPistol = game.HasShotgun = true; game.Weapon = 1; game.Bullets = 60; game.Shells = 20; game.Health = 100;
            }
            if (System.Array.IndexOf(a, "-wintest") >= 0) { game.St = GState.Won; Sfx.Fanfare(); Lock(false); return; }   // dev option: jump straight to the victory screen
            pitch = 0; Lock(true); startedThisFrame = true; }
        void Pause() { if (game.St == GState.Playing) { game.St = GState.Paused; Lock(false); } }
        void Resume() { if (game.St == GState.Paused) { game.St = GState.Playing; Lock(true); startedThisFrame = true; } }

        // ------------------------------------------------------------------ frame
        void Update()
        {
            startedThisFrame = false;
            UpdateFireworks();
            HandleStateKeys();

            if (game.St == GState.Playing && !shotMode)
            {
                inp.Fwd = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
                inp.Back = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
                inp.Left = Input.GetKey(KeyCode.A);
                inp.Right = Input.GetKey(KeyCode.D);
                inp.TurnL = Input.GetKey(KeyCode.LeftArrow);
                inp.TurnR = Input.GetKey(KeyCode.RightArrow);
                inp.Run = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                inp.Fire = !startedThisFrame && (Input.GetMouseButton(0) || Input.GetKey(KeyCode.Space));
                if (Input.GetKeyDown(KeyCode.Alpha1)) inp.Switch = 1;
                if (Input.GetKeyDown(KeyCode.Alpha2)) inp.Switch = 2;
                if (skipMouse > 0) { skipMouse--; inp.MouseDX = inp.MouseDY = 0; }
                else
                {
                    inp.MouseDX = Input.GetAxisRaw("Mouse X") * 18f;
                    float my = Input.GetAxisRaw("Mouse Y");
                    pitch = Mathf.Clamp(pitch - my * 2.3f, -80f, 80f);
                    inp.MouseDY = 0;
                }
                game.Update(Mathf.Min(Time.deltaTime, 0.05f), inp);
                if (game.St != GState.Playing) { Lock(false); if (game.St == GState.Won) SubmitRun(true); }
            }

            if (viewWorld != game.W) BuildLevelVisuals(game.W);
            SyncVisuals();
        }

        void HandleStateKeys()
        {
            if (shotMode) return;
            bool click = Input.GetMouseButtonDown(0), enter = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
            if (Input.GetKeyDown(KeyCode.Tab)) showMap = !showMap;
            if (Input.GetKeyDown(KeyCode.F11)) ToggleFullscreen();
            switch (game.St)
            {
                case GState.Title:
                    {
                        float ts = Screen.height / 720f;
                        if (showScores) { if (click || enter || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.F2)) showScores = false; break; }
                        TypeName();
                        if (Input.GetKeyDown(KeyCode.F2) || ScoresClick(click, ts)) { showScores = true; Sfx.Click(); break; }
                        if (FsClick(click, ts)) { ToggleFullscreen(); click = false; }
                        int pick = DiffClick(click, ts);
                        if (pick >= 0) { SetDifficulty(pick); click = false; }
                        if (Input.GetKeyDown(KeyCode.LeftArrow)) SetDifficulty(Game.Diff - 1);
                        if (Input.GetKeyDown(KeyCode.RightArrow)) SetDifficulty(Game.Diff + 1);
                        if (click || enter) TryStart();
                        break;
                    }
                case GState.Paused:
                    if (FsClick(click, Screen.height / 720f)) { ToggleFullscreen(); click = false; }
                    if (Input.GetKeyDown(KeyCode.Q)) { SubmitRun(false); game.Reset(); game.St = GState.Title; Lock(false); break; }
                    if (click || enter || Input.GetKeyDown(KeyCode.Escape)) Resume(); break;
                case GState.Playing: if (Input.GetKeyDown(KeyCode.Escape)) Pause(); break;
                case GState.Dead: if (click || enter) { game.Retry(); Lock(true); startedThisFrame = true; } break;
                case GState.LevelDone: if (click || enter) { game.NextLevel(); pitch = 0; Lock(true); startedThisFrame = true; } break;
                case GState.Won: if (click || enter) { game.Reset(); game.St = GState.Title; Lock(false); } break;
            }
        }

        // ------------------------------------------------------------------ level geometry
        static readonly Color[] FogCols = {
            new Color(0.05f, 0.05f, 0.07f), new Color(0.08f, 0.1f, 0.1f), new Color(0.015f, 0.025f, 0.06f),
            new Color(0.07f, 0.04f, 0.03f), new Color(0.03f, 0.06f, 0.04f) };

        void BuildLevelVisuals(World w)
        {
            if (levelRoot != null) Destroy(levelRoot);
            foreach (var v in enemyViews.Values) if (v.Rig.Root != null) Destroy(v.Rig.Root);
            foreach (var v in itemViews) if (v.Go != null) Destroy(v.Go);
            enemyViews.Clear(); itemViews.Clear(); doorViews.Clear();
            viewWorld = w;
            levelRoot = new GameObject("level");

            wallMats = new Material[Tex.Walls.Length];
            for (int i = 0; i < wallMats.Length; i++) wallMats[i] = Models.TexMat(Tex.Walls[i]);

            var fog = FogCols[Mathf.Clamp(w.Theme, 0, FogCols.Length - 1)];
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.034f; RenderSettings.fogColor = fog;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Color.Lerp(fog, Color.white, 0.2f) * 1.5f;
            cam.backgroundColor = fog;

            for (int y = 0; y < World.H; y++)
                for (int x = 0; x < World.W; x++)
                {
                    char c = w.Map[x, y];
                    if (c == '.') continue;
                    bool open = false;
                    for (int d = 0; d < 4 && !open; d++)
                    {
                        int nx = x + (d == 0 ? 1 : d == 1 ? -1 : 0), ny = y + (d == 2 ? 1 : d == 3 ? -1 : 0);
                        if (nx >= 0 && ny >= 0 && nx < World.W && ny < World.H && w.Map[nx, ny] != '#') open = true;
                    }
                    if (!open) continue;
                    var mat = wallMats[w.Style[x, y]];
                    if (c == '#' || c == 'E')
                    {
                        Models.Part(levelRoot.transform, PrimitiveType.Cube, ToWorld(x + 0.5f, y + 0.5f, WallH / 2), new Vector3(T, WallH, T), mat, "wall");
                        if (c == 'E')
                        {
                            var l = new GameObject("exitLight").AddComponent<Light>();
                            l.transform.SetParent(levelRoot.transform, false);
                            l.transform.position = ToWorld(x - 0.4f, y + 0.5f, 2f);
                            l.type = LightType.Point; l.color = new Color(0.3f, 1f, 0.45f); l.range = 12f; l.intensity = 2.2f;
                        }
                    }
                    else
                    {
                        bool alongX = !w.Passable(x - 1, y) && !w.Passable(x + 1, y) && w.Map[x - 1, y] != '.' && w.Map[x + 1, y] != '.';
                        var size = alongX ? new Vector3(T, WallH, T * 0.4f) : new Vector3(T * 0.4f, WallH, T);
                        var go = Models.Part(levelRoot.transform, PrimitiveType.Cube, ToWorld(x + 0.5f, y + 0.5f, WallH / 2), size, mat, "door");
                        doorViews.Add(new DoorView { T = go.transform, X = x, Y = y, Base = go.transform.position, Axis = alongX ? Vector3.right : Vector3.back });
                    }
                }

            // floor and ceiling
            var floorTex = Tex.Floors[w.Theme]; var ceilTex = Tex.Ceilings[w.Theme];
            var fl = Models.Part(levelRoot.transform, PrimitiveType.Quad, new Vector3(World.W * T / 2, 0, -World.H * T / 2), new Vector3(World.W * T, World.H * T, 1), Models.TexMat(floorTex, World.W, World.H), "floor");
            fl.transform.rotation = Quaternion.Euler(90, 0, 0);
            var ce = Models.Part(levelRoot.transform, PrimitiveType.Quad, new Vector3(World.W * T / 2, WallH, -World.H * T / 2), new Vector3(World.W * T, World.H * T, 1), Models.TexMat(ceilTex, World.W, World.H), "ceiling");
            ce.transform.rotation = Quaternion.Euler(-90, 0, 0);

            // ceiling lamps
            for (int y = 2; y < World.H - 1; y += 3)
                for (int x = 2; x < World.W - 1; x += 3)
                    if (w.Map[x, y] == '.' && w.Map[x + 1, y] == '.' && w.Map[x, y + 1] == '.')
                    {
                        var lamp = Models.Part(levelRoot.transform, PrimitiveType.Cube, ToWorld(x + 0.5f, y + 0.5f, WallH - 0.03f), new Vector3(1.0f, 0.05f, 0.5f), Models.Mat(new Color(1f, 0.95f, 0.75f), 1.6f), "lamp");
                        lamp.transform.localScale = new Vector3(1.0f, 0.05f, 0.5f);
                    }
        }

        // ------------------------------------------------------------------ per-frame visuals
        void SyncVisuals()
        {
            // camera
            float bob = Mathf.Sin(game.BobT * 2f) * 0.05f * game.BobAmt;
            var camT = cam.transform;
            camT.position = ToWorld(game.PX, game.PY, EyeH + bob);
            var fwd = new Vector3(Mathf.Cos(game.Ang), 0, -Mathf.Sin(game.Ang));
            camT.rotation = Quaternion.LookRotation(fwd) * Quaternion.Euler(pitch, 0, 0);
            flashlight.enabled = game.St != GState.Title;

            // doors
            foreach (var d in doorViews)
                d.T.position = d.Base + d.Axis * (viewWorld.Open[d.X, d.Y] * T);

            // pickups
            foreach (var it in game.Items)
            {
                ItemView iv = null;
                foreach (var v in itemViews) if (v.It == it) { iv = v; break; }
                if (iv == null)
                {
                    iv = new ItemView { It = it, Go = Models.BuildItem(it.K), Phase = Random.value * 6f };
                    iv.Go.transform.SetParent(levelRoot.transform, true);
                    itemViews.Add(iv);
                }
                iv.Go.SetActive(!it.Taken);
                iv.Go.transform.position = ToWorld(it.X, it.Y, 0.35f + Mathf.Sin(Time.time * 2f + iv.Phase) * 0.08f);
                iv.Go.transform.rotation = Quaternion.Euler(0, Time.time * 60f + iv.Phase * 20f, 0);
            }

            // enemies
            foreach (var e in game.Enemies)
            {
                if (!enemyViews.TryGetValue(e, out var ev))
                {
                    ev = new EnemyView { E = e, Rig = Models.BuildEnemy(e) };
                    ev.Rig.Root.transform.SetParent(levelRoot.transform, false);
                    ev.Last = ToWorld(e.X, e.Y);
                    enemyViews[e] = ev;
                }
                AnimateEnemy(ev);
            }

            SyncWeapon();
        }

        void AnimateEnemy(EnemyView v)
        {
            var e = v.E; var r = v.Rig; float dt = Time.deltaTime;
            var pos = ToWorld(e.X, e.Y);
            float moved = (pos - v.Last).magnitude; v.Last = pos;
            r.Root.transform.position = pos;
            var fwd = new Vector3(Mathf.Cos(e.Facing), 0, -Mathf.Sin(e.Facing));
            if (!e.Dead) r.Root.transform.rotation = Quaternion.Slerp(r.Root.transform.rotation, Quaternion.LookRotation(fwd), Mathf.Min(1f, dt * 12f));

            v.Walk += moved * 3.4f / (r.IsDog ? 0.7f : 1f);
            v.Amp = Mathf.Lerp(v.Amp, moved > 0.002f && !e.Dead ? 1f : 0f, Mathf.Min(1f, dt * 10f));
            float sw = Mathf.Sin(v.Walk) * 38f * v.Amp;

            if (e.Dead)
            {
                v.DeathT += dt;
                float k = Mathf.Clamp01(v.DeathT / 0.35f);
                r.Body.localRotation = Quaternion.Euler(Mathf.Lerp(0, -88f, k), 0, 0);
                r.Body.localPosition = new Vector3(0, 0.12f * k, 0);
                if (r.Flash != null) { r.Flash.enabled = false; r.FlashBall.SetActive(false); }
            }
            else if (r.IsDog)
            {
                r.DogLegs[0].localRotation = Quaternion.Euler(sw, 0, 0); r.DogLegs[3].localRotation = Quaternion.Euler(sw, 0, 0);
                r.DogLegs[1].localRotation = Quaternion.Euler(-sw, 0, 0); r.DogLegs[2].localRotation = Quaternion.Euler(-sw, 0, 0);
                float bite = e.FlashTimer > 0 ? 1f : 0f;
                r.Head.localPosition = Vector3.Lerp(r.Head.localPosition, new Vector3(0, 0.78f - 0.05f * bite, 0.5f + 0.25f * bite), Mathf.Min(1f, dt * 25f));
                r.Body.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(v.Walk)) * 0.05f * v.Amp, 0);
            }
            else
            {
                r.LegL.localRotation = Quaternion.Euler(sw, 0, 0);
                r.LegR.localRotation = Quaternion.Euler(-sw, 0, 0);
                r.KneeL.localRotation = Quaternion.Euler(Mathf.Max(0f, -sw) * 1.1f, 0, 0); r.KneeR.localRotation = Quaternion.Euler(Mathf.Max(0f, sw) * 1.1f, 0, 0);
                r.Head.localRotation = Quaternion.Euler(0, Mathf.Sin(v.Walk * 0.5f) * 4f * v.Amp, 0);
                r.ArmL.localRotation = Quaternion.Euler(-sw * 0.6f, 0, 0);
                float ar;
                if (r.Melee)
                    ar = e.FlashTimer > 0 ? -165f * (e.FlashTimer / 0.25f) : (e.State == 1 ? -25f : sw * 0.6f);
                else
                    ar = e.State == 1 ? -80f : sw * 0.6f;
                r.ArmR.localRotation = Quaternion.Euler(ar, 0, 0);
                r.ElbowL.localRotation = Quaternion.Euler(-12f - Mathf.Max(0f, sw) * 0.5f, 0, 0);
                r.ElbowR.localRotation = Quaternion.Euler(r.Melee ? 0f : (e.State == 1 ? -8f : -14f), 0, 0);
                r.Body.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(v.Walk)) * 0.04f * v.Amp, 0);
                bool flash = e.FlashTimer > 0 && !r.Melee;
                r.FlashBall.SetActive(flash); r.Flash.enabled = flash;
                if (flash) r.FlashBall.transform.localScale = Vector3.one * Random.Range(0.14f, 0.26f);
            }

            r.ApplyPose();

            bool tint = e.HurtTimer > 0 && !e.Dead;
            if (tint != v.Tinted)
            {
                v.Tinted = tint;
                r.SetTint(tint);
            }
        }

        void SyncWeapon()
        {
            bool show = game.St != GState.Title && game.St != GState.Dead;
            vm.Pistol.gameObject.SetActive(show && game.Weapon == 1);
            vm.Shotgun.gameObject.SetActive(show && game.Weapon == 2);
            float rc = game.Recoil;
            float bx = Mathf.Sin(game.BobT) * 0.012f * game.BobAmt, by = Mathf.Abs(Mathf.Cos(game.BobT)) * 0.01f * game.BobAmt;
            var off = new Vector3(bx, by, -0.1f * rc);
            vm.Pistol.localPosition = pistolBase + off; vm.Shotgun.localPosition = shotgunBase + off * 1.4f;
            vm.Pistol.localRotation = Quaternion.Euler(-9f * rc, 0, 0); vm.Shotgun.localRotation = Quaternion.Euler(-14f * rc, 0, 0);
            bool flash = game.MuzzleFlash > 0;
            vm.PistolFlash.SetActive(flash && game.Weapon == 1); vm.ShotgunFlash.SetActive(flash && game.Weapon == 2);
            if (flash) { vm.PistolFlash.transform.localScale = Vector3.one * Random.Range(0.08f, 0.15f); vm.ShotgunFlash.transform.localScale = Vector3.one * Random.Range(0.14f, 0.26f); }
            vm.FlashLight.enabled = flash;
        }

        // ------------------------------------------------------------------ HUD (IMGUI)
        void InitStyle()
        {
            if (style != null) return;
            style = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, wordWrap = false, richText = false };
        }

        void Box(float x, float y, float w, float h, Color c)
        {
            var o = GUI.color; GUI.color = c; GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture); GUI.color = o;
        }

        void Txt(string t, float x, float y, float size, Color c, TextAnchor a = TextAnchor.UpperLeft)
        {
            style.fontSize = Mathf.Max(8, Mathf.RoundToInt(size));
            style.alignment = a;
            float w = 1600f, h = size * 1.6f;
            float rx = a == TextAnchor.UpperCenter ? x - w / 2 : a == TextAnchor.UpperRight ? x - w : x;
            style.normal.textColor = new Color(0, 0, 0, 0.85f);
            GUI.Label(new Rect(rx + 2, y + 2, w, h), t, style);
            style.normal.textColor = c;
            GUI.Label(new Rect(rx, y, w, h), t, style);
        }

        void OnGUI()
        {
            if (game == null) return;
            InitStyle();
            if (shotMode) { DrawShotHud(); return; }
            float sw = Screen.width, sh = Screen.height, s = sh / 720f, cx = sw / 2, cy = sh / 2;
            var st = game.St;

            if (st != GState.Title)
            {
                if (game.HurtFlash > 0) Box(0, 0, sw, sh, new Color(0.8f, 0f, 0f, Mathf.Min(1f, game.HurtFlash) * 0.45f));
                DrawHud(sw, sh, s, cx, cy);
            }
            Color gold = new Color(1f, 0.84f, 0.1f), light = new Color(0.85f, 0.85f, 0.85f);
            switch (st)
            {
                case GState.Title:
                    Box(0, 0, sw, sh, new Color(0, 0, 0, 0.78f));
                    Txt("CELLBLOCK ESCAPE", cx, 90 * s, 64 * s, new Color(1f, 0.3f, 0.1f), TextAnchor.UpperCenter);
                    DrawFsButton(s); DrawScoresButton(s);
                    Txt("Riot in Block 9. Your door is open. Nobody is coming to help.", cx, 190 * s, 24 * s, light, TextAnchor.UpperCenter);
                    string[] lines = {
                        "WASD  move        SHIFT  run",
                        "MOUSE  look       LEFT CLICK / SPACE  fire",
                        "1 / 2  switch weapon      TAB  map      ESC  pause      F11  fullscreen",
                        "",
                        "Twelve levels, twelve bosses. Find keycards, reach each east gate." };
                    for (int i = 0; i < lines.Length; i++) Txt(lines[i], cx, (310 + i * 32) * s, 20 * s, light, TextAnchor.UpperCenter);
                    DrawName(s, cx);
                    DrawDifficulty(s, cx);
                    if ((int)(Time.time * 2) % 2 == 0) Txt("press ENTER to begin", cx, 610 * s, 24 * s, gold, TextAnchor.UpperCenter);
                    if (showScores) DrawScoreTable(s, cx, sw, sh);
                    break;
                case GState.Paused:
                    Box(0, 0, sw, sh, new Color(0, 0, 0, 0.6f));
                    Txt("PAUSED", cx, cy - 60 * s, 56 * s, Color.white, TextAnchor.UpperCenter);
                    Txt("Click or press ESC to resume", cx, cy + 20 * s, 22 * s, light, TextAnchor.UpperCenter);
                    Txt(PlayerName + "   -   Difficulty: " + Game.DiffNames[Game.Diff], cx, cy + 56 * s, 20 * s, gold, TextAnchor.UpperCenter);
                    Txt("Score " + game.Score.ToString("N0"), cx, cy + 86 * s, 20 * s, light, TextAnchor.UpperCenter);
                    Txt("Press Q to end this run and save your score", cx, cy + 118 * s, 18 * s, new Color(0.7f, 0.7f, 0.7f), TextAnchor.UpperCenter);
                    DrawFsButton(s);
                    break;
                case GState.Dead:
                    Box(0, 0, sw, sh, new Color(0.35f, 0, 0, 0.7f));
                    Txt("YOU DIED", cx, cy - 80 * s, 64 * s, Color.white, TextAnchor.UpperCenter);
                    Txt($"Guards down: {game.Kills}/{game.TotalEnemies}", cx, cy, 22 * s, light, TextAnchor.UpperCenter);
                    Txt("Click or press ENTER to retry this level", cx, cy + 50 * s, 22 * s, gold, TextAnchor.UpperCenter);
                    break;
                case GState.LevelDone:
                    {
                        Box(0, 0, sw, sh, new Color(0, 0.1f, 0.2f, 0.75f));
                        int t = (int)game.Time;
                        Txt("LEVEL COMPLETE", cx, cy - 110 * s, 56 * s, new Color(0.3f, 0.8f, 1f), TextAnchor.UpperCenter);
                        Txt($"Time {t / 60}:{t % 60:00}    Guards down {game.Kills}/{game.TotalEnemies}", cx, cy - 20 * s, 22 * s, light, TextAnchor.UpperCenter);
                        Txt("+30 health.  Keycards do not carry over.", cx, cy + 20 * s, 22 * s, light, TextAnchor.UpperCenter);
                        Txt($"Level bonus +{game.LevelBonus:N0}      Score {game.Score:N0}", cx, cy + 48 * s, 22 * s, new Color(1f, 0.84f, 0.1f), TextAnchor.UpperCenter);
                        Txt("Click or press ENTER for the next level", cx, cy + 80 * s, 22 * s, gold, TextAnchor.UpperCenter);
                        break;
                    }
                case GState.Won:
                    {
                        Box(0, 0, sw, sh, new Color(0, 0.06f, 0.03f, 0.88f));
                        DrawFireworks(s);
                        int t = (int)game.Time;
                        Txt("YOU ESCAPED", cx, cy - 100 * s + Mathf.Sin(Time.time * 3f) * 4 * s, (64 + Mathf.Sin(Time.time * 3f) * 3) * s, Color.HSVToRGB(Mathf.Repeat(Time.time * 0.25f, 1f), 0.55f, 1f), TextAnchor.UpperCenter);
                        Txt(PlayerName + ", freedom smells like cold air and gun smoke.", cx, cy - 10 * s, 22 * s, Color.white, TextAnchor.UpperCenter);
                        Txt($"Time {t / 60}:{t % 60:00}    Guards down {game.Kills}/{game.TotalEnemies}    Health {(int)game.Health}", cx, cy + 30 * s, 22 * s, light, TextAnchor.UpperCenter);
                        Txt($"FINAL SCORE {game.Score:N0}" + (lastRank >= 0 ? $"    HIGH SCORE #{lastRank + 1}!" : ""), cx, cy + 62 * s, 26 * s, new Color(1f, 0.84f, 0.1f), TextAnchor.UpperCenter);
                        Txt("Click or press ENTER to return to the title", cx, cy + 108 * s, 22 * s, gold, TextAnchor.UpperCenter);
                        break;
                    }
            }
        }

        void DrawShotHud()
        {
            float s = Screen.height / 720f;
            Box(24 * s, Screen.height - 56 * s, 284 * s, 32 * s, Color.black);
            Box(26 * s, Screen.height - 54 * s, 280 * s * Mathf.Clamp01(game.Health / 100f), 28 * s, new Color(0.2f, 0.8f, 0.2f));
            Txt("HEALTH " + (int)game.Health, 34 * s, Screen.height - 52 * s, 20 * s, Color.white);
            Txt($"LEVEL {game.Level + 1}/{Game.LevelCount}: {game.W.Name}  [{Game.DiffNames[Game.Diff]}]", 20 * s, 14 * s, 22 * s, Color.white);
            if (game.BossBar(out var n, out var f))
            {
                float bw = 520 * s, bx = Screen.width / 2 - bw / 2;
                Box(bx - 3, 50 * s - 3, bw + 6, 28 * s + 6, Color.black);
                Box(bx, 50 * s, bw * f, 28 * s, new Color(0.7f, 0.1f, 0.1f));
                Txt(n, Screen.width / 2, 20 * s, 20 * s, Color.white, TextAnchor.UpperCenter);
            }
        }

        void DrawHud(float sw, float sh, float s, float cx, float cy)
        {
            var white = Color.white;
            if (game.St == GState.Playing)
            {
                float cr = 9 * s, gap = 5 * s, th = Mathf.Max(1, 2 * s);
                var cc = new Color(1, 1, 1, 0.85f);
                Box(cx - cr - gap, cy - th / 2, cr, th, cc); Box(cx + gap, cy - th / 2, cr, th, cc);
                Box(cx - th / 2, cy - cr - gap, th, cr, cc); Box(cx - th / 2, cy + gap, th, cr, cc);
            }
            // health
            float bx = 24 * s, by = sh - 56 * s, bw = 280 * s, bh = 26 * s;
            Box(bx - 3, by - 3, bw + 6, bh + 6, Color.black);
            float hp = Mathf.Clamp01(game.Health / 100f);
            Box(bx, by, bw * hp, bh, hp > 0.5f ? new Color(0.24f, 0.78f, 0.24f) : hp > 0.25f ? new Color(1f, 0.65f, 0f) : Color.red);
            Txt($"HEALTH {Mathf.CeilToInt(game.Health)}", bx + 6 * s, by + 2 * s, 18 * s, white);
            // ammo
            string wname = game.Weapon == 2 ? "SHOTGUN" : game.Weapon == 1 ? "PISTOL" : "UNARMED";
            int ammo = game.Weapon == 2 ? game.Shells : game.Bullets;
            string atxt = game.Weapon == 2 ? $"{game.Shells} shells" : game.Weapon == 1 ? $"{game.Bullets} rounds" : "";
            Txt(wname, sw - 24 * s, sh - 84 * s, 18 * s, new Color(0.85f, 0.85f, 0.85f), TextAnchor.UpperRight);
            Txt(atxt, sw - 24 * s, sh - 62 * s, 26 * s, ammo == 0 && game.Weapon != 0 ? Color.red : white, TextAnchor.UpperRight);
            Txt("SCORE " + game.Score.ToString("N0"), sw - 24 * s, 44 * s, 20 * s, new Color(1f, 0.84f, 0.1f), TextAnchor.UpperRight);
            // keys
            float kx = sw - 150 * s;
            Box(kx, 16 * s, 44 * s, 18 * s, game.KeyY ? new Color(1f, 0.84f, 0f) : new Color(0.4f, 0.4f, 0.4f));
            Box(kx + 54 * s, 16 * s, 44 * s, 18 * s, game.KeyR ? new Color(0.86f, 0.08f, 0.24f) : new Color(0.4f, 0.4f, 0.4f));
            Txt("KEYS", kx - 14 * s, 14 * s, 18 * s, new Color(0.85f, 0.85f, 0.85f), TextAnchor.UpperRight);
            // objective, level, message
            Txt("> " + game.Objective(), 18 * s, 14 * s, 18 * s, new Color(0.9f, 0.9f, 0.9f));
            Txt($"{PlayerName}  -  LEVEL {game.Level + 1}/{Game.LevelCount}: {game.W.Name}  [{Game.DiffNames[Game.Diff]}]", 18 * s, 40 * s, 18 * s, new Color(0.65f, 0.65f, 0.65f));
            Txt($"Guards down {game.Kills}/{game.TotalEnemies}", 18 * s, 64 * s, 18 * s, new Color(0.55f, 0.55f, 0.55f));
            if (game.MsgT > 0) Txt(game.Msg, cx, sh * 0.72f, 26 * s, new Color(1f, 0.84f, 0.1f), TextAnchor.UpperCenter);
            if (game.BossBar(out var bn, out var bf))
            {
                float bw2 = 520 * s, bx2 = cx - bw2 / 2, by2 = 100 * s;
                Box(bx2 - 3, by2 - 3, bw2 + 6, 22 * s + 6, Color.black);
                Box(bx2, by2, bw2 * bf, 22 * s, new Color(0.7f, 0.1f, 0.1f));
                Txt(bn, cx, by2 - 26 * s, 20 * s, white, TextAnchor.UpperCenter);
            }
            if (showMap) DrawMap(18 * s, 94 * s, 6 * s);
        }

        void DrawMap(float ox, float oy, float t)
        {
            var w = game.W;
            for (int y = 0; y < World.H; y++)
                for (int x = 0; x < World.W; x++)
                {
                    char c = w.Map[x, y];
                    Color col = c == '.' ? new Color(0.4f, 0.4f, 0.4f) : c == '#' ? Color.black : c == 'E' ? Color.green
                              : c == 'Y' ? new Color(1f, 0.84f, 0f) : c == 'R' ? new Color(0.86f, 0.08f, 0.24f) : new Color(0.27f, 0.51f, 0.71f);
                    Box(ox + x * t, oy + y * t, t, t, col);
                }
            foreach (var e in game.Enemies) if (!e.Dead) Box(ox + e.X * t - 2, oy + e.Y * t - 2, 4, 4, new Color(1f, 0.27f, 0f));
            Box(ox + game.PX * t - 3, oy + game.PY * t - 3, 6, 6, Color.cyan);
            Box(ox + (game.PX + Mathf.Cos(game.Ang) * 1.5f) * t - 1, oy + (game.PY + Mathf.Sin(game.Ang) * 1.5f) * t - 1, 3, 3, Color.cyan);
        }

        // ------------------------------------------------------------------ screenshot mode:  -shots <folder>
        bool closeUp = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-closeup") >= 0;
        IEnumerator Shots(string dir)
        {
            Directory.CreateDirectory(dir);
            yield return null; yield return null;
            game.Reset(); game.St = GState.Playing;
            game.HasPistol = true; game.HasShotgun = true; game.Weapon = 1; game.Bullets = 24; game.Shells = 6;
            yield return Snap(dir, "corridor", 9.5f, 5.5f, 0f, -1);
            for (int lvl = 2; lvl <= 12; lvl++)
            {
                game.NextLevel();
                game.HasPistol = true; game.HasShotgun = true; game.Weapon = lvl % 3 == 0 ? 2 : 1;
                yield return Snap(dir, "level" + lvl, 0, 0, 0, 0);
            }
            Application.Quit();
        }

        IEnumerator Snap(string dir, string name, float x, float y, float ang, int boss)
        {
            yield return null; yield return null;
            if (boss >= 0)
            {
                Enemy b = null; int i = 0;
                foreach (var e in game.Enemies) if (e.IsBoss) { if (i++ == boss) b = e; }
                float dist = closeUp ? 1.5f : 4.6f; float dmin = closeUp ? 1.0f : 2.5f;
                for (int a = 0; a < 360 && b != null; a += 15)
                    for (float d = dist; d >= dmin; d -= 0.3f)
                    {
                        float px = b.X - Mathf.Cos(a * Mathf.Deg2Rad) * d, py = b.Y - Mathf.Sin(a * Mathf.Deg2Rad) * d;
                        if (game.W.Walkable(px, py, 0.3f) && game.W.HasLOS(px, py, b.X, b.Y))
                        { game.PX = px; game.PY = py; game.Ang = Mathf.Atan2(b.Y - py, b.X - px); b.State = 1; b.Facing = Mathf.Atan2(py - b.Y, px - b.X); goto placed; }
                    }
            placed:;
            }
            else { game.PX = x; game.PY = y; game.Ang = ang; }
            pitch = 0;
            for (int w = 0; w < 45; w++) yield return null;
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
            yield return null; yield return null;
        }
    }
}
