using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
[RequireComponent(typeof(MeshCollider))]
public class Chunck : MonoBehaviour
{
    public Texture2D blockAtlas;
    public int chunkWidth = 16;
    public int chunkHeight = 16;
    public int chunkDepth = 16;

    private Block[,,] blocks;

    List<Vector3> vertices = new List<Vector3>();
    List<int> triangles = new List<int>();
    List<Vector2> uv = new List<Vector2>();  // 新增：存储UV坐标
    Mesh mesh;

    void Start()
    {
        // 确保BlockList存在
        if (BlockList.Instance == null)
        {
            GameObject blockListObj = new GameObject("BlockList");
            blockListObj.AddComponent<BlockList>();
        }

        // 初始化三维数组
        blocks = new Block[chunkWidth, chunkHeight, chunkDepth];

        // 填充空气
        for (int x = 0; x < chunkWidth; x++)
        {
            for (int y = 0; y < chunkHeight; y++)
            {
                for (int z = 0; z < chunkDepth; z++)
                {
                    blocks[x, y, z] = new Block(Block.BlockType.Air);
                }
            }
        }

        // 生成测试地形
        GenerateTestTerrain();

        // 生成网格
        GenerateMesh();

        // 创建材质
        CreateMaterial();

        // 赋值给组件
        mesh = new Mesh();
        mesh.name = "Chunck";
        mesh.vertices = vertices.ToArray();
        mesh.triangles = triangles.ToArray();
        mesh.uv = uv.ToArray();  // 添加UV坐标
        mesh.RecalculateBounds();
        mesh.RecalculateNormals();

        GetComponent<MeshCollider>().sharedMesh = mesh;
        GetComponent<MeshFilter>().mesh = mesh;
    }

    // 创建材质（使用标准材质和贴图）
    void CreateMaterial()
    {
        MeshRenderer renderer = GetComponent<MeshRenderer>();
        Material material = new Material(Shader.Find("Standard"));

        // 使用拖拽的贴图
        if (blockAtlas != null)
        {
            material.mainTexture = blockAtlas;
            Debug.Log("成功加载贴图：" + blockAtlas.name);
        }
        else
        {
            Debug.LogError("请将贴图拖拽到 Chunck 组件的 Block Atlas 字段中！");
            material.color = Color.gray; // 使用灰色方便调试
        }

        renderer.material = material;
    }
    // 生成地形
    void GenerateTestTerrain()
    {
        for (int x = 0; x < chunkWidth; x++)
        {
            for (int z = 0; z < chunkDepth; z++)
            {
                int height = 5 + Mathf.RoundToInt(Mathf.Sin(x * 0.5f) * Mathf.Cos(z * 0.5f) * 2);

                for (int y = 0; y < chunkHeight; y++)
                {
                    if (y < height)
                    {
                        if (y == height - 1)
                        {
                            blocks[x, y, z] = new Block(Block.BlockType.Grass);
                        }
                        else if (y >= height - 4)
                        {
                            blocks[x, y, z] = new Block(Block.BlockType.Dirt);
                        }
                        else
                        {
                            blocks[x, y, z] = new Block(Block.BlockType.Stone);
                        }
                    }
                }
            }
        }

        // 添加树木
        AddTree(5, 6, 5);
        AddTree(10, 6, 8);
        AddTree(3, 6, 12);
    }

    void AddTree(int x, int y, int z)
    {
        if (x < 0 || x >= chunkWidth || z < 0 || z >= chunkDepth)
            return;

        // 树干
        for (int i = 0; i < 4; i++)
        {
            if (y + i < chunkHeight)
            {
                blocks[x, y + i, z] = new Block(Block.BlockType.Wood);
            }
        }

        // 树叶
        int leafStartY = y + 2;
        for (int ix = -1; ix <= 1; ix++)
        {
            for (int iz = -1; iz <= 1; iz++)
            {
                for (int iy = 0; iy < 2; iy++)
                {
                    int newX = x + ix;
                    int newZ = z + iz;
                    int newY = leafStartY + iy;

                    if (newX >= 0 && newX < chunkWidth &&
                        newZ >= 0 && newZ < chunkDepth &&
                        newY >= 0 && newY < chunkHeight)
                    {
                        if (blocks[newX, newY, newZ].type == Block.BlockType.Air)
                        {
                            blocks[newX, newY, newZ] = new Block(Block.BlockType.Leaves);
                        }
                    }
                }
            }
        }
    }

    void GenerateMesh()
    {
        vertices.Clear();
        triangles.Clear();
        uv.Clear();  // 清空UV列表

        for (int x = 0; x < chunkWidth; x++)
        {
            for (int y = 0; y < chunkHeight; y++)
            {
                for (int z = 0; z < chunkDepth; z++)
                {
                    Block currentBlock = blocks[x, y, z];

                    if (!currentBlock.isSolid)
                        continue;

                    // 获取这个方块的贴图数据
                    BlockTextureData textureData = BlockList.Instance.GetBlockTexture(currentBlock.type);

                    // 前面 (Z+)
                    if (z + 1 >= chunkDepth || !blocks[x, y, z + 1].isSolid || blocks[x, y, z + 1].isTransparent)
                        AddFace(x, y, z, FaceDirection.Front, textureData.sideUV);

                    // 后面 (Z-)
                    if (z - 1 < 0 || !blocks[x, y, z - 1].isSolid || blocks[x, y, z - 1].isTransparent)
                        AddFace(x, y, z, FaceDirection.Back, textureData.sideUV);

                    // 右面 (X+)
                    if (x + 1 >= chunkWidth || !blocks[x + 1, y, z].isSolid || blocks[x + 1, y, z].isTransparent)
                        AddFace(x, y, z, FaceDirection.Right, textureData.sideUV);

                    // 左面 (X-)
                    if (x - 1 < 0 || !blocks[x - 1, y, z].isSolid || blocks[x - 1, y, z].isTransparent)
                        AddFace(x, y, z, FaceDirection.Left, textureData.sideUV);

                    // 上面 (Y+)
                    if (y + 1 >= chunkHeight || !blocks[x, y + 1, z].isSolid || blocks[x, y + 1, z].isTransparent)
                        AddFace(x, y, z, FaceDirection.Up, textureData.topUV);

                    // 下面 (Y-)
                    if (y - 1 < 0 || !blocks[x, y - 1, z].isSolid || blocks[x, y - 1, z].isTransparent)
                        AddFace(x, y, z, FaceDirection.Down, textureData.bottomUV);
                }
            }
        }
    }

    enum FaceDirection
    {
        Front, Back, Left, Right, Up, Down
    }

    // 修改AddFace，添加UV参数
    void AddFace(int x, int y, int z, FaceDirection direction, Vector2[] uvCoordinates)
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

        // 添加三角形
        triangles.Add(startIndex + 0);
        triangles.Add(startIndex + 3);
        triangles.Add(startIndex + 2);
        triangles.Add(startIndex + 2);
        triangles.Add(startIndex + 1);
        triangles.Add(startIndex + 0);

        // 添加UV坐标（与顶点顺序对应）
        uv.Add(uvCoordinates[0]);  // 左下
        uv.Add(uvCoordinates[1]);  // 右下
        uv.Add(uvCoordinates[2]);  // 右上
        uv.Add(uvCoordinates[3]);  // 左上
    }

    // 辅助方法
    public bool IsSolidBlock(int x, int y, int z)
    {
        if (x < 0 || x >= chunkWidth || y < 0 || y >= chunkHeight || z < 0 || z >= chunkDepth)
            return true;

        return blocks[x, y, z].isSolid;
    }

    public Block GetBlock(int x, int y, int z)
    {
        if (x < 0 || x >= chunkWidth || y < 0 || y >= chunkHeight || z < 0 || z >= chunkDepth)
            return null;

        return blocks[x, y, z];
    }

    public void SetBlock(int x, int y, int z, Block.BlockType type)
    {
        if (x < 0 || x >= chunkWidth || y < 0 || y >= chunkHeight || z < 0 || z >= chunkDepth)
            return;

        blocks[x, y, z] = new Block(type);

        // 重新生成网格
        GenerateMesh();
        UpdateMesh();
    }

    void UpdateMesh()
    {
        vertices.Clear();
        triangles.Clear();
        uv.Clear();

        GenerateMesh();

        mesh.Clear();  // 清空网格数据
        mesh.vertices = vertices.ToArray();
        mesh.triangles = triangles.ToArray();
        mesh.uv = uv.ToArray();
        mesh.RecalculateBounds();
        mesh.RecalculateNormals();

        GetComponent<MeshCollider>().sharedMesh = mesh;
    }
}