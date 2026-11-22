using System.Collections.Generic;
using UnityEngine;

namespace CardNarrator.Core
{
    // 落点裁决：纯函数，不碰棋盘状态，便于单元测试。
    // 优先级：其他堆吸附 > 自身堆取消 > 桌面成堆 > 弹回。
    public enum DropAction { StackOntoPile, NewPile, Reject }

    public struct DropDecision
    {
        public DropAction Action;
        public int TargetPile;
        public Vector2 Anchor;
    }

    public static class DropResolver
    {
        // 落点距某堆堆顶卡小于该距离即吸附入堆
        public const float SnapRadius = 150f;

        public static DropDecision Resolve(
            IReadOnlyList<Pile> piles, int fromPile, int fromIndex,
            Vector2 dropPoint, Vector2 tableHalf)
        {
            // 1. 其他堆：距其堆顶卡最近且小于吸附半径 → 入堆
            int best = -1;
            float bestD = SnapRadius;
            for (int i = 0; i < piles.Count; i++)
            {
                if (i == fromPile) continue;
                float d = Vector2.Distance(piles[i].TopPosition, dropPoint);
                if (d < bestD) { bestD = d; best = i; }
            }
            if (best >= 0)
                return new DropDecision { Action = DropAction.StackOntoPile, TargetPile = best };

            // 2. 拖回自己堆附近 = 取消，还原（不被上一步覆盖，因为其他堆优先）
            float selfD = Vector2.Distance(piles[fromPile].TopPosition, dropPoint);
            if (selfD < SnapRadius)
                return new DropDecision { Action = DropAction.Reject };

            // 3. 桌面范围内 → 落成新堆（锚点夹取进范围）
            if (Mathf.Abs(dropPoint.x) <= tableHalf.x && Mathf.Abs(dropPoint.y) <= tableHalf.y)
            {
                var anchor = new Vector2(
                    Mathf.Clamp(dropPoint.x, -tableHalf.x, tableHalf.x),
                    Mathf.Clamp(dropPoint.y, -tableHalf.y, tableHalf.y));
                return new DropDecision { Action = DropAction.NewPile, Anchor = anchor };
            }

            // 4. 超出桌面 → 弹回
            return new DropDecision { Action = DropAction.Reject };
        }
    }
}
