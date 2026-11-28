using System;
using System.Collections.Generic;
using ianco99.ToolBox.Services;
using Shooter.Architecture.Data;
using Shooter.View.Data;
using Shooter.View.Resources;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace Shooter.View.Arena
{
    public sealed class ArenaBuilderView : IDisposable
    {
        private const string ARENA_ROOT_NAME = "Arena";

        private GameTables GameTables => ServiceProvider.Instance.GetService<GameTables>();
        private PrefabsRegistryView PrefabsRegistryView => ServiceProvider.Instance.GetService<PrefabsRegistryView>();

        private readonly Transform parent;
        private GameObject arenaRoot;
        private NavMeshSurface navMeshSurface;
        private Bounds floorBounds;
        private bool hasFloor;

        public Bounds FloorBounds => floorBounds;
        public bool HasFloor => hasFloor;

        public ArenaBuilderView(Transform parent)
        {
            this.parent = parent;
        }

        public void Build(string mapID)
        {
            arenaRoot = new GameObject(ARENA_ROOT_NAME);
            arenaRoot.transform.SetParent(parent, false);
            IReadOnlyList<ArenaBlockData> blocks = GameTables.BlocksOf(mapID);

            for (int i = 0; i < blocks.Count; i++)
            {
                CreateBlock(blocks[i], i);
            }

            navMeshSurface = arenaRoot.AddComponent<NavMeshSurface>();
            navMeshSurface.collectObjects = CollectObjects.Children;
            navMeshSurface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            navMeshSurface.BuildNavMesh();
        }

        private void CreateBlock(ArenaBlockData block, int blockIndex)
        {
            PrefabsRegistryView.TryGetBlockKind(block.kind, out BlockKindData blockKind);
            GameObject blockObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blockObject.name = $"{block.kind} {blockIndex}";
            blockObject.transform.SetParent(arenaRoot.transform, false);
            blockObject.transform.localPosition = new Vector3(block.positionX, block.positionY, block.positionZ);
            blockObject.transform.localRotation = Quaternion.Euler(0f, block.yaw, 0f);
            blockObject.transform.localScale = new Vector3(block.sizeX, block.sizeY, block.sizeZ);

            MeshRenderer meshRenderer = blockObject.GetComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = PrefabsRegistryView.MaterialOfBlockKind(block.kind);
            meshRenderer.enabled = blockKind.isVisible;
            blockObject.GetComponent<Collider>().enabled = blockKind.hasCollider;

            if (!block.IsFloor)
                return;

            Bounds blockBounds = meshRenderer.bounds;
            floorBounds = hasFloor ? Encapsulate(floorBounds, blockBounds) : blockBounds;
            hasFloor = true;
        }

        private static Bounds Encapsulate(Bounds bounds, Bounds other)
        {
            bounds.Encapsulate(other);
            return bounds;
        }

        public void Dispose()
        {
            if (navMeshSurface != null)
                navMeshSurface.RemoveData();

            if (arenaRoot != null)
                Object.Destroy(arenaRoot);

            NavMesh.RemoveAllNavMeshData();
        }
    }
}
