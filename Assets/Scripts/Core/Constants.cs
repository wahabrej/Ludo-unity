using UnityEngine;

namespace LudoTournament.Core
{
    public static class Constants
    {
        public const int MainPathLength = 52;
        public const int HomeColumnCells = 5;
        public const int FinishedProgress = MainPathLength + HomeColumnCells - 1;
        public const int TokensPerPlayer = 4;
        public const int SafeCell0 = 0;
        public const int SafeCell1 = 8;
        public const int SafeCell2 = 13;
        public const int SafeCell3 = 21;
        public const int SafeCell4 = 26;
        public const int SafeCell5 = 34;
        public const int SafeCell6 = 39;
        public const int SafeCell7 = 47;

        public static readonly int[] SafeCells = { 0, 8, 13, 21, 26, 34, 39, 47 };
        public static readonly string[] Colors = { "red", "green", "yellow", "blue" };

        public static int GetStartCell(string color)
        {
            switch (color)
            {
                case "red": return 0;
                case "green": return 13;
                case "yellow": return 26;
                case "blue": return 39;
                default: return 0;
            }
        }

        public static bool IsSafeCell(int pathPosition)
        {
            foreach (int safe in SafeCells)
            {
                if (safe == pathPosition) return true;
            }
            return false;
        }

        public static string BackendUrl = "ws://localhost:8000";
        public const int ReconnectWindowSeconds = 30;
    }
}
