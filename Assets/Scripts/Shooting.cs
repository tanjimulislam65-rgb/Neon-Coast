using UnityEngine;

namespace NeonCoast
{
    /// <summary>
    /// On-foot shooting for Rio. Two weapons (pistol + SMG), raycast from the
    /// camera centre, auto-aim assist to the nearest enemy inside a cone,
    /// muzzle flash, ammo + reload, and a shot sound made in code.
    /// </summary>
    public class Shooting : MonoBehaviour
    {
        public enum Weapon { Pistol, SMG }

        public Weapon CurrentWeapon = Weapon.Pistol;
        public int Ammo = 12;
        public int ReserveAmmo = 60;
        public float FireCooldown = 0f;

        GameObject muzzleFlash;
        AudioSource shotSource;
        float flashTimer = 0f;
        float heatCooldown = 0f;

        void Awake()
        {
            muzzleFlash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            muzzleFlash.name = "MuzzleFlash";
            muzzleFlash.transform.SetParent(transform);
            muzzleFlash.transform.localPosition = new Vector3(0.35f, 1.1f, 0.7f);
            muzzleFlash.transform.localScale = new Vector3(0.25f, 0.25f, 0.25f);
            Material m = new Material(Shader.Find("Standard"));
            m.color = new Color(1f, 0.85f, 0.3f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", new Color(1f, 0.85f, 0.3f) * 2f);
            muzzleFlash.GetComponent<Renderer>().material = m;
            Object.Destroy(muzzleFlash.GetComponent<Collider>());
            muzzleFlash.SetActive(false);

            shotSource = gameObject.AddComponent<AudioSource>();
            shotSource.playOnAwake = false;
            shotSource.clip = MakeShotClip();
        }

        AudioClip MakeShotClip()
        {
            int rate = 22050;
            int len = rate / 12;
            AudioClip clip = AudioClip.Create("Shot", len, 1, rate, false);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                data[i] = (1f - t) * 0.5f * Mathf.Sin(2f * Mathf.PI * 180f * (float)i / rate)
                        + (1f - t) * 0.3f * (Mathf.PerlinNoise(i * 0.3f, 0f) - 0.5f);
            }
            clip.SetData(data, 0);
            return clip;
        }

        public int MagSize()
        {
            return CurrentWeapon == Weapon.Pistol ? 12 : 30;
        }

        public string WeaponName()
        {
            return CurrentWeapon == Weapon.Pistol ? "Pistol" : "SMG";
        }

        void Update()
        {
            FireCooldown -= Time.deltaTime;
            heatCooldown -= Time.deltaTime;
            if (flashTimer > 0f)
            {
                flashTimer -= Time.deltaTime;
                if (flashTimer <= 0f) muzzleFlash.SetActive(false);
            }

            PlayerController player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            HUD hud = GameManager.Instance != null ? GameManager.Instance.Hud : null;
            if (player == null || hud == null || player.InCar) return;
            if (GameManager.Instance.Phone != null && GameManager.Instance.Phone.IsOpen) return;

            if (hud.FireHeld && FireCooldown <= 0f)
            {
                Fire();
            }
            if (hud.ConsumeReload())
            {
                Reload();
            }
            if (hud.ConsumeWeapon())
            {
                SwitchWeapon();
            }
            hud.SetAmmo(Ammo, ReserveAmmo, WeaponName());
        }

        public void Fire()
        {
            if (Ammo <= 0)
            {
                Reload();
                return;
            }
            FireCooldown = CurrentWeapon == Weapon.Pistol ? 0.28f : 0.11f;
            Ammo--;
            muzzleFlash.SetActive(true);
            flashTimer = 0.06f;
            if (shotSource != null) shotSource.Play();

            UnityEngine.Camera cam = UnityEngine.Camera.main;
            if (cam == null) return;
            Vector3 origin = cam.transform.position;
            Vector3 dir = cam.transform.forward;

            // Auto-aim assist: snap to the nearest living enemy inside a cone.
            EnemyAI best = null;
            float bestAngle = 16f;
            foreach (EnemyAI e in EnemyAI.All)
            {
                if (e == null || e.IsDead) continue;
                Vector3 to = e.transform.position + Vector3.up * 1.2f - origin;
                float dist = to.magnitude;
                if (dist > 70f) continue;
                float angle = Vector3.Angle(dir, to.normalized);
                if (angle < bestAngle)
                {
                    bestAngle = angle;
                    best = e;
                }
            }
            if (best != null)
            {
                dir = (best.transform.position + Vector3.up * 1.2f - origin).normalized;
            }

            // Raycast from the camera. The ray passes through Rio's own
            // CharacterController, so re-cast just past it if that is the hit.
            Vector3 rayOrigin = origin;
            for (int attempt = 0; attempt < 3; attempt++)
            {
                RaycastHit hit;
                if (!Physics.Raycast(rayOrigin, dir, out hit, 80f)) break;
                EnemyAI enemy = hit.collider.GetComponentInParent<EnemyAI>();
                if (enemy != null)
                {
                    enemy.TakeDamage(CurrentWeapon == Weapon.Pistol ? 34f : 22f);
                    break;
                }
                if (hit.collider.gameObject == gameObject)
                {
                    rayOrigin = hit.point + dir * 0.1f;
                    continue;
                }
                break; // hit a wall, building or bystander: the shot stops
            }

            // Firing in public draws attention, at most once every 2 seconds.
            if (heatCooldown <= 0f)
            {
                heatCooldown = 2f;
                if (GameManager.Instance.Wanted != null) GameManager.Instance.Wanted.AddHeat(1);
                if (GameManager.Instance.NPCs != null) GameManager.Instance.NPCs.OnCrime(transform.position);
            }
        }

        public void Reload()
        {
            if (Ammo >= MagSize() || ReserveAmmo <= 0) return;
            int need = MagSize() - Ammo;
            int take = Mathf.Min(need, ReserveAmmo);
            Ammo += take;
            ReserveAmmo -= take;
        }

        public void SwitchWeapon()
        {
            CurrentWeapon = CurrentWeapon == Weapon.Pistol ? Weapon.SMG : Weapon.Pistol;
            Ammo = 0;
            Reload();
            if (GameManager.Instance.Hud != null)
            {
                GameManager.Instance.Hud.ShowMessage(WeaponName() + " equipped");
            }
        }

        public void AddReserveAmmo(int amount)
        {
            ReserveAmmo += amount;
        }
    }
}
