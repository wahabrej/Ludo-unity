using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace LudoTournament.UI
{
    public class LobbyUI : MonoBehaviour
    {
        public TextMeshProUGUI playerListText;
        public Button startButton;

        private void Start()
        {
            if (startButton != null) startButton.interactable = false;
        }

        public void UpdatePlayerList(string[] usernames)
        {
            if (playerListText == null) return;
            playerListText.text = "Players:\n" + string.Join("\n", usernames);
            if (startButton != null) startButton.interactable = usernames.Length >= 2;
        }
    }
}
