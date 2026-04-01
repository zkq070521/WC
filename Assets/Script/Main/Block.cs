using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 这个类用于定义单个方块的属性
// 注意：这个类不需要挂载到物体上，它只是一个"数据容器"
public class Block
{
    // 方块类型枚举（方便阅读）
    public enum BlockType
    {
        Air = 0,      // 空气
        Stone = 1,    // 石头
        Dirt = 2,     // 泥土
        Grass = 3,    // 草方块
        Wood = 4,     // 木头
        Leaves = 5    // 树叶
    }

    // 方块的类型
    public BlockType type;

    // 方块是否可以被穿过（比如空气、水）
    public bool isSolid;

    // 方块是否透明（用于性能优化，透明的方块需要特殊渲染）
    public bool isTransparent;

    // 方块的硬度（破坏所需时间，后面会用到）
    public float hardness;

    // 构造方法：创建一个新的方块
    public Block(BlockType blockType)
    {
        type = blockType;

        // 根据类型设置属性
        switch (type)
        {
            case BlockType.Air:
                isSolid = false;
                isTransparent = true;
                hardness = 0;
                break;

            case BlockType.Stone:
                isSolid = true;
                isTransparent = false;
                hardness = 2f;  // 石头比较硬
                break;

            case BlockType.Dirt:
                isSolid = true;
                isTransparent = false;
                hardness = 0.5f;  // 泥土较软
                break;

            case BlockType.Grass:
                isSolid = true;
                isTransparent = false;
                hardness = 0.6f;  // 草方块
                break;

            case BlockType.Wood:
                isSolid = true;
                isTransparent = false;
                hardness = 1.5f;  // 木头
                break;

            case BlockType.Leaves:
                isSolid = true;
                isTransparent = true;  // 树叶半透明
                hardness = 0.3f;
                break;
        }
    }

    // 获取方块的名字（用于UI显示）
    public string GetName()
    {
        switch (type)
        {
            case BlockType.Stone:
                return "石头";
            case BlockType.Dirt:
                return "泥土";
            case BlockType.Grass:
                return "草方块";
            case BlockType.Wood:
                return "木头";
            case BlockType.Leaves:
                return "树叶";
            default:
                return "空气";
        }
    }
}