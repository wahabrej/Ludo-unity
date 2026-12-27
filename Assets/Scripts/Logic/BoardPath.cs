using System.Collections.Generic;
using UnityEngine;
using LudoTournament.Core;

namespace LudoTournament.Logic
{
    public static class BoardPath
    {
        private static Vector3[] _path;
        private static Dictionary<string, Vector3[]> _homeColumns;
        private static Vector3 _center;

        static BoardPath()
        {
            _center = Vector3.zero;
            List<Vector3> path = new List<Vector3>();
            Vector3[] ring =
            {
                new Vector3(-6f,-1f), new Vector3(-5f,-1f), new Vector3(-4f,-1f),
                new Vector3(-3f,-1f), new Vector3(-2f,-1f), new Vector3(-1f,-2f),
                new Vector3(-1f,-3f), new Vector3(-1f,-4f), new Vector3(-1f,-5f),
                new Vector3(-1f,-6f), new Vector3(-1f,-7f), new Vector3(0f,-7f),
                new Vector3(1f,-7f), new Vector3(1f,-6f), new Vector3(1f,-5f),
                new Vector3(1f,-4f), new Vector3(1f,-3f), new Vector3(1f,-2f),
                new Vector3(2f,-1f), new Vector3(3f,-1f), new Vector3(4f,-1f),
                new Vector3(5f,-1f), new Vector3(6f,-1f), new Vector3(7f,-1f),
                new Vector3(7f,0f), new Vector3(7f,1f), new Vector3(6f,1f),
                new Vector3(5f,1f), new Vector3(4f,1f), new Vector3(3f,1f),
                new Vector3(2f,1f), new Vector3(1f,1f), new Vector3(1f,2f),
                new Vector3(1f,3f), new Vector3(1f,4f), new Vector3(1f,5f),
                new Vector3(1f,6f), new Vector3(1f,7f), new Vector3(0f,7f),
                new Vector3(-1f,7f), new Vector3(-1f,6f), new Vector3(-1f,5f),
                new Vector3(-1f,4f), new Vector3(-1f,3f), new Vector3(-1f,2f),
                new Vector3(-2f,1f), new Vector3(-3f,1f), new Vector3(-4f,1f),
                new Vector3(-5f,1f), new Vector3(-6f,1f), new Vector3(-7f,1f),
                new Vector3(-7f,0f)
            };
            path.AddRange(ring);
            _path = path.ToArray();

            _homeColumns = new Dictionary<string, Vector3[]>();
            _homeColumns["red"] = new Vector3[]
            {
                new Vector3(0f, 1f, 0f), new Vector3(0f, 2f, 0f),
                new Vector3(0f, 3f, 0f), new Vector3(0f, 4f, 0f),
                new Vector3(0f, 5f, 0f)
            };
            _homeColumns["green"] = new Vector3[]
            {
                new Vector3(-6f, 0f, 0f), new Vector3(-5f, 0f, 0f),
                new Vector3(-4f, 0f, 0f), new Vector3(-3f, 0f, 0f),
                new Vector3(-2f, 0f, 0f)
            };
            _homeColumns["yellow"] = new Vector3[]
            {
                new Vector3(0f, -5f, 0f), new Vector3(0f, -4f, 0f),
                new Vector3(0f, -3f, 0f), new Vector3(0f, -2f, 0f),
                new Vector3(0f, -1f, 0f)
            };
            _homeColumns["blue"] = new Vector3[]
            {
                new Vector3(2f, 0f, 0f), new Vector3(3f, 0f, 0f),
                new Vector3(4f, 0f, 0f), new Vector3(5f, 0f, 0f),
                new Vector3(6f, 0f, 0f)
            };
        }

        public static Vector3 GetPathPosition(int pathPosition)
        {
            if (pathPosition < 0 || pathPosition >= _path.Length) return _center;
            return _path[pathPosition];
        }

        public static Vector3 GetHomePosition(string color, int homeStep)
        {
            if (!_homeColumns.TryGetValue(color, out var col)) return _center;
            int idx = Mathf.Clamp(homeStep, 0, col.Length - 1);
            return col[idx];
        }

        public static Vector3 GetFinishedPosition() => _center;

        public static Vector3 GetBasePosition(string color, int tokenId)
        {
            Vector3 center;
            switch (color)
            {
                case "red": center = new Vector3(-4f, 4f, 0f); break;
                case "green": center = new Vector3(-4f, -4f, 0f); break;
                case "yellow": center = new Vector3(4f, -4f, 0f); break;
                case "blue": center = new Vector3(4f, 4f, 0f); break;
                default: return _center;
            }

            Vector3[] offsets =
            {
                new Vector3(-0.75f, -0.75f, 0f),
                new Vector3(0.75f, -0.75f, 0f),
                new Vector3(-0.75f, 0.75f, 0f),
                new Vector3(0.75f, 0.75f, 0f)
            };
            return center + offsets[Mathf.Abs(tokenId) % offsets.Length];
        }
    }
}
