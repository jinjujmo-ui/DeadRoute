using System;
using UnityEngine;

namespace DeadRoute
{
    [Serializable]
    public class Story
    {
        [Serializable] public class Line { public string actor, mood, text; }
        [Serializable] public class Block { public string id; public Line[] lines; }
        public Block[] events;

        public Line[] this[string key] => Array.Find(events, item => item.id == key).lines;
        public static Story Load() => JsonUtility.FromJson<Story>(Resources.Load<TextAsset>("RouteStory").text);
    }
}
