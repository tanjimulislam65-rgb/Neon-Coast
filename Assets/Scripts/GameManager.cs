using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

namespace NeonCoast
{
    /// <summary>
    /// Bootstrap + coordinator. Created automatically at start-up (empty scene),
    /// builds the city, camera, sun, player, cars and every system at runtime,
    /// following the same pattern as the flight-sim SimManager.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance;

        public PlayerController Player;
        public WantedSystem Wanted;
        public MissionManager Missions;
        public NPCManager NPCs;
        public RadioManager Radio;
        public HUD Hud;
        public PhoneUI Phone;
        public Shooting Shooting;

        public int Cash { get { return SaveSystem.Cash; } }
        public bool IsDriving { get { return Player != null && Player.InCar; } }
        public CarController CurrentCar { get { return Player != null ? Player.CurrentCar : null; } }

        public List<CarController> AllCars = new List<CarController>();

        struct Pickup
        {
            public GameObject go;
            public int amount;
        }
        List<Pickup> pickups = new List<Pickup>();

        static Text bootText;
        static string bootLog = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance != null) return;
            // On-screen boot log: if the game ever shows a black screen, this
            // yellow text says exactly how far startup got (no PC / logcat
            // needed to read it). It also captures any runtime error.
            GameObject canvasGo = new GameObject("BootCanvas");
            DontDestroyOnLoad(canvasGo);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            GameObject textGo = new GameObject("BootLog");
            textGo.transform.SetParent(canvasGo.transform);
            bootText = textGo.AddComponent<Text>();
            bootText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            bootText.fontSize = 22;
            bootText.color = Color.yellow;
            bootText.alignment = TextAnchor.UpperLeft;
            RectTransform rt = textGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(10f, -10f);
            rt.sizeDelta = new Vector2(1200f, 400f);
            Note("BOOT");
            Application.logMessageReceived += (condition, stackTrace, type) =>
            {
                if (type == LogType.Error || type == LogType.Exception)
                    Note("ERR: " + condition);
            };
            GameObject go = new GameObject("GameManager");
            DontDestroyOnLoad(go);
            go.AddComponent<GameManager>();
        }

        public static void Note(string line)
        {
            bootLog += line + "\n";
            if (bootText != null) bootText.text = bootLog;
        }

        void Awake()
        {
            Instance = this;
            SaveSystem.Load();
            Note("Save loaded");

            Application.targetFrameRate = 30;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Time.fixedDeltaTime = 0.02f;
            Time.maximumDeltaTime = 0.05f;

            // Camera FIRST: if anything below throws, the screen still shows
            // sky instead of black, and the boot log stays visible.
            GameObject camGo = new GameObject("MainCamera");
            camGo.tag = "MainCamera";
            UnityEngine.Camera cam = camGo.AddComponent<UnityEngine.Camera>();
            camGo.AddComponent<AudioListener>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.45f, 0.65f, 0.85f);
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 1200f;
            cam.fieldOfView = 62f;
            Note("Camera ready");

            // World.
            try { CityBuilder.Build(); Note("City built"); }
            catch (System.Exception e) { Note("CITY FAIL: " + e.Message); }

            // Sun + sky.
            GameObject sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(transform);
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.85f, 0.65f); // warm late-afternoon sun
            sun.intensity = 1.1f;
            sun.transform.rotation = Quaternion.Euler(45f, 30f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.65f, 0.8f);
            RenderSettings.ambientEquatorColor = new Color(0.5f, 0.45f, 0.4f);
            RenderSettings.ambientGroundColor = new Color(0.25f, 0.22f, 0.2f);
            Note("Sun ready");

            // Player.
            GameObject playerGo = new GameObject("Rio");
            playerGo.transform.position = CityBuilder.PlayerSpawn;
            Player = playerGo.AddComponent<PlayerController>();
            Shooting = playerGo.AddComponent<Shooting>();
            Note("Player ready");

            // Parked cars.
            Color[] carColors = {
                new Color(0.85f, 0.2f, 0.25f),
                new Color(0.15f, 0.5f, 0.9f),
                new Color(0.95f, 0.75f, 0.2f),
                new Color(0.25f, 0.75f, 0.35f),
                new Color(0.85f, 0.85f, 0.85f),
            };
            for (int i = 0; i < CityBuilder.CarSpawns.Length; i++)
            {
                CarController car = CarController.CreateCar(
                    CityBuilder.CarSpawns[i], i * 70f, carColors[i % carColors.Length], "ParkedCar" + i);
                AllCars.Add(car);
            }
            // Marina boat.
            CarController boat = CarController.CreateBoat(
                CityBuilder.MarinaPos, 90f, new Color(0.9f, 0.9f, 0.9f), "MarinaBoat");
            AllCars.Add(boat);

            // Systems.
            try
            {
                Wanted = gameObject.AddComponent<WantedSystem>();
                Missions = gameObject.AddComponent<MissionManager>();
                NPCs = gameObject.AddComponent<NPCManager>();
                Radio = gameObject.AddComponent<RadioManager>();
                Hud = gameObject.AddComponent<HUD>();
                Phone = gameObject.AddComponent<PhoneUI>();
                Note("Systems ready");
            }
            catch (System.Exception e) { Note("SYSTEMS FAIL: " + e.Message); }

            if (Hud != null) Hud.SetCash(SaveSystem.Cash);
            if (Hud != null && Missions != null) Hud.SetObjective(Missions.CurrentTitle, Missions.CurrentObjective);
            Note("READY");
        }

        void Update()
        {
            // Cash pickup collection (visuals only, no colliders).
            if (Player == null) return;
            for (int i = pickups.Count - 1; i >= 0; i--)
            {
                Pickup p = pickups[i];
                if (p.go == null) { pickups.RemoveAt(i); continue; }
                p.go.transform.Rotate(0f, 120f * Time.deltaTime, 0f);
                p.go.transform.position += Vector3.up * Mathf.Sin(Time.time * 3f) * 0.15f * Time.deltaTime;
                if (Vector3.Distance(Player.transform.position, p.go.transform.position) < 2.2f)
                {
                    AddCash(p.amount);
                    Hud.ShowMessage("+$" + p.amount);
                    Destroy(p.go);
                    pickups.RemoveAt(i);
                }
            }
        }

        public void AddCash(int amount)
        {
            SaveSystem.Cash += amount;
            SaveSystem.TotalEarned += amount;
            if (Hud != null) Hud.SetCash(SaveSystem.Cash);
        }

        public void SpendCash(int amount)
        {
            SaveSystem.Cash = Mathf.Max(0, SaveSystem.Cash - amount);
            if (Hud != null) Hud.SetCash(SaveSystem.Cash);
        }

        public void SpawnCashPickup(Vector3 pos, int amount)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "CashPickup";
            go.transform.position = pos + Vector3.up * 0.6f;
            go.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
            Material m = new Material(Shader.Find("Standard"));
            m.color = new Color(0.2f, 0.9f, 0.3f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", new Color(0.2f, 0.9f, 0.3f) * 1.5f);
            go.GetComponent<Renderer>().material = m;
            Object.Destroy(go.GetComponent<Collider>());
            Pickup p = new Pickup();
            p.go = go;
            p.amount = amount;
            pickups.Add(p);
        }

        public CarController NearestCar(Vector3 pos, float maxDist)
        {
            CarController best = null;
            float bestD = maxDist;
            foreach (CarController car in AllCars)
            {
                if (car == null || car.Occupied) continue;
                float d = Vector3.Distance(pos, car.transform.position);
                if (d < bestD) { bestD = d; best = car; }
            }
            return best;
        }

        public void EnterCar(CarController car)
        {
            if (Player == null || car == null) return;
            if (car.IsTraffic && NPCs != null) NPCs.RemoveTraffic(car);
            Player.EnterCar(car);
            if (Hud != null) Hud.SetDriving(true);
            if (Radio != null) Radio.SetPlaying(true);
        }

        public void ExitCar()
        {
            if (Player == null) return;
            Player.ExitCar();
            if (Hud != null) Hud.SetDriving(false);
        }

        public void OnPlayerDied()
        {
            // Respawn at the safehouse, keep the story going.
            if (Player != null)
            {
                Player.RespawnAt(CityBuilder.SafehousePos + new Vector3(0f, 0.2f, 12f));
            }
            if (Wanted != null) Wanted.ClearHeat();
            if (Hud != null) Hud.ShowMessage("You woke up at the safehouse.");
            SaveSystem.Save();
        }

        void OnApplicationPause(bool paused) { if (paused) SaveSystem.Save(); }
        void OnApplicationQuit() { SaveSystem.Save(); }
    }
}
