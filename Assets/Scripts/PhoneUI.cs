using UnityEngine;
using UnityEngine.UI;

namespace NeonCoast
{
    /// <summary>
    /// Rio's phone: a pause overlay with four tabs — Messages (texts from
    /// Mara and Sal), Map (enlarged minimap), Music (radio stations) and
    /// Stats. Opens with the PHONE button, pauses game time while open.
    /// Tabs are switched by touch on the tab buttons (same rect test as HUD).
    /// </summary>
    public class PhoneUI : MonoBehaviour
    {
        public bool IsOpen = false;

        GameObject panel;
        Text contentText;
        Text titleText;
        RectTransform[] tabBtns;
        string[] tabNames = { "Messages", "Map", "Music", "Stats" };
        int currentTab = 0;

        Image mapPanel;
        Image mapPlayerDot;
        Image mapBeaconDot;
        Image mapSafeDot;
        float mapTimer = 0f;
        Font font;

        void Awake()
        {
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            GameObject canvasGo = new GameObject("PhoneCanvas");
            canvasGo.transform.SetParent(transform);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10; // above the HUD
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            panel = new GameObject("PhonePanel");
            panel.transform.SetParent(canvasGo.transform);
            Image bg = panel.AddComponent<Image>();
            bg.color = new Color(0.05f, 0.06f, 0.1f, 0.95f);
            RectTransform prt = panel.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.5f, 0.5f);
            prt.anchorMax = new Vector2(0.5f, 0.5f);
            prt.anchoredPosition = Vector2.zero;
            prt.sizeDelta = new Vector2(700f, 560f);

            titleText = MakeText(panel.transform, "PhoneTitle", new Vector2(0f, 250f),
                new Vector2(640f, 40f), 26, new Color(1f, 0.85f, 0.3f), TextAnchor.MiddleCenter);

            // Tab buttons.
            tabBtns = new RectTransform[4];
            for (int i = 0; i < 4; i++)
            {
                Image btn = MakeImage(panel.transform, "Tab" + i, new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f), new Vector2(-255f + i * 170f, 200f),
                    new Vector2(150f, 44f), new Color(0.2f, 0.3f, 0.5f, 0.9f));
                Text label = MakeText(btn.rectTransform, "TabLabel" + i, Vector2.zero,
                    new Vector2(150f, 44f), 18, Color.white, TextAnchor.MiddleCenter);
                label.text = tabNames[i];
                tabBtns[i] = btn.rectTransform;
            }

            // Close button.
            RectTransform closeBtn = MakeImage(panel.transform, "CloseBtn", new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(300f, 250f), new Vector2(70f, 44f),
                new Color(0.7f, 0.2f, 0.2f, 0.9f)).rectTransform;
            Text closeLabel = MakeText(closeBtn, "CloseLabel", Vector2.zero,
                new Vector2(70f, 44f), 18, Color.white, TextAnchor.MiddleCenter);
            closeLabel.text = "X";
            closeBtnRef = closeBtn;

            contentText = MakeText(panel.transform, "PhoneContent", new Vector2(0f, -30f),
                new Vector2(620f, 380f), 19, Color.white, TextAnchor.UpperLeft);

            // Enlarged minimap (Map tab only).
            mapPanel = MakeImage(panel.transform, "PhoneMap", new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, -30f), new Vector2(360f, 360f),
                new Color(0.05f, 0.08f, 0.12f, 1f));
            mapPlayerDot = MakeDot(mapPanel.rectTransform, "P", Color.white, 14f);
            mapBeaconDot = MakeDot(mapPanel.rectTransform, "B", Color.yellow, 14f);
            mapSafeDot = MakeDot(mapPanel.rectTransform, "S", Color.green, 12f);
            mapPanel.gameObject.SetActive(false);

            panel.SetActive(false);
        }

        RectTransform closeBtnRef;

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
            return MakeImage(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(size, size), color);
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

        public void Open()
        {
            IsOpen = true;
            panel.SetActive(true);
            Time.timeScale = 0f;
            RefreshTab();
        }

        public void Close()
        {
            IsOpen = false;
            panel.SetActive(false);
            Time.timeScale = 1f;
        }

        public void Toggle()
        {
            if (IsOpen) Close(); else Open();
        }

        void RefreshTab()
        {
            titleText.text = "PHONE — " + tabNames[currentTab];
            bool isMap = currentTab == 1;
            mapPanel.gameObject.SetActive(isMap);
            contentText.gameObject.SetActive(!isMap);
            if (isMap) return;

            GameManager gm = GameManager.Instance;
            if (currentTab == 0)
            {
                // Messages from Mara and Sal, keyed to progress.
                int m = SaveSystem.CurrentMission;
                string[] msgs = {
                    "Mara: You're out. Meet me at the north lot — package job, easy money. Don't be late, Rio.",
                    "Sal: Plaza crew needs handling. They've been leaning on my shops. Make it clean.",
                    "Mara: Corner store on the west block. Six seconds and the till is yours. Alarm = heat. Go.",
                    "Sal: Cops are all over you. East docks, 90 seconds. Drive like you mean it.",
                    "Mara: Fare downtown needs a ride west. Easy $700. Try not to scare them.",
                    "Sal: Bank bag. Two guards. Bring it to my garage and we are square. Almost.",
                    "Mara: Boat's waiting at the marina. Get there and get gone.",
                    "Sal: They came for the money. End it at the plaza, then come home.",
                };
                string done = SaveSystem.MissionsCompleted > 0
                    ? "\n\nSal: " + SaveSystem.MissionsCompleted + " jobs done. Keep it up."
                    : "";
                contentText.text = (m < msgs.Length ? msgs[m] : "Sal: All jobs done. The coast is yours.") + done
                    + "\n\nMara: Be careful out there. Call when it's done.";
            }
            else if (currentTab == 2)
            {
                string station = gm != null && gm.Radio != null ? gm.Radio.CurrentStationName : "—";
                contentText.text = "Now playing: " + station
                    + "\n\nTap RADIO on the HUD to change station."
                    + "\n\nStations:\n• Neon Wave — synth\n• Solana Latin — latin groove\n• Bay Lo-Fi — mellow beats"
                    + "\n\nAll music is original, made in code. No licensed tracks.";
            }
            else
            {
                string best = SaveSystem.BestGetawayTime > 0f
                    ? SaveSystem.BestGetawayTime.ToString("F1") + "s" : "—";
                contentText.text = "RIO — STATS"
                    + "\n\nCash: $" + SaveSystem.Cash
                    + "\nJobs done: " + SaveSystem.MissionsCompleted + " / 8"
                    + "\nTotal earned: $" + SaveSystem.TotalEarned
                    + "\nBest getaway: " + best
                    + "\nHeat now: " + (gm != null && gm.Wanted != null ? gm.Wanted.Stars : 0) + " stars";
            }
        }

        void Update()
        {
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.Hud != null && gm.Hud.ConsumePhone())
            {
                Toggle();
            }
            if (!IsOpen) return;

            // Tab + close touches (timeScale is 0, so use unscaled input).
            foreach (Touch t in Input.touches)
            {
                if (t.phase != TouchPhase.Began) continue;
                for (int i = 0; i < tabBtns.Length; i++)
                {
                    if (RectTransformUtility.RectangleContainsScreenPoint(tabBtns[i], t.position, null))
                    {
                        currentTab = i;
                        RefreshTab();
                        break;
                    }
                }
                if (RectTransformUtility.RectangleContainsScreenPoint(closeBtnRef, t.position, null))
                {
                    Close();
                }
            }
            if (Input.GetKeyDown(KeyCode.P)) Close();
            if (Input.GetKeyDown(KeyCode.Escape)) Close();

            // Live map dots on the Map tab.
            if (currentTab == 1)
            {
                mapTimer -= Time.unscaledDeltaTime;
                if (mapTimer <= 0f)
                {
                    mapTimer = 0.1f;
                    UpdatePhoneMap();
                }
            }
        }

        void UpdatePhoneMap()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.Player == null) return;
            Vector3 playerPos = gm.Player.transform.position;
            float scale = 175f / 300f; // 300 m radius across the 360 px panel
            mapPlayerDot.rectTransform.anchoredPosition = Vector2.zero;
            if (gm.Missions != null && gm.Missions.HasTarget)
            {
                mapBeaconDot.gameObject.SetActive(true);
                Vector3 off = gm.Missions.CurrentTarget - playerPos;
                Vector2 v = new Vector2(off.x * scale, off.z * scale);
                if (v.magnitude > 168f) v = v.normalized * 168f;
                mapBeaconDot.rectTransform.anchoredPosition = v;
            }
            else mapBeaconDot.gameObject.SetActive(false);
            Vector3 soff = CityBuilder.SafehousePos - playerPos;
            Vector2 sv = new Vector2(soff.x * scale, soff.z * scale);
            if (sv.magnitude > 168f) sv = sv.normalized * 168f;
            mapSafeDot.rectTransform.anchoredPosition = sv;
        }
    }
}
