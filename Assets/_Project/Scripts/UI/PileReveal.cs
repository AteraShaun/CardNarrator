using System.Collections.Generic;
using CardNarrator.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CardNarrator.UI
{
    // 只在回合结算前后比较牌堆引用。配方产出创建新堆，事件在原堆中增删卡牌。
    public sealed class PileReveal : MonoBehaviour
    {
        public Sprite Smoke;
        [Min(0.1f)] public float Duration = 0.78f;
        readonly HashSet<Pile> _before = new HashSet<Pile>();
        readonly List<Image> _clouds = new List<Image>();
        readonly List<Wave> _waves = new List<Wave>();
        int _used;

        struct Wave
        {
            public List<CardView> Cards;
            public int Cloud, CloudCount;
            public Vector2 Origin;
        }

        float _started;

        public void Capture(IReadOnlyList<Pile> piles)
        {
            Finish();
            _before.Clear();
            _before.UnionWith(piles);
        }

        public void PlayRecipeOutputs(IReadOnlyList<Pile> piles, List<List<CardView>> views)
        {
            _started = Time.unscaledTime;
            for (int p = 0; p < piles.Count; p++)
            {
                var pile = piles[p];
                if (!_before.Contains(pile)) Begin(pile.Position, views[p]);
            }
            _before.Clear();
        }

        void Begin(Vector2 origin, List<CardView> cards)
        {
            var wave = new Wave
            {
                Cards = cards, Cloud = _used,
                CloudCount = Mathf.Clamp(cards.Count + 2, 4, 12),
                Origin = origin
            };
            for (int i = 0; i < wave.CloudCount; i++)
            {
                if (_used == _clouds.Count)
                {
                    var go = new GameObject("Smoke", typeof(RectTransform), typeof(Image));
                    go.transform.SetParent(transform, false);
                    var image = go.GetComponent<Image>();
                    image.sprite = Smoke;
                    image.raycastTarget = false;
                    _clouds.Add(image);
                }
                _clouds[_used++].gameObject.SetActive(true);
            }
            _waves.Add(wave);
            Draw(wave, 0f);
        }

        void Update()
        {
            if (_waves.Count == 0) return;
            float t = Mathf.Clamp01((Time.unscaledTime - _started) / Duration);
            foreach (var wave in _waves) Draw(wave, t);
            if (t >= 1f) Clear();
        }

        void Draw(Wave wave, float t)
        {
            int last = wave.Cards.Count - 1;
            for (int i = 0; i <= last; i++)
            {
                float delay = 0.06f + 0.21f * i / Mathf.Max(1, last);
                wave.Cards[i].SetReveal(Mathf.SmoothStep(0f, 1f, (t - delay) / 0.52f));
            }

            // 一簇烟覆盖牌面，分层向两边卷起。位置和转速确定，不使用游戏的随机数。
            for (int i = 0; i < wave.CloudCount; i++)
            {
                var cloud = _clouds[wave.Cloud + i];
                float along = (float)i / (wave.CloudCount - 1);
                float side = i % 2 == 0 ? -1f : 1f;
                float rise = Mathf.Clamp01(t * (1f + (i % 3) * 0.1f));
                float size = (200f + 28f * (i % 3)) * (1f + 0.48f * rise);
                var rt = cloud.rectTransform;
                rt.sizeDelta = Vector2.one * size;
                rt.anchoredPosition = wave.Origin + new Vector2(
                    side * (16f + (67f + 13f * (i % 4)) * rise),
                    76f - along * (152f + Mathf.Max(0, last) * PileLayout.NameStripHeight) + 115f * rise * rise);
                rt.localRotation = Quaternion.Euler(0, 0, i * 113f + side * 46f * rise);
                float alpha = 1f - Mathf.SmoothStep(0f, 1f, (rise - 0.18f) / 0.82f);
                cloud.color = new Color(0.61f, 0.64f, 0.68f, alpha);
            }
        }

        // 合成动画未结束就开始拖动时先归位。
        public void Finish()
        {
            foreach (var wave in _waves)
                foreach (var card in wave.Cards) card.SetReveal(1f);
            Clear();
        }

        public void Clear()
        {
            _waves.Clear();
            while (_used > 0) _clouds[--_used].gameObject.SetActive(false);
        }
    }
}
