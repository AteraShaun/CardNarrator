using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using CardNarrator.Core;

namespace CardNarrator.Editor
{
    // 手改 CSV 后的一键刷新工具（菜单 Card Narrator → Refresh CSV Data）：
    // 1. 把文件统一转成 UTF-8（带 BOM），无论你用记事本/Excel 存成了 GBK 还是 UTF-8；
    // 2. 强制 Unity 重新导入，游戏立刻读取到新内容；
    // 3. 立即跑一遍数据校验，错误行号直接打印到 Console。
    public static class CsvRefresher
    {
        const string DataDir = "Assets/_Project/Resources/Data";
        static readonly string[] Files =
        {
            "cards.csv", "recipes.csv", "hazards.csv", "endings.csv", "initial.csv"
        };

        [MenuItem("Card Narrator/Refresh CSV Data")]
        public static void RefreshAll()
        {
            foreach (var name in Files)
                NormalizeAndImport(Path.Combine(DataDir, name).Replace('\\', '/'));
            Validate();
        }

        static void NormalizeAndImport(string path)
        {
            var bytes = File.ReadAllBytes(path);
            var text = TryDecodeUtf8(bytes) ?? DecodeGbk(bytes);
            // 剥掉解码后可能残留的 BOM 字符，再统一以 UTF-8(BOM) 写回
            if (text.Length > 0 && text[0] == '\uFEFF')
                text = text.Substring(1);
            File.WriteAllText(path, text, new UTF8Encoding(true));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            Debug.Log($"[CsvRefresher] 已刷新 {Path.GetFileName(path)}");
        }

        // 严格 UTF-8 解码：失败返回 null（说明文件是其他编码）
        static string TryDecodeUtf8(byte[] bytes)
        {
            try
            {
                return new UTF8Encoding(false, true).GetString(bytes);
            }
            catch (DecoderFallbackException)
            {
                return null;
            }
        }

        // 按简体中文代码页 936（GBK）解码
        static string DecodeGbk(byte[] bytes)
            => Encoding.GetEncoding(936).GetString(bytes);

        static void Validate()
        {
            TextAsset Load(string name)
                => AssetDatabase.LoadAssetAtPath<TextAsset>($"{DataDir}/{name}");
            try
            {
                var db = GameDatabase.Load(
                    Load("cards.csv")?.text ?? "",
                    Load("recipes.csv")?.text ?? "",
                    Load("hazards.csv")?.text ?? "",
                    Load("initial.csv")?.text ?? "",
                    Load("endings.csv")?.text ?? "");
                Debug.Log($"[CsvRefresher] 校验通过：{db.Cards.Count} 张卡、" +
                          $"{db.Recipes.Count} 条配方、{db.Hazards.Count} 条 hazard、" +
                          $"{db.Endings.Count} 个结局、初始 {db.InitialCards.Count} 张");
            }
            catch (ImportException ex)
            {
                Debug.LogError("[CsvRefresher] 数据校验失败：\n" + ex.Message);
            }
        }
    }
}
