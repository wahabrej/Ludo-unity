using UnityEngine;
using UnityEngine.UI;

namespace LudoTournament.UI
{
    public class MainMenuUI : MonoBehaviour
    {
        public InputField usernameInput;
        public InputField matchIdInput;
        public Button connectButton;
        public GameObject lobbyPanel;

        private void Awake()
        {
            if (connectButton != null) connectButton.onClick.AddListener(OnConnect);
        }

        private void OnConnect()
        {
            string username = string.IsNullOrEmpty(usernameInput.text) ? "Player" : usernameInput.text;
            string matchId = string.IsNullOrEmpty(matchIdInput.text) ? "match1" : matchIdInput.text;

            GameManager.Instance.ConnectToMatch(matchId, username, username);

            gameObject.SetActive(false);
            if (lobbyPanel != null) lobbyPanel.SetActive(true);
        }
    }
}
