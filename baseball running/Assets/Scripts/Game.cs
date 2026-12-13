using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Game : MonoBehaviour
{
    [SerializeField, Range(5, 30), Header("Block")]
    private float blockSpeed = 15.0f;
    public float BlockSpeed => blockSpeed;

    [SerializeField, Range(1, 10)]
    private float raiseTime = 5.0f;

    [SerializeField, Range(0.1f, 1.0f)]
    private float raiseRatio = 0.2f;


    [SerializeField, Header("Monster")]
    private bool bSpawnMonsters = true;
    public bool SpawnMonsters => bSpawnMonsters;

    [SerializeField]
    private bool bRigidSpeed = true;
    public bool RigidSpeed => bRigidSpeed;

    [SerializeField, Range(0, 5)]
    private float monsterSpeed = 0.5f;
    public float MonsterSpeed
    {
        get
        {
            if (bRigidSpeed)
                return monsterSpeed + blockSpeed;
            else
                return monsterSpeed;
        }
    }

    [SerializeField]
    private float monsterMoveMargin = 0.5f;
    public float MonsterMoveMargin => monsterMoveMargin;


    private float raiseTimer;
    private Image uiImageTimer;


    private bool bGameStart;
    public bool GameStart => bGameStart;

    private bool bGameOver;
    public bool IsGameOver => bGameOver;

    private GameObject panel_GameOver;

    private void Awake()
    {
        //비활성 객체는 찾을 수 없음
        //panel_GameOver = GameObject.Find("Panel_GameOver");

        //GameObject canvas = GameObject.Find("Canvas");
        //Transform t = canvas.transform.Find("Panel_GameOver");
        //panel_GameOver = t.gameObject;
        //panel_GameOver.SetActive(false);

        //GameObject obj = GameObject.Find("Image_Time");
        //uiImageTimer = obj.GetComponent<Image>();
    }

    private void Start()
    {
        //uiImageTimer.fillAmount = 0.0f;
    }

    private void Update()
    {
        if (bGameStart == false)
            return;

        if (bGameOver)
            return;

        raiseTimer += Time.deltaTime;
        if (raiseTimer >= raiseTime)
        {
            raiseTimer = 0.0f;
            blockSpeed += blockSpeed * raiseRatio;
        }

        //uiImageTimer.fillAmount = raiseTimer / raiseTime;
    }

    public void StartGame()
    {
        bGameStart = true;
    }

    public void GameOver()
    {
        bGameOver = true;


        GameObject player = GameObject.Find("Player");
        Rigidbody2D rigid = player.GetComponent<Rigidbody2D>();
        //rigid.AddForce(Vector2.up * 20.0f, ForceMode2D.Impulse);

        rigid.linearVelocityY = 15.0f;


        BoxCollider2D collider = player.GetComponent<BoxCollider2D>();
        collider.enabled = false;


        Animator animator = player.GetComponent<Animator>();
        animator.SetTrigger("Death");

        Destroy(player, 1.0f);

        //panel_GameOver.SetActive(true);
    }

    public void RestartGame()
    {
        string name = SceneManager.GetActiveScene().name;

        SceneManager.LoadScene(name);
    }
}