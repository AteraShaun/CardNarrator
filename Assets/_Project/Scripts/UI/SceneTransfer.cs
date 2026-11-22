namespace CardNarrator.UI
{
    // 跨场景传递参数（静态类，切场景不销毁）：
    // 是否读档继续、以及本局触发的结局 id。
    public static class SceneTransfer
    {
        public static bool ContinueFromSave;
        public static string EndingId;
    }
}
