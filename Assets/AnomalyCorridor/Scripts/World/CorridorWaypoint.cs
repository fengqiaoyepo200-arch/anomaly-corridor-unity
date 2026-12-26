using System.Collections.Generic;
using UnityEngine;

namespace AnomalyCorridor
{
    /// <summary>
    /// 走廊寻路图节点：替代 NavMesh，零烘焙依赖、兼容 Unity 2022.3 / 团结引擎 / Unity 6 及 WebGL 小游戏。
    /// </summary>
    public class CorridorWaypoint : MonoBehaviour
    {
        public List<CorridorWaypoint> neighbors = new List<CorridorWaypoint>();

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawSphere(transform.position, 0.25f);
            if (neighbors == null) return;
            foreach (CorridorWaypoint n in neighbors)
            {
                if (n != null) Gizmos.DrawLine(transform.position, n.transform.position);
            }
        }
    }
}
