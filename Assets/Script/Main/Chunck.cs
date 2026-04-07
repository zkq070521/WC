using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
[RequireComponent(typeof(MeshCollider))]
public class Chunck : MonoBehaviour
{
    public int chunkWidth = 16;
    public int chunkHeight = 16;
    public int chunkDepth = 16;

    [HideInInspector]
    public int chunkX;
    [HideInInspector]
    public int chunkZ;

    private Block[,,] blocks;
    private Mesh mesh;
    private List<Vector3> vertices = new List<Vector3>();
    private List<int> triangles = new List<int>();
    private List<Vector2> uvs = new List<Vector2>(); // 新增：UV贴图坐标

    // 方块类型到贴图索引的映射（后面会用到）
    private Dictionary<Block.BlockType, int> blockTextureIndex = new Dictionary<Block.BlockType, int>();

    void Awake()
    {
        InitializeTextureMapping();
    }

    void InitializeTextureMapping()
    {
        // 为每种方块分配贴图索引（后续课程会详细讲解）
        blockTextureIndex[Block.BlockType.Stone] = 1;
        blockTextureIndex[Block.BlockType.Dirt] = 2;
        blockTextureIndex[Block.BlockType.Grass] = 3;
        blockTextureIndex[Block.BlockType.Wood] = 4;
        blockTextureIndex[Block.BlockType.Leaves] = 5;
    }

    public void Initialize(int x, int z, int width = 16, int height = 16, int depth = 16)
    {
        chunkX = x;
        chunkZ = z;
        chunkWidth = width;
        chunkHeight = height;
        chunkDepth = depth;

        transform.position = new Vector3(x * chunkWidth, 0, z * chunkDepth);
        gameObject.name = $"Chunk_{x}_{z}";

        blocks = new Block[chunkWidth, chunkHeight, chunkDepth];

        // 初始化为空气
        for (int ix = 0; ix < chunkWidth; ix++)
        {
            for (int iy = 0; iy < chunkHeight; iy++)
            {
                for (int iz = 0; iz < chunkDepth; iz++)
                {
                    blocks[ix, iy, iz] = new Block(Block.BlockType.Air);
                }
            }
        }

        GenerateTerrain();
        GenerateMesh();
        UpdateMesh();
    }

    void GenerateTerrain()
    {
        int worldOffsetX = chunkX * chunkWidth;
        int worldOffsetZ = chunkZ * chunkDepth;

        for (int x = 0; x < chunkWidth; x++)
        {
            for (int z = 0; z < chunkDepth; z++)
            {
                float worldX = worldOffsetX + x;
                float worldZ = worldOffsetZ + z;

                float noiseValue = Mathf.PerlinNoise(worldX * 0.1f, worldZ * 0.1f);
                int height = Mathf.FloorToInt(noiseValue * 7) + 3;
                height = Mathf.Clamp(height, 1, chunkHeight - 1);

                for (int y = 0; y < chunkHeight; y++)
                {
                    if (y < height)
                    {
                        if (y == height - 1)
                            blocks[x, y, z] = new Block(Block.BlockType.Grass);
                        else if (y >= height - 4)
                            blocks[x, y, z] = new Block(Block.BlockType.Dirt);
                        else
                            blocks[x, y, z] = new Block(Block.BlockType.Stone);
                    }
                }
            }
        }

        // 随机生成树木（10%概率）
        if (Random.Range(0, 100) < 10)
        {
            int treeX = Random.Range(3, chunkWidth - 3);
            int treeZ = Random.Range(3, chunkDepth - 3);

            int groundY = 0;
            for (int y = chunkHeight - 1; y >= 0; y--)
            {
                if (blocks[treeX, y, treeZ].type != Block.BlockType.Air)
                {
                    groundY = y + 1;
                    break;
                }
            }

            GenerateTree(treeX, groundY, treeZ);
        }
    }

    void GenerateTree(int x, int y, int z)
    {
        // 树干
        for (int i = 0; i < 4; i++)
        {
            if (y + i < chunkHeight)
                blocks[x, y + i, z] = new Block(Block.BlockType.Wood);
        }

        // 树叶
        int leafStartY = y + 2;
        for (int ix = -2; ix <= 2; ix++)
        {
            for (int iz = -2; iz <= 2; iz++)
            {
                for (int iy = 0; iy < 3; iy++)
                {
                    int newX = x + ix;
                    int newZ = z + iz;
                    int newY = leafStartY + iy;

                    if (newX >= 0 && newX < chunkWidth &&
                        newZ >= 0 && newZ < chunkDepth &&
                        newY >= 0 && newY < chunkHeight)
                    {
                        float radius = Mathf.Sqrt(ix * ix + iz * iz + (iy - 1) * (iy - 1));
                        if (radius <= 2.2f && blocks[newX, newY, newZ].type == Block.BlockType.Air)
                        {
                            blocks[newX, newY, newZ] = new Block(Block.BlockType.Leaves);
                        }
                    }
                }
            }
        }
    }

    // 核心方法：破坏方块
    public bool BreakBlock(int x, int y, int z)
    {
        if (x < 0 || x >= chunkWidth || y < 0 || y >= chunkHeight || z < 0 || z >= chunkDepth)
            return false;

        // 检查是否是空气
        if (blocks[x, y, z].type == Block.BlockType.Air)
            return false;

        // 记录被破坏的方块类型（用于掉落物）
        Block.BlockType brokenBlockType = blocks[x, y, z].type;

        // 设置为空气
        blocks[x, y, z] = new Block(Block.BlockType.Air);

        // 重新生成网格
        GenerateMesh();
        UpdateMesh();

        // 检查是否需要更新相邻的Chunk（因为边界方块被破坏）
        CheckAndUpdateNeighborChunks(x, y, z);

        // 生成掉落物（可选）
        SpawnDropItem(new Vector3(x, y, z), brokenBlockType);

        Debug.Log($"破坏方块: {x}, {y}, {z}, 类型: {brokenBlockType}");
        return true;
    }

    // 核心方法：放置方块
    public bool PlaceBlock(int x, int y, int z, Block.BlockType type)
    {
        if (x < 0 || x >= chunkWidth || y < 0 || y >= chunkHeight || z < 0 || z >= chunkDepth)
            return false;

        // 检查目标位置是否是空气
        if (blocks[x, y, z].type != Block.BlockType.Air)
            return false;

        // 放置新方块
        blocks[x, y, z] = new Block(type);

        // 重新生成网格
        GenerateMesh();
        UpdateMesh();

        // 检查是否需要更新相邻的Chunk
        CheckAndUpdateNeighborChunks(x, y, z);

        Debug.Log($"放置方块: {x}, {y}, {z}, 类型: {type}");
        return true;
    }

    // 检查相邻Chunk是否需要更新（处理边界情况）
    void CheckAndUpdateNeighborChunks(int x, int y, int z)
    {
        // 如果在边界上，需要更新相邻的Chunk
        if (x == 0 && WorldManager.Instance != null)
        {
            Chunck neighborChunk = WorldManager.Instance.GetChunkAtWorldPosition(
                transform.position + new Vector3(-1, 0, 0));
            if (neighborChunk != null)
            {
                neighborChunk.GenerateMesh();
                neighborChunk.UpdateMesh();
            }
        }

        if (x == chunkWidth - 1 && WorldManager.Instance != null)
        {
            Chunck neighborChunk = WorldManager.Instance.GetChunkAtWorldPosition(
                transform.position + new Vector3(1, 0, 0));
            if (neighborChunk != null)
            {
                neighborChunk.GenerateMesh();
                neighborChunk.UpdateMesh();
            }
        }

        if (z == 0 && WorldManager.Instance != null)
        {
            Chunck neighborChunk = WorldManager.Instance.GetChunkAtWorldPosition(
                transform.position + new Vector3(0, 0, -1));
            if (neighborChunk != null)
            {
                neighborChunk.GenerateMesh();
                neighborChunk.UpdateMesh();
            }
        }

        if (z == chunkDepth - 1 && WorldManager.Instance != null)
        {
            Chunck neighborChunk = WorldManager.Instance.GetChunkAtWorldPosition(
                transform.position + new Vector3(0, 0, 1));
            if (neighborChunk != null)
            {
                neighborChunk.GenerateMesh();
                neighborChunk.UpdateMesh();
            }
        }
    }

    // 生成掉落物（简单版本）
    void SpawnDropItem(Vector3 position, Block.BlockType type)
    {
        // 这里先不实现具体的掉落物，下一课会详细讲解
        // 目前只是记录日志
        Debug.Log($"应该生成掉落物: {type} 在位置 {position}");
    }

    // 生成网格（优化版，只生成可见面）
    void GenerateMesh()
    {
        vertices.Clear();
        triangles.Clear();
        uvs.Clear();

        for (int x = 0; x < chunkWidth; x++)
        {
            for (int y = 0; y < chunkHeight; y++)
            {
                for (int z = 0; z < chunkDepth; z++)
                {
                    Block currentBlock = blocks[x, y, z];

                    if (!currentBlock.isSolid)
                        continue;

                    // 检查六个面
                    if (IsFaceVisible(x, y, z, Direction.Front))
                        AddFace(x, y, z, Direction.Front, currentBlock);

                    if (IsFaceVisible(x, y, z, Direction.Back))
                        AddFace(x, y, z, Direction.Back, currentBlock);

                    if (IsFaceVisible(x, y, z, Direction.Right))
                        AddFace(x, y, z, Direction.Right, currentBlock);

                    if (IsFaceVisible(x, y, z, Direction.Left))
                        AddFace(x, y, z, Direction.Left, currentBlock);

                    if (IsFaceVisible(x, y, z, Direction.Up))
                        AddFace(x, y, z, Direction.Up, currentBlock);

                    if (IsFaceVisible(x, y, z, Direction.Down))
                        AddFace(x, y, z, Direction.Down, currentBlock);
                }
            }
        }
    }

    enum Direction { Front, Back, Left, Right, Up, Down }

    bool IsFaceVisible(int x, int y, int z, Direction direction)
    {
        switch (direction)
        {
            case Direction.Front:
                return (z + 1 >= chunkDepth || !blocks[x, y, z + 1].isSolid);
            case Direction.Back:
                return (z - 1 < 0 || !blocks[x, y, z - 1].isSolid);
            case Direction.Right:
                return (x + 1 >= chunkWidth || !blocks[x + 1, y, z].isSolid);
            case Direction.Left:
                return (x - 1 < 0 || !blocks[x - 1, y, z].isSolid);
            case Direction.Up:
                return (y + 1 >= chunkHeight || !blocks[x, y + 1, z].isSolid);
            case Direction.Down:
                return (y - 1 < 0 || !blocks[x, y - 1, z].isSolid);
            default:
                return false;
        }
    }

    void AddFace(int x, int y, int z, Direction direction, Block block)
    {
        Vector3 v0, v1, v2, v3;
        Vector2 uv0, uv1, uv2, uv3;

        // 获取方块类型的贴图索引
        int textureIndex = GetTextureIndex(block.type);

        // 计算UV坐标（假设贴图是16x16的图集）
        float textureSize = 0.0625f; // 1/16 = 0.0625
        float u = textureIndex * textureSize;

        switch (direction)
        {
            case Direction.Front:
                v0 = new Vector3(x, y, z + 1);
                v1 = new Vector3(x, y + 1, z + 1);
                v2 = new Vector3(x + 1, y + 1, z + 1);
                v3 = new Vector3(x + 1, y, z + 1);

                uv0 = new Vector2(u, 0);
                uv1 = new Vector2(u + textureSize, 0);
                uv2 = new Vector2(u + textureSize, textureSize);
                uv3 = new Vector2(u, textureSize);
                break;

            case Direction.Back:
                v0 = new Vector3(x, y + 1, z);
                v1 = new Vector3(x, y, z);
                v2 = new Vector3(x + 1, y, z);
                v3 = new Vector3(x + 1, y + 1, z);

                uv0 = new Vector2(u, 0);
                uv1 = new Vector2(u + textureSize, 0);
                uv2 = new Vector2(u + textureSize, textureSize);
                uv3 = new Vector2(u, textureSize);
                break;

            case Direction.Right:
                v0 = new Vector3(x + 1, y, z);
                v1 = new Vector3(x + 1, y, z + 1);
                v2 = new Vector3(x + 1, y + 1, z + 1);
                v3 = new Vector3(x + 1, y + 1, z);
                uv0 = new Vector2(u, 0);
                uv1 = new Vector2(u + textureSize, 0);
                uv2 = new Vector2(u + textureSize, textureSize);
                uv3 = new Vector2(u, textureSize);
                break;

            case Direction.Left:
                v0 = new Vector3(x, y, z + 1);
                v1 = new Vector3(x, y, z);
                v2 = new Vector3(x, y + 1, z);
                v3 = new Vector3(x, y + 1, z + 1);

                uv0 = new Vector2(u, 0);
                uv1 = new Vector2(u + textureSize, 0);
                uv2 = new Vector2(u + textureSize, textureSize);
                uv3 = new Vector2(u, textureSize);
                break;

            case Direction.Up:
                v0 = new Vector3(x, y + 1, z);
                v1 = new Vector3(x + 1, y + 1, z);
                v2 = new Vector3(x + 1, y + 1, z + 1);
                v3 = new Vector3(x, y + 1, z + 1);

                uv0 = new Vector2(u, 0);
                uv1 = new Vector2(u + textureSize, 0);
                uv2 = new Vector2(u + textureSize, textureSize);
                uv3 = new Vector2(u, textureSize);
                break;

            case Direction.Down:
                v0 = new Vector3(x, y, z);
                v1 = new Vector3(x, y, z + 1);
                v2 = new Vector3(x + 1, y, z + 1);
                v3 = new Vector3(x + 1, y, z);

                uv0 = new Vector2(u, 0);
                uv1 = new Vector2(u + textureSize, 0);
                uv2 = new Vector2(u + textureSize, textureSize);
                uv3 = new Vector2(u, textureSize);
                break;

            default:
                return;
        }

        int startIndex = vertices.Count;
        vertices.Add(v0);
        vertices.Add(v1);
        vertices.Add(v2);
        vertices.Add(v3);

        uvs.Add(uv0);
        uvs.Add(uv1);
        uvs.Add(uv2);
        uvs.Add(uv3);

        triangles.Add(startIndex + 0);
        triangles.Add(startIndex + 3);
        triangles.Add(startIndex + 2);
        triangles.Add(startIndex + 2);
        triangles.Add(startIndex + 1);
        triangles.Add(startIndex + 0);
    }

    int GetTextureIndex(Block.BlockType type)
    {
        switch (type)
        {
            case Block.BlockType.Stone: return 1;
            case Block.BlockType.Dirt: return 2;
            case Block.BlockType.Grass: return 3;
            case Block.BlockType.Wood: return 4;
            case Block.BlockType.Leaves: return 5;
            default: return 0;
        }
    }

    public void UpdateMesh()
    {
        if (mesh == null)
        {
            mesh = new Mesh();
            mesh.name = $"Chunk_{chunkX}_{chunkZ}";
        }

        mesh.Clear();
        mesh.vertices = vertices.ToArray();
        mesh.triangles = triangles.ToArray();
        mesh.uv = uvs.ToArray();
        mesh.RecalculateBounds();
        mesh.RecalculateNormals();

        GetComponent<MeshFilter>().mesh = mesh;

        MeshCollider collider = GetComponent<MeshCollider>();
        if (collider != null)
        {
            collider.sharedMesh = null;
            collider.sharedMesh = mesh;
        }
    }

    public Block GetBlock(int x, int y, int z)
    {
        if (x < 0 || x >= chunkWidth || y < 0 || y >= chunkHeight || z < 0 || z >= chunkDepth)
            return null;
        return blocks[x, y, z];
    }
}