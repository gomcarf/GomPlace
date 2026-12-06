using UnityEngine;

public class Creator : MonoBehaviour
{
    [SerializeField]
    private GameObject blockPrefab;

    [SerializeField]
    private Vector2 distance = new Vector2(4, 8);

    [SerializeField]
    private Vector2 size = new Vector2(10, 16);

    [SerializeField]
    private Vector2 height = new Vector2(1, 3);

    private GameObject blocks;
    private int blockCount = 0;

    private void Awake()
    {
        blocks = GameObject.Find("Blocks");
    }

#if UNITY_EDITOR
    private void Reset()
    {
        blockPrefab = Resources.Load<GameObject>("Prefabs/Block");
    }
#endif

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.name.Contains("Block") == false)
            return;


        GameObject obj = Instantiate<GameObject>(blockPrefab, blocks.transform);
        obj.name = $"Block_{++blockCount}";

        float x = transform.position.x;

        x += Random.Range(distance.x, distance.y);

        float scaleX = Random.Range(size.x, size.y);
        x += scaleX * 0.5f;


        if (collision.gameObject.name != "Block_Start")
        {
            x += collision.GetComponent<SpriteRenderer>().size.x;
        }


        Vector2 position = obj.transform.localPosition;
        position.x = x;
        obj.transform.localPosition = position;

        int scaleY = Random.Range((int)height.x, (int)height.y + 1);

        SpriteRenderer spriteRenderer = obj.GetComponent<SpriteRenderer>();
        spriteRenderer.size = new Vector2(scaleX, scaleY);

        BoxCollider2D boxCollider2D = obj.GetComponent<BoxCollider2D>();
        boxCollider2D.size = new Vector2(scaleX, scaleY);
        boxCollider2D.offset = new Vector2(0.0f, scaleY * 0.5f);
    }
}
