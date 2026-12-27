using System;

namespace LudoTournament.Network
{
    [Serializable]
    public class JoinRoomPayload
    {
        public string room_id;
        public string username;
    }

    [Serializable]
    public class MoveTokenPayload
    {
        public int token_id;
    }

    public static class WebSocketEvents
    {
        public const string RollDice = "ROLL_DICE";
        public const string MoveToken = "MOVE_TOKEN";
        public const string JoinRoom = "JOIN_ROOM";

        public const string StateUpdate = "STATE_UPDATE";
        public const string DiceResult = "DICE_RESULT";
        public const string TurnChanged = "TURN_CHANGED";
        public const string TokenCaptured = "TOKEN_CAPTURED";
        public const string GameOver = "GAME_OVER";
        public const string Error = "ERROR";
    }
}
