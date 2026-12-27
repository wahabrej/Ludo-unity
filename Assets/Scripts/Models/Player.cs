using System.Collections.Generic;
using UnityEngine;
using LudoTournament.Core;

namespace LudoTournament.Models
{
    public class Token
    {
        public int tokenId;
        public string playerId;
        public string color;
        public int? progress;
        public Transform view;

        public string State
        {
            get
            {
                if (progress == null) return "base";
                if (progress >= Constants.FinishedProgress) return "finished";
                if (progress >= Constants.MainPathLength) return "home_column";
                return "on_path";
            }
        }

        public int? PathPosition
        {
            get
            {
                if (State != "on_path") return null;
                int start = Constants.GetStartCell(color);
                return (start + progress.Value) % Constants.MainPathLength;
            }
        }

        public int? HomeStep
        {
            get
            {
                if (State != "home_column") return null;
                return progress.Value - Constants.MainPathLength;
            }
        }
    }

    public class Player
    {
        public string userId;
        public string username;
        public string color;
        public List<Token> tokens = new List<Token>();

        public bool AllFinished()
        {
            foreach (Token t in tokens)
            {
                if (t.State != "finished") return false;
            }
            return true;
        }
    }
}
