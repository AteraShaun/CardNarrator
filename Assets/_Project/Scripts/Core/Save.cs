using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CardNarrator.Core
{
    [Serializable]
    public class PileState
    {
        public float x;
        public float y;
        public List<int> ids = new List<int>();

        public PileState() { }

        public PileState(Vector2 position, IReadOnlyList<int> ids)
        {
            x = position.x;
            y = position.y;
            this.ids.AddRange(ids);
        }
    }

    [Serializable]
    public class SaveData
    {
        public int turnNumber = 1;
        public List<PileState> piles = new List<PileState>();
    }

    public class SaveManager
    {
        public string Path { get; }

        public SaveManager(string path) => Path = path;

        public static SaveManager Default()
            => new SaveManager(System.IO.Path.Combine(Application.persistentDataPath, "card_narrator_save.json"));

        public bool Exists => File.Exists(Path);

        public void Save(SaveData data) => File.WriteAllText(Path, JsonUtility.ToJson(data));

        public SaveData Load() => JsonUtility.FromJson<SaveData>(File.ReadAllText(Path));

        public void Delete() { if (Exists) File.Delete(Path); }
    }
}
