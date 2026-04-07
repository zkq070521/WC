using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BlockRaycaster : MonoBehaviour
{
    [Header("射线设置")]
    public float rayDistance = 5f;
    public LayerMask blockLayer;

    [Header("方块选择")]
    public Block.BlockType selectedBlockType = Block.BlockType.Stone; // 当前选中的方块类型

    [Header("视觉效果")]
    public Material highlightMaterial;
    public Color highlightColor = new Color(1, 1, 0, 0.5f);

    [Header("准星")]
    public Texture2D crosshairTexture;
    public int crosshairSize = 20;

    private RaycastHit hitInfo;
    private GameObject currentHighlightObject;
    private bool isHit = false;
    private Chunck currentChunk;
    private Vector3Int currentBlockPos;

    void Start()
    {
        if (blockLayer == 0)
        {
            blockLayer = LayerMask.GetMask("Default");
        }

        if (crosshairTexture == null)
        {
            crosshairTexture = CreateSimpleCrosshair();
        }
    }

    void Update()
    {
        // 射线检测
        RaycastBlock();

        // 左键破坏
        if (Input.GetMouseButtonDown(0))
        {
            TryBreakBlock();
        }

        // 右键放置
        if (Input.GetMouseButtonDown(1))
        {
            TryPlaceBlock();
        }

        // 数字键切换方块类型
        HandleBlockSelection();
    }

    void RaycastBlock()
    {
        Ray ray = Camera.main.ScreenPointToRay(new Vector3(Screen.width / 2, Screen.height / 2, 0));

        if (Physics.Raycast(ray, out hitInfo, rayDistance, blockLayer))
        {
            if (!isHit)
            {
                isHit = true;

                // 获取Chunk和方块位置
                currentChunk = hitInfo.collider.GetComponent<Chunck>();
                if (currentChunk != null)
                {
                    Vector3 localPos = hitInfo.point - currentChunk.transform.position;
                    currentBlockPos = new Vector3Int(
                        Mathf.FloorToInt(localPos.x - hitInfo.normal.x * 0.01f),
                        Mathf.FloorToInt(localPos.y - hitInfo.normal.y * 0.01f),
                        Mathf.FloorToInt(localPos.z - hitInfo.normal.z * 0.01f)
                    );

                    // 显示高亮效果
                    ShowHighlight(currentBlockPos);
                }
            }
        }
        else
        {
            if (isHit)
            {
                isHit = false;
                HideHighlight();
            }
        }
    }

    void ShowHighlight(Vector3Int blockPos)
    {
        // 创建一个简单的方块轮廓效果
        if (currentHighlightObject == null)
        {
            currentHighlightObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            currentHighlightObject.name = "BlockHighlight";

            // 设置材质
            Material mat = new Material(Shader.Find("Sprites/Default"));
            mat.color = highlightColor;
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = 3000;

            currentHighlightObject.GetComponent<Renderer>().material = mat;

            // 禁用碰撞
            Destroy(currentHighlightObject.GetComponent<Collider>());
        }

        // 设置位置（稍微比方块大一点）
        Vector3 worldPos = currentChunk.transform.position + new Vector3(blockPos.x, blockPos.y, blockPos.z);
        currentHighlightObject.transform.position = worldPos + Vector3.one * 0.5f;
        currentHighlightObject.transform.localScale = Vector3.one * 1.02f;
        currentHighlightObject.SetActive(true);
    }

    void HideHighlight()
    {
        if (currentHighlightObject != null)
        {
            currentHighlightObject.SetActive(false);
        }
    }

    void TryBreakBlock()
    {
        if (isHit && currentChunk != null)
        {
            bool success = currentChunk.BreakBlock(currentBlockPos.x, currentBlockPos.y, currentBlockPos.z);
            if (success)
            {
                Debug.Log($"成功破坏方块: {currentBlockPos}");
                HideHighlight();
            }
        }
    }

    void TryPlaceBlock()
    {
        if (isHit && currentChunk != null)
        {
            // 计算放置位置（在击中的面的外侧）
            Vector3 placePos = hitInfo.point + hitInfo.normal * 0.5f;
            Vector3 localPlacePos = placePos - currentChunk.transform.position;

            int x = Mathf.FloorToInt(localPlacePos.x);
            int y = Mathf.FloorToInt(localPlacePos.y);
            int z = Mathf.FloorToInt(localPlacePos.z);

            bool success = currentChunk.PlaceBlock(x, y, z, selectedBlockType);
            if (success)
            {
                Debug.Log($"成功放置方块: {x}, {y}, {z}, 类型: {selectedBlockType}");
            }
        }
    }

    void HandleBlockSelection()
    {
        // 数字键1-5切换方块类型
        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            selectedBlockType = Block.BlockType.Stone;
            Debug.Log("当前方块: 石头");
        }
        else if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            selectedBlockType = Block.BlockType.Dirt;
            Debug.Log("当前方块: 泥土");
        }
        else if (Input.GetKeyDown(KeyCode.Alpha3))
        {
            selectedBlockType = Block.BlockType.Grass;
            Debug.Log("当前方块: 草方块");
        }
        else if (Input.GetKeyDown(KeyCode.Alpha4))
        {
            selectedBlockType = Block.BlockType.Wood;
            Debug.Log("当前方块: 木头");
        }
        else if (Input.GetKeyDown(KeyCode.Alpha5))
        {
            selectedBlockType = Block.BlockType.Leaves;
            Debug.Log("当前方块: 树叶");
        }
    }

    Texture2D CreateSimpleCrosshair()
    {
        Texture2D texture = new Texture2D(32, 32);
        Color[] colors = new Color[32 * 32];

        for (int i = 0; i < colors.Length; i++)
        {
            colors[i] = Color.clear;
        }

        for (int i = 14; i <= 17; i++)
        {
            colors[i * 32 + 15] = Color.white;
            colors[i * 32 + 16] = Color.white;
            colors[15 * 32 + i] = Color.white;
            colors[16 * 32 + i] = Color.white;
        }

        texture.SetPixels(colors);
        texture.Apply();
        return texture;
    }

    void OnGUI()
    {
        if (crosshairTexture != null)
        {
            float x = (Screen.width - crosshairSize) / 2;
            float y = (Screen.height - crosshairSize) / 2;
            GUI.DrawTexture(new Rect(x, y, crosshairSize, crosshairSize), crosshairTexture);
        }

        // 显示当前选中的方块
        GUI.Box(new Rect(10, Screen.height - 50, 150, 40), $"当前方块: {selectedBlockType}");
    }
}