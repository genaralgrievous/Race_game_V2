using UnityEngine;

namespace RaceGame
{
    /// <summary>
    /// Throwaway IMGUI readout so the drift loop is legible the instant you press Play —
    /// speed, current charge tier (with its color), and whether a mini-turbo is live.
    /// Replace with a real UI canvas later; this exists only to feel the physics.
    /// </summary>
    public class KartHud : MonoBehaviour
    {
        public KartController kart;

        GUIStyle _style;

        void Reset() => kart = GetComponent<KartController>();

        void OnGUI()
        {
            if (kart == null || kart.stats == null) return;

            _style ??= new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };

            GUILayout.BeginArea(new Rect(20, 20, 360, 220), GUI.skin.box);

            _style.normal.textColor = Color.white;
            GUILayout.Label($"Speed: {kart.Speed:0.0}", _style);

            int tier = kart.DriftTier;
            if (kart.IsDrifting)
            {
                _style.normal.textColor = tier > 0 ? kart.stats.miniTurboTiers[tier - 1].sparkColor : Color.gray;
                string name = tier > 0 ? kart.stats.miniTurboTiers[tier - 1].name : "charging…";
                GUILayout.Label($"DRIFT — {name}", _style);
            }

            if (kart.IsBoosting)
            {
                _style.normal.textColor = Color.cyan;
                GUILayout.Label("BOOST!", _style);
            }

            _style.normal.textColor = new Color(0.8f, 0.8f, 0.8f);
            GUILayout.Label("W accel · S brake · A/D steer", _style);
            GUILayout.Label("Space = hop, hold + steer = drift", _style);

            GUILayout.EndArea();
        }
    }
}
