using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace LudoTournament.UI
{
    public class ResultUI : MonoBehaviour
    {
        public TextMeshProUGUI resultText;
        public Button menuButton;

        public void Show(string[] winners)
        {
            gameObject.SetActive(true);
            string text = "Game Over\nWinners: " + string.Join(", ", winners);
            resultText.text = text;
        }
    }
}
