using System.Collections.Generic;
using System.Linq;

namespace CardNarrator.Core
{
    // 效果列解析的共享实现：recipes.csv 与 hazards.csv 使用同一套"类型 参数"规则
    public static class EffectParser
    {
        public static EffectSpec Parse(string field, int line, string source)
        {
            var f = field.Trim();
            if (f.Length == 0) return null;
            int sp = f.IndexOfAny(new[] { ' ', '\t' });
            if (sp < 0)
                throw new ImportException($"{source} 第 {line} 行: 效果 '{f}' 缺少参数 (格式: 类型 参数)");
            var type = f.Substring(0, sp).Trim();
            var param = f.Substring(sp + 1).Trim();
            if (param.Length == 0)
                throw new ImportException($"{source} 第 {line} 行: 效果类型 '{type}' 缺少参数");
            return new EffectSpec { Type = type, Parameter = param };
        }
    }

    public class CardCsvParser
    {
        public List<CardData> Parse(string text)
        {
            var rows = Csv.ParseAll(text);
            var cards = new List<CardData>();
            var seen = new HashSet<int>();
            foreach (var row in rows)
            {
                if (row.Fields.Length > 0 && row.Fields[0] == "id") continue;
                if (row.Fields.Length < 4)
                    throw new ImportException($"cards.csv 第 {row.Line} 行: 需要 4 列 (id,name,image,description)，实际 {row.Fields.Length}");
                var id = Csv.ParseInt(row.Fields[0], row.Line, "卡牌 id");
                if (!seen.Add(id))
                    throw new ImportException($"cards.csv 第 {row.Line} 行: 卡牌 id {id} 重复");
                cards.Add(new CardData
                {
                    Id = id,
                    Name = row.Fields[1],
                    Image = row.Fields[2],
                    Description = row.Fields[3]
                });
            }
            return cards;
        }
    }

    public class RecipeCsvParser
    {
        public List<RecipeData> Parse(string text)
        {
            var rows = Csv.ParseAll(text);
            var recipes = new List<RecipeData>();
            var seenIds = new HashSet<string>();
            foreach (var row in rows)
            {
                if (row.Fields.Length > 0 && row.Fields[0] == "id") continue;
                if (row.Fields.Length < 5)
                    throw new ImportException($"recipes.csv 第 {row.Line} 行: 至少 5 列 (id,input,output,probability,once[,effect...])，实际 {row.Fields.Length}");
                var recipe = new RecipeData { SourceLine = row.Line };
                recipe.Id = row.Fields[0].Trim();
                if (recipe.Id.Length == 0)
                    throw new ImportException($"recipes.csv 第 {row.Line} 行: 配方 id 不能为空");
                if (!seenIds.Add(recipe.Id))
                    throw new ImportException($"recipes.csv 第 {row.Line} 行: 配方 id '{recipe.Id}' 重复");
                recipe.Inputs = Csv.ParseIdList(row.Fields[1], row.Line, "输入卡牌");
                recipe.Outputs = Csv.ParseIdList(row.Fields[2], row.Line, "输出卡牌");
                recipe.Probability = Csv.ParseInt(row.Fields[3], row.Line, "触发几率");
                if (recipe.Probability < 0 || recipe.Probability > 100)
                    throw new ImportException($"recipes.csv 第 {row.Line} 行: 触发几率必须在 0-100，实际 {recipe.Probability}");
                if (recipe.Inputs.Count == 0)
                    throw new ImportException($"recipes.csv 第 {row.Line} 行: 输入卡牌不能为空");
                var once = row.Fields[4].Trim();
                if (once == "1") recipe.Once = true;
                else if (once.Length > 0 && once != "0")
                    throw new ImportException($"recipes.csv 第 {row.Line} 行: once 必须是 0 或 1，实际 '{once}'");
                for (int i = 5; i < row.Fields.Length; i++)
                {
                    var spec = EffectParser.Parse(row.Fields[i], row.Line, "recipes.csv");
                    if (spec != null) recipe.Effects.Add(spec);
                }
                recipes.Add(recipe);
            }
            return recipes;
        }

    }

    public class HazardCsvParser
    {
        public List<HazardData> Parse(string text)
        {
            var rows = Csv.ParseAll(text);
            var hazards = new List<HazardData>();
            foreach (var row in rows)
            {
                if (row.Fields.Length > 0 && row.Fields[0] == "card_id") continue;
                if (row.Fields.Length < 8)
                    throw new ImportException($"hazards.csv 第 {row.Line} 行: 需要 8 列 (card_id,scope,threshold,probability,consume,output,effect_type,effect_param)，实际 {row.Fields.Length}");
                var h = new HazardData { SourceLine = row.Line };
                h.CardId = Csv.ParseInt(row.Fields[0], row.Line, "卡牌 id");
                switch (row.Fields[1].Trim().ToLowerInvariant())
                {
                    case "pile": h.Scope = HazardScope.Pile; break;
                    case "global": h.Scope = HazardScope.Global; break;
                    default:
                        throw new ImportException($"hazards.csv 第 {row.Line} 行: scope 必须是 pile 或 global，实际 '{row.Fields[1]}'");
                }
                h.Threshold = Csv.ParseInt(row.Fields[2], row.Line, "阈值");
                if (h.Threshold < 1)
                    throw new ImportException($"hazards.csv 第 {row.Line} 行: 阈值必须 ≥1，实际 {h.Threshold}");
                h.Probability = Csv.ParseInt(row.Fields[3], row.Line, "触发几率");
                if (h.Probability < 0 || h.Probability > 100)
                    throw new ImportException($"hazards.csv 第 {row.Line} 行: 触发几率必须在 0-100，实际 {h.Probability}");
                var consume = row.Fields[4].Trim();
                if (consume == "1") h.ConsumeOne = true;
                else if (consume.Length > 0 && consume != "0")
                    throw new ImportException($"hazards.csv 第 {row.Line} 行: consume 必须是 0 或 1，实际 '{consume}'");
                h.Outputs = Csv.ParseIdList(row.Fields[5], row.Line, "输出卡牌");
                // 第 7 列（索引 6）为 action（新格式）；旧格式无此列，默认 trigger
                int effectStart;
                if (row.Fields.Length >= 9)
                {
                    var action = row.Fields[6].Trim();
                    if (action.Length == 0 || action == "trigger") h.Action = HazardAction.Trigger;
                    else if (action == "remove_extra") h.Action = HazardAction.RemoveExtra;
                    else
                        throw new ImportException($"hazards.csv 第 {row.Line} 行: action 必须是 trigger 或 remove_extra，实际 '{action}'");
                    effectStart = 7;
                }
                else
                {
                    effectStart = 6;
                }
                // effect_type / effect_param 成对出现，可多对
                for (int i = effectStart; i < row.Fields.Length; i += 2)
                {
                    if (i + 1 >= row.Fields.Length)
                        throw new ImportException($"hazards.csv 第 {row.Line} 行: effect_param 缺失（effect_type/effect_param 必须成对）");
                    var spec = EffectParser.Parse($"{row.Fields[i]} {row.Fields[i + 1]}", row.Line, "hazards.csv");
                    if (spec != null) h.Effects.Add(spec);
                }
                if (h.Action == HazardAction.RemoveExtra)
                {
                    if (h.Scope != HazardScope.Global)
                        throw new ImportException($"hazards.csv 第 {row.Line} 行: remove_extra 只能用于 global 范围");
                    if (h.ConsumeOne || h.Outputs.Count > 0 || h.Effects.Count > 0)
                        throw new ImportException($"hazards.csv 第 {row.Line} 行: remove_extra 不能同时使用 consume/output/effect");
                }
                hazards.Add(h);
            }
            return hazards;
        }
    }

    public class InitialConfigParser
    {
        public List<int> Parse(string text)
        {
            var rows = Csv.ParseAll(text);
            if (rows.Count == 0) return new List<int>();
            var row = rows[0];
            var ids = new List<int>();
            foreach (var field in row.Fields)
            {
                if (field.Length == 0) continue;
                ids.Add(Csv.ParseInt(field, row.Line, "初始卡牌 id"));
            }
            return ids;
        }
    }

    public class EndingsCsvParser
    {
        public List<EndingData> Parse(string text)
        {
            var rows = Csv.ParseAll(text);
            var endings = new List<EndingData>();
            var seen = new HashSet<string>();
            foreach (var row in rows)
            {
                if (row.Fields.Length > 0 && row.Fields[0] == "id") continue;
                if (row.Fields.Length < 3)
                    throw new ImportException($"endings.csv 第 {row.Line} 行: 需要 3 列 (id,text,background_key)，实际 {row.Fields.Length}");
                var id = row.Fields[0];
                if (!seen.Add(id))
                    throw new ImportException($"endings.csv 第 {row.Line} 行: 结局 id '{id}' 重复");
                endings.Add(new EndingData
                {
                    Id = id,
                    Text = row.Fields[1],
                    BackgroundKey = row.Fields[2]
                });
            }
            return endings;
        }
    }

    public class GameDatabase
    {
        public Dictionary<int, CardData> Cards = new Dictionary<int, CardData>();
        public List<RecipeData> Recipes = new List<RecipeData>();
        public List<HazardData> Hazards = new List<HazardData>();
        public List<int> InitialCards = new List<int>();
        public Dictionary<string, EndingData> Endings = new Dictionary<string, EndingData>();

        public static GameDatabase Load(
            string cardsCsv, string recipesCsv, string hazardsCsv, string initialCsv, string endingsCsv)
        {
            var db = new GameDatabase();
            foreach (var c in new CardCsvParser().Parse(cardsCsv)) db.Cards.Add(c.Id, c);
            db.Recipes = new RecipeCsvParser().Parse(recipesCsv);
            db.Hazards = new HazardCsvParser().Parse(hazardsCsv);
            db.InitialCards = new InitialConfigParser().Parse(initialCsv);
            foreach (var e in new EndingsCsvParser().Parse(endingsCsv)) db.Endings.Add(e.Id, e);
            db.Validate();
            return db;
        }

        public void Validate()
        {
            // 交叉校验：配方引用的卡牌/结局必须存在，效果类型必须已知。
            // 错误信息都带 CSV 行号，手写表格配错时能直接定位。
            foreach (var r in Recipes)
            {
                foreach (var id in r.Inputs) RequireCard(id, r.SourceLine, "输入", "recipes.csv");
                foreach (var id in r.Outputs) RequireCard(id, r.SourceLine, "输出", "recipes.csv");
                ValidateEffects(r.Effects, r.SourceLine, "recipes.csv");
            }
            foreach (var h in Hazards)
            {
                RequireCard(h.CardId, h.SourceLine, "危险牌", "hazards.csv");
                foreach (var id in h.Outputs) RequireCard(id, h.SourceLine, "危险产出", "hazards.csv");
                ValidateEffects(h.Effects, h.SourceLine, "hazards.csv");
            }
            foreach (var id in InitialCards) RequireCard(id, 0, "初始", "initial.csv");
        }

        void ValidateEffects(List<EffectSpec> effects, int line, string source)
        {
            foreach (var e in effects)
            {
                if (e.Type == "death" || e.Type == "victory")
                {
                    if (!Endings.ContainsKey(e.Parameter))
                        throw new ImportException($"{source} 第 {line} 行: 结局 '{e.Parameter}' 在 endings.csv 中不存在");
                }
                else if (e.Type != "subtitle" && e.Type != "sound")
                {
                    throw new ImportException($"{source} 第 {line} 行: 未知效果类型 '{e.Type}'");
                }
            }
        }

        void RequireCard(int id, int line, string what, string source)
        {
            if (!Cards.ContainsKey(id))
                throw new ImportException($"{source} 第 {line} 行: {what}卡牌 id {id} 不存在");
        }

        public CardData GetCard(int id) => Cards[id];
    }
}
