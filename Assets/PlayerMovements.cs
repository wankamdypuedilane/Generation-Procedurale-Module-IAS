using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerMovements : MonoBehaviour
{
    public float speed = 5f;
    public float jumpForce = 7f;

    public SpriteRenderer spriteRenderer;

    private Rigidbody2D rb;

    private float moveInput;

    // Start is called before the first frame update
    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    // Update is called once per frame
    void Update()
    {
        // Horizontal movement only (let gravity handle Y)
        moveInput = Input.GetAxisRaw("Horizontal");
        if(moveInput > 0)
        {
            spriteRenderer.flipX = false; // Facing right
        }
        else if(moveInput < 0)
        {
            spriteRenderer.flipX = true; // Facing left
        }
        // Vertical movement
        if (Input.GetButtonDown("Jump"))
        {
            rb.velocity = new Vector2(rb.velocity.x, jumpForce);
        }
    }

    void FixedUpdate()
    {
        // Apply horizontal movement, keep current Y velocity (gravity)
        rb.velocity = new Vector2(moveInput * speed, rb.velocity.y);

    }
}
/*
using UnityEngine;

public class PlayerMovement2 : MonoBehaviour
{
    public float speed = 5f;
    public float jumpForce = 7f;

    private Rigidbody2D rb;
    // public Game_Manager gameManager;
    public Animator animator;

    private float moveInput;
    private bool isGrounded;

    public SpriteRenderer spriteRenderer;

    public Transform groundCheck;
    public float groundCheckRadius = 0.2f;
    public LayerMask groundLayer;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        //gameManager = FindObjectOfType<Game_Manager>();
    }

    void Update()
    {
        // if (gameManager.Player_Lives <= 0)
        // {
        //     Debug.Log("Game Over!");
        //     return;
        // }

        // Horizontal movement only (let gravity handle Y)
        moveInput = Input.GetAxisRaw("Horizontal");
        if(moveInput > 0)
        {
            spriteRenderer.flipX = false; // Facing right
        }
        else if(moveInput < 0)
        {
            spriteRenderer.flipX = true; // Facing left
        }
        animator.SetBool("Walking", Mathf.Abs(moveInput) > 0);

        // Ground check
        isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
        if (isGrounded)
        {
            animator.SetBool("Jumping", false);
        }
        else
        {
            animator.SetBool("Jumping", true);
        }

        // Jump
        if (Input.GetButtonDown("Jump") && isGrounded)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
        }
    }

    void FixedUpdate()
    {
        // Apply horizontal movement, keep current Y velocity (gravity)
        rb.linearVelocity = new Vector2(moveInput * speed, rb.linearVelocity.y);

    }

    void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.CompareTag("Alert"))
        {
            Debug.Log("You've Entered Enemy Zone!!!!!");
        }
        else if (collision.gameObject.CompareTag("Key"))
        {
            Debug.Log("Key Collected!");
            // gameManager.Add_Key();
            Destroy(collision.gameObject);
        }
        else if (collision.gameObject.CompareTag("Heart"))
        {
            Debug.Log("Life Collected!");
            // gameManager.Add_Life();
            Destroy(collision.gameObject);
        }
        else if (collision.gameObject.CompareTag("Enemy"))
        {
            Debug.Log("Enemy Encountered!");
            // gameManager.Remove_Life();
        }
        else if (collision.gameObject.CompareTag("Gem"))
        {
            Debug.Log("Score Collected!");
            // gameManager.Add_Score(10);
            Destroy(collision.gameObject);
        }
    }
}*/