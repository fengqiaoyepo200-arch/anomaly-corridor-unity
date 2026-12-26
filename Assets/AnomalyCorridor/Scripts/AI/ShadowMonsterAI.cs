using System.Collections.Generic;
using UnityEngine;

namespace AnomalyCorridor
{
    /// <summary>
    /// 悬疑微恐黑影怪物 AI（零血腥、过审友好）：
    /// - 基于 CorridorWaypoint 走廊图 BFS 寻路，零 NavMesh 依赖，手机与 WebGL 零卡顿；
    /// - 四态状态机：Patrol（巡逻） -> Investigate（听声调查） -> Chase（视野追逐） -> Stunned（强光/复活定身）；
    /// - 靠近玩家时动态驱动心跳音效与手机微震动。
    /// </summary>
    public class ShadowMonsterAI : MonoBehaviour
    {
        public enum State
        {
            Patrol,
            Investigate,
            Chase,
            Stunned
        }

        [Header("基础数值（会由当前 FloorConfig 自动覆盖）")]
        public float patrolSpeed = 2.4f;
        public float chaseSpeed = 4.5f;
        public float hearingRange = 11f;
        public float sightRange = 13f;
        public float catchDistance = 1.25f;
        public float loseSightDuration = 4.0f;

        [Header("引用")]
        public Transform playerTarget;
        public FlashlightController playerFlashlight;
        public List<CorridorWaypoint> allWaypoints = new List<CorridorWaypoint>();
        public Renderer[] eyeRenderers;

        public State CurrentState { get; private set; } = State.Patrol;
        public bool IsStunned => CurrentState == State.Stunned;

        private readonly Queue<CorridorWaypoint> _pathQueue = new Queue<CorridorWaypoint>();
        private CorridorWaypoint _currentGoalNode;
        private Vector3 _investigatePos;
        private float _stunTimer;
        private float _loseSightTimer;
        private float _repathTimer;
        private float _vibrateCooldown;
        private Vector3 _baseVisualScale;

        private void OnEnable()
        {
            FirstPersonController.OnNoiseEmitted += HandleNoiseHeard;
        }

        private void OnDisable()
        {
            FirstPersonController.OnNoiseEmitted -= HandleNoiseHeard;
        }

        private void Start()
        {
            _baseVisualScale = transform.localScale;
            if (playerTarget == null)
            {
                FirstPersonController fps = UIRuntimeHelper.FindSceneObject<FirstPersonController>();
                if (fps != null) playerTarget = fps.transform;
            }
            if (playerFlashlight == null)
            {
                playerFlashlight = UIRuntimeHelper.FindSceneObject<FlashlightController>();
            }
            PickNextPatrolPath();
        }

        public void ApplyFloorConfig(FloorConfig cfg)
        {
            if (cfg == null) return;
            patrolSpeed = cfg.monsterPatrolSpeed;
            chaseSpeed = cfg.monsterChaseSpeed;
            hearingRange = cfg.monsterHearingRange;
            sightRange = cfg.monsterSightRange;
        }

        public void Stun(float seconds)
        {
            CurrentState = State.Stunned;
            _stunTimer = Mathf.Max(_stunTimer, seconds);
            SetEyeGlow(new Color(0.25f, 0.55f, 0.95f));
        }

        /// <summary>
        /// 玩家看广告原地复活后调用：定身怪物并将其推离至最远巡逻点，避免刚复活立刻再次暴毙。
        /// </summary>
        public void RepelAfterRevive(float stunSeconds)
        {
            CorridorWaypoint farthest = FindFarthestWaypointFromPlayer();
            if (farthest != null)
            {
                Vector3 pos = farthest.transform.position;
                pos.y = transform.position.y;
                transform.position = pos;
            }

            _pathQueue.Clear();
            _currentGoalNode = null;
            Stun(stunSeconds);
        }

        private void Update()
        {
            if (Time.timeScale <= 0.001f || playerTarget == null) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            UpdateDangerFeedback();

            if (CurrentState == State.Stunned)
            {
                _stunTimer -= Time.deltaTime;
                // 定身抖动视觉反馈
                float jitter = Mathf.Sin(Time.time * 42f) * 0.04f;
                transform.localScale = _baseVisualScale + new Vector3(jitter, -jitter, jitter);
                if (_stunTimer <= 0f)
                {
                    transform.localScale = _baseVisualScale;
                    CurrentState = State.Patrol;
                    SetEyeGlow(new Color(0.95f, 0.18f, 0.18f));
                    PickNextPatrolPath();
                }
                return;
            }

            bool seesPlayer = CanSeePlayer();
            if (seesPlayer)
            {
                if (CurrentState != State.Chase)
                {
                    CurrentState = State.Chase;
                    SetEyeGlow(new Color(1f, 0.05f, 0.05f) * 2.5f);
                }
                _loseSightTimer = loseSightDuration;
            }
            else if (CurrentState == State.Chase)
            {
                _loseSightTimer -= Time.deltaTime;
                if (_loseSightTimer <= 0f)
                {
                    CurrentState = State.Patrol;
                    SetEyeGlow(new Color(0.95f, 0.18f, 0.18f));
                    PickNextPatrolPath();
                }
            }

            switch (CurrentState)
            {
                case State.Chase:
                    TickChase(seesPlayer);
                    break;
                case State.Investigate:
                    TickInvestigate();
                    break;
                case State.Patrol:
                    TickPatrol();
                    break;
            }

            // 抓捕判定
            Vector3 flatDelta = playerTarget.position - transform.position;
            flatDelta.y = 0f;
            if (flatDelta.magnitude <= catchDistance)
            {
                ProceduralHorrorAudio.Instance?.PlayCaughtSting();
                GameManager.Instance?.TriggerPlayerCaught();
            }
        }

        private void TickChase(bool directSight)
        {
            if (directSight)
            {
                MoveToward(playerTarget.position, chaseSpeed);
                return;
            }

            _repathTimer -= Time.deltaTime;
            if (_repathTimer <= 0f)
            {
                _repathTimer = 0.65f;
                BuildPathToPosition(playerTarget.position);
            }
            FollowPath(chaseSpeed);
        }

        private void TickInvestigate()
        {
            if (!FollowPath(patrolSpeed * 1.25f))
            {
                Vector3 toTarget = _investigatePos - transform.position;
                toTarget.y = 0f;
                if (toTarget.magnitude > 0.8f)
                {
                    MoveToward(_investigatePos, patrolSpeed * 1.15f);
                }
                else
                {
                    CurrentState = State.Patrol;
                    PickNextPatrolPath();
                }
            }
        }

        private void TickPatrol()
        {
            if (!FollowPath(patrolSpeed))
            {
                PickNextPatrolPath();
            }
        }

        private bool FollowPath(float speed)
        {
            if (_currentGoalNode == null)
            {
                if (_pathQueue.Count == 0) return false;
                _currentGoalNode = _pathQueue.Dequeue();
            }

            Vector3 target = _currentGoalNode.transform.position;
            Vector3 delta = target - transform.position;
            delta.y = 0f;

            if (delta.magnitude < 0.45f)
            {
                _currentGoalNode = _pathQueue.Count > 0 ? _pathQueue.Dequeue() : null;
                return _currentGoalNode != null;
            }

            MoveToward(target, speed);
            return true;
        }

        private void MoveToward(Vector3 worldPos, float speed)
        {
            Vector3 dir = worldPos - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) return;

            Vector3 norm = dir.normalized;
            transform.position += norm * (speed * Time.deltaTime);

            Quaternion targetRot = Quaternion.LookRotation(norm, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 8f);
        }

        private void HandleNoiseHeard(Vector3 noisePos, float noiseRadius)
        {
            if (CurrentState == State.Stunned || CurrentState == State.Chase) return;

            float dist = Vector3.Distance(transform.position, noisePos);
            float effectiveRange = Mathf.Max(hearingRange, noiseRadius);
            if (dist <= effectiveRange)
            {
                _investigatePos = noisePos;
                CurrentState = State.Investigate;
                BuildPathToPosition(noisePos);
            }
        }

        private bool CanSeePlayer()
        {
            Vector3 eyeOrigin = transform.position + Vector3.up * 1.55f;
            Vector3 playerEye = playerTarget.position + Vector3.up * 1.35f;
            Vector3 toPlayer = playerEye - eyeOrigin;
            float dist = toPlayer.magnitude;

            // 玩家开手电筒会显著增加暴露距离，形成经典手电筒博弈
            bool lightOn = playerFlashlight != null && playerFlashlight.IsLightOn;
            float effectiveSight = lightOn ? sightRange * 1.35f : sightRange * 0.72f;
            if (dist > effectiveSight) return false;

            float angle = Vector3.Angle(transform.forward, toPlayer.normalized);
            if (angle > 78f && dist > 3.2f) return false;

            if (Physics.Raycast(eyeOrigin, toPlayer.normalized, out RaycastHit hit, dist))
            {
                return hit.transform == playerTarget || hit.transform.IsChildOf(playerTarget);
            }
            return true;
        }

        private void UpdateDangerFeedback()
        {
            if (CurrentState == State.Stunned)
            {
                ProceduralHorrorAudio.Instance?.UpdateDangerHeartbeat(0f);
                return;
            }

            float dist = Vector3.Distance(transform.position, playerTarget.position);
            float danger01 = Mathf.Clamp01(1f - (dist - 1.5f) / 13f);
            ProceduralHorrorAudio.Instance?.UpdateDangerHeartbeat(danger01);

            _vibrateCooldown -= Time.deltaTime;
            if (danger01 > 0.72f && _vibrateCooldown <= 0f)
            {
                _vibrateCooldown = 1.6f;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
                Handheld.Vibrate();
#endif
            }
        }

        private void PickNextPatrolPath()
        {
            if (allWaypoints == null || allWaypoints.Count == 0) return;
            CorridorWaypoint randomGoal = allWaypoints[Random.Range(0, allWaypoints.Count)];
            BuildPathToNode(randomGoal);
        }

        private void BuildPathToPosition(Vector3 worldPos)
        {
            CorridorWaypoint goal = FindNearestWaypoint(worldPos);
            if (goal != null) BuildPathToNode(goal);
        }

        private void BuildPathToNode(CorridorWaypoint goal)
        {
            _pathQueue.Clear();
            _currentGoalNode = null;

            CorridorWaypoint start = FindNearestWaypoint(transform.position);
            if (start == null || goal == null) return;
            if (start == goal)
            {
                _pathQueue.Enqueue(goal);
                return;
            }

            // 轻量 BFS 求走廊最短路径
            Queue<CorridorWaypoint> frontier = new Queue<CorridorWaypoint>();
            Dictionary<CorridorWaypoint, CorridorWaypoint> cameFrom = new Dictionary<CorridorWaypoint, CorridorWaypoint>();

            frontier.Enqueue(start);
            cameFrom[start] = null;

            while (frontier.Count > 0)
            {
                CorridorWaypoint current = frontier.Dequeue();
                if (current == goal) break;

                if (current.neighbors == null) continue;
                foreach (CorridorWaypoint next in current.neighbors)
                {
                    if (next == null || cameFrom.ContainsKey(next)) continue;
                    cameFrom[next] = current;
                    frontier.Enqueue(next);
                }
            }

            if (!cameFrom.ContainsKey(goal))
            {
                _pathQueue.Enqueue(goal);
                return;
            }

            List<CorridorWaypoint> reversed = new List<CorridorWaypoint>();
            CorridorWaypoint step = goal;
            while (step != null && step != start)
            {
                reversed.Add(step);
                step = cameFrom[step];
            }
            reversed.Reverse();

            foreach (CorridorWaypoint node in reversed)
            {
                _pathQueue.Enqueue(node);
            }
        }

        private CorridorWaypoint FindNearestWaypoint(Vector3 pos)
        {
            CorridorWaypoint best = null;
            float bestSqr = float.MaxValue;
            foreach (CorridorWaypoint wp in allWaypoints)
            {
                if (wp == null) continue;
                float d = (wp.transform.position - pos).sqrMagnitude;
                if (d < bestSqr)
                {
                    bestSqr = d;
                    best = wp;
                }
            }
            return best;
        }

        private CorridorWaypoint FindFarthestWaypointFromPlayer()
        {
            if (playerTarget == null) return null;
            CorridorWaypoint best = null;
            float bestSqr = -1f;
            foreach (CorridorWaypoint wp in allWaypoints)
            {
                if (wp == null) continue;
                float d = (wp.transform.position - playerTarget.position).sqrMagnitude;
                if (d > bestSqr)
                {
                    bestSqr = d;
                    best = wp;
                }
            }
            return best;
        }

        private void SetEyeGlow(Color c)
        {
            if (eyeRenderers == null) return;
            foreach (Renderer r in eyeRenderers)
            {
                if (r == null || r.material == null) continue;
                if (r.material.HasProperty("_BaseColor")) r.material.SetColor("_BaseColor", c);
                if (r.material.HasProperty("_Color")) r.material.SetColor("_Color", c);
                if (r.material.HasProperty("_EmissionColor")) r.material.SetColor("_EmissionColor", c * 2.2f);
            }
        }
    }
}
