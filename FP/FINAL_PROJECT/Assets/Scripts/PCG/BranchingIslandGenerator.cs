using System.Collections.Generic;
using UnityEngine;
using SkyGate.Core;
using SkyGate.MathGate;
using SkyGate.World;
using SkyGate.World.Challenges;

namespace SkyGate.PCG
{
    [RequireComponent(typeof(IslandContentSpawner))]
    [RequireComponent(typeof(RuntimeNavMeshBuilder))]
    public class BranchingIslandGenerator : MonoBehaviour
    {
        [Header("PCG Configuration")]
        [SerializeField] private PCGConfigSO config;
        [SerializeField] private Transform worldRoot;
        [Tooltip("When true and IslandNodes already exist in the active scene, PCG preserves your editable scene layout (islands, bridges, gates, backdrops) and randomizes ONLY challenges, objectives, gate effects, and enemies.")]
        [SerializeField] private bool preferExistingSceneLayout = true;

        private IslandContentSpawner contentSpawner;
        private RuntimeNavMeshBuilder navMeshBuilder;
        private readonly List<IslandGraphNode> graphNodes = new List<IslandGraphNode>();
        private readonly List<IslandNode> spawnedIslands = new List<IslandNode>();
        private readonly List<GameObject> spawnedBridges = new List<GameObject>();

        public PCGConfigSO Config => config;
        public IReadOnlyList<IslandGraphNode> GraphNodes => graphNodes;
        public IReadOnlyList<IslandNode> SpawnedIslands => spawnedIslands;

        private void Awake()
        {
            EnsureReferences();
        }

        private void EnsureReferences()
        {
            if (contentSpawner == null)
                contentSpawner = GetComponent<IslandContentSpawner>();
            if (navMeshBuilder == null)
                navMeshBuilder = GetComponent<RuntimeNavMeshBuilder>();
            if (worldRoot == null)
            {
                GameObject rootObj = new GameObject("GeneratedArchipelago");
                rootObj.transform.SetParent(transform, false);
                worldRoot = rootObj.transform;
            }
        }

        public void SetConfig(PCGConfigSO pcgConfig)
        {
            config = pcgConfig;
        }

        public void ClearGeneratedWorld()
        {
            graphNodes.Clear();
            spawnedIslands.Clear();
            spawnedBridges.Clear();

            if (worldRoot != null)
            {
                for (int i = worldRoot.childCount - 1; i >= 0; i--)
                {
                    Destroy(worldRoot.GetChild(i).gameObject);
                }
            }
        }

        /// <summary>
        /// Generates the 5-Depth Step-Terrace Archipelago (Depth 0 -> Depth 4, +2.5m per step)
        /// from a deterministic integer seed and validates 100% reachability via BFS.
        /// </summary>
        public IslandNode GenerateArchipelago(int runSeed, DifficultyContext initialDdaContext)
        {
            EnsureReferences();
            if (config == null)
            {
                Debug.LogError("[BranchingIslandGenerator] Missing PCGConfigSO!");
                return null;
            }

            System.Random rng = new System.Random(runSeed);

            if (preferExistingSceneLayout)
            {
                List<IslandNode> sceneIslands = CollectSceneIslands();
                if (sceneIslands.Count > 0)
                {
                    return PopulateExistingSceneLayout(sceneIslands, rng, runSeed, initialDdaContext);
                }
            }

            ClearGeneratedWorld();

            // 1. Build Step-Terrace Branching Graph (Depths 0..4)
            BuildIslandGraph(rng);

            // 2. Validate Graph Connectivity via BFS (Stage 1 ID 0 -> Stage 4 Boss Sanctum ID 6)
            bool reachable = IslandGraphNode.ValidatePathExistsBFS(graphNodes, 0, 6);
            if (!reachable)
            {
                Debug.LogWarning("[BranchingIslandGenerator] BFS detected disconnected graph; repairing edges.");
                graphNodes[0].nextNodeIds.Add(1);
                graphNodes[1].nextNodeIds.Add(3);
                graphNodes[3].nextNodeIds.Add(6);
            }

            // 3. Instantiate Island Platforms & RoomControllers
            Dictionary<int, IslandGraphNode> lookup = new Dictionary<int, IslandGraphNode>();
            for (int i = 0; i < graphNodes.Count; i++)
            {
                IslandGraphNode gNode = graphNodes[i];
                lookup[gNode.id] = gNode;

                IslandNode island = SpawnIslandPlatform(gNode);
                gNode.spawnedIsland = island;
                spawnedIslands.Add(island);
            }

            // 4. Instantiate Connecting Arched Bridges and Paired MathGate Doors
            for (int i = 0; i < graphNodes.Count; i++)
            {
                IslandGraphNode fromNode = graphNodes[i];
                if (fromNode.nextNodeIds.Count == 0) continue;

                SpawnBridgesAndGatesForIsland(fromNode, lookup, rng, initialDdaContext.difficultyMultiplier);
            }

            // 5. Procedurally randomize island foliage/trees + build perimeter borders & bake NavMesh
            for (int i = 0; i < spawnedIslands.Count; i++)
            {
                System.Random decorRng = new System.Random(runSeed + spawnedIslands[i].IslandId * 3571);
                ProceduralIslandDecorator.RandomizeIslandDecor(spawnedIslands[i], config, decorRng, runSeed);
            }
            Physics.SyncTransforms();
            for (int i = 0; i < spawnedIslands.Count; i++)
                EnsurePerimeterBorder(spawnedIslands[i]);

            if (navMeshBuilder != null)
            {
                navMeshBuilder.RebuildNavMesh();
            }

            // 6. Populate Islands (Pillars, Objectives, Backdrops, Enemies) & Refresh NavMesh with Obstacles
            for (int i = 0; i < graphNodes.Count; i++)
            {
                IslandGraphNode gNode = graphNodes[i];
                System.Random islandRng = new System.Random(runSeed + gNode.id * 997);
                contentSpawner.PopulateIsland(gNode.spawnedIsland, config, islandRng, initialDdaContext);
            }

            if (navMeshBuilder != null)
            {
                navMeshBuilder.RebuildNavMesh();
            }

            return spawnedIslands.Count > 0 ? spawnedIslands[0] : null;
        }

        public void ApplyDifficultyToUnvisitedIslands(DifficultyContext ctx)
        {
            for (int i = 0; i < spawnedIslands.Count; i++)
            {
                IslandNode island = spawnedIslands[i];
                if (island == null) continue;

                RoomController rc = island.GetComponentInChildren<RoomController>();
                if (rc != null && (rc.HasEntered || rc.IsCleared))
                    continue;

                for (int e = 0; e < island.SpawnedEnemies.Count; e++)
                {
                    if (island.SpawnedEnemies[e] != null)
                    {
                        island.SpawnedEnemies[e].ApplyDifficulty(ctx);
                    }
                }
            }
        }

        private List<IslandNode> CollectSceneIslands()
        {
            IslandNode[] found = FindObjectsByType<IslandNode>();
            List<IslandNode> list = new List<IslandNode>(found.Length);
            for (int i = 0; i < found.Length; i++)
            {
                IslandNode node = found[i];
                if (node == null || !node.gameObject.scene.IsValid()) continue;
                list.Add(node);
            }

            list.Sort((a, b) =>
            {
                int depthCmp = a.Depth.CompareTo(b.Depth);
                return depthCmp != 0 ? depthCmp : a.IslandId.CompareTo(b.IslandId);
            });
            return list;
        }

        private IslandNode PopulateExistingSceneLayout(
            List<IslandNode> sceneIslands,
            System.Random rng,
            int runSeed,
            DifficultyContext initialDdaContext)
        {
            graphNodes.Clear();
            spawnedIslands.Clear();
            spawnedBridges.Clear();
            spawnedIslands.AddRange(sceneIslands);

            int maxDepth = 0;
            for (int i = 0; i < sceneIslands.Count; i++)
            {
                if (sceneIslands[i].Depth > maxDepth)
                    maxDepth = sceneIslands[i].Depth;
            }

            // Group scene islands by Depth so sibling branches never share identical challenges
            Dictionary<int, List<IslandNode>> byDepth = new Dictionary<int, List<IslandNode>>();
            for (int i = 0; i < sceneIslands.Count; i++)
            {
                IslandNode node = sceneIslands[i];
                if (!byDepth.TryGetValue(node.Depth, out List<IslandNode> bucket))
                {
                    bucket = new List<IslandNode>();
                    byDepth[node.Depth] = bucket;
                }
                bucket.Add(node);
            }

            IslandEncounterType[] challengePool =
            {
                IslandEncounterType.Skirmish,
                IslandEncounterType.SunBeaconSanctuary,
                IslandEncounterType.StormSurgeTower,
                IslandEncounterType.ColossusArena,
                IslandEncounterType.WindSanctuary
            };

            // Avoid repeating the exact same Stage 1 challenge back-to-back on consecutive Play runs (while preserving determinism for Retry Same Seed)
            int lastSeed = PlayerPrefs.GetInt("SkyGate_LastRunSeed", -1);
            int lastStage0 = PlayerPrefs.GetInt("SkyGate_LastStage0Challenge", -1);
            IslandEncounterType stage0Challenge = challengePool[rng.Next(0, challengePool.Length)];
            if (runSeed != lastSeed && (int)stage0Challenge == lastStage0)
            {
                int idx = System.Array.IndexOf(challengePool, stage0Challenge);
                int shift = 1 + rng.Next(0, challengePool.Length - 1);
                stage0Challenge = challengePool[(idx + shift) % challengePool.Length];
            }
            PlayerPrefs.SetInt("SkyGate_LastRunSeed", runSeed);
            PlayerPrefs.SetInt("SkyGate_LastStage0Challenge", (int)stage0Challenge);

            foreach (var kv in byDepth)
            {
                int depth = kv.Key;
                List<IslandNode> nodesAtDepth = kv.Value;

                if (maxDepth > 0 && depth == maxDepth)
                {
                    for (int i = 0; i < nodesAtDepth.Count; i++)
                        nodesAtDepth[i].SetEncounterType(IslandEncounterType.BossSanctum);
                    continue;
                }

                if (depth == 0)
                {
                    for (int i = 0; i < nodesAtDepth.Count; i++)
                    {
                        IslandEncounterType pick = i == 0 ? stage0Challenge : challengePool[rng.Next(0, challengePool.Length)];
                        nodesAtDepth[i].SetEncounterType(pick);
                    }
                    continue;
                }

                // Depth 1..3: pick distinct challenge types across sibling branches (Left != Right)
                List<IslandEncounterType> shuffled = new List<IslandEncounterType>(challengePool);
                for (int s = shuffled.Count - 1; s > 0; s--)
                {
                    int swapIdx = rng.Next(0, s + 1);
                    (shuffled[s], shuffled[swapIdx]) = (shuffled[swapIdx], shuffled[s]);
                }

                if (depth == 1 && shuffled.Count > 2 && shuffled[0] == stage0Challenge)
                {
                    // Avoid repeating Stage 1's exact challenge immediately on the first branch
                    (shuffled[0], shuffled[shuffled.Count - 1]) = (shuffled[shuffled.Count - 1], shuffled[0]);
                }

                for (int i = 0; i < nodesAtDepth.Count; i++)
                {
                    nodesAtDepth[i].SetEncounterType(shuffled[i % shuffled.Count]);
                }
            }

            // Reset dynamic objects, attach randomized challenge logic, and refresh gate modifiers
            for (int i = 0; i < sceneIslands.Count; i++)
            {
                IslandNode island = sceneIslands[i];
                island.ClearDynamicContent();

                RoomController rc = island.GetComponentInChildren<RoomController>();
                if (rc != null)
                {
                    MonoBehaviour[] behaviors = rc.GetComponents<MonoBehaviour>();
                    for (int b = 0; b < behaviors.Length; b++)
                    {
                        if (behaviors[b] != null && behaviors[b] is IRoomChallenge)
                        {
                            behaviors[b].enabled = false;
                            if (Application.isPlaying)
                                Destroy(behaviors[b]);
                            else
                                DestroyImmediate(behaviors[b]);
                        }
                    }

                    IRoomChallenge newChallenge = AttachChallengeForEncounter(rc.gameObject, island.EncounterType);
                    rc.InitializeRoom(island, newChallenge);
                }

                RefreshSceneGatesForIsland(island, rng, initialDdaContext.difficultyMultiplier);
            }

            // Procedurally randomize island trees, seasonal foliage colors, wildflowers, grass & stones per runSeed!
            for (int i = 0; i < sceneIslands.Count; i++)
            {
                System.Random decorRng = new System.Random(runSeed + sceneIslands[i].IslandId * 3571);
                ProceduralIslandDecorator.RandomizeIslandDecor(sceneIslands[i], config, decorRng, runSeed);
            }

            // Build low bush perimeter borders with colliders & bake NavMesh over randomized trees/obstacles
            Physics.SyncTransforms();
            for (int i = 0; i < sceneIslands.Count; i++)
                EnsurePerimeterBorder(sceneIslands[i]);

            if (navMeshBuilder != null)
                navMeshBuilder.RebuildNavMesh();

            for (int i = 0; i < sceneIslands.Count; i++)
            {
                IslandNode island = sceneIslands[i];
                System.Random islandRng = new System.Random(runSeed + island.IslandId * 997);
                contentSpawner.PopulateIsland(island, config, islandRng, initialDdaContext, spawnStaticLayoutProps: false);
            }

            if (navMeshBuilder != null)
                navMeshBuilder.RebuildNavMesh();

            return sceneIslands[0];
        }

        private void RefreshSceneGatesForIsland(IslandNode island, System.Random rng, float ddaMult)
        {
            if (island == null || island.MathGateDoors == null || island.MathGateDoors.Count == 0)
                return;

            int targetA = island.NextIslandIds.Count > 0 ? island.NextIslandIds[0] : (island.IslandId + 1);
            int targetB = island.NextIslandIds.Count > 1 ? island.NextIslandIds[1] : targetA;

            MathGateSelector.GenerateGatePair(
                rng,
                targetA,
                targetB,
                ddaMult,
                out MathGateOptionData safeData,
                out MathGateOptionData riskyData
            );

            MathGateDoor doorA = island.MathGateDoors[0];
            MathGateDoor doorB = island.MathGateDoors.Count > 1 ? island.MathGateDoors[1] : null;

            if (doorA != null)
                doorA.ConfigureGate(safeData, doorB, false);
            if (doorB != null)
                doorB.ConfigureGate(riskyData, doorA, false);
        }

        private void BuildIslandGraph(System.Random rng)
        {
            float zStep = config.depthForwardSpacing;
            float yStep = config.terraceElevationStep;
            float xBranch = config.branchLateralOffset;
            float d2OuterX = Mathf.Max(xBranch * 1.8f, config.normalArenaSize.x + 14.0f);

            IslandEncounterType[] midPool = new IslandEncounterType[]
            {
                IslandEncounterType.Skirmish,
                IslandEncounterType.SunBeaconSanctuary,
                IslandEncounterType.ColossusArena,
                IslandEncounterType.StormSurgeTower,
                IslandEncounterType.WindSanctuary
            };

            IslandEncounterType d0Type = midPool[rng.Next(0, midPool.Length)];
            PickDistinctPair(midPool, rng, out IslandEncounterType d1L, out IslandEncounterType d1R);

            // Shuffle 3 distinct encounter types for the 3-island Stage 3 row
            var d2List = new List<IslandEncounterType>(midPool);
            for (int s = d2List.Count - 1; s > 0; s--)
            {
                int k = rng.Next(0, s + 1);
                (d2List[s], d2List[k]) = (d2List[k], d2List[s]);
            }

            // Stage 1 (Depth 0): Start Garden Island (ID 0) -> splits to ID 1 & ID 2
            var d0 = new IslandGraphNode
            {
                id = 0,
                depth = 0,
                branchIndex = 0,
                encounterType = d0Type,
                worldPosition = new Vector3(0f, 0f, 0f),
                arenaSize = config.normalArenaSize
            };
            d0.nextNodeIds.Add(1);
            d0.nextNodeIds.Add(2);
            graphNodes.Add(d0);

            // Stage 2 (Depth 1): Left (ID 1) -> [3, 4] & Right (ID 2) -> [4, 5] (100% planar, 0 crossing!)
            var d1Left = new IslandGraphNode
            {
                id = 1,
                depth = 1,
                branchIndex = -1,
                encounterType = d1L,
                worldPosition = new Vector3(-xBranch, yStep * 1f, zStep * 1f),
                arenaSize = config.normalArenaSize
            };
            d1Left.nextNodeIds.Add(3);
            d1Left.nextNodeIds.Add(4);

            var d1Right = new IslandGraphNode
            {
                id = 2,
                depth = 1,
                branchIndex = 1,
                encounterType = d1R,
                worldPosition = new Vector3(xBranch, yStep * 1f, zStep * 1f),
                arenaSize = config.normalArenaSize
            };
            d1Right.nextNodeIds.Add(4);
            d1Right.nextNodeIds.Add(5);
            graphNodes.Add(d1Left);
            graphNodes.Add(d1Right);

            // Stage 3 (Depth 2): 3 Thematic Garden Islands (Left ID 3, Center ID 4, Right ID 5) -> Boss ID 6
            var d2Left = new IslandGraphNode
            {
                id = 3,
                depth = 2,
                branchIndex = -1,
                encounterType = d2List[0],
                worldPosition = new Vector3(-d2OuterX, yStep * 2f, zStep * 2f),
                arenaSize = config.normalArenaSize
            };
            d2Left.nextNodeIds.Add(6);

            var d2Center = new IslandGraphNode
            {
                id = 4,
                depth = 2,
                branchIndex = 0,
                encounterType = d2List[1],
                worldPosition = new Vector3(0f, yStep * 2f, zStep * 2f),
                arenaSize = config.normalArenaSize
            };
            d2Center.nextNodeIds.Add(6);

            var d2Right = new IslandGraphNode
            {
                id = 5,
                depth = 2,
                branchIndex = 1,
                encounterType = d2List[2],
                worldPosition = new Vector3(d2OuterX, yStep * 2f, zStep * 2f),
                arenaSize = config.normalArenaSize
            };
            d2Right.nextNodeIds.Add(6);
            graphNodes.Add(d2Left);
            graphNodes.Add(d2Center);
            graphNodes.Add(d2Right);

            // Stage 4 (Depth 3): Open-Air Celestial Blossom Boss Pavilion (ID 6)
            var d3Boss = new IslandGraphNode
            {
                id = 6,
                depth = 3,
                branchIndex = 0,
                encounterType = IslandEncounterType.BossSanctum,
                worldPosition = new Vector3(0f, yStep * 3f, zStep * 3f),
                arenaSize = config.bossArenaSize
            };
            graphNodes.Add(d3Boss);
        }

        private static void PickDistinctPair(
            IslandEncounterType[] pool,
            System.Random rng,
            out IslandEncounterType left,
            out IslandEncounterType right)
        {
            int idxL = rng.Next(0, pool.Length);
            int idxR = rng.Next(0, pool.Length - 1);
            if (idxR >= idxL) idxR++;
            left = pool[idxL];
            right = pool[idxR];
        }

        private IslandNode SpawnIslandPlatform(IslandGraphNode gNode)
        {
            GameObject islandObj;
            if (config.islandPlatformPrefab != null)
            {
                islandObj = Instantiate(config.islandPlatformPrefab, gNode.worldPosition, Quaternion.identity, worldRoot);
            }
            else
            {
                islandObj = new GameObject();
                islandObj.transform.SetParent(worldRoot, false);
                islandObj.transform.position = gNode.worldPosition;
            }

            islandObj.name = $"Island_D{gNode.depth}_ID{gNode.id}_{gNode.encounterType}";

            Transform slab = islandObj.transform.Find("PlatformSlab");
            if (slab != null)
            {
                slab.localScale = new Vector3(gNode.arenaSize.x, 3.0f, gNode.arenaSize.y);
            }
            Transform visualArch = islandObj.transform.Find("IslandVisualArch");
            if (visualArch != null)
            {
                visualArch.localScale = new Vector3(gNode.arenaSize.x / 22f, 1f, gNode.arenaSize.y / 22f);
            }

            GameObject entranceObj = new GameObject("EntranceSpawnPoint");
            entranceObj.transform.SetParent(islandObj.transform, false);
            entranceObj.transform.localPosition = new Vector3(0f, 0.1f, -gNode.arenaSize.y * 0.38f);

            IslandNode node = islandObj.GetComponent<IslandNode>();
            if (node == null) node = islandObj.AddComponent<IslandNode>();
            node.ConfigureIsland(gNode.id, gNode.depth, gNode.encounterType, gNode.arenaSize, entranceObj.transform);

            if (config.lockdownBarrierPrefab != null)
            {
                Vector3 northBarrierPos = gNode.worldPosition + new Vector3(0f, 0.9f, gNode.arenaSize.y * 0.48f);
                GameObject northBarrier = Instantiate(config.lockdownBarrierPrefab, northBarrierPos, Quaternion.identity, islandObj.transform);
                northBarrier.transform.localScale = new Vector3(Mathf.Max(1.0f, gNode.arenaSize.x / 18f), 1f, 1f);
                northBarrier.SetActive(false);
                node.RegisterLockdownBarrier(northBarrier);
            }

            GameObject zoneObj = new GameObject("RoomZoneTrigger");
            zoneObj.tag = "RoomZone";
            int triggerLayer = LayerMask.NameToLayer("TriggerZone");
            if (triggerLayer >= 0) zoneObj.layer = triggerLayer;
            zoneObj.transform.SetParent(islandObj.transform, false);
            zoneObj.transform.localPosition = new Vector3(0f, 1.5f, 0f);

            BoxCollider box = zoneObj.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(gNode.arenaSize.x * 0.86f, 4.0f, gNode.arenaSize.y * 0.86f);

            RoomController rc = zoneObj.AddComponent<RoomController>();
            IRoomChallenge challenge = AttachChallengeForEncounter(zoneObj, gNode.encounterType);
            rc.InitializeRoom(node, challenge);

            return node;
        }

        private static void EnsurePerimeterBorder(IslandNode island)
        {
            if (island == null) return;
            IslandPerimeterBorder border = island.GetComponent<IslandPerimeterBorder>();
            if (border == null)
                border = island.gameObject.AddComponent<IslandPerimeterBorder>();
            border.BuildPerimeterIfNeeded(island);
        }

        private IRoomChallenge AttachChallengeForEncounter(GameObject zoneObj, IslandEncounterType type)
        {
            switch (type)
            {
                case IslandEncounterType.SunBeaconSanctuary:
                    return zoneObj.AddComponent<SunBeaconChallenge>();
                case IslandEncounterType.ColossusArena:
                    return zoneObj.AddComponent<ColossusChallenge>();
                case IslandEncounterType.StormSurgeTower:
                    return zoneObj.AddComponent<StormSurgeChallenge>();
                case IslandEncounterType.WindSanctuary:
                    return zoneObj.AddComponent<WindSanctuaryChallenge>();
                case IslandEncounterType.BossSanctum:
                    return zoneObj.AddComponent<BossChallenge>();
                default:
                    return zoneObj.AddComponent<SkirmishChallenge>();
            }
        }

        private void SpawnBridgesAndGatesForIsland(
            IslandGraphNode fromNode,
            Dictionary<int, IslandGraphNode> lookup,
            System.Random rng,
            float ddaMult)
        {
            int nextCount = fromNode.nextNodeIds.Count;
            if (nextCount == 0) return;

            int targetA = fromNode.nextNodeIds[0];
            int targetB = nextCount > 1 ? fromNode.nextNodeIds[1] : targetA;

            MathGateSelector.GenerateGatePair(
                rng,
                targetA,
                targetB,
                ddaMult,
                out MathGateOptionData gateDataA,
                out MathGateOptionData gateDataB
            );

            MathGateDoor doorA = null;
            MathGateDoor doorB = null;

            int bridgeCount = nextCount == 1 ? 2 : nextCount;
            for (int i = 0; i < bridgeCount; i++)
            {
                int toId = nextCount == 1 ? fromNode.nextNodeIds[0] : fromNode.nextNodeIds[i];
                if (!lookup.TryGetValue(toId, out IslandGraphNode toNode)) continue;

                // Planar Diamond landing (12 non-crossing bridges total — 2 distinct bridges out of EVERY non-boss island!)
                Vector3 startEdge;
                Vector3 endEdge;
                if (toNode.depth == 3)
                {
                    if (fromNode.branchIndex < 0)
                    {
                        startEdge = fromNode.worldPosition + (i == 0
                            ? new Vector3(-6.5f, 0f, fromNode.arenaSize.y * 0.48f)
                            : new Vector3( 8.5f, 0f, fromNode.arenaSize.y * 0.41f));
                        endEdge = toNode.worldPosition + (i == 0
                            ? new Vector3(-toNode.arenaSize.x * 0.475f, 0f, -5.5f)
                            : new Vector3(-13.5f, 0f, -toNode.arenaSize.y * 0.41f));
                    }
                    else if (fromNode.branchIndex > 0)
                    {
                        startEdge = fromNode.worldPosition + (i == 0
                            ? new Vector3(-8.5f, 0f, fromNode.arenaSize.y * 0.41f)
                            : new Vector3( 6.5f, 0f, fromNode.arenaSize.y * 0.48f));
                        endEdge = toNode.worldPosition + (i == 0
                            ? new Vector3( 13.5f, 0f, -toNode.arenaSize.y * 0.41f)
                            : new Vector3( toNode.arenaSize.x * 0.475f, 0f, -5.5f));
                    }
                    else
                    {
                        startEdge = fromNode.worldPosition + new Vector3(i == 0 ? -5.8f : 5.8f, 0f, fromNode.arenaSize.y * 0.48f);
                        endEdge = toNode.worldPosition + new Vector3(i == 0 ? -4.8f : 4.8f, 0f, -toNode.arenaSize.y * 0.475f);
                    }
                }
                else
                {
                    float xOffset = (i == 0) ? -5.8f : 5.8f;
                    startEdge = fromNode.worldPosition + new Vector3(xOffset, 0f, fromNode.arenaSize.y * 0.48f);
                    float endOffsetX = (toNode.depth == 2 && toNode.branchIndex == 0) ? fromNode.branchIndex * 6.0f : 0f;
                    endEdge = toNode.worldPosition + new Vector3(endOffsetX, 0f, -toNode.arenaSize.y * 0.48f);
                }

                SpawnBridgeSegment(startEdge, endEdge);

                if (config.mathGateDoorPrefab != null)
                {
                    Vector3 gateDir = (endEdge - startEdge);
                    gateDir.y = 0f;
                    Quaternion gateRot = gateDir.sqrMagnitude > 0.01f
                        ? Quaternion.LookRotation(gateDir.normalized, Vector3.up)
                        : Quaternion.identity;

                    Vector3 gatePos = startEdge + gateDir.normalized * 1.1f;
                    GameObject gateObj = Instantiate(config.mathGateDoorPrefab, gatePos, gateRot, fromNode.spawnedIsland.transform);
                    MathGateDoor door = gateObj.GetComponent<MathGateDoor>();
                    if (door != null)
                    {
                        door.ConfigureGate(i == 0 ? gateDataA : gateDataB, null, false);
                        fromNode.spawnedIsland.RegisterMathGateDoor(door);
                        if (i == 0) doorA = door;
                        else if (i == 1) doorB = door;
                    }
                }
            }

            if (doorA != null && doorB != null)
            {
                doorA.SetPartnerDoor(doorB);
                doorB.SetPartnerDoor(doorA);
            }
        }

        private void SpawnBridgeSegment(Vector3 startEdge, Vector3 endEdge)
        {
            Vector3 delta = endEdge - startEdge;
            float length = delta.magnitude;
            if (length < 0.5f) return;

            Vector3 midPoint = (startEdge + endEdge) * 0.5f;
            Quaternion rotation = Quaternion.LookRotation(delta.normalized, Vector3.up);

            GameObject bridgeObj;
            if (config.archedBridgePrefab != null)
            {
                bridgeObj = Instantiate(config.archedBridgePrefab, midPoint, rotation, worldRoot);
            }
            else
            {
                bridgeObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bridgeObj.transform.SetParent(worldRoot, false);
                bridgeObj.transform.SetPositionAndRotation(midPoint, rotation);
            }

            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer >= 0) bridgeObj.layer = groundLayer;

            Transform deckCollider = bridgeObj.transform.Find("BridgeDeckCollider");
            Transform railL = bridgeObj.transform.Find("BridgeRailCollider_L");
            Transform railR = bridgeObj.transform.Find("BridgeRailCollider_R");
            Transform tileTemplate = bridgeObj.transform.Find("BridgeTileTemplate");
            if (deckCollider != null)
            {
                deckCollider.localScale = new Vector3(4.2f, 0.45f, length + 1.4f);
                if (railL != null) railL.localScale = new Vector3(0.24f, 1.25f, length + 0.6f);
                if (railR != null) railR.localScale = new Vector3(0.24f, 1.25f, length + 0.6f);

                if (tileTemplate != null)
                {
                    float spanStep = 3.8f;
                    int spanCount = Mathf.Max(2, Mathf.CeilToInt((length + 0.8f) / spanStep));
                    float actualStep = (length + 0.8f) / spanCount;
                    float startZ = -actualStep * (spanCount - 1) * 0.5f;

                    for (int s = 0; s < spanCount; s++)
                    {
                        GameObject span = Instantiate(tileTemplate.gameObject, bridgeObj.transform, false);
                        span.name = $"BridgeSpan_{s}";
                        span.SetActive(true);
                        span.transform.localPosition = new Vector3(0f, 0f, startZ + s * actualStep);
                        span.transform.localRotation = Quaternion.identity;
                        span.transform.localScale = new Vector3(1f, 1f, actualStep / 3.9f);
                    }
                    tileTemplate.gameObject.SetActive(false);
                }
            }
            else
            {
                bridgeObj.transform.localScale = new Vector3(4.2f, 0.45f, length + 1.2f);
            }

            spawnedBridges.Add(bridgeObj);
        }
    }
}