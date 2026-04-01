using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 这个类管理所有方块的贴图信息
public class BlockList : MonoBehaviour
{
    // 单例模式，方便其他脚本访问
    public static BlockList Instance;

    // 贴图集的大小（假设每行有4个贴图）
    public int textureWidth = 4;
    public int textureHeight = 4;

    // 每个贴图的大小（像素）
    public float textureSize = 0.25f; // 1/4 = 0.25

    // 存储每个方块类型的贴图信息
    private Dictionary<Block.BlockType, BlockTextureData> textureMap;

    void Awake()
    {
        // 单例初始化
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }

        InitializeTextures();
    }

    void InitializeTextures()
    {
        textureMap = new Dictionary<Block.BlockType, BlockTextureData>();

        // 示例：假设你的贴图位置如下
        // 石头在 (0, 0)
        textureMap[Block.BlockType.Stone] = new BlockTextureData(
            GetTextureUV(0, 0),  // 侧面
            GetTextureUV(0, 0),  // 上面
            GetTextureUV(0, 0)   // 下面
        );

        // 泥土在 (1, 0)
        textureMap[Block.BlockType.Dirt] = new BlockTextureData(
            GetTextureUV(1, 0),
            GetTextureUV(1, 0),
            GetTextureUV(1, 0)
        );

        // 草方块：侧面(2,0) 上面(3,0) 下面(1,0)
        textureMap[Block.BlockType.Grass] = new BlockTextureData(
            GetTextureUV(2, 0),  // 侧面（带草的泥土）
            GetTextureUV(3, 0),  // 上面（草）
            GetTextureUV(1, 0)   // 下面（泥土）
        );

        // 木头在 (0, 1)
        textureMap[Block.BlockType.Wood] = new BlockTextureData(
            GetTextureUV(0, 1),
            GetTextureUV(0, 1),
            GetTextureUV(0, 1)
        );

        // 树叶在 (1, 1)
        textureMap[Block.BlockType.Leaves] = new BlockTextureData(
            GetTextureUV(1, 1),
            GetTextureUV(1, 1),
            GetTextureUV(1, 1)
        );
    }

    // 获取指定坐标的UV（贴图坐标）
    Vector2[] GetTextureUV(int x, int y)
    {
        // 计算贴图在贴图集中的位置
        float uMin = x * textureSize;
        float vMin = y * textureSize;
        float uMax = uMin + textureSize;
        float vMax = vMin + textureSize;

        // 返回四个顶点对应的UV坐标
        return new Vector2[]
        {
            new Vector2(uMin, vMin),  // 左下
            new Vector2(uMax, vMin),  // 右下
            new Vector2(uMax, vMax),  // 右上
            new Vector2(uMin, vMax)   // 左上
        };
    }

    // 获取方块的贴图数据
    public BlockTextureData GetBlockTexture(Block.BlockType type)
    {
        if (textureMap.ContainsKey(type))
        {
            return textureMap[type];
        }
        return textureMap[Block.BlockType.Stone]; // 默认返回石头
    }
}

// 存储一个方块的六个面的贴图信息
public class BlockTextureData
{
    public Vector2[] sideUV;   // 侧面的UV
    public Vector2[] topUV;     // 顶面的UV
    public Vector2[] bottomUV;  // 底面的UV

    public BlockTextureData(Vector2[] side, Vector2[] top, Vector2[] bottom)
    {
        sideUV = side;
        topUV = top;
        bottomUV = bottom;
    }
}