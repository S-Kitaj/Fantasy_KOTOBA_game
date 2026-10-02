using UnityEngine;
using UnityEngine.InputSystem;


public class Player1Controller : MonoBehaviour
{
    // Variables related to player character movement
    public InputAction MoveAction;
    InputAction dashAction;

    Rigidbody2D rigidbody2d;
    Vector2 move;
    public float speed = 3.0f;
    public float dashSpeed = 6.0f;

    // Variables related to the health system
    public int maxHealth = 1;
    public int health { get { return currentHealth; } }
    int currentHealth;

    // Variables related to temporary invincibility
    public float timeInvincible = 2.0f;
    bool isInvincible;
    float damageCooldown;
    public float currentSpeed;
    Animator animator;
    SpriteRenderer spriteRenderer;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        MoveAction.Enable(); 
        rigidbody2d = GetComponent<Rigidbody2D>(); 
        currentHealth = maxHealth; 
        dashAction = InputSystem.actions.FindAction("Dash");
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    // Update is called once per frame
    void Update()
    {
        move = MoveAction.ReadValue<Vector2>();
        if (move.y < 0)
        {
            animator.SetInteger("Direction", 0); // 下
        }
        else if (move.y > 0)
        {
            animator.SetInteger("Direction", 1); // 上
        }
        else if (move.x < 0)
        {
            animator.SetInteger("Direction", 2); // 左
            spriteRenderer.flipX = false;
        }
        else if (move.x > 0)
        {
            animator.SetInteger("Direction", 2); // 横向き画像を使用
            spriteRenderer.flipX = true;
        }
        animator.SetBool("IsMoving", move.sqrMagnitude > 0);

        //Debug.Log(move);
        //Debug.Log(Keyboard.current.leftShiftKey.isPressed);
        if (isInvincible)
        {
            damageCooldown -= Time.deltaTime;
            if (damageCooldown < 0)
            {
                isInvincible = false;
            }
        }

        if (Keyboard.current.leftShiftKey.isPressed)
        {
            currentSpeed = dashSpeed;
        }
        else
        {
            currentSpeed = speed;
        }

        
    }
    // FixedUpdate has the same call rate as the physics system
    void FixedUpdate()
    {
        Vector2 position = (Vector2)rigidbody2d.position + move * currentSpeed * Time.deltaTime;
        rigidbody2d.MovePosition(position);
    }

    public void ChangeHealth(int amount)
    {
        if (amount < 0)
        {
            if (isInvincible)
            {
                return;
            }
            isInvincible = true;
            damageCooldown = timeInvincible;
        }

        currentHealth = Mathf.Clamp(currentHealth + amount, 0, maxHealth);
        Debug.Log(currentHealth + "/" + maxHealth);
    }
}