using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

namespace NeonCoast
{
    /// <summary>
    /// All HUD and touch controls, built at runtime with UnityEngine.UI.
    /// Touch input is handled here by testing touch positions against button
    /// rects (no EventSystem needed): left joystick to move/drive, drag on
    /// the right half to look, FIRE / JUMP / ENTER / RLD / GUN buttons, and
    /// PHONE + RADIO buttons. Also draws health, cash, Heat stars, objective
    /// text, ammo, messages and a live minimap with dots.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        public Vector2 JoystickMove = Vector2.zero;
        public bool FireHeld = false;

        bool jumpPressed = false;
        bool enterPressed = false;
        bool hornPressed = false;
        bool reloadPressed = false;
        bool weaponPressed = false;
        bool phonePressed = false;
        bool radioPressed = false;
        Vector2 lookDelta = Vector2.zero;

        bool driving = false;

        Canvas canvas;
        Text cashText;
        Text starsText;
        Text titleText;
        Text objectiveText;
        Text ammoText;
        Text toastText;
        Text stationText;
        Image healthFill;
        Image minimapPanel;
        RectTransform joystickBase;
        RectTransform joystickKnob;
        RectTransform fireBtn;
        RectTransform jumpBtn;
        RectTransform enterBtn;
        RectTransform reloadBtn;
        RectTransform weaponBtn;
        RectTransform phoneBtn;
        RectTransform radioBtn;
        Text fireLabel;
        Text enterLabel;

        List<Image> policeDots = new List<Image>();
        List<Image> carDots = new List<Image>();
        Image playerDot;
        Image beaconDot;
        Image safeDot;
        float minimapTimer = 0f;
        float toastTimer = 0f;

        int joyId = -1;
        int lookId = -1;
        int fireId = -1;

        Font font;

        void Awake()
        {
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            GameObject canvasGo = new GameObject("HUDCanvas");
            canvasGo.transform.SetParent(transform);
            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            RectTransform root = canvas.GetComponent<RectTransform>();

            // --- Minimap (top-left) ---
            minimapPanel = MakeImage(root, "Minimap", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(80f, -80f), new Vector2(140f, 140f), new Color(0.05f, 0.08f, 0.12f, 0.65f));
            playerDot = MakeDot(minimapPanel.rectTransform, "PlayerDot", Color.white, 12f);
            beaconDot = MakeDot(minimapPanel.rectTransform, "BeaconDot", Color.yellow, 12f);
            safeDot = MakeDot(minimapPanel.rectTransform, "SafeDot", Color.green, 10f);
            for (int i = 0; i < 10; i++) policeDots.Add(MakeDot(minimapPanel.rectTransform, "PoliceDot" + i, Color.red, 8f));
            for (int i = 0; i < 8; i++) carDots.Add(MakeDot(minimapPanel.rectTransform, "CarDot" + i, new Color(0.3f, 0.7f, 1f), 8f));

            // --- Health bar under the minimap ---
            Image healthBg = MakeImage(root, "HealthBg", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(110f, -168f), new Vector2(200f, 18f), new Color(0f, 0f, 0f, 0.6f));
            healthFill = MakeImage(healthBg.rectTransform, "HealthFill", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(0f, 0f), new Vector2(200f, 18f), new Color(0.2f, 0.85f, 0.3f));
            healthFill.type = Image.Type.Filled;
            healthFill.fillMethod = Image.FillMethod.Horizontal;
            healthFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            MakeText(healthBg.rectTransform, "HP", new Vector2(-28f, 0f), new Vector2(30f, 18f), 16, Color.white, TextAnchor.MiddleRight);

            // --- Objective (top-centre) ---
            titleText = MakeText(root, "Title", new Vector2(0f, -28f), new Vector2(520f, 30f), 24,
                new Color(1f, 0.85f, 0.3f), TextAnchor.MiddleCenter);
            titleText.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            titleText.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            objectiveText = MakeText(root, "Objective", new Vector2(0f, -62f), new Vector2(560f, 30f), 18,
                Color.white, TextAnchor.MiddleCenter);
            objectiveText.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            objectiveText.rectTransform.anchorMax = new Vector2(0.5f, 1f);

            // --- Cash + Heat (top-right) ---
            cashText = MakeText(root, "Cash", new Vector2(-20f, -28f), new Vector2(240f, 30f), 24,
                new Color(0.4f, 1f, 0.5f), TextAnchor.MiddleRight);
            cashText.rectTransform.anchorMin = new Vector2(1f, 1f);
            cashText.rectTransform.anchorMax = new Vector2(1f, 1f);
            starsText = MakeText(root, "Stars", new Vector2(-20f, -62f), new Vector2(240f, 30f), 24,
                new Color(1f, 0.3f, 0.3f), TextAnchor.MiddleRight);
            starsText.rectTransform.anchorMin = new Vector2(1f, 1f);
            starsText.rectTransform.anchorMax = new Vector2(1f, 1f);

            // --- PHONE + RADIO buttons (top-right, below cash) ---
            phoneBtn = MakeButton(root, "PhoneBtn", new Vector2(1f, 1f), new Vector2(-70f, -112f),
                new Vector2(100f, 44f), "PHONE", new Color(0.15f, 0.35f, 0.6f, 0.85f));
            radioBtn = MakeButton(root, "RadioBtn", new Vector2(1f, 1f), new Vector2(-200f, -112f),
                new Vector2(150f, 44f), "NEON WAVE", new Color(0.45f, 0.15f, 0.55f, 0.85f));
            stationText = radioBtn.GetComponentInChildren<Text>();

            // --- Toast (centre) ---
            toastText = MakeText(root, "Toast", new Vector2(0f, 150f), new Vector2(640f, 40f), 22,
                new Color(1f, 0.9f, 0.4f), TextAnchor.MiddleCenter);
            toastText.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            toastText.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            toastText.text = "";

            // --- Joystick (bottom-left) ---
            joystickBase = MakeImage(root, "JoyBase", new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(120f, 120f), new Vector2(150f, 150f), new Color(1f, 1f, 1f, 0.18f)).rectTransform;
            joystickKnob = MakeImage(joystickBase, "JoyKnob", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(70f, 70f), new Color(1f, 1f, 1f, 0.45f)).rectTransform;

            // --- Action buttons (bottom-right) ---
            fireBtn = MakeButton(root, "FireBtn", new Vector2(1f, 0f), new Vector2(-110f, 110f),
                new Vector2(120f, 120f), "FIRE", new Color(0.8f, 0.15f, 0.15f, 0.8f));
            fireLabel = fireBtn.GetComponentInChildren<Text>();
            jumpBtn = MakeButton(root, "JumpBtn", new Vector2(1f, 0f), new Vector2(-255f, 95f),
                new Vector2(90f, 90f), "JUMP", new Color(0.2f, 0.5f, 0.9f, 0.8f));
            enterBtn = MakeButton(root, "EnterBtn", new Vector2(1f, 0f), new Vector2(-110f, 265f),
                new Vector2(120f, 60f), "ENTER", new Color(0.9f, 0.65f, 0.15f, 0.85f));
            enterLabel = enterBtn.GetComponentInChildren<Text>();
            reloadBtn = MakeButton(root, "ReloadBtn", new Vector2(1f, 0f), new Vector2(-255f, 205f),
                new Vector2(70f, 44f), "RLD", new Color(0.3f, 0.3f, 0.35f, 0.8f));
            weaponBtn = MakeButton(root, "WeaponBtn", new Vector2(1f, 0f), new Vector2(-340f, 205f),
                new Vector2(70f, 44f), "GUN", new Color(0.3f, 0.3f, 0.35f, 0.8f));

            // --- Ammo (above the action buttons) ---
            ammoText = MakeText(root, "Ammo", new Vector2(-110f, 335f), new Vector2(220f, 30f), 20,
                Color.white, TextAnchor.MiddleCenter);
            ammoText.rectTransform.anchorMin = new Vector2(1f, 0f);
            ammoText.rectTransform.anchorMax = new Vector2(1f, 0f);

            SetStars(0);
            SetCash(SaveSystem.Cash);
        }

        Image MakeImage(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            Image img = go.AddComponent<Image>();
            img.color = color;
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            return img;
        }

        Image MakeDot(Transform parent, string name, Color color, float size)
        {
            Image dot = MakeImage(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(size, size), color);
            return dot;
        }

        Text MakeText(Transform parent, string name, Vector2 anchoredPos, Vector2 size,
            int fontSize, Color color, TextAnchor align)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            Text t = go.AddComponent<Text>();
            t.font = font;
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = align;
            t.text = "";
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            return t;
        }

        RectTransform MakeButton(Transform parent, string name, Vector2 anchor, Vector2 anchoredPos,
            Vector2 size, string label, Color color)
        {
            Image img = MakeImage(parent, name, anchor, anchor, anchoredPos, size, color);
            Text t = MakeText(img.rectTransform, name + "Label", Vector2.zero, size, 20, Color.white, TextAnchor.MiddleCenter);
            t.text = label;
            return img.rectTransform;
        }

        // ---- Public setters used by the other systems ----

        public void SetObjective(string title, string objective)
        {
            if (titleText != null) titleText.text = title;
            if (objectiveText != null) objectiveText.text = objective;
        }

        public void SetCash(int cash)
        {
            if (cashText != null) cashText.text = "$" + cash;
        }

        public void SetHealth(float health)
        {
            if (healthFill != null) healthFill.fillAmount = Mathf.Clamp01(health / 100f);
        }

        public void SetStars(int stars)
        {
            if (starsText == null) return;
            string s = "";
            for (int i = 0; i < 5; i++) s += (i < stars) ? "★" : "☆";
            starsText.text = s;
        }

        public void SetAmmo(int ammo, int reserve, string weapon)
        {
            if (ammoText != null) ammoText.text = weapon + "  " + ammo + " / " + reserve;
        }

        public void SetRadioStation(string station)
        {
            if (stationText != null) stationText.text = station;
        }

        public void ShowMessage(string msg)
        {
            if (toastText == null) return;
            toastText.text = msg;
            toastTimer = 3f;
            Color c = toastText.color;
            c.a = 1f;
            toastText.color = c;
        }

        public void SetDriving(bool isDriving)
        {
            driving = isDriving;
            if (fireLabel != null) fireLabel.text = isDriving ? "HORN" : "FIRE";
            if (enterLabel != null) enterLabel.text = isDriving ? "EXIT" : "ENTER";
            if (jumpBtn != null) jumpBtn.gameObject.SetActive(!isDriving);
            if (reloadBtn != null) reloadBtn.gameObject.SetActive(!isDriving);
            if (weaponBtn != null) weaponBtn.gameObject.SetActive(!isDriving);
            if (ammoText != null) ammoText.gameObject.SetActive(!isDriving);
        }

        // ---- Input consumption (edge-triggered flags) ----

        public Vector2 ConsumeLookDelta()
        {
            Vector2 d = lookDelta;
            lookDelta = Vector2.zero;
            return d;
        }

        public bool ConsumeJump() { bool v = jumpPressed; jumpPressed = false; return v; }
        public bool ConsumeEnter() { bool v = enterPressed; enterPressed = false; return v; }
        public bool ConsumeHorn() { bool v = hornPressed; hornPressed = false; return v; }
        public bool ConsumeReload() { bool v = reloadPressed; reloadPressed = false; return v; }
        public bool ConsumeWeapon() { bool v = weaponPressed; weaponPressed = false; return v; }
        public bool ConsumePhone() { bool v = phonePressed; phonePressed = false; return v; }
        public bool ConsumeRadio() { bool v = radioPressed; radioPressed = false; return v; }

        // ---- Touch handling ----

        bool Hit(RectTransform rt, Vector2 screenPos)
        {
            if (rt == null || !rt.gameObject.activeInHierarchy) return false;
            return RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos, canvas.worldCamera);
        }

        void Update()
        {
            // Toast fade.
            if (toastTimer > 0f)
            {
                toastTimer -= Time.unscaledDeltaTime;
                if (toastTimer <= 0f)
                {
                    Color c = toastText.color;
                    c.a = 0f;
                    toastText.color = c;
                }
            }

            // Keyboard fallback (editor / testing only, harmless on a phone).
            if (Input.GetKeyDown(KeyCode.Space)) jumpPressed = true;
            if (Input.GetKeyDown(KeyCode.E)) enterPressed = true;
            if (Input.GetKeyDown(KeyCode.R)) reloadPressed = true;
            if (Input.GetKeyDown(KeyCode.Q)) weaponPressed = true;
            if (Input.GetKeyDown(KeyCode.P)) phonePressed = true;
            if (Input.GetKey(KeyCode.F)) FireHeld = true;
            else if (fireId < 0) FireHeld = false;
            Vector2 keys = new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"));
            if (keys.sqrMagnitude > 0.01f && joyId < 0) JoystickMove = keys;

            // Touches. While the phone is open it owns the screen: only the
            // PHONE button still reaches the HUD (to close the phone).
            bool phoneOpen = GameManager.Instance != null && GameManager.Instance.Phone != null
                && GameManager.Instance.Phone.IsOpen;
            foreach (Touch t in Input.touches)
            {
                Vector2 pos = t.position;
                if (t.phase == TouchPhase.Began)
                {
                    if (Hit(phoneBtn, pos)) { phonePressed = true; continue; }
                    if (phoneOpen) continue;
                    if (Hit(radioBtn, pos)) { radioPressed = true; continue; }
                    if (Hit(fireBtn, pos))
                    {
                        fireId = t.fingerId;
                        if (driving) hornPressed = true;
                        else FireHeld = true;
                        continue;
                    }
                    if (Hit(jumpBtn, pos)) { jumpPressed = true; continue; }
                    if (Hit(enterBtn, pos)) { enterPressed = true; continue; }
                    if (Hit(reloadBtn, pos)) { reloadPressed = true; continue; }
                    if (Hit(weaponBtn, pos)) { weaponPressed = true; continue; }
                    // Joystick: touch inside its base rect (bottom-left).
                    Vector2 joyLocal;
                    if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                            joystickBase, pos, null, out joyLocal)
                        && joyLocal.magnitude < 110f)
                    {
                        joyId = t.fingerId;
                        UpdateJoystick(pos);
                        continue;
                    }
                    // Everything else on the right half is look-drag.
                    if (pos.x > Screen.width * 0.5f)
                    {
                        lookId = t.fingerId;
                    }
                }
                else if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary)
                {
                    if (t.fingerId == joyId) UpdateJoystick(pos);
                    else if (t.fingerId == lookId) lookDelta += t.deltaPosition * 0.35f;
                }
                else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                {
                    if (t.fingerId == joyId)
                    {
                        joyId = -1;
                        JoystickMove = Vector2.zero;
                        joystickKnob.anchoredPosition = Vector2.zero;
                    }
                    else if (t.fingerId == lookId) lookId = -1;
                    else if (t.fingerId == fireId)
                    {
                        fireId = -1;
                        FireHeld = false;
                    }
                }
            }

            // Minimap refresh at 10 Hz.
            minimapTimer -= Time.unscaledDeltaTime;
            if (minimapTimer <= 0f)
            {
                minimapTimer = 0.1f;
                UpdateMinimap();
            }
        }

        void UpdateJoystick(Vector2 screenPos)
        {
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    joystickBase, screenPos, null, out local))
            {
                return;
            }
            float max = 65f;
            if (local.magnitude > max) local = local.normalized * max;
            joystickKnob.anchoredPosition = local;
            // Local Y up = forward.
            JoystickMove = new Vector2(local.x / max, local.y / max);
        }

        void UpdateMinimap()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.Player == null || minimapPanel == null) return;
            Vector3 playerPos = gm.Player.transform.position;
            float scale = 70f / 160f; // 160 m shown from the centre

            SetDot(playerDot, Vector2.zero, true);
            if (gm.Missions != null && gm.Missions.HasTarget)
            {
                SetDot(beaconDot, WorldToMap(gm.Missions.CurrentTarget - playerPos, scale), true);
            }
            else SetDot(beaconDot, Vector2.zero, false);
            SetDot(safeDot, WorldToMap(CityBuilder.SafehousePos - playerPos, scale), true);

            int pi = 0;
            if (gm.Wanted != null)
            {
                foreach (EnemyAI p in gm.Wanted.ActivePolice)
                {
                    if (pi >= policeDots.Count) break;
                    if (p == null) continue;
                    SetDot(policeDots[pi], WorldToMap(p.transform.position - playerPos, scale), true);
                    pi++;
                }
            }
            for (; pi < policeDots.Count; pi++) SetDot(policeDots[pi], Vector2.zero, false);

            int ci = 0;
            if (gm.NPCs != null)
            {
                foreach (CarController c in gm.NPCs.TrafficCars)
                {
                    if (ci >= carDots.Count) break;
                    if (c == null) continue;
                    SetDot(carDots[ci], WorldToMap(c.transform.position - playerPos, scale), true);
                    ci++;
                }
            }
            for (; ci < carDots.Count; ci++) SetDot(carDots[ci], Vector2.zero, false);
        }

        Vector2 WorldToMap(Vector3 offset, float scale)
        {
            // North-up: world +Z is up on the map, world +X is right.
            Vector2 v = new Vector2(offset.x * scale, offset.z * scale);
            if (v.magnitude > 62f) v = v.normalized * 62f;
            return v;
        }

        void SetDot(Image dot, Vector2 pos, bool visible)
        {
            if (dot == null) return;
            dot.gameObject.SetActive(visible);
            if (visible) dot.rectTransform.anchoredPosition = pos;
        }
    }
}
