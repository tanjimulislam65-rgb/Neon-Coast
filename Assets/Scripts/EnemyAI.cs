using UnityEngine;
using System.Collections.Generic;

namespace NeonCoast
{
    /// <summary>
    /// Enemy on foot: Thug, Guard or Police. Chases the player when close,
    /// shoots with inaccuracy, falls over and fades on death, drops cash.
    /// Enemies are spawned by MissionManager and WantedSystem, never by hand.
    /// </summary>
    public class EnemyAI : MonoBehaviour
    {
        public enum EnemyType { Thug, Guard, Police }

        public static List<EnemyAI> All = new List<EnemyAI>();

        public EnemyType Type;
        public float Health = 60f;
        public bool IsDead = false;

        float speed = 3.5f;
        float shootRange = 26f;
        float chaseRange = 45f;
        float damagePerShot = 6f;
        float fireInterval = 1.3f;
        float fireTimer = 0f;
        float hitChance = 0.3f;
        float deadTimer = 0f;
        GameObject body;
        GameObject flash;

        public static EnemyAI Spawn(EnemyType type, Vector3 pos)
        {
            GameObject go = new GameObject("Enemy_" + type);
            go.transform.position = pos;
            EnemyAI e = go.AddComponent<EnemyAI>();
            e.Type = type;
            e.Build(type);
            All.Add(e);
            return e;
        }

        void Build(EnemyType type)
        {
            switch (type)
            {
                case EnemyType.Thug:
                    Health = 50f; speed = 3.5f; damagePerShot = 5f;
                    fireInterval = 1.6f; hitChance = 0.22f;
                    break;
                case EnemyType.Guard:
                    Health = 80f; speed = 4f; damagePerShot = 8f;
                    fireInterval = 1.2f; hitChance = 0.3f;
                    break;
                case EnemyType.Police:
                    Health = 100f; speed = 4.6f; damagePerShot = 9f;
                    fireInterval = 1.1f; hitChance = 0.32f;
                    chaseRange = 70f;
                    break;
            }

            CharacterController cc = gameObject.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.4f;
            cc.center = new Vector3(0f, 0.9f, 0f);

            // Visual parts have no colliders: the CharacterController on the
            // root is the hit target for the shooting raycast.
            body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(transform);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.transform.localScale = new Vector3(0.85f, 1f, 0.85f);
            Object.Destroy(body.GetComponent<Collider>());
            Material m = new Material(Shader.Find("Standard"));
            if (type == EnemyType.Police) m.color = new Color(0.1f, 0.15f, 0.45f);       // navy
            else if (type == EnemyType.Guard) m.color = new Color(0.25f, 0.25f, 0.25f);  // dark grey
            else m.color = new Color(0.55f, 0.3f, 0.15f);                                // brown jacket
            body.GetComponent<Renderer>().material = m;

            GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head";
            head.transform.SetParent(transform);
            head.transform.localPosition = new Vector3(0f, 1.85f, 0f);
            head.transform.localScale = new Vector3(0.55f, 0.55f, 0.55f);
            Object.Destroy(head.GetComponent<Collider>());
            Material skin = new Material(Shader.Find("Standard"));
            skin.color = new Color(0.8f, 0.62f, 0.48f);
            head.GetComponent<Renderer>().material = skin;

            GameObject gun = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gun.name = "Gun";
            gun.transform.SetParent(transform);
            gun.transform.localPosition = new Vector3(0.3f, 1.1f, 0.35f);
            gun.transform.localScale = new Vector3(0.08f, 0.12f, 0.45f);
            Object.Destroy(gun.GetComponent<Collider>());
            Material dark = new Material(Shader.Find("Standard"));
            dark.color = new Color(0.12f, 0.12f, 0.14f);
            gun.GetComponent<Renderer>().material = dark;

            flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flash.name = "Flash";
            flash.transform.SetParent(transform);
            flash.transform.localPosition = new Vector3(0.3f, 1.1f, 0.7f);
            flash.transform.localScale = new Vector3(0.22f, 0.22f, 0.22f);
            Material fm = new Material(Shader.Find("Standard"));
            fm.color = new Color(1f, 0.85f, 0.3f);
            fm.EnableKeyword("_EMISSION");
            fm.SetColor("_EmissionColor", new Color(1f, 0.85f, 0.3f) * 2f);
            flash.GetComponent<Renderer>().material = fm;
            Object.Destroy(flash.GetComponent<Collider>());
            flash.SetActive(false);
        }

        void Update()
        {
            if (IsDead)
            {
                deadTimer += Time.deltaTime;
                if (deadTimer > 3f)
                {
                    // Sink away, then remove.
                    transform.position += Vector3.down * Time.deltaTime * 0.5f;
                    if (deadTimer > 5f) Destroy(gameObject);
                }
                return;
            }

            GameManager gm = GameManager.Instance;
            if (gm == null || gm.Player == null) return;
            Vector3 playerPos = gm.Player.transform.position;
            float dist = Vector3.Distance(transform.position, playerPos);

            if (dist > chaseRange)
            {
                // Idle: face the street, don't wander off.
                return;
            }

            // Chase.
            Vector3 to = playerPos - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.Slerp(
                    transform.rotation, Quaternion.LookRotation(to.normalized), 6f * Time.deltaTime);
            }
            CharacterController cc = GetComponent<CharacterController>();
            if (dist > 8f)
            {
                cc.Move(transform.forward * speed * Time.deltaTime + Vector3.down * 0.5f * Time.deltaTime);
            }

            // Shoot.
            fireTimer -= Time.deltaTime;
            if (dist <= shootRange && fireTimer <= 0f)
            {
                fireTimer = fireInterval * (0.8f + Random.value * 0.4f);
                flash.SetActive(true);
                Invoke("HideFlash", 0.06f);
                if (Random.value < hitChance)
                {
                    if (gm.Player.InCar && gm.Player.CurrentCar != null)
                    {
                        gm.Player.CurrentCar.Damage(damagePerShot);
                        if (gm.Player.CurrentCar.Health <= 0f) gm.ExitCar();
                    }
                    else
                    {
                        gm.Player.TakeDamage(damagePerShot);
                    }
                }
            }
        }

        void HideFlash()
        {
            if (flash != null) flash.SetActive(false);
        }

        public void TakeDamage(float amount)
        {
            if (IsDead) return;
            Health -= amount;
            if (Health <= 0f)
            {
                Health = 0f;
                IsDead = true;
                // Fall over.
                transform.rotation = Quaternion.Euler(90f, transform.eulerAngles.y, 0f);
                CharacterController cc = GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                int cash = Type == EnemyType.Police ? 60 : (Type == EnemyType.Guard ? 100 : 80);
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.SpawnCashPickup(transform.position, cash);
                }
            }
        }

        void OnDestroy()
        {
            All.Remove(this);
        }
    }
}
