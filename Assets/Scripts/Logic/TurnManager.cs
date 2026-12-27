using System.Collections.Generic;
using UnityEngine;

namespace LudoTournament.Logic
{
    public class TurnManager : MonoBehaviour
    {
        public string currentTurnUserId;
        public int dieValue;
        public bool canRoll;
        public bool canMove;

        public System.Action<string> OnTurnChanged;
        public System.Action<int> OnDiceRolled;
        public System.Action<bool> OnMoveAllowedChanged;

        public void SetTurn(string userId, int? die)
        {
            currentTurnUserId = userId;
            dieValue = die ?? -1;
            canRoll = die == null;
            canMove = die != null;
            OnTurnChanged?.Invoke(userId);
            OnDiceRolled?.Invoke(dieValue);
            OnMoveAllowedChanged?.Invoke(canMove);
        }
    }
}
