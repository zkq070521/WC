using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WorldManager : MonoBehaviour
{
    public static WorldManager Instance;

    private Dictionary<Vector2Int, Chunck> allChunks = new Dictionary<Vector2Int, Chunck>();

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void RegisterChunk(Chunck chunk, int x, int z)
    {
        Vector2Int key = new Vector2Int(x, z);
        if (!allChunks.ContainsKey(key))
        {
            allChunks.Add(key, chunk);
        }
    }

    public void UnregisterChunk(int x, int z)
    {
        Vector2Int key = new Vector2Int(x, z);
        if (allChunks.ContainsKey(key))
        {
            allChunks.Remove(key);
        }
    }

    public Chunck GetChunkAtWorldPosition(Vector3 worldPos)
    {
        int chunkX = Mathf.FloorToInt(worldPos.x / 16);
        int chunkZ = Mathf.FloorToInt(worldPos.z / 16);
        Vector2Int key = new Vector2Int(chunkX, chunkZ);

        if (allChunks.ContainsKey(key))
        {
            return allChunks[key];
        }
        return null;
    }

    public Chunck GetChunkAtChunkPosition(int x, int z)
    {
        Vector2Int key = new Vector2Int(x, z);
        if (allChunks.ContainsKey(key))
        {
            return allChunks[key];
        }
        return null;
    }
}