using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace LudoTournament.UI
{
    public class GameHUD : MonoBehaviour
    {
        public TextMeshProUGUI turnText;
        public TextMeshProUGUI diceText;
        public Button rollButton;
        public GameObject tokenButtonContainer;

        public void SetTurn(string text) => turnText.text = text;
        public void SetDice(int value) => diceText.text = value == -1 ? "Dice: -" : "Dice: " + value;
        public void SetRollInteractable(bool interactable)
        {
            if (rollButton != null) rollButton.interactable = interactable;
        }
    }
}
