using UnityEngine;
using UnityEngine.UI;

namespace TankCommander
{
    /// <summary>Military-themed main menu: start mission, garage, settings (volume, sensitivity, graphics), exit.</summary>
    public class MainMenuController : MonoBehaviour
    {
        GameObject mainPanel, settingsPanel;
        Text qualityLabel;

        void Awake()
        {
            GameSettings.ApplyAll();
            Build();
        }

        void Build()
        {
            var canvas = UIFactory.CreateCanvas("MenuCanvas", 1);
            var safe = UIFactory.SafeArea(canvas.transform);
            Vector2 tl = new Vector2(0f, 1f), bl = Vector2.zero, br = new Vector2(1f, 0f), center = new Vector2(0.5f, 0.5f);

            mainPanel = UIFactory.Stretch(safe, "MainPanel").gameObject;
            var mp = mainPanel.transform;

            UIFactory.Box(mp, "Shade", new Vector2(0f, 0.5f), new Vector2(450f, 0f), new Vector2(900f, 720f), new Color(0f, 0f, 0f, 0.4f));
            UIFactory.LabelAt(mp, "TANK COMMANDER 3D", 74, TextAnchor.MiddleLeft, UIFactory.Sand, tl, new Vector2(470f, -110f), new Vector2(880f, 110f));
            UIFactory.LabelAt(mp, "MISSION 01 - DESERT OUTPOST", 30, TextAnchor.MiddleLeft, Color.white, tl, new Vector2(470f, -180f), new Vector2(880f, 44f));

            Vector2 size = new Vector2(520f, 88f);
            UIFactory.MakeButton(mp, "START MISSION", tl, new Vector2(300f, -330f), size, UIFactory.Olive, () => SceneLoader.Load(SceneLoader.Battle), 38);
            UIFactory.MakeButton(mp, "TANK GARAGE", tl, new Vector2(300f, -435f), size, UIFactory.Olive, () => SceneLoader.Load(SceneLoader.Garage), 38);
            UIFactory.MakeButton(mp, "SETTINGS", tl, new Vector2(300f, -540f), size, UIFactory.Olive, () => ShowSettings(true), 38);
            UIFactory.MakeButton(mp, "EXIT", tl, new Vector2(300f, -645f), size, UIFactory.Danger, Quit, 38);

            var d = SaveSystem.Data;
            UIFactory.LabelAt(mp, "Missions completed: " + d.missionsCompleted + "   |   Best kills (M01): " + d.bestKillsMission01,
                22, TextAnchor.MiddleLeft, new Color(1f, 1f, 1f, 0.75f), bl, new Vector2(330f, 30f), new Vector2(620f, 30f));
            UIFactory.LabelAt(mp, "AL-AWNI LAB  |  v0.1.0 prototype", 22, TextAnchor.MiddleRight, new Color(1f, 1f, 1f, 0.75f),
                br, new Vector2(-260f, 30f), new Vector2(480f, 30f));

            BuildSettings(safe, center);
            ShowSettings(false);
        }

        void BuildSettings(Transform parent, Vector2 center)
        {
            settingsPanel = UIFactory.Fill(parent, "SettingsPanel", new Color(0f, 0f, 0f, 0.88f)).gameObject;
            var sp = settingsPanel.transform;
            UIFactory.LabelAt(sp, "SETTINGS", 64, TextAnchor.MiddleCenter, UIFactory.Sand, center, new Vector2(0f, 270f), new Vector2(800f, 90f));

            AddRow(sp, center, "MASTER VOLUME", 170f, 0f, 1f, GameSettings.MasterVolume, GameSettings.SetMaster);
            AddRow(sp, center, "EFFECTS VOLUME", 85f, 0f, 1f, GameSettings.SfxVolume, GameSettings.SetSfx);
            AddRow(sp, center, "AMBIENT VOLUME", 0f, 0f, 1f, GameSettings.MusicVolume, GameSettings.SetMusic);
            AddRow(sp, center, "LOOK SENSITIVITY", -85f, 0.3f, 2.5f, GameSettings.LookSensitivity, GameSettings.SetSensitivity);

            UIFactory.LabelAt(sp, "GRAPHICS", 30, TextAnchor.MiddleLeft, Color.white, center, new Vector2(-380f, -170f), new Vector2(360f, 50f));
            UIFactory.MakeButton(sp, "LOW", center, new Vector2(60f, -170f), new Vector2(240f, 70f), UIFactory.Olive, () => SetQuality(GameSettings.QualityLow), 30);
            UIFactory.MakeButton(sp, "MEDIUM", center, new Vector2(320f, -170f), new Vector2(240f, 70f), UIFactory.Olive, () => SetQuality(GameSettings.QualityMedium), 30);
            qualityLabel = UIFactory.LabelAt(sp, "", 24, TextAnchor.MiddleCenter, UIFactory.Sand, center, new Vector2(190f, -225f), new Vector2(520f, 36f));

            UIFactory.MakeButton(sp, "BACK", center, new Vector2(0f, -300f), new Vector2(400f, 80f), UIFactory.Danger, () => ShowSettings(false), 36);
            RefreshQuality();
        }

        void AddRow(Transform parent, Vector2 center, string label, float y, float min, float max, float value, UnityEngine.Events.UnityAction<float> setter)
        {
            UIFactory.LabelAt(parent, label, 30, TextAnchor.MiddleLeft, Color.white, center, new Vector2(-380f, y), new Vector2(360f, 50f));
            UIFactory.MakeSlider(parent, center, new Vector2(150f, y), new Vector2(620f, 50f), min, max, value, setter);
        }

        void SetQuality(int q)
        {
            GameSettings.SetQuality(q);
            RefreshQuality();
        }

        void RefreshQuality()
        {
            qualityLabel.text = "Current preset: " + (GameSettings.GraphicsQuality == GameSettings.QualityLow ? "LOW (30 FPS cap)" : "MEDIUM (60 FPS cap)");
        }

        void ShowSettings(bool show)
        {
            settingsPanel.SetActive(show);
            mainPanel.SetActive(!show);
            if (!show) SaveSystem.Save();
        }

        void Quit()
        {
            SaveSystem.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
