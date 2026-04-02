using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
[RequireComponent(typeof(MeshCollider))]
public class Chunck : MonoBehaviour
{
    // Chunk的尺寸（每个Chunk包含多少方块）
    public int chunkWidth = 16;
    public int chunkHeight = 16;
    public int chunkDepth = 16;

    // 新增：Chunk在世界的坐标（不是方块坐标！）
    [HideInInspector]
    public int chunkX;  // Chunk的X索引
    [HideInInspector]
    public int chunkZ;  // Chunk的Z索引

    // 三维数组存储方块
    private Block[,,] blocks;

    List<Vector3> vertices = new List<Vector3>();
    List<int> triangles = new List<int>();
    Mesh mesh;

    // 新增：世界坐标转Chunk坐标的方法
    public static Vector2Int GetChunkPosition(Vector3 worldPos, int chunkSize)
    {
        int x = Mathf.FloorToInt(worldPos.x / chunkSize);
        int z = Mathf.FloorToInt(worldPos.z / chunkSize);
        return new Vector2Int(x, z);
    }

    // 初始化Chunk（由ChunkManager调用）
    public void Initialize(int x, int z, int width = 16, int height = 16, int depth = 16)
    {
        chunkX = x;
        chunkZ = z;
        chunkWidth = width;
        chunkHeight = height;
        chunkDepth = depth;

        // 设置位置（世界坐标）
        transform.position = new Vector3(x * chunkWidth, 0, z * chunkDepth);
        gameObject.name = $"Chunk_{x}_{z}";

        // 初始化方块数组
        blocks = new Block[chunkWidth, chunkHeight, chunkDepth];

        // 先用空气填充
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

        // 生成地形
        GenerateTerrain();

        // 生成网格
        GenerateMesh();
        UpdateMesh();
    }

    // 生成地形（使用柏林噪声）
    void GenerateTerrain()
    {
        // 世界坐标的偏移
        int worldOffsetX = chunkX * chunkWidth;
        int worldOffsetZ = chunkZ * chunkDepth;

        for (int x = 0; x < chunkWidth; x++)
        {
            for (int z = 0; z < chunkDepth; z++)
            {
                // 获取世界坐标
                float worldX = worldOffsetX + x;
                float worldZ = worldOffsetZ + z;

                // 使用柏林噪声生成高度
                // 柏林噪声返回0-1之间的值
                float noiseValue = Mathf.PerlinNoise(worldX * 0.1f, worldZ * 0.1f);

                // 将噪声映射到高度范围（3-10格）
                int height = Mathf.FloorToInt(noiseValue * 7) + 3;

                // 限制高度范围
                height = Mathf.Clamp(height, 1, chunkHeight - 1);

                for (int y = 0; y < chunkHeight; y++)
                {
                    if (y < height)
                    {
                        // 最上层是草
                        if (y == height - 1)
                        {
                            blocks[x, y, z] = new Block(Block.BlockType.Grass);
                        }
                        // 中间是泥土
                        else if (y >= height - 4)
                        {
                            blocks[x, y, z] = new Block(Block.BlockType.Dirt);
                        }
                        // 下面是石头
                        else
                        {
                            blocks[x, y, z] = new Block(Block.BlockType.Stone);
                        }
                    }
                }
            }
        }

        // 随机生成一些树木
        if (Random.Range(0, 100) < 10) // 10%的Chunk会有树
        {
            int treeX = Random.Range(3, chunkWidth - 3);
            int treeZ = Random.Range(3, chunkDepth - 3);

            // 找到地面高度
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

    // 生成一棵树
    void GenerateTree(int x, int y, int z)
    {
        // 树干（4格高）
        for (int i = 0; i < 4; i++)
        {
            if (y + i < chunkHeight)
            {
                blocks[x, y + i, z] = new Block(Block.BlockType.Wood);
            }
        }

        // 树叶（简单的树冠）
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
                        // 计算距离中心的半径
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

    // 生成网格（和之前一样）
    void GenerateMesh()
    {
        vertices.Clear();
        triangles.Clear();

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
                    if (z + 1 >= chunkDepth || !blocks[x, y, z + 1].isSolid || blocks[x, y, z + 1].isTransparent)
                        AddFace(x, y, z, FaceDirection.Front, currentBlock);

                    if (z - 1 < 0 || !blocks[x, y, z - 1].isSolid || blocks[x, y, z - 1].isTransparent)
                        AddFace(x, y, z, FaceDirection.Back, currentBlock);

                    if (x + 1 >= chunkWidth || !blocks[x + 1, y, z].isSolid || blocks[x + 1, y, z].isTransparent)
                        AddFace(x, y, z, FaceDirection.Right, currentBlock);

                    if (x - 1 < 0 || !blocks[x - 1, y, z].isSolid || blocks[x - 1, y, z].isTransparent)
                        AddFace(x, y, z, FaceDirection.Left, currentBlock);

                    if (y + 1 >= chunkHeight || !blocks[x, y + 1, z].isSolid || blocks[x, y + 1, z].isTransparent)
                        AddFace(x, y, z, FaceDirection.Up, currentBlock);

                    if (y - 1 < 0 || !blocks[x, y - 1, z].isSolid || blocks[x, y - 1, z].isTransparent)
                        AddFace(x, y, z, FaceDirection.Down, currentBlock);
                }
            }
        }
    }

    enum FaceDirection
    {
        Front, Back, Left, Right, Up, Down
    }

    void AddFace(int x, int y, int z, FaceDirection direction, Block block)
    {
        Vector3 v0, v1, v2, v3;

        switch (direction)
        {
            case FaceDirection.Front:
                v0 = new Vector3(x, y, z + 1);
                v1 = new Vector3(x, y + 1, z + 1);
                v2 = new Vector3(x + 1, y + 1, z + 1);
                v3 = new Vector3(x + 1, y, z + 1);
                break;

            case FaceDirection.Back:
                v0 = new Vector3(x, y + 1, z);
                v1 = new Vector3(x, y, z);
                v2 = new Vector3(x + 1, y, z);
                v3 = new Vector3(x + 1, y + 1, z);
                break;

            case FaceDirection.Right:
                v0 = new Vector3(x + 1, y, z);
                v1 = new Vector3(x + 1, y, z + 1);
                v2 = new Vector3(x + 1, y + 1, z + 1);
                v3 = new Vector3(x + 1, y + 1, z);
                break;

            case FaceDirection.Left:
                v0 = new Vector3(x, y, z + 1);
                v1 = new Vector3(x, y, z);
                v2 = new Vector3(x, y + 1, z);
                v3 = new Vector3(x, y + 1, z + 1);
                break;

            case FaceDirection.Up:
                v0 = new Vector3(x, y + 1, z);
                v1 = new Vector3(x + 1, y + 1, z);
                v2 = new Vector3(x + 1, y + 1, z + 1);
                v3 = new Vector3(x, y + 1, z + 1);
                break;

            case FaceDirection.Down:
                v0 = new Vector3(x, y, z);
                v1 = new Vector3(x, y, z + 1);
                v2 = new Vector3(x + 1, y, z + 1);
                v3 = new Vector3(x + 1, y, z);
                break;

            default:
                return;
        }

        int startIndex = vertices.Count;
        vertices.Add(v0);
        vertices.Add(v1);
        vertices.Add(v2);
        vertices.Add(v3);

        triangles.Add(startIndex + 0);
        triangles.Add(startIndex + 3);
        triangles.Add(startIndex + 2);
        triangles.Add(startIndex + 2);
        triangles.Add(startIndex + 1);
        triangles.Add(startIndex + 0);
    }

    void UpdateMesh()
    {
        if (mesh == null)
        {
            mesh = new Mesh();
            mesh.name = $"Chunk_{chunkX}_{chunkZ}";
        }

        mesh.Clear();
        mesh.vertices = vertices.ToArray();
        mesh.triangles = triangles.ToArray();
        mesh.RecalculateBounds();
        mesh.RecalculateNormals();

        GetComponent<MeshFilter>().mesh = mesh;
        GetComponent<MeshCollider>().sharedMesh = mesh;
    }

    // 获取方块
    public Block GetBlock(int x, int y, int z)
    {
        if (x < 0 || x >= chunkWidth || y < 0 || y >= chunkHeight || z < 0 || z >= chunkDepth)
            return null;
        return blocks[x, y, z];
    }
}