using UnityEngine;
using System.Collections.Generic;

namespace NeonCoast
{
    /// <summary>
    /// 8 hand-authored missions, one short arc: Rio is just out, owes the
    /// fixer Sal, and the jobs escalate. Mara texts the briefings.
    /// Progress is saved in PlayerPrefs; after the finale the city stays
    /// open with repeatable side jobs.
    /// </summary>
    public class MissionManager : MonoBehaviour
    {
        public enum MissionKind { GoTo, Eliminate, Hold, Getaway, Deliver, BoatEscape, Finale }

        public class MissionDef
        {
            public string title;
            public string objective;
            public MissionKind kind;
            public Vector3 targetA;
            public Vector3 targetB;
            public int reward;
            public float timeLimit;
            public EnemyAI.EnemyType enemyType;
            public int enemyCount;
        }

        public int CurrentIndex { get { return SaveSystem.CurrentMission; } }
        public int MissionsDone { get { return SaveSystem.MissionsCompleted; } }
        public bool FreeRoam = false;
        public string CurrentTitle = "";
        public string CurrentObjective = "";
        public Vector3 CurrentTarget;
        public bool HasTarget = false;
        public float MissionTimer = 0f;

        MissionDef[] defs;
        bool active = false;
        int stage = 0;
        float holdProgress = 0f;
        bool alarmTripped = false;
        float getawayElapsed = 0f;
        float sideJobDelay = 0f;
        List<EnemyAI> spawned = new List<EnemyAI>();
        GameObject beacon;
        GameObject beaconBall;

        void Awake()
        {
            Vector3[] s = CityBuilder.MissionSpots;
            Vector3 garage = new Vector3(108f, 0f, -60f); // Sal's garage
            defs = new MissionDef[]
            {
                new MissionDef { title = "1. First Pickup", kind = MissionKind.GoTo,
                    objective = "Mara: Grab the package at the north lot. Don't get seen.",
                    targetA = s[0], reward = 500 },
                new MissionDef { title = "2. Hold the Line", kind = MissionKind.Eliminate,
                    objective = "Sal: Rival crew at the plaza. Clear them out.",
                    targetA = s[1], reward = 800,
                    enemyType = EnemyAI.EnemyType.Thug, enemyCount = 3 },
                new MissionDef { title = "3. Corner Store", kind = MissionKind.Hold,
                    objective = "Hold the store for 6 seconds. The alarm will bring heat.",
                    targetA = s[2], reward = 1200 },
                new MissionDef { title = "4. Hot Wheels", kind = MissionKind.Getaway,
                    objective = "Heat is on! Reach the east docks in 90 seconds.",
                    targetA = s[3], reward = 1500, timeLimit = 90f },
                new MissionDef { title = "5. Cab Call", kind = MissionKind.Deliver,
                    objective = "Pick up the fare downtown, then drop them at the west end.",
                    targetA = s[4], targetB = s[5], reward = 700 },
                new MissionDef { title = "6. Bank Run", kind = MissionKind.Deliver,
                    objective = "Collect the bag at the bank, then bring it to Sal's garage.",
                    targetA = s[6], targetB = garage, reward = 2000,
                    enemyType = EnemyAI.EnemyType.Guard, enemyCount = 2 },
                new MissionDef { title = "7. Marina Run", kind = MissionKind.BoatEscape,
                    objective = "Get to the marina and reach the boat. Lose the tail.",
                    targetA = s[7], reward = 1800 },
                new MissionDef { title = "8. The Last Score", kind = MissionKind.Finale,
                    objective = "Sal's rivals came for the money. Finish them, then get home.",
                    targetA = s[1], reward = 5000,
                    enemyType = EnemyAI.EnemyType.Guard, enemyCount = 4 },
            };

            // Beacon: tall glowing pillar + bobbing ball at the target.
            beacon = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beacon.name = "MissionBeacon";
            beacon.transform.localScale = new Vector3(2f, 40f, 2f);
            Material bm = new Material(Shader.Find("Standard"));
            bm.color = new Color(1f, 0.8f, 0.1f);
            bm.EnableKeyword("_EMISSION");
            bm.SetColor("_EmissionColor", new Color(1f, 0.8f, 0.1f) * 1.6f);
            beacon.GetComponent<Renderer>().material = bm;
            Object.Destroy(beacon.GetComponent<Collider>());

            beaconBall = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            beaconBall.name = "MissionBall";
            beaconBall.transform.localScale = new Vector3(1.6f, 1.6f, 1.6f);
            beaconBall.GetComponent<Renderer>().material = bm;
            Object.Destroy(beaconBall.GetComponent<Collider>());

            if (SaveSystem.CurrentMission >= defs.Length)
            {
                FreeRoam = true;
                CurrentTitle = "Free Roam";
                CurrentObjective = "All jobs done. The coast is yours — side jobs keep coming.";
            }
            else
            {
                StartMission(SaveSystem.CurrentMission);
            }
        }

        void StartMission(int index)
        {
            MissionDef d = defs[index];
            active = true;
            stage = 0;
            holdProgress = 0f;
            alarmTripped = false;
            getawayElapsed = 0f;
            MissionTimer = d.timeLimit;
            CurrentTitle = d.title;
            CurrentObjective = d.objective;
            CurrentTarget = d.targetA;
            HasTarget = true;
            ClearSpawned();

            if (d.kind == MissionKind.Eliminate || d.kind == MissionKind.Finale)
            {
                SpawnEnemies(d.targetA, d.enemyType, d.enemyCount);
            }
            if (d.kind == MissionKind.Deliver && index == 5)
            {
                SpawnEnemies(d.targetA, d.enemyType, d.enemyCount);
            }
            if (d.kind == MissionKind.Getaway)
            {
                if (GameManager.Instance.Wanted != null) GameManager.Instance.Wanted.AddHeat(3);
            }
            if (d.kind == MissionKind.BoatEscape)
            {
                if (GameManager.Instance.Wanted != null) GameManager.Instance.Wanted.AddHeat(2);
            }
            if (d.kind == MissionKind.Finale)
            {
                SpawnEnemies(d.targetA, EnemyAI.EnemyType.Police, 2);
            }
            UpdateHud();
        }

        void SpawnEnemies(Vector3 centre, EnemyAI.EnemyType type, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 pos = centre + new Vector3(Random.Range(-8f, 8f), 0.2f, Random.Range(-8f, 8f));
                spawned.Add(EnemyAI.Spawn(type, pos));
            }
        }

        void ClearSpawned()
        {
            foreach (EnemyAI e in spawned)
            {
                if (e != null && !e.IsDead) Destroy(e.gameObject);
            }
            spawned.Clear();
        }

        void Update()
        {
            if (FreeRoam)
            {
                UpdateBeacon();
                if (!sideJobActive)
                {
                    sideJobDelay += Time.deltaTime;
                    if (sideJobDelay > 8f)
                    {
                        sideJobDelay = 0f;
                        StartSideJob();
                    }
                }
                return;
            }
            if (!active) return;

            GameManager gm = GameManager.Instance;
            if (gm == null || gm.Player == null) return;
            Vector3 playerPos = gm.Player.transform.position;
            MissionDef d = defs[SaveSystem.CurrentMission];

            UpdateBeacon();

            switch (d.kind)
            {
                case MissionKind.GoTo:
                    if (Vector3.Distance(playerPos, d.targetA) < 6f) CompleteCurrent();
                    break;

                case MissionKind.Eliminate:
                    if (AllSpawnedDead()) CompleteCurrent();
                    break;

                case MissionKind.Hold:
                    if (Vector3.Distance(playerPos, d.targetA) < 7f)
                    {
                        holdProgress += Time.deltaTime;
                        if (!alarmTripped && holdProgress >= 3f)
                        {
                            alarmTripped = true;
                            if (gm.Wanted != null) gm.Wanted.AddHeat(2);
                            if (gm.Hud != null) gm.Hud.ShowMessage("Alarm! Police are coming.");
                        }
                        if (holdProgress >= 6f) CompleteCurrent();
                        else CurrentObjective = "Hold the store... " + Mathf.CeilToInt(6f - holdProgress) + "s";
                    }
                    else
                    {
                        holdProgress = Mathf.Max(0f, holdProgress - Time.deltaTime * 2f);
                        CurrentObjective = d.objective;
                    }
                    UpdateHud();
                    break;

                case MissionKind.Getaway:
                    MissionTimer -= Time.deltaTime;
                    getawayElapsed += Time.deltaTime;
                    CurrentObjective = "Reach the east docks! " + Mathf.CeilToInt(MissionTimer) + "s left";
                    UpdateHud();
                    if (Vector3.Distance(playerPos, d.targetA) < 8f)
                    {
                        if (SaveSystem.BestGetawayTime <= 0f || getawayElapsed < SaveSystem.BestGetawayTime)
                        {
                            SaveSystem.BestGetawayTime = getawayElapsed;
                        }
                        CompleteCurrent();
                    }
                    else if (MissionTimer <= 0f)
                    {
                        if (gm.Hud != null) gm.Hud.ShowMessage("Too slow — try again.");
                        StartMission(SaveSystem.CurrentMission);
                    }
                    break;

                case MissionKind.Deliver:
                    Vector3 target = stage == 0 ? d.targetA : d.targetB;
                    CurrentTarget = target;
                    if (Vector3.Distance(playerPos, target) < 6f)
                    {
                        if (stage == 0)
                        {
                            stage = 1;
                            CurrentObjective = "Got it. Now take it to the drop-off.";
                            UpdateHud();
                        }
                        else CompleteCurrent();
                    }
                    break;

                case MissionKind.BoatEscape:
                    if (stage == 0)
                    {
                        CurrentTarget = d.targetA;
                        if (Vector3.Distance(playerPos, d.targetA) < 8f)
                        {
                            stage = 1;
                            CurrentObjective = "Now get to the boat!";
                            UpdateHud();
                        }
                    }
                    else
                    {
                        CarController boat = FindBoat();
                        if (boat != null)
                        {
                            CurrentTarget = boat.transform.position;
                            if (Vector3.Distance(playerPos, boat.transform.position) < 5f) CompleteCurrent();
                        }
                    }
                    break;

                case MissionKind.Finale:
                    if (stage == 0)
                    {
                        CurrentTarget = d.targetA;
                        if (AllSpawnedDead())
                        {
                            stage = 1;
                            CurrentTarget = CityBuilder.SafehousePos;
                            CurrentObjective = "Done. Get back to the safehouse!";
                            UpdateHud();
                        }
                    }
                    else
                    {
                        if (Vector3.Distance(playerPos, CityBuilder.SafehousePos) < 10f) CompleteCurrent();
                    }
                    break;
            }
        }

        CarController FindBoat()
        {
            if (GameManager.Instance == null) return null;
            foreach (CarController c in GameManager.Instance.AllCars)
            {
                if (c != null && c.IsBoat) return c;
            }
            return null;
        }

        bool AllSpawnedDead()
        {
            foreach (EnemyAI e in spawned)
            {
                if (e != null && !e.IsDead) return false;
            }
            return spawned.Count > 0;
        }

        void CompleteCurrent()
        {
            MissionDef d = defs[SaveSystem.CurrentMission];
            active = false;
            HasTarget = false;
            ClearSpawned();
            GameManager.Instance.AddCash(d.reward);
            SaveSystem.MissionsCompleted++;
            SaveSystem.CurrentMission++;
            SaveSystem.Save();
            if (GameManager.Instance.Hud != null)
            {
                GameManager.Instance.Hud.ShowMessage("Job done! +$" + d.reward);
            }
            if (SaveSystem.CurrentMission >= defs.Length)
            {
                FreeRoam = true;
                CurrentTitle = "Free Roam";
                CurrentObjective = "All jobs done. The coast is yours — side jobs keep coming.";
                UpdateHud();
            }
            else
            {
                StartMission(SaveSystem.CurrentMission);
            }
        }

        void StartSideJob()
        {
            // Repeatable delivery: reach a random spot across town, $300.
            Vector3 b = CityBuilder.MissionSpots[Random.Range(0, CityBuilder.MissionSpots.Length)];
            CurrentTitle = "Side Job: Delivery";
            CurrentObjective = "Drop a package across town. $300 on delivery.";
            CurrentTarget = b;
            HasTarget = true;
            sideJobTarget = b;
            sideJobActive = true;
            UpdateHud();
        }

        Vector3 sideJobTarget;
        bool sideJobActive = false;

        void UpdateBeacon()
        {
            if (beacon == null) return;
            if (!HasTarget)
            {
                beacon.SetActive(false);
                beaconBall.SetActive(false);
                return;
            }
            beacon.SetActive(true);
            beaconBall.SetActive(true);
            beacon.transform.position = CurrentTarget + Vector3.up * 20f;
            beaconBall.transform.position = CurrentTarget + Vector3.up * (3f + Mathf.Sin(Time.time * 2f) * 0.5f);

            // Side-job completion check lives here so Update() stays readable.
            if (sideJobActive && GameManager.Instance != null && GameManager.Instance.Player != null)
            {
                if (Vector3.Distance(GameManager.Instance.Player.transform.position, sideJobTarget) < 6f)
                {
                    sideJobActive = false;
                    active = false;
                    HasTarget = false;
                    GameManager.Instance.AddCash(300);
                    SaveSystem.TotalEarned += 300;
                    SaveSystem.Save();
                    if (GameManager.Instance.Hud != null)
                    {
                        GameManager.Instance.Hud.ShowMessage("Side job done! +$300");
                    }
                }
            }
        }

        void UpdateHud()
        {
            if (GameManager.Instance != null && GameManager.Instance.Hud != null)
            {
                GameManager.Instance.Hud.SetObjective(CurrentTitle, CurrentObjective);
            }
        }
    }
}
