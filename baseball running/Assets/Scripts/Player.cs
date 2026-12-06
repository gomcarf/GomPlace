using UnityEngine;
using TMPro;
using Unity.VisualScripting;


#if UNITY_EDITOR
using UnityEditor;
#endif

public class Player : MonoBehaviour
{
    [SerializeField, Range(1, 20)]
    private float jumpPower = 10.0f;

    [SerializeField, Range(1, 4)]
    private int maxJumpCount = 2;

    [SerializeField, Range(0.1f, 2.0f)]
    private float maxBufferTime = 0.2f;
    private float bufferTimer;

    [SerializeField, Range(0.1f, 2.0f)]
    private float maxCoyoteTime = 0.1f;
    private float coyoteTimer;

    private Animator animator;
    private new Rigidbody2D rigidbody2D;
    private BoxCollider2D boxCollider2D;
    private Vector2 normalSize;
    private Vector2 normalOffset;

    [SerializeField]
    private Vector2 slideSize;
    [SerializeField]
    private Vector2 slideOffset;

    private TextMeshProUGUI tmp;

    private Game game;

    private bool bLanded;
    private int jumpCount;

    private bool isSliding = false;

    private float startX;

    private void Awake()
    {
        boxCollider2D = GetComponent<BoxCollider2D>();
        normalSize = boxCollider2D.size;
        normalOffset = boxCollider2D.offset;

        animator = GetComponent<Animator>();
        rigidbody2D = GetComponent<Rigidbody2D>();

        GameObject obj = GameObject.Find("Game");
        game = obj.GetComponent<Game>();

        tmp = GetComponentInChildren<TextMeshProUGUI>(true);
    }

    private void Start()
    {
        startX = transform.position.x;
    }

    private void Update()
    {
        //string text = "";
        //text += "Buffer : " + bufferTimer.ToString("F2") + "\n";
        //text += "Coyote : " + coyoteTimer.ToString("F2");
        //tmp.text = text;


        Update_JumpStart();

        bool slideKey = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);

        if (slideKey && bLanded && !isSliding)
            StartSlide();
        else if (!slideKey && isSliding)
            EndSlide();

        if (transform.position.y < -Camera.main.orthographicSize)
        {
            game.GameOver();

            return;
        }


        Vector2 position = transform.position;
        position.x = startX;
        transform.position = position;

    }

    private void StartSlide()
    {
        isSliding = true;
        animator.SetBool("Slide", true);
        boxCollider2D.size = slideSize;
        boxCollider2D.offset = slideOffset;
    }

    private void EndSlide()
    {
        isSliding = false;
        animator.SetBool("Slide", false);
        boxCollider2D.size = normalSize;
        boxCollider2D.offset = normalOffset;
    }

    private void Update_JumpStart()
    {
        if (game.IsGameOver)
            return;

        if (game.GameStart == false)
            return;


        if (bLanded == false)
        {
            if (coyoteTimer <= 0.0f && jumpCount == 0)
                jumpCount = maxJumpCount;

            coyoteTimer -= Time.deltaTime;
        }
        else
            coyoteTimer = maxCoyoteTime;


        if (Input.GetKeyDown(KeyCode.Space))
            bufferTimer = maxBufferTime;
        else
        {
            bufferTimer -= Time.deltaTime;

            if (bufferTimer < 0.0f)
                bufferTimer = 0.0f;
        }


        if (jumpCount < maxJumpCount && bufferTimer > 0.0f)
        {
            if (coyoteTimer > 0.0f || jumpCount > 0)
                StartJump();
        }
    }

    private void StartJump()
    {
        bufferTimer = 0.0f;
        coyoteTimer = 0.0f;

        bLanded = false;
        jumpCount++;

        animator.SetBool("Jump", true);
        rigidbody2D.linearVelocityY = jumpPower;
    }


    private void OnCollisionEnter2D(Collision2D collision)
    {
        //print(gameObject.name); //Player
        //print(collision.gameObject.name); //Block

        if (game.GameStart == false)
        {
            game.StartGame();

            animator.SetTrigger("Run");
        }

        bLanded = true;
        jumpCount = 0;

        animator.SetBool("Jump", false);
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        bLanded = false;
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        Vector2 position = transform.position;
        position.x -= 0.5f;
        position.y += 1.6f;


        GUIStyle style = GUIStyle.none;
        style.normal.textColor = Color.green;
        style.fontSize = 10;
        style.fontStyle = FontStyle.Bold;
        style.alignment = TextAnchor.MiddleCenter;

        //Handles.Label(position, $"Buffer : {bufferTimer.ToString("F2")}", style);
    }
#endif
}