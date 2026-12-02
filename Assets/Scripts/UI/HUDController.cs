using UnityEngine;
using UnityEngine.UI;

namespace TankCommander
{
    /// <summary>Health bar, ammo counter, reload indicator, objective, crosshair, pause and result panels.</summary>
    public class HUDController : MonoBehaviour
    {
        TankHealth health;
        TankWeaponSystem weapon;
        MissionManager mission;
        CameraModeManager cameras;

        RectTransform healthFill, reloadFill;
        Text healthText, ammoText, reloadText, objectiveText, cameraText, resultTitle, resultDetail;
        Image damageFlash;
        GameObject pausePanel, resultPanel;

        int lastAmmo = -1, lastReloadStep = -1;
        float lastHealth = -1f;
        string lastObjective;

        void Awake()
        {
            Build();
        }

        void Build()
        {
            var hud = UIFactory.CreateCanvas("HUDCanvas", 5);
            var safe = UIFactory.SafeArea(hud.transform);
            Vector2 tl = new Vector2(0f, 1f), tc = new Vector2(0.5f, 1f), tr = new Vector2(1f, 1f), center = new Vector2(0.5f, 0.5f);

            // Health
            var hbg = UIFactory.Box(safe, "HealthBG", tl, new Vector2(250f, -45f), new Vector2(440f, 38f), new Color(0f, 0f, 0f, 0.55f));
            var fill = UIFactory.Rect(hbg.transform, "Fill", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            fill.gameObject.AddComponent<Image>().color = new Color(0.35f, 0.8f, 0.3f, 0.95f);
            fill.GetComponent<Image>().raycastTarget = false;
            healthFill = fill;
            healthText = UIFactory.Label(hbg.transform, "HP", 24, TextAnchor.MiddleCenter, Color.white);

            ammoText = UIFactory.LabelAt(safe, "AMMO", 28, TextAnchor.MiddleLeft, UIFactory.Sand, tl, new Vector2(250f, -95f), new Vector2(440f, 36f));

            var rbg = UIFactory.Box(safe, "ReloadBG", tl, new Vector2(250f, -132f), new Vector2(440f, 16f), new Color(0f, 0f, 0f, 0.55f));
            var rfill = UIFactory.Rect(rbg.transform, "Fill", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            rfill.gameObject.AddComponent<Image>().color = new Color(1f, 0.75f, 0.2f, 0.95f);
            rfill.GetComponent<Image>().raycastTarget = false;
            reloadFill = rfill;
            reloadText = UIFactory.LabelAt(safe, "READY", 22, TextAnchor.MiddleLeft, Color.white, tl, new Vector2(250f, -160f), new Vector2(440f, 28f));

            // Objective + camera label
            var obg = UIFactory.Box(safe, "ObjectiveBG", tc, new Vector2(0f, -45f), new Vector2(720f, 58f), new Color(0f, 0f, 0f, 0.5f));
            objectiveText = UIFactory.Label(obg.transform, "", 28, TextAnchor.MiddleCenter, Color.white);
            cameraText = UIFactory.LabelAt(safe, "", 22, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.7f), tc, new Vector2(0f, -100f), new Vector2(500f, 30f));

            // Crosshair
            UIFactory.Box(safe, "CrossH", center, Vector2.zero, new Vector2(46f, 3f), new Color(1f, 1f, 1f, 0.8f));
            UIFactory.Box(safe, "CrossV", center, Vector2.zero, new Vector2(3f, 46f), new Color(1f, 1f, 1f, 0.8f));

            // Pause button
            UIFactory.MakeButton(safe, "II", tr, new Vector2(-75f, -55f), new Vector2(110f, 80f),
                new Color(0.2f, 0.25f, 0.2f, 0.85f), () => { if (GameManager.Instance != null) GameManager.Instance.Pause(); }, 40);

            // Damage flash (full screen)
            damageFlash = UIFactory.Fill(hud.transform, "DamageFlash", new Color(0.8f, 0f, 0f, 0f));
            damageFlash.raycastTarget = false;

            // Modal panels live on a higher canvas so they block the touch controls underneath.
            var modal = UIFactory.CreateCanvas("ModalCanvas", 20);
            var msafe = UIFactory.SafeArea(modal.transform);

            pausePanel = UIFactory.Fill(msafe, "PausePanel", new Color(0f, 0f, 0f, 0.75f)).gameObject;
            UIFactory.LabelAt(pausePanel.transform, "PAUSED", 80, TextAnchor.MiddleCenter, UIFactory.Sand, center, new Vector2(0f, 190f), new Vector2(800f, 110f));
            UIFactory.MakeButton(pausePanel.transform, "RESUME", center, new Vector2(0f, 60f), new Vector2(460f, 90f), UIFactory.Olive,
                () => { if (GameManager.Instance != null) GameManager.Instance.Resume(); }, 38);
            UIFactory.MakeButton(pausePanel.transform, "RESTART", center, new Vector2(0f, -50f), new Vector2(460f, 90f), UIFactory.Olive,
                () => { if (GameManager.Instance != null) GameManager.Instance.Restart(); }, 38);
            UIFactory.MakeButton(pausePanel.transform, "MAIN MENU", center, new Vector2(0f, -160f), new Vector2(460f, 90f), UIFactory.Danger,
                () => { if (GameManager.Instance != null) GameManager.Instance.QuitToMenu(); }, 38);
            pausePanel.SetActive(false);

            resultPanel = UIFactory.Fill(msafe, "ResultPanel", new Color(0f, 0f, 0f, 0.7f)).gameObject;
            resultTitle = UIFactory.LabelAt(resultPanel.transform, "", 96, TextAnchor.MiddleCenter, UIFactory.Sand, center, new Vector2(0f, 150f), new Vector2(1000f, 130f));
            resultDetail = UIFactory.LabelAt(resultPanel.transform, "", 32, TextAnchor.MiddleCenter, Color.white, center, new Vector2(0f, 50f), new Vector2(1000f, 80f));
            UIFactory.MakeButton(resultPanel.transform, "RESTART", center, new Vector2(0f, -70f), new Vector2(460f, 90f), UIFactory.Olive,
                () => { if (GameManager.Instance != null) GameManager.Instance.Restart(); }, 38);
            UIFactory.MakeButton(resultPanel.transform, "MAIN MENU", center, new Vector2(0f, -180f), new Vector2(460f, 90f), UIFactory.Danger,
                () => { if (GameManager.Instance != null) GameManager.Instance.QuitToMenu(); }, 38);
            resultPanel.SetActive(false);
        }

        public void Bind(TankHealth playerHealth, TankWeaponSystem playerWeapon, MissionManager missionManager, CameraModeManager cameraModes)
        {
            health = playerHealth;
            weapon = playerWeapon;
            mission = missionManager;
            cameras = cameraModes;
            if (health != null)
            {
                health.Changed += OnHealthChanged;
                OnHealthChanged(health.Current, health.maxHealth);
            }
            if (GameManager.Instance != null) GameManager.Instance.StateChanged += OnStateChanged;
        }

        void OnDestroy()
        {
            if (health != null) health.Changed -= OnHealthChanged;
            if (GameManager.Instance != null) GameManager.Instance.StateChanged -= OnStateChanged;
        }

        void OnHealthChanged(float current, float max)
        {
            float pct = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            healthFill.anchorMax = new Vector2(pct, 1f);
            healthText.text = "HP  " + Mathf.CeilToInt(current) + " / " + Mathf.CeilToInt(max);
            if (lastHealth >= 0f && current < lastHealth) damageFlash.color = new Color(0.8f, 0f, 0f, 0.4f);
            lastHealth = current;
        }

        void OnStateChanged(GameState s)
        {
            pausePanel.SetActive(s == GameState.Paused);
            bool end = s == GameState.Victory || s == GameState.Defeat;
            resultPanel.SetActive(end);
            if (!end) return;
            if (s == GameState.Victory)
            {
                resultTitle.text = "VICTORY";
                resultDetail.text = "Desert Outpost secured.  Enemy tanks destroyed: " + (mission != null ? mission.Kills : 0);
            }
            else
            {
                resultTitle.text = "DEFEAT";
                resultDetail.text = "Your tank was destroyed.";
            }
        }

        void Update()
        {
            if (weapon != null)
            {
                if (weapon.Ammo != lastAmmo)
                {
                    lastAmmo = weapon.Ammo;
                    ammoText.text = weapon.infiniteAmmo ? "SHELLS  INF" : "SHELLS  " + weapon.Ammo + " / " + weapon.maxAmmo;
                }
                float p = weapon.ReloadProgress;
                int step = Mathf.RoundToInt(p * 40f);
                if (step != lastReloadStep)
                {
                    lastReloadStep = step;
                    reloadFill.anchorMax = new Vector2(p, 1f);
                    if (weapon.Ammo <= 0 && !weapon.infiniteAmmo) reloadText.text = "OUT OF AMMO";
                    else reloadText.text = p < 1f ? "RELOADING..." : "READY";
                }
            }

            if (mission != null && mission.ObjectiveText != lastObjective)
            {
                lastObjective = mission.ObjectiveText;
                objectiveText.text = lastObjective;
            }

            if (cameras != null) cameraText.text = "CAMERA: " + cameras.ModeLabel;

            if (damageFlash.color.a > 0f)
            {
                var c = damageFlash.color;
                c.a = Mathf.MoveTowards(c.a, 0f, Time.unscaledDeltaTime * 1.2f);
                damageFlash.color = c;
            }
        }
    }
}
