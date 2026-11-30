using UnityEngine;

namespace NeonCoast
{
    /// <summary>
    /// Arcade car built from primitives. No wheel physics, no Rigidbody:
    /// transform movement with a speed model, a forward sphere-cast so it
    /// stops at buildings instead of driving through them, and a smoke
    /// signal when badly damaged. Also used for traffic cars and the boat.
    /// </summary>
    public class CarController : MonoBehaviour
    {
        public bool Occupied = false;
        public bool IsTraffic = false;
        public bool IsBoat = false;
        public float Speed = 0f;
        public float Health = 100f;
        public float MaxSpeed = 28f;

        public Vector2 DriveInput; // x = steer (-1..1), y = throttle (-1..1)

        GameObject[] wheels;
        GameObject smoke;
        AudioSource hornSource;
        float hornCooldown = 0f;
        Vector3 autoTarget;
        bool hasAutoTarget = false;

        public static CarController CreateCar(Vector3 pos, float heading, Color bodyColor, string carName)
        {
            GameObject go = new GameObject(carName);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, heading, 0f);
            CarController car = go.AddComponent<CarController>();
            car.BuildBody(bodyColor, false);
            return car;
        }

        public static CarController CreateBoat(Vector3 pos, float heading, Color bodyColor, string boatName)
        {
            GameObject go = new GameObject(boatName);
            go.transform.position = new Vector3(pos.x, 0.4f, pos.z);
            go.transform.rotation = Quaternion.Euler(0f, heading, 0f);
            CarController boat = go.AddComponent<CarController>();
            boat.IsBoat = true;
            boat.MaxSpeed = 18f;
            boat.BuildBody(bodyColor, true);
            return boat;
        }

        void BuildBody(Color bodyColor, bool boat)
        {
            Material bodyMat = new Material(Shader.Find("Standard"));
            bodyMat.color = bodyColor;
            Material glassMat = new Material(Shader.Find("Standard"));
            glassMat.color = new Color(0.15f, 0.2f, 0.28f);
            Material darkMat = new Material(Shader.Find("Standard"));
            darkMat.color = new Color(0.1f, 0.1f, 0.12f);
            Material lightMat = new Material(Shader.Find("Standard"));
            lightMat.color = new Color(1f, 0.95f, 0.75f);
            lightMat.EnableKeyword("_EMISSION");
            lightMat.SetColor("_EmissionColor", new Color(1f, 0.95f, 0.75f) * 1.5f);

            // Body.
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(transform);
            body.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            body.transform.localScale = boat ? new Vector3(2.2f, 0.8f, 5.2f) : new Vector3(2f, 0.7f, 4.4f);
            body.GetComponent<Renderer>().material = bodyMat;

            // Cabin.
            GameObject cabin = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cabin.name = "Cabin";
            cabin.transform.SetParent(transform);
            cabin.transform.localPosition = new Vector3(0f, 1.15f, boat ? 0.6f : -0.3f);
            cabin.transform.localScale = boat ? new Vector3(1.8f, 0.9f, 1.6f) : new Vector3(1.7f, 0.65f, 2.2f);
            cabin.GetComponent<Renderer>().material = boat ? bodyMat : glassMat;

            // Headlights / bow light.
            GameObject lightL = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lightL.name = "LightL";
            lightL.transform.SetParent(transform);
            lightL.transform.localPosition = new Vector3(-0.7f, 0.6f, boat ? 2.6f : 2.25f);
            lightL.transform.localScale = new Vector3(0.4f, 0.2f, 0.1f);
            lightL.GetComponent<Renderer>().material = lightMat;
            GameObject lightR = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lightR.name = "LightR";
            lightR.transform.SetParent(transform);
            lightR.transform.localPosition = new Vector3(0.7f, 0.6f, boat ? 2.6f : 2.25f);
            lightR.transform.localScale = new Vector3(0.4f, 0.2f, 0.1f);
            lightR.GetComponent<Renderer>().material = lightMat;

            // Wheels (cars only).
            wheels = new GameObject[boat ? 0 : 4];
            if (!boat)
            {
                Vector3[] spots = {
                    new Vector3(-1f, 0.35f, 1.45f),
                    new Vector3(1f, 0.35f, 1.45f),
                    new Vector3(-1f, 0.35f, -1.45f),
                    new Vector3(1f, 0.35f, -1.45f),
                };
                for (int i = 0; i < 4; i++)
                {
                    GameObject w = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    w.name = "Wheel" + i;
                    w.transform.SetParent(transform);
                    w.transform.localPosition = spots[i];
                    w.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    w.transform.localScale = new Vector3(0.7f, 0.35f, 0.7f);
                    w.GetComponent<Renderer>().material = darkMat;
                    wheels[i] = w;
                }
            }

            // Damage smoke (hidden until Health is low).
            smoke = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            smoke.name = "Smoke";
            smoke.transform.SetParent(transform);
            smoke.transform.localPosition = new Vector3(0f, 1.2f, 1.6f);
            smoke.transform.localScale = new Vector3(0.8f, 0.8f, 0.8f);
            Material smokeMat = new Material(Shader.Find("Standard"));
            smokeMat.color = new Color(0.3f, 0.3f, 0.3f, 0.6f);
            smoke.GetComponent<Renderer>().material = smokeMat;
            Object.Destroy(smoke.GetComponent<Collider>());
            smoke.SetActive(false);

            // Body collider for the player + other cars to hit.
            BoxCollider col = gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.7f, 0f);
            col.size = boat ? new Vector3(2.4f, 1.4f, 5.4f) : new Vector3(2.2f, 1.4f, 4.6f);

            hornSource = gameObject.AddComponent<AudioSource>();
            hornSource.playOnAwake = false;
            hornSource.clip = MakeBeepClip();
        }

        AudioClip MakeBeepClip()
        {
            int rate = 22050;
            int len = rate / 3;
            AudioClip clip = AudioClip.Create("Horn", len, 1, rate, false);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / rate;
                data[i] = 0.25f * Mathf.Sin(2f * Mathf.PI * 440f * t)
                        + 0.15f * Mathf.Sin(2f * Mathf.PI * 554f * t);
            }
            clip.SetData(data, 0);
            return clip;
        }

        public void SetOccupied(bool occupied)
        {
            Occupied = occupied;
            if (!occupied) DriveInput = Vector2.zero;
        }

        public void Damage(float amount)
        {
            Health -= amount;
            if (Health < 0f) Health = 0f;
            if (Health <= 0f)
            {
                // Wrecked: stop dead, heavy smoke.
                Speed = 0f;
                if (smoke != null) smoke.SetActive(true);
            }
        }

        public void Repair()
        {
            Health = 100f;
            if (smoke != null) smoke.SetActive(false);
        }

        public void Honk()
        {
            if (hornCooldown > 0f || hornSource == null) return;
            hornCooldown = 0.6f;
            hornSource.Play();
        }

        public void AutoDriveTo(Vector3 target, float speed)
        {
            autoTarget = target;
            hasAutoTarget = true;
            DriveInput = new Vector2(0f, 0f);
            // Steer toward the target.
            Vector3 to = target - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude < 1f) return;
            float angle = Vector3.SignedAngle(transform.forward, to.normalized, Vector3.up);
            DriveInput = new Vector2(Mathf.Clamp(angle / 45f, -1f, 1f), Mathf.Clamp(speed / MaxSpeed, 0f, 1f));
            if (Mathf.Abs(angle) > 120f) DriveInput.y = -0.5f; // back out of a bad angle
        }

        void Update()
        {
            hornCooldown -= Time.deltaTime;
            bool driven = Occupied || IsTraffic;
            if (!driven)
            {
                if (Speed > 0.1f) Speed = Mathf.MoveTowards(Speed, 0f, 8f * Time.deltaTime);
                return;
            }

            // HUD joystick drives the car when the player is inside.
            if (Occupied && GameManager.Instance != null && GameManager.Instance.Hud != null)
            {
                DriveInput = GameManager.Instance.Hud.JoystickMove;
            }

            float steer = DriveInput.x;
            float throttle = DriveInput.y;

            if (Health <= 0f)
            {
                Speed = 0f;
            }
            else if (throttle > 0.05f)
            {
                Speed = Mathf.MoveTowards(Speed, MaxSpeed * throttle, 12f * Time.deltaTime);
            }
            else if (throttle < -0.05f)
            {
                if (Speed > 0.5f) Speed = Mathf.MoveTowards(Speed, 0f, 20f * Time.deltaTime); // brake
                else Speed = Mathf.MoveTowards(Speed, -8f, 8f * Time.deltaTime); // reverse
            }
            else
            {
                Speed = Mathf.MoveTowards(Speed, 0f, 6f * Time.deltaTime); // coast
            }

            // Steering scales with speed, less at full speed.
            float steerFactor = Mathf.Clamp(Mathf.Abs(Speed) / 8f, 0f, 1f);
            transform.Rotate(0f, steer * steerFactor * 55f * Time.deltaTime * Mathf.Sign(Speed), 0f);

            // Move, unless something solid is right ahead (not on water).
            Vector3 step = transform.forward * Speed * Time.deltaTime;
            if (!IsBoat && Mathf.Abs(Speed) > 0.5f)
            {
                // Cast at bumper height with a radius that stays above the
                // ground plane, so the ground itself is never reported.
                Vector3 origin = transform.position + Vector3.up * 1.0f;
                RaycastHit hit;
                float dist = Mathf.Abs(Speed) * Time.deltaTime + 2.4f;
                if (Physics.SphereCast(origin, 0.9f, transform.forward * Mathf.Sign(Speed), out hit, dist))
                {
                    if (!hit.transform.IsChildOf(transform) && hit.transform != transform
                        && hit.collider.gameObject.name != "Ground")
                    {
                        if (Mathf.Abs(Speed) > 10f) Damage(12f);
                        Speed *= 0.3f;
                        step = Vector3.zero;
                    }
                }
            }

            transform.position += step;

            // Stay in bounds: streets for cars, open water for the boat.
            Vector3 p = transform.position;
            if (IsBoat)
            {
                p.x = Mathf.Clamp(p.x, -480f, -300f);
                p.z = Mathf.Clamp(p.z, -280f, 280f);
                p.y = 0.4f;
            }
            else
            {
                p.x = Mathf.Clamp(p.x, -295f, 295f);
                p.z = Mathf.Clamp(p.z, -295f, 295f);
                p.y = 0f;
            }
            transform.position = p;

            // Spin the wheels.
            if (wheels != null)
            {
                foreach (GameObject w in wheels)
                {
                    if (w != null) w.transform.Rotate(Speed * Time.deltaTime * 40f, 0f, 0f);
                }
            }

            // Smoke when badly damaged.
            if (smoke != null)
            {
                bool show = Health < 45f && Health > 0f;
                smoke.SetActive(show || Health <= 0f);
                if (smoke.activeSelf)
                {
                    float s = 0.8f + Mathf.Sin(Time.time * 6f) * 0.3f;
                    smoke.transform.localScale = new Vector3(s, s, s);
                }
            }

            if (hasAutoTarget && Vector3.Distance(transform.position, autoTarget) < 6f)
            {
                hasAutoTarget = false;
            }
        }
    }
}
