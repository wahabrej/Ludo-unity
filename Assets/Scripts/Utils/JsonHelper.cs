using UnityEngine;

namespace LudoTournament.Utils
{
    public static class JsonHelper
    {
        public static string ToJson(object obj) => JsonUtility.ToJson(obj, true);

        public static T FromJson<T>(string json) => JsonUtility.FromJson<T>(json);

        public static string WrapArray<T>(T[] array)
        {
            Wrapper<T> wrapper = new Wrapper<T> { items = array };
            return JsonUtility.ToJson(wrapper, true);
        }

        public static T[] FromJsonArray<T>(string json)
        {
            Wrapper<T> wrapper = JsonUtility.FromJson<Wrapper<T>>(json);
            return wrapper.items;
        }

        [System.Serializable]
        private class Wrapper<T>
        {
            public T[] items;
        }
    }
}
