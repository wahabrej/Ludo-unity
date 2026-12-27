using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace LudoTournament.UI
{
    public class LeaderboardUI : MonoBehaviour
    {
        public TextMeshProUGUI leaderboardText;
        public Button backButton;

        public void Show(string[] entries)
        {
            gameObject.SetActive(true);
            leaderboardText.text = "Leaderboard:\n" + string.Join("\n", entries);
        }
    }
}
