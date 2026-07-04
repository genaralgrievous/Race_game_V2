using UnityEngine;

namespace RaceGame
{
    /// <summary>
    /// Throwaway IMGUI race readout: position, lap, speed, and drift charge. Swap for a
    /// proper UI canvas later — this exists so the race is legible immediately.
    /// </summary>
    public class RaceHud : MonoBehaviour
    {
        public RaceManager race;
        public KartController playerKart;
        public KartItemHolder playerItems;
        public KartCharacter playerCharacter;

        GUIStyle _big, _mid;

        void OnGUI()
        {
            if (race == null) return;
            _big ??= new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold };
            _mid ??= new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };

            var p = race.Player;
            int total = race.Racers.Count;

            GUILayout.BeginArea(new Rect(20, 20, 320, 250), GUI.skin.box);
            _big.normal.textColor = Color.white;
            if (p != null)
            {
                GUILayout.Label($"POS  {p.position} / {total}", _big);
                int shownLap = Mathf.Clamp(p.lap + 1, 1, race.totalLaps);
                GUILayout.Label($"LAP  {shownLap} / {race.totalLaps}", _mid);
            }
            if (playerCharacter != null)
            {
                _mid.normal.textColor = playerCharacter.themeColor;
                GUILayout.Label($"{playerCharacter.displayName} ({playerCharacter.weight})", _mid);
            }
            if (playerKart != null)
            {
                _mid.normal.textColor = Color.white;
                GUILayout.Label($"Speed {playerKart.Speed:0}", _mid);
                if (playerKart.IsInvincible)
                {
                    _mid.normal.textColor = ItemType.Star.Color();
                    GUILayout.Label("★ STAR!", _mid);
                }
                else if (playerKart.IsShrunk)
                {
                    _mid.normal.textColor = ItemType.Lightning.Color();
                    GUILayout.Label("SHRUNK!", _mid);
                }
                if (playerKart.IsDrifting && playerKart.stats != null)
                {
                    int tier = playerKart.DriftTier;
                    _mid.normal.textColor = tier > 0 ? playerKart.stats.miniTurboTiers[tier - 1].sparkColor : Color.gray;
                    string n = tier > 0 ? playerKart.stats.miniTurboTiers[tier - 1].name : "charging…";
                    GUILayout.Label($"DRIFT {n}", _mid);
                }
                else if (playerKart.IsBoosting)
                {
                    _mid.normal.textColor = Color.cyan;
                    GUILayout.Label("BOOST!", _mid);
                }
            }
            GUILayout.EndArea();

            // Held item, top-right.
            if (playerItems != null)
            {
                var box = new Rect(Screen.width - 180, 20, 160, 70);
                GUI.Box(box, GUIContent.none);
                var center = new GUIStyle(_mid) { alignment = TextAnchor.MiddleCenter };
                if (playerItems.IsRolling) { center.normal.textColor = Color.white; GUI.Label(box, "[ ? ]", center); }
                else if (playerItems.Current != ItemType.None)
                {
                    center.normal.textColor = playerItems.Current.Color();
                    GUI.Label(box, playerItems.Current.DisplayName(), center);
                }
                else { center.normal.textColor = new Color(0.6f, 0.6f, 0.6f); GUI.Label(box, "—", center); }
            }

            if (p != null && p.finished)
            {
                var center = new GUIStyle(_big) { alignment = TextAnchor.MiddleCenter };
                center.normal.textColor = Color.yellow;
                GUI.Label(new Rect(Screen.width / 2 - 200, Screen.height / 2 - 30, 400, 60),
                          $"FINISHED  P{p.position}", center);
            }
        }
    }
}
