using System.Collections.Generic;
using UnityEngine;

namespace AnomalyCorridor
{
    /// <summary>
    /// 基于 7x7 网格的零穿模走廊关卡生成器：
    /// 依据 FloorConfig 自动生成带程序化污渍纹理的回字形走廊、可开合侧室房门、
    /// 闪烁荧光灯管、门禁卡、逃生门、黑影怪物与完整寻路图。
    /// </summary>
    public class CorridorLevelGenerator : MonoBehaviour
    {
        public const float CellSize = 4.0f;
        public const float WallHeight = 3.4f;

        [Header("可选自定义替换资源（后期换皮直接拖模型/贴图即可）")]
        public Texture2D customWallTexture;
        public Texture2D customFloorTexture;
        public GameObject customMonsterPrefab;

        public GameObject CurrentLevelRoot { get; private set; }
        public ExitDoor CurrentExitDoor { get; private set; }
        public ShadowMonsterAI CurrentMonster { get; private set; }
        public Vector3 PlayerSpawnPosition { get; private set; }
        public Quaternion PlayerSpawnRotation { get; private set; }

        private enum CellType
        {
            Wall = 0,
            Corridor = 1,
            Room = 2
        }

        public void ClearLevel()
        {
            if (CurrentLevelRoot != null)
            {
                Destroy(CurrentLevelRoot);
                CurrentLevelRoot = null;
            }
            CurrentExitDoor = null;
            CurrentMonster = null;
        }

        public void GenerateFloor(FloorConfig config, Transform playerTransform, FlashlightController flashlight)
        {
            ClearLevel();

            CurrentLevelRoot = new GameObject($"FloorRoot_{config.floorId}");
            CurrentLevelRoot.transform.SetParent(transform, false);

            // 应用本层视觉氛围（保证手机端高可读性，不做死黑反光）
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = config.ambientColor;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = config.fogColor;
            RenderSettings.fogDensity = config.fogDensity;

            // 生成微污渍程序化贴图，让白盒秒变复古 VHS/PS2 独立微恐质感
            Texture2D wallTex = customWallTexture != null ? customWallTexture : CreateProceduralGrimeTexture(config.wallColor, 128, config.layoutSeed, true);
            Texture2D floorTex = customFloorTexture != null ? customFloorTexture : CreateProceduralGrimeTexture(config.floorColor, 128, config.layoutSeed + 17, false);

            Material wallMat = UIRuntimeHelper.CreateSafeLitMaterial(Color.white, 0.14f);
            wallMat.mainTexture = wallTex;
            if (wallMat.HasProperty("_BaseMap")) wallMat.SetTexture("_BaseMap", wallTex);
            Material floorMat = UIRuntimeHelper.CreateSafeLitMaterial(Color.white, 0.28f);
            floorMat.mainTexture = floorTex;
            if (floorMat.HasProperty("_BaseMap")) floorMat.SetTexture("_BaseMap", floorTex);
            Material ceilingMat = UIRuntimeHelper.CreateSafeLitMaterial(config.ceilingColor, 0.08f);
            Material doorMat = UIRuntimeHelper.CreateSafeLitMaterial(new Color(0.24f, 0.17f, 0.13f), 0.25f);
            Material frameMat = UIRuntimeHelper.CreateSafeLitMaterial(new Color(0.12f, 0.12f, 0.13f), 0.3f);

            // 7x7 回字形 + 4 个侧室网格；高楼层额外打通中心交叉室增加压迫感
            int size = 7;
            CellType[,] grid = new CellType[size, size];
            for (int x = 1; x <= 5; x++)
            {
                grid[x, 1] = CellType.Corridor;
                grid[x, 5] = CellType.Corridor;
            }
            for (int z = 1; z <= 5; z++)
            {
                grid[1, z] = CellType.Corridor;
                grid[5, z] = CellType.Corridor;
            }

            grid[3, 4] = CellType.Room; // 北侧室
            grid[3, 2] = CellType.Room; // 南侧室
            grid[2, 3] = CellType.Room; // 西侧室
            grid[4, 3] = CellType.Room; // 东侧室

            if (config.floorIndex >= 2)
            {
                grid[3, 3] = CellType.Corridor; // 高楼层开放中心穿堂，可四向绕怪也更惊险
            }

            // 构建墙体、地板、天花板和寻路节点
            CorridorWaypoint[,] waypoints = new CorridorWaypoint[size, size];
            List<CorridorWaypoint> allWaypoints = new List<CorridorWaypoint>();
            Transform geoParent = new GameObject("Geometry").transform;
            geoParent.SetParent(CurrentLevelRoot.transform, false);

            Transform wpParent = new GameObject("Waypoints").transform;
            wpParent.SetParent(CurrentLevelRoot.transform, false);

            for (int x = 0; x < size; x++)
            {
                for (int z = 0; z < size; z++)
                {
                    Vector3 center = GridToWorld(x, z);
                    if (grid[x, z] == CellType.Wall)
                    {
                        if (HasWalkableNeighbor(grid, size, x, z))
                        {
                            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                            wall.name = $"Wall_{x}_{z}";
                            wall.transform.SetParent(geoParent, false);
                            wall.transform.position = center + Vector3.up * (WallHeight * 0.5f);
                            wall.transform.localScale = new Vector3(CellSize, WallHeight, CellSize);
                            wall.GetComponent<Renderer>().sharedMaterial = wallMat;
                        }
                    }
                    else
                    {
                        // 地板
                        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        floor.name = $"Floor_{x}_{z}";
                        floor.transform.SetParent(geoParent, false);
                        floor.transform.position = center + Vector3.down * 0.1f;
                        floor.transform.localScale = new Vector3(CellSize, 0.2f, CellSize);
                        floor.GetComponent<Renderer>().sharedMaterial = floorMat;

                        // 天花板
                        GameObject ceil = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        ceil.name = $"Ceiling_{x}_{z}";
                        ceil.transform.SetParent(geoParent, false);
                        ceil.transform.position = center + Vector3.up * (WallHeight + 0.1f);
                        ceil.transform.localScale = new Vector3(CellSize, 0.2f, CellSize);
                        ceil.GetComponent<Renderer>().sharedMaterial = ceilingMat;

                        // 寻路节点
                        GameObject wpGo = new GameObject($"WP_{x}_{z}");
                        wpGo.transform.SetParent(wpParent, false);
                        wpGo.transform.position = center + Vector3.up * 0.1f;
                        CorridorWaypoint wp = wpGo.AddComponent<CorridorWaypoint>();
                        waypoints[x, z] = wp;
                        allWaypoints.Add(wp);
                    }
                }
            }

            // 连接相邻寻路节点
            int[] dx = { 1, -1, 0, 0 };
            int[] dz = { 0, 0, 1, -1 };
            for (int x = 0; x < size; x++)
            {
                for (int z = 0; z < size; z++)
                {
                    if (waypoints[x, z] == null) continue;
                    for (int i = 0; i < 4; i++)
                    {
                        int nx = x + dx[i];
                        int nz = z + dz[i];
                        if (nx >= 0 && nx < size && nz >= 0 && nz < size && waypoints[nx, nz] != null)
                        {
                            waypoints[x, z].neighbors.Add(waypoints[nx, nz]);
                        }
                    }
                }
            }

            // 在 4 个侧室入口放置可开关木门与门框
            Transform doorsParent = new GameObject("Doors").transform;
            doorsParent.SetParent(CurrentLevelRoot.transform, false);
            BuildDoorway(doorsParent, GridToWorld(3, 4) + Vector3.forward * (CellSize * 0.5f), 0f, doorMat, frameMat);
            BuildDoorway(doorsParent, GridToWorld(3, 2) + Vector3.back * (CellSize * 0.5f), 180f, doorMat, frameMat);
            BuildDoorway(doorsParent, GridToWorld(2, 3) + Vector3.left * (CellSize * 0.5f), -90f, doorMat, frameMat);
            BuildDoorway(doorsParent, GridToWorld(4, 3) + Vector3.right * (CellSize * 0.5f), 90f, doorMat, frameMat);

            // 放置 4 盏老旧闪烁荧光灯管（仅在四角挂 PointLight，严格控制移动端像素光照数量）
            Transform lightsParent = new GameObject("Lights").transform;
            lightsParent.SetParent(CurrentLevelRoot.transform, false);
            Vector2Int[] lightCells = { new Vector2Int(1, 3), new Vector2Int(5, 3), new Vector2Int(3, 5), new Vector2Int(3, 1) };
            for (int i = 0; i < lightCells.Length; i++)
            {
                BuildFlickeringFixture(lightsParent, GridToWorld(lightCells[i].x, lightCells[i].y), config.corridorLightColor, i % 2 == 0 ? 0.14f : 0.05f);
            }

            // 放置东北角逃生安全门
            CurrentExitDoor = BuildExitDoor(CurrentLevelRoot.transform, GridToWorld(5, 5) + Vector3.forward * (CellSize * 0.48f), frameMat);

            // 按关卡种子随机摆放门禁卡
            SpawnKeycards(CurrentLevelRoot.transform, config);

            // 记录玩家出生点（西南角，面向东侧走廊）
            PlayerSpawnPosition = GridToWorld(1, 1) + Vector3.up * 0.15f;
            PlayerSpawnRotation = Quaternion.Euler(0f, 90f, 0f);

            // 生成黑影怪物（位于西北角，远离出生点）
            CurrentMonster = SpawnShadowMonster(CurrentLevelRoot.transform, GridToWorld(1, 5), config, playerTransform, flashlight, allWaypoints);
        }

        private void BuildDoorway(Transform parent, Vector3 wallPos, float yaw, Material doorMat, Material frameMat)
        {
            GameObject root = new GameObject($"Doorway_{yaw}");
            root.transform.SetParent(parent, false);
            root.transform.position = wallPos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            // 左右门垛，中间留出 1.5m 门洞
            CreateStaticBox(root.transform, "SideLeft", new Vector3(-1.375f, WallHeight * 0.5f, 0f), new Vector3(1.25f, WallHeight, 0.28f), frameMat);
            CreateStaticBox(root.transform, "SideRight", new Vector3(1.375f, WallHeight * 0.5f, 0f), new Vector3(1.25f, WallHeight, 0.28f), frameMat);
            CreateStaticBox(root.transform, "Header", new Vector3(0f, 2.95f, 0f), new Vector3(1.5f, 0.9f, 0.28f), frameMat);

            // 门轴与门板
            GameObject hinge = new GameObject("DoorHinge");
            hinge.transform.SetParent(root.transform, false);
            hinge.transform.localPosition = new Vector3(-0.74f, 0f, 0f);

            GameObject leaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leaf.name = "DoorLeaf";
            leaf.transform.SetParent(hinge.transform, false);
            leaf.transform.localPosition = new Vector3(0.74f, 1.24f, 0f);
            leaf.transform.localScale = new Vector3(1.46f, 2.48f, 0.10f);
            leaf.GetComponent<Renderer>().sharedMaterial = doorMat;

            InteractableDoor door = leaf.AddComponent<InteractableDoor>();
            door.hingePivot = hinge.transform;
        }

        private ExitDoor BuildExitDoor(Transform parent, Vector3 pos, Material frameMat)
        {
            GameObject root = new GameObject("ExitDoor");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            Material exitDoorMat = UIRuntimeHelper.CreateSafeLitMaterial(new Color(0.14f, 0.18f, 0.16f), 0.35f);
            GameObject panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panel.name = "ExitDoorPanel";
            panel.transform.SetParent(root.transform, false);
            panel.transform.localPosition = new Vector3(0f, 1.35f, 0f);
            panel.transform.localScale = new Vector3(1.9f, 2.7f, 0.24f);
            panel.GetComponent<Renderer>().sharedMaterial = exitDoorMat;

            Material signMat = UIRuntimeHelper.CreateSafeLitMaterial(new Color(0.95f, 0.2f, 0.18f), 0.2f, new Color(0.95f, 0.2f, 0.18f) * 2.2f);
            GameObject sign = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sign.name = "ExitIndicatorSign";
            sign.transform.SetParent(root.transform, false);
            sign.transform.localPosition = new Vector3(0f, 2.95f, -0.15f);
            sign.transform.localScale = new Vector3(1.1f, 0.28f, 0.12f);
            Destroy(sign.GetComponent<Collider>());
            Renderer signRend = sign.GetComponent<Renderer>();
            signRend.material = signMat;

            GameObject lightGo = new GameObject("ExitStatusLight");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 2.85f, -0.6f);
            Light exitLight = lightGo.AddComponent<Light>();
            exitLight.type = LightType.Point;
            exitLight.color = new Color(0.95f, 0.2f, 0.18f);
            exitLight.range = 6.5f;
            exitLight.intensity = 1.9f;
            exitLight.shadows = LightShadows.None;

            ExitDoor exitDoor = panel.AddComponent<ExitDoor>();
            exitDoor.statusLight = exitLight;
            exitDoor.indicatorRenderer = signRend;
            return exitDoor;
        }

        private void BuildFlickeringFixture(Transform parent, Vector3 cellCenter, Color lightColor, float flickerChance)
        {
            GameObject fixture = new GameObject("FluorescentFixture");
            fixture.transform.SetParent(parent, false);
            fixture.transform.position = cellCenter + Vector3.up * (WallHeight - 0.08f);

            GameObject tube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tube.name = "Tube";
            tube.transform.SetParent(fixture.transform, false);
            tube.transform.localScale = new Vector3(1.3f, 0.06f, 0.12f);
            Destroy(tube.GetComponent<Collider>());
            Renderer tubeRend = tube.GetComponent<Renderer>();
            tubeRend.material = UIRuntimeHelper.CreateSafeLitMaterial(lightColor, 0.1f, lightColor * 1.4f);

            GameObject lGo = new GameObject("CorridorLight");
            lGo.transform.SetParent(fixture.transform, false);
            lGo.transform.localPosition = Vector3.down * 0.25f;
            Light pt = lGo.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = lightColor;
            pt.range = 10.5f;
            pt.intensity = 1.55f;
            pt.shadows = LightShadows.None;

            FlickeringLight flicker = fixture.AddComponent<FlickeringLight>();
            flicker.targetLight = pt;
            flicker.tubeRenderer = tubeRend;
            flicker.baseIntensity = 1.55f;
            flicker.flickerChance = flickerChance;
        }

        private void SpawnKeycards(Transform parent, FloorConfig config)
        {
            List<Vector2Int> candidates = new List<Vector2Int>
            {
                new Vector2Int(3, 4),
                new Vector2Int(3, 2),
                new Vector2Int(2, 3),
                new Vector2Int(4, 3),
                new Vector2Int(5, 1),
                new Vector2Int(1, 5),
                new Vector2Int(5, 4),
                new Vector2Int(2, 5)
            };

            System.Random rng = new System.Random(config.layoutSeed);
            for (int i = candidates.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                Vector2Int tmp = candidates[i];
                candidates[i] = candidates[j];
                candidates[j] = tmp;
            }

            int count = Mathf.Clamp(config.requiredKeycards, 1, candidates.Count);
            Material cardMat = UIRuntimeHelper.CreateSafeLitMaterial(
                new Color(0.18f, 0.88f, 0.96f),
                0.6f,
                new Color(0.15f, 0.85f, 0.98f) * 2.0f);

            Transform cardsParent = new GameObject("Keycards").transform;
            cardsParent.SetParent(parent, false);

            for (int i = 0; i < count; i++)
            {
                Vector3 pos = GridToWorld(candidates[i].x, candidates[i].y) + Vector3.up * 1.15f;
                GameObject card = GameObject.CreatePrimitive(PrimitiveType.Cube);
                card.name = $"Keycard_{i + 1}";
                card.transform.SetParent(cardsParent, false);
                card.transform.position = pos;
                card.transform.localScale = new Vector3(0.32f, 0.22f, 0.05f);
                card.GetComponent<Renderer>().sharedMaterial = cardMat;

                // 扩大一点碰撞体方便手机准星拾取
                BoxCollider col = card.GetComponent<BoxCollider>();
                col.size = new Vector3(2.2f, 2.5f, 8.0f);

                CollectibleKeycard ck = card.AddComponent<CollectibleKeycard>();
                ck.cardName = $"异常门禁卡 #{i + 1}";
            }
        }

        private ShadowMonsterAI SpawnShadowMonster(
            Transform parent,
            Vector3 spawnPos,
            FloorConfig config,
            Transform playerTransform,
            FlashlightController flashlight,
            List<CorridorWaypoint> waypoints)
        {
            GameObject monsterRoot;
            List<Renderer> eyeRends = new List<Renderer>();

            if (customMonsterPrefab != null)
            {
                monsterRoot = Instantiate(customMonsterPrefab, spawnPos, Quaternion.identity, parent);
            }
            else
            {
                // 合规且极有压迫感的“纯黑瘦高无脸黑影 + 微红双眸”轮廓（零血腥、过审无忧）
                monsterRoot = new GameObject("ShadowEntity");
                monsterRoot.transform.SetParent(parent, false);
                monsterRoot.transform.position = spawnPos;

                Material shadowMat = UIRuntimeHelper.CreateSafeLitMaterial(new Color(0.02f, 0.02f, 0.03f), 0.05f);
                Material eyeMat = UIRuntimeHelper.CreateSafeLitMaterial(new Color(1f, 0.14f, 0.14f), 0.2f, new Color(1f, 0.14f, 0.14f) * 2.4f);

                CreateVisualPrimitive(monsterRoot.transform, PrimitiveType.Capsule, "Torso", new Vector3(0f, 1.18f, 0f), new Vector3(0.56f, 0.95f, 0.36f), shadowMat);
                CreateVisualPrimitive(monsterRoot.transform, PrimitiveType.Sphere, "Head", new Vector3(0f, 2.28f, 0.02f), new Vector3(0.42f, 0.50f, 0.42f), shadowMat);
                CreateVisualPrimitive(monsterRoot.transform, PrimitiveType.Capsule, "LeftArm", new Vector3(-0.42f, 1.15f, 0.08f), new Vector3(0.14f, 0.72f, 0.14f), shadowMat);
                CreateVisualPrimitive(monsterRoot.transform, PrimitiveType.Capsule, "RightArm", new Vector3(0.42f, 1.15f, 0.08f), new Vector3(0.14f, 0.72f, 0.14f), shadowMat);

                GameObject leftEye = CreateVisualPrimitive(monsterRoot.transform, PrimitiveType.Sphere, "LeftEye", new Vector3(-0.09f, 2.31f, 0.20f), Vector3.one * 0.065f, eyeMat);
                GameObject rightEye = CreateVisualPrimitive(monsterRoot.transform, PrimitiveType.Sphere, "RightEye", new Vector3(0.09f, 2.31f, 0.20f), Vector3.one * 0.065f, eyeMat);
                eyeRends.Add(leftEye.GetComponent<Renderer>());
                eyeRends.Add(rightEye.GetComponent<Renderer>());
            }

            ShadowMonsterAI ai = monsterRoot.GetComponent<ShadowMonsterAI>();
            if (ai == null) ai = monsterRoot.AddComponent<ShadowMonsterAI>();
            ai.playerTarget = playerTransform;
            ai.playerFlashlight = flashlight;
            ai.allWaypoints = waypoints;
            ai.eyeRenderers = eyeRends.ToArray();
            ai.ApplyFloorConfig(config);
            return ai;
        }

        private static GameObject CreateVisualPrimitive(Transform parent, PrimitiveType type, string name, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            Collider col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.GetComponent<Renderer>().material = mat;
            return go;
        }

        private static void CreateStaticBox(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static bool HasWalkableNeighbor(CellType[,] grid, int size, int x, int z)
        {
            for (int ox = -1; ox <= 1; ox++)
            {
                for (int oz = -1; oz <= 1; oz++)
                {
                    int nx = x + ox;
                    int nz = z + oz;
                    if (nx >= 0 && nx < size && nz >= 0 && nz < size && grid[nx, nz] != CellType.Wall)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private static Vector3 GridToWorld(int x, int z)
        {
            return new Vector3(x * CellSize, 0f, z * CellSize);
        }

        /// <summary>
        /// 运行时生成复古斑驳水泥/瓷砖贴图（极小内存占用，兼顾低端机与 WebGL 小游戏包体）。
        /// </summary>
        private static Texture2D CreateProceduralGrimeTexture(Color baseColor, int res, int seed, bool verticalDampGradient)
        {
            Texture2D tex = new Texture2D(res, res, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;

            float offset = (seed % 97) * 3.17f;
            Color[] pixels = new Color[res * res];
            for (int y = 0; y < res; y++)
            {
                float v = (float)y / res;
                float damp = verticalDampGradient ? Mathf.Lerp(0.68f, 1.06f, Mathf.SmoothStep(0f, 0.55f, v)) : 1f;
                for (int x = 0; x < res; x++)
                {
                    float u = (float)x / res;
                    float n1 = Mathf.PerlinNoise(u * 8f + offset, v * 8f + offset);
                    float n2 = Mathf.PerlinNoise(u * 24f + offset, v * 24f + offset);
                    float grain = Mathf.Lerp(0.84f, 1.14f, n1 * 0.7f + n2 * 0.3f);

                    bool seam = (!verticalDampGradient && (x % 32 == 0 || y % 32 == 0))
                             || (verticalDampGradient && y == 14);
                    float seamMul = seam ? 0.72f : 1f;

                    Color c = baseColor * (grain * damp * seamMul);
                    c.a = 1f;
                    pixels[y * res + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }
    }
}
