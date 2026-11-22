using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CardNarrator.Core
{
    [Serializable]
    public class PileState
    {
        public List<int> ids = new List<int>();
        public List<Vector2> positions = new List<Vector2>();

        public PileState() { }

        public PileState(IReadOnlyList<PileCard> cards)
        {
            foreach (var c in cards)
            {
                ids.Add(c.Id);
                positions.Add(c.Position);
            }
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

        // 游戏内统一用这个默认档（持久化目录下的 JSON）
        public static SaveManager Default()
            => new SaveManager(System.IO.Path.Combine(Application.persistentDataPath, "card_narrator_save.json"));

        public bool Exists => File.Exists(Path);

        // 格式是否完整可用：存在、可解析、每堆 positions 与 ids 数量一致且非空。
        // 旧格式（只有 x/y 锚点、无逐卡位置）会被判为无效。
        public bool IsValid()
        {
            if (!Exists) return false;
            try
            {
                var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(Path));
                return data != null && IsWellFormed(data);
            }
            catch { return false; }
        }

        // 每回合结束由 GameController 调用；触发结局时删除存档
        public void Save(SaveData data) => File.WriteAllText(Path, JsonUtility.ToJson(data));

        // 读取合法存档；旧格式或损坏的档直接删除并返回 null（旧档作废）
        public SaveData Load()
        {
            if (!Exists) return null;
            try
            {
                var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(Path));
                if (data == null || !IsWellFormed(data))
                {
                    Delete();
                    return null;
                }
                return data;
            }
            catch
            {
                Delete();
                return null;
            }
        }

        static bool IsWellFormed(SaveData data)
        {
            if (data.piles == null) return false;
            foreach (var ps in data.piles)
            {
                if (ps.ids == null || ps.positions == null) return false;
                if (ps.ids.Count == 0 || ps.ids.Count != ps.positions.Count) return false;
            }
            return true;
        }

        public void Delete() { if (Exists) File.Delete(Path); }
    }
}
