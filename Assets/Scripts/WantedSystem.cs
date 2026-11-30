using UnityEngine;
using System.Collections.Generic;

namespace NeonCoast
{
    /// <summary>
    /// Simplified Heat: 1-5 stars. Shooting, robbery and being seen committing
    /// crimes raise Heat; police spawn in waves near the player. Break line of
    /// sight for 12 seconds (no police within 40 m) to drop a star. Walking
    /// into the safehouse clears Heat. No face/camera/clothing simulation.
    /// </summary>
    public class WantedSystem : MonoBehaviour
    {
        public int Stars = 0;
        public float LoseTimer = 0f;
        public List<EnemyAI> ActivePolice = new List<EnemyAI>();

        float spawnTimer = 0f;
        float lastCrimeTime = -100f;
        float safehouseTimer = 0f;

        public void AddHeat(int amount)
        {
            if (Stars >= 5) return;
            Stars = Mathf.Min(5, Stars + amount);
            lastCrimeTime = Time.time;
            LoseTimer = 0f;
            if (GameManager.Instance != null && GameManager.Instance.Hud != null)
            {
                GameManager.Instance.Hud.SetStars(Stars);
            }
        }

        public void ClearHeat()
        {
            Stars = 0;
            LoseTimer = 0f;
            DespawnPolice();
            if (GameManager.Instance != null && GameManager.Instance.Hud != null)
            {
                GameManager.Instance.Hud.SetStars(0);
            }
        }

        void DespawnPolice()
        {
            foreach (EnemyAI p in ActivePolice)
            {
                if (p != null) Destroy(p.gameObject);
            }
            ActivePolice.Clear();
        }

        void Update()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.Player == null) return;

            // Clean up dead / destroyed police from the list.
            for (int i = ActivePolice.Count - 1; i >= 0; i--)
            {
                if (ActivePolice[i] == null || ActivePolice[i].IsDead)
                {
                    ActivePolice.RemoveAt(i);
                }
            }

            if (Stars <= 0) return;

            Vector3 playerPos = gm.Player.transform.position;

            // Spawn police waves: more stars = faster spawns, more police.
            int cap = Stars * 2;
            spawnTimer -= Time.deltaTime;
            if (ActivePolice.Count < cap && spawnTimer <= 0f)
            {
                spawnTimer = Mathf.Max(2.5f, 9f - Stars * 1.2f);
                Vector3 spawnPos = playerPos + new Vector3(
                    Random.Range(-45f, 45f), 0f, Random.Range(-45f, 45f));
                spawnPos.x = Mathf.Clamp(spawnPos.x, -290f, 290f);
                spawnPos.z = Mathf.Clamp(spawnPos.z, -290f, 290f);
                spawnPos.y = 0.2f;
                EnemyAI police = EnemyAI.Spawn(EnemyAI.EnemyType.Police, spawnPos);
                ActivePolice.Add(police);
            }

            // Lose Heat: no police within 40 m for 12 seconds.
            float nearest = float.MaxValue;
            foreach (EnemyAI p in ActivePolice)
            {
                if (p == null) continue;
                float d = Vector3.Distance(playerPos, p.transform.position);
                if (d < nearest) nearest = d;
            }
            if (nearest > 40f && Time.time - lastCrimeTime > 4f)
            {
                LoseTimer += Time.deltaTime;
                if (LoseTimer >= 12f)
                {
                    LoseTimer = 0f;
                    Stars--;
                    if (GameManager.Instance.Hud != null) GameManager.Instance.Hud.SetStars(Stars);
                    if (Stars == 0) DespawnPolice();
                }
            }
            else
            {
                LoseTimer = 0f;
            }

            // Safehouse clears Heat: 1 star every 3 seconds inside.
            if (Vector3.Distance(playerPos, CityBuilder.SafehousePos) < 14f)
            {
                safehouseTimer += Time.deltaTime;
                if (safehouseTimer >= 3f)
                {
                    safehouseTimer = 0f;
                    Stars = Mathf.Max(0, Stars - 1);
                    if (GameManager.Instance.Hud != null) GameManager.Instance.Hud.SetStars(Stars);
                    if (Stars == 0) DespawnPolice();
                }
            }
            else
            {
                safehouseTimer = 0f;
            }
        }
    }
}
