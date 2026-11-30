using UnityEngine;
using System.Collections.Generic;

namespace NeonCoast
{
    /// <summary>
    /// City life: 24 pooled pedestrians (walk / idle / flee) and 8 traffic
    /// cars looping the road grid. Both only live near the player — far
    /// pedestrians are teleported back to a sidewalk near the player instead
    /// of being simulated across the whole district.
    /// </summary>
    public class NPCManager : MonoBehaviour
    {
        public List<CarController> TrafficCars = new List<CarController>();

        class Ped
        {
            public GameObject go;
            public Vector3 target;
            public float speed;
            public int state; // 0 idle, 1 walk, 2 flee
            public float stateTimer;
        }

        List<Ped> peds = new List<Ped>();
        float[] roads = { -200f, -100f, 0f, 100f, 200f };
        Color[] pedColors = {
            new Color(0.9f, 0.85f, 0.7f),
            new Color(0.4f, 0.6f, 0.9f),
            new Color(0.85f, 0.5f, 0.5f),
            new Color(0.5f, 0.8f, 0.5f),
        };

        List<Vector3>[] trafficRoutes;
        int[] trafficWp;

        void Awake()
        {
            for (int i = 0; i < 24; i++)
            {
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                go.name = "Ped" + i;
                go.transform.localScale = new Vector3(0.75f, 1f, 0.75f);
                Material m = new Material(Shader.Find("Standard"));
                m.color = pedColors[i % pedColors.Length];
                go.GetComponent<Renderer>().material = m;
                Ped p = new Ped();
                p.go = go;
                p.speed = Random.Range(1.2f, 2.2f);
                p.state = 1;
                p.stateTimer = Random.Range(2f, 8f);
                p.target = RandomSidewalkPoint(Vector3.zero);
                go.transform.position = p.target;
                peds.Add(p);
            }

            // Traffic cars: 8 looping the grid on the main roads.
            Color[] trafficColors = {
                new Color(0.7f, 0.7f, 0.72f),
                new Color(0.2f, 0.25f, 0.35f),
                new Color(0.6f, 0.4f, 0.2f),
                new Color(0.85f, 0.85f, 0.8f),
            };
            for (int i = 0; i < 8; i++)
            {
                float road = roads[i % roads.Length];
                Vector3 pos = new Vector3(road, 0.2f, -240f + i * 60f);
                CarController car = CarController.CreateCar(pos, (i % 2 == 0) ? 0f : 180f,
                    trafficColors[i % trafficColors.Length], "Traffic" + i);
                car.IsTraffic = true;
                TrafficCars.Add(car);
                if (GameManager.Instance != null) GameManager.Instance.AllCars.Add(car);
            }

            // Each traffic car loops a rectangle around one city block.
            trafficRoutes = new List<Vector3>[TrafficCars.Count];
            trafficWp = new int[TrafficCars.Count];
            for (int i = 0; i < TrafficCars.Count; i++)
            {
                float x0 = roads[i % roads.Length];
                float x1 = roads[(i + 1) % roads.Length];
                float z0 = roads[(i + 2) % roads.Length];
                float z1 = roads[(i + 3) % roads.Length];
                trafficRoutes[i] = new List<Vector3>();
                trafficRoutes[i].Add(new Vector3(x0, 0.2f, z0));
                trafficRoutes[i].Add(new Vector3(x0, 0.2f, z1));
                trafficRoutes[i].Add(new Vector3(x1, 0.2f, z1));
                trafficRoutes[i].Add(new Vector3(x1, 0.2f, z0));
                trafficWp[i] = 0;
            }
        }

        Vector3 RandomSidewalkPoint(Vector3 near)
        {
            float road = roads[Random.Range(0, roads.Length)];
            float along = Random.Range(-280f, 280f);
            bool alongX = Random.value > 0.5f;
            Vector3 p;
            if (alongX) p = new Vector3(along, 0.9f, road + (Random.value > 0.5f ? 8f : -8f));
            else p = new Vector3(road + (Random.value > 0.5f ? 8f : -8f), 0.9f, along);
            // Bias toward the player when a reference point is given.
            if (near != Vector3.zero)
            {
                p.x = Mathf.Clamp(near.x + Random.Range(-70f, 70f), -290f, 290f);
                p.z = Mathf.Clamp(near.z + Random.Range(-70f, 70f), -290f, 290f);
            }
            p.x = Mathf.Clamp(p.x, -290f, 290f);
            p.z = Mathf.Clamp(p.z, -290f, 290f);
            return p;
        }

        public void OnCrime(Vector3 pos)
        {
            foreach (Ped p in peds)
            {
                if (Vector3.Distance(p.go.transform.position, pos) < 30f)
                {
                    p.state = 2;
                    p.stateTimer = 4f;
                    Vector3 away = p.go.transform.position - pos;
                    away.y = 0f;
                    p.target = p.go.transform.position + away.normalized * 40f;
                    p.target.x = Mathf.Clamp(p.target.x, -290f, 290f);
                    p.target.z = Mathf.Clamp(p.target.z, -290f, 290f);
                }
            }
        }

        public void RemoveTraffic(CarController car)
        {
            car.IsTraffic = false;
            TrafficCars.Remove(car);
        }

        void Update()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.Player == null) return;
            Vector3 playerPos = gm.Player.transform.position;

            foreach (Ped p in peds)
            {
                // Recycle far pedestrians near the player.
                if (Vector3.Distance(p.go.transform.position, playerPos) > 120f)
                {
                    p.go.transform.position = RandomSidewalkPoint(playerPos);
                    p.target = RandomSidewalkPoint(playerPos);
                    p.state = 1;
                }

                p.stateTimer -= Time.deltaTime;
                if (p.stateTimer <= 0f)
                {
                    if (p.state == 2)
                    {
                        p.state = 1;
                    }
                    else if (p.state == 1)
                    {
                        p.state = 0;
                        p.stateTimer = Random.Range(2f, 5f);
                    }
                    else
                    {
                        p.state = 1;
                        p.target = RandomSidewalkPoint(playerPos);
                        p.stateTimer = Random.Range(6f, 14f);
                    }
                }

                if (p.state == 0) continue; // idle
                float speed = p.state == 2 ? p.speed * 2.2f : p.speed;
                Vector3 to = p.target - p.go.transform.position;
                to.y = 0f;
                if (to.sqrMagnitude < 1f)
                {
                    p.target = RandomSidewalkPoint(playerPos);
                    continue;
                }
                p.go.transform.rotation = Quaternion.Slerp(
                    p.go.transform.rotation, Quaternion.LookRotation(to.normalized), 6f * Time.deltaTime);
                p.go.transform.position += p.go.transform.forward * speed * Time.deltaTime;
                p.go.transform.position = new Vector3(
                    p.go.transform.position.x, 0.9f, p.go.transform.position.z);
            }

            // Traffic: each car drives its rectangle loop, corner to corner.
            for (int i = 0; i < TrafficCars.Count; i++)
            {
                CarController car = TrafficCars[i];
                if (car == null || trafficRoutes == null || trafficRoutes[i] == null) continue;
                Vector3 target = trafficRoutes[i][trafficWp[i]];
                if (Vector3.Distance(car.transform.position, target) < 10f)
                {
                    trafficWp[i] = (trafficWp[i] + 1) % trafficRoutes[i].Count;
                    target = trafficRoutes[i][trafficWp[i]];
                }
                car.AutoDriveTo(target, 10f);
            }
        }
    }
}
