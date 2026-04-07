using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 第一人称角色控制器
public class PlayerController : MonoBehaviour
{
    [Header("移动设置")]
    public float walkSpeed = 5f;      // 行走速度
    public float runSpeed = 10f;      // 奔跑速度
    public float jumpForce = 5f;      // 跳跃力度
    public bool isJump;

    private float jumpCooldown = 0f;
    public float gravity = -20f;       // 重力

    [Header("视角设置")]
    public float mouseSensitivity = 2f;  // 鼠标灵敏度
    public float maxLookAngle = 80f;     // 最大上下视角

    [Header("状态")]
    public bool canMove = true;           // 是否可移动
    public bool canJump = true;           // 是否可跳跃

    // 组件引用
    private CharacterController controller;
    private Camera playerCamera;

    // 移动相关变量
    private Vector3 velocity;
    public bool isGrounded;
    private float currentSpeed;

    // 视角相关变量
    private float xRotation = 0f;

    void Start()
    {
        // 获取组件
        controller = GetComponent<CharacterController>();
        playerCamera = GetComponentInChildren<Camera>();
        // 锁定鼠标到游戏窗口
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // 初始化当前速度
        currentSpeed = walkSpeed;
    }

    void Update()
    {
        if (!canMove) return;
        //isJump = !controller.isGrounded;
        isGrounded = controller.isGrounded;

        // 处理重力
        HandleGravity();
        HandleMovement();
        // 处理跳跃
        if (canJump)
        {
            HandleJump();
        }

        // 处理移动






        // 处理视角
        HandleMouseLook();

        // 处理奔跑
        HandleSprint();
    }

    void HandleMovement()
    {
        // 获取输入（WASD 或 方向键）
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");

        // 计算移动方向（相对于玩家朝向）
        Vector3 move = transform.right * horizontal + transform.forward * vertical;
        if (horizontal != 0 || vertical != 0)
        {
            // 应用移动
            controller.Move(move * currentSpeed * Time.deltaTime);
        }
    }

    void HandleJump()
    {
        jumpCooldown -= Time.deltaTime;

        if (Input.GetButtonDown("Jump") && isGrounded && jumpCooldown <= 0)
        {
            velocity.y = Mathf.Sqrt(jumpForce * -2f * gravity);
            jumpCooldown = 0.2f; // 200ms冷却
            isJump = true;
            Debug.Log("执行跳跃");
        }
    }

    void HandleGravity()
    {
        // 检查是否在地面上
        isGrounded = controller.isGrounded;

        // 重置垂直速度（在地面上时）
        if (isGrounded && velocity.y < 0)
        {
            velocity.y = -2f; // 轻微向下，保持贴地
        }

        // 应用重力
        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);

    }

    void HandleMouseLook()
    {
        // 获取鼠标移动
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        // 水平旋转（左右看）- 旋转整个玩家物体
        transform.Rotate(Vector3.up * mouseX);

        // 垂直旋转（上下看）- 只旋转相机
        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -maxLookAngle, maxLookAngle);
        playerCamera.transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
    }

    void HandleSprint()
    {
        // 按住左 Shift 奔跑
        if (Input.GetKey(KeyCode.LeftShift) && isGrounded)
        {
            currentSpeed = runSpeed;
        }
        else
        {
            currentSpeed = walkSpeed;
        }
    }

    // 公共方法：外部可以控制玩家状态
    public void SetCanMove(bool canMove)
    {
        this.canMove = canMove;

        // 当不能移动时，解锁鼠标
        if (!canMove)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }
}