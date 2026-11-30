using UnityEngine;

namespace NeonCoast
{
    /// <summary>
    /// Third-person on-foot controller for Rio.
    /// Walk/run + jump with a CharacterController, touch joystick to move,
    /// drag on the right half of the screen to look, camera follows behind.
    /// All touch input is owned by HUD; this class only reads its values.
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        public float Health = 100f;
        public float MaxHealth = 100f;
        public bool InCar = false;
        public CarController CurrentCar;

        public float walkSpeed = 5f;
        public float runSpeed = 9f;
        public float jumpSpeed = 7f;
        public float gravity = -18f;

        float yaw = 0f;
        float pitch = 12f;
        float verticalSpeed = 0f;
        CharacterController cc;
        GameObject body;
        GameObject gun;
        bool dead = false;

        void Awake()
        {
            cc = gameObject.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.4f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.3f;

            // Visible body: capsule + head + a simple gun in hand.
            // Visual parts have no colliders: the CharacterController is the
            // only collider, so the shooting raycast never hits Rio himself.
            body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(transform);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.transform.localScale = new Vector3(0.8f, 1f, 0.8f);
            Object.Destroy(body.GetComponent<Collider>());
            Material m = new Material(Shader.Find("Standard"));
            m.color = new Color(0.9f, 0.35f, 0.2f); // Rio's red jacket
            body.GetComponent<Renderer>().material = m;

            GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head";
            head.transform.SetParent(transform);
            head.transform.localPosition = new Vector3(0f, 1.85f, 0f);
            head.transform.localScale = new Vector3(0.55f, 0.55f, 0.55f);
            Object.Destroy(head.GetComponent<Collider>());
            Material skin = new Material(Shader.Find("Standard"));
            skin.color = new Color(0.85f, 0.65f, 0.5f);
            head.GetComponent<Renderer>().material = skin;

            gun = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gun.name = "Gun";
            gun.transform.SetParent(transform);
            gun.transform.localPosition = new Vector3(0.35f, 1.1f, 0.35f);
            gun.transform.localScale = new Vector3(0.08f, 0.12f, 0.45f);
            Object.Destroy(gun.GetComponent<Collider>());
            Material dark = new Material(Shader.Find("Standard"));
            dark.color = new Color(0.12f, 0.12f, 0.14f);
            gun.GetComponent<Renderer>().material = dark;

            yaw = 180f; // face into the district from the safehouse side
        }

        void Update()
        {
            if (dead) return;
            HUD hud = GameManager.Instance != null ? GameManager.Instance.Hud : null;
            if (hud == null) return;

            // Look: touch drag from HUD, plus mouse for editor testing.
            Vector2 look = hud.ConsumeLookDelta();
            look.x += Input.GetAxis("Mouse X") * 3f;
            look.y -= Input.GetAxis("Mouse Y") * 3f;
            yaw += look.x;
            pitch = Mathf.Clamp(pitch + look.y * 0.5f, -8f, 42f);

            if (InCar)
            {
                // While driving, the car owns movement; the camera stays behind it.
                if (hud.ConsumeJump()) { /* jump does nothing in a car */ }
                if (hud.ConsumeEnter()) GameManager.Instance.ExitCar();
                if (hud.ConsumeHorn() && CurrentCar != null) CurrentCar.Honk();
                return;
            }

            // Move: joystick, camera-relative.
            Vector2 joy = hud.JoystickMove;
            float speed = joy.magnitude > 0.9f ? runSpeed : walkSpeed;
            Vector3 forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            Vector3 right = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
            Vector3 move = (forward * joy.y + right * joy.x);
            if (move.sqrMagnitude > 1f) move.Normalize();
            move *= speed;

            // Jump + gravity.
            if (cc.isGrounded)
            {
                verticalSpeed = -0.5f;
                if (hud.ConsumeJump()) verticalSpeed = jumpSpeed;
            }
            else
            {
                verticalSpeed += gravity * Time.deltaTime;
            }
            move.y = verticalSpeed;

            cc.Move(move * Time.deltaTime);

            // Face the movement direction.
            Vector3 flat = new Vector3(move.x, 0f, move.z);
            if (flat.sqrMagnitude > 0.5f)
            {
                Quaternion target = Quaternion.LookRotation(flat.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, target, 10f * Time.deltaTime);
            }

            // Stay inside the district (the ocean has no floor).
            Vector3 p = transform.position;
            p.x = Mathf.Clamp(p.x, -295f, 295f);
            p.z = Mathf.Clamp(p.z, -295f, 295f);
            transform.position = p;

            // Enter a nearby car.
            if (hud.ConsumeEnter())
            {
                CarController car = GameManager.Instance.NearestCar(transform.position, 4.5f);
                if (car != null) GameManager.Instance.EnterCar(car);
            }

            // Regenerate a little health out of combat.
            if (Health < MaxHealth && GameManager.Instance.Wanted.Stars == 0)
            {
                Health = Mathf.Min(MaxHealth, Health + 2f * Time.deltaTime);
            }
            GameManager.Instance.Hud.SetHealth(Health);
        }

        void LateUpdate()
        {
            if (dead) return;
            UnityEngine.Camera cam = UnityEngine.Camera.main;
            if (cam == null) return;
            Vector3 anchor = InCar && CurrentCar != null
                ? CurrentCar.transform.position
                : transform.position;
            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 offset = rot * new Vector3(0f, 1.4f, -6.5f);
            cam.transform.position = anchor + offset + Vector3.up * 1.2f;
            cam.transform.LookAt(anchor + Vector3.up * 1.6f);
        }

        public void TakeDamage(float amount)
        {
            if (dead || InCar) return;
            Health -= amount;
            if (Health <= 0f)
            {
                Health = 0f;
                dead = true;
                GameManager.Instance.OnPlayerDied();
                dead = false;
                Health = MaxHealth;
            }
        }

        public void EnterCar(CarController car)
        {
            CurrentCar = car;
            InCar = true;
            car.SetOccupied(true);
            SetVisible(false);
            cc.enabled = false;
            transform.position = car.transform.position;
        }

        public void ExitCar()
        {
            if (CurrentCar == null) return;
            CarController car = CurrentCar;
            CurrentCar = null;
            InCar = false;
            car.SetOccupied(false);
            Vector3 side = car.transform.position + car.transform.right * 2.5f;
            side.y = 0.2f;
            transform.position = side;
            yaw = car.transform.eulerAngles.y;
            cc.enabled = true;
            SetVisible(true);
        }

        public void RespawnAt(Vector3 pos)
        {
            if (InCar) ExitCar();
            transform.position = pos;
            Health = MaxHealth;
            yaw = 180f;
            pitch = 12f;
        }

        public void SetVisible(bool visible)
        {
            if (body != null) body.SetActive(visible);
            if (gun != null) gun.SetActive(visible);
        }

        public Vector3 GunTip()
        {
            return transform.position + Vector3.up * 1.1f + transform.forward * 0.5f;
        }
    }
}
