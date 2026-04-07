using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ChunkManager : MonoBehaviour
{
    [Header("Chunk设置")]
    public GameObject chunkPrefab;      // Chunk预制体
    public int chunkSize = 16;          // Chunk大小（16x16方块）
    public int renderDistance = 3;      // 渲染距离（3 = 7x7个Chunk）

    [Header("玩家")]
    public Transform player;

    // 存储已加载的Chunk
    private Dictionary<Vector2Int, Chunck> loadedChunks = new Dictionary<Vector2Int, Chunck>();

    // 当前玩家所在的Chunk坐标
    private Vector2Int currentChunkPos;

    void Start()
    {
        if (player == null)
        {
            // 尝试找到玩家
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
                player = playerObj.transform;
            else
                Debug.LogError("找不到玩家！请给玩家物体添加'Player'标签");
        }

        if (chunkPrefab == null)
        {
            Debug.LogError("请将Chunk预制体拖拽到ChunkManager的chunkPrefab字段");
            return;
        }

        // 初始加载
        currentChunkPos = GetChunkPosition(player.position);
        UpdateChunks();
    }

    void Update()
    {
        if (player == null) return;

        // 检查玩家是否移动到了新的Chunk
        Vector2Int newChunkPos = GetChunkPosition(player.position);
        if (newChunkPos != currentChunkPos)
        {
            currentChunkPos = newChunkPos;
            UpdateChunks();
        }
    }

    // 获取世界坐标对应的Chunk坐标
    Vector2Int GetChunkPosition(Vector3 worldPos)
    {
        int x = Mathf.FloorToInt(worldPos.x / chunkSize);
        int z = Mathf.FloorToInt(worldPos.z / chunkSize);
        return new Vector2Int(x, z);
    }

    // 更新所有Chunk（九宫格加载）
    void UpdateChunks()
    {
        // 需要加载的Chunk坐标集合
        HashSet<Vector2Int> chunksToKeep = new HashSet<Vector2Int>();

        // 计算需要加载的Chunk范围（九宫格）
        for (int x = -renderDistance; x <= renderDistance; x++)
        {
            for (int z = -renderDistance; z <= renderDistance; z++)
            {
                Vector2Int chunkPos = new Vector2Int(currentChunkPos.x + x, currentChunkPos.y + z);
                chunksToKeep.Add(chunkPos);

                // 如果这个Chunk还没加载，就加载它
                if (!loadedChunks.ContainsKey(chunkPos))
                {
                    LoadChunk(chunkPos);
                }
            }
        }

        // 卸载不再需要的Chunk
        List<Vector2Int> toRemove = new List<Vector2Int>();
        foreach (var chunk in loadedChunks)
        {
            if (!chunksToKeep.Contains(chunk.Key))
            {
                toRemove.Add(chunk.Key);
            }
        }

        foreach (Vector2Int pos in toRemove)
        {
            UnloadChunk(pos);
        }
    }

    void LoadChunk(Vector2Int chunkPos)
    {
        GameObject chunkObj = Instantiate(chunkPrefab, transform);
        Chunck chunk = chunkObj.GetComponent<Chunck>();

        if (chunk == null)
        {
            Debug.LogError("Chunk预制体没有Chunck组件！");
            Destroy(chunkObj);
            return;
        }

        chunk.Initialize(chunkPos.x, chunkPos.y);

        // 注册到世界管理器
        if (WorldManager.Instance != null)
        {
            WorldManager.Instance.RegisterChunk(chunk, chunkPos.x, chunkPos.y);
        }

        loadedChunks.Add(chunkPos, chunk);
    }

    void UnloadChunk(Vector2Int chunkPos)
    {
        if (loadedChunks.TryGetValue(chunkPos, out Chunck chunk))
        {
            // 从世界管理器注销
            if (WorldManager.Instance != null)
            {
                WorldManager.Instance.UnregisterChunk(chunkPos.x, chunkPos.y);
            }

            Destroy(chunk.gameObject);
            loadedChunks.Remove(chunkPos);
        }
    }
    // 获取指定位置的Chunk（供其他脚本使用）
    public Chunck GetChunk(Vector2Int chunkPos)
    {
        loadedChunks.TryGetValue(chunkPos, out Chunck chunk);
        return chunk;
    }

    // 获取世界坐标的方块
    public Block GetBlockAtWorldPosition(Vector3 worldPos)
    {
        Vector2Int chunkPos = GetChunkPosition(worldPos);
        Chunck chunk = GetChunk(chunkPos);

        if (chunk == null) return null;

        // 计算Chunk内的局部坐标
        int localX = Mathf.FloorToInt(worldPos.x) - (chunkPos.x * chunkSize);
        int localY = Mathf.FloorToInt(worldPos.y);
        int localZ = Mathf.FloorToInt(worldPos.z) - (chunkPos.y * chunkSize);

        return chunk.GetBlock(localX, localY, localZ);
    }
}