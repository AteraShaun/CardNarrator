using System.Collections.Generic;

namespace CardNarrator.Core
{
    // 整局范围内的"仅一次"配方状态：记录已触发过的 once 配方 id，随存档持久化。
    // 新游戏为空；读档时由 SaveData.firedRecipes 恢复。
    public class RecipeRunState
    {
        readonly HashSet<string> _fired = new HashSet<string>();

        // 该配方是否已被用掉：仅对 once 配方有意义
        public bool IsSpent(RecipeData recipe)
            => recipe.Once && recipe.Id != null && _fired.Contains(recipe.Id);

        // 触发成功后记录（仅 once 配方会被记录）
        public void Mark(RecipeData recipe)
        {
            if (recipe.Once && recipe.Id != null)
                _fired.Add(recipe.Id);
        }

        public void Restore(IEnumerable<string> ids)
        {
            _fired.Clear();
            if (ids == null) return;
            foreach (var id in ids)
                if (!string.IsNullOrEmpty(id))
                    _fired.Add(id);
        }

        public List<string> Snapshot() => new List<string>(_fired);
    }
}
