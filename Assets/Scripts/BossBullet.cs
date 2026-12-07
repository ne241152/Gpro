using UnityEngine;

public class BossBullet : MonoBehaviour
{
    [Header("弾の設定")]
    public float moveSpeed = 4f;
    public int damage = 5;
    public float lifeTime = 5f;

    [Header("バリア防御時の設定")]
    [Min(0f)]
    public float barrierKnockbackDistance = 1.5f;

    private Vector2 direction;
    private Rigidbody2D rb;
    private bool hasHit = false;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void Start()
    {
        // 一定時間経過したら弾を消す
        Destroy(gameObject, lifeTime);
    }

    // 発射方向を設定する
    public void SetDirection(Vector2 newDirection)
    {
        direction = newDirection.normalized;

        // 発射方向に合わせて弾を回転させる
        float angle = Mathf.Atan2(direction.y, direction.x)
            * Mathf.Rad2Deg;

        rb.rotation = angle;
    }

    void FixedUpdate()
    {
        if (rb == null || hasHit) return;

        // 設定された方向へ移動する
        rb.MovePosition(
            rb.position + direction * moveSpeed * Time.fixedDeltaTime
        );
    }

    void OnTriggerEnter2D(Collider2D collision)
    {
        if (hasHit) return;

        PlayerHealth playerHealth =
            collision.GetComponentInParent<PlayerHealth>();

        if (playerHealth == null) return;

        // 同じ弾による重複ダメージを防ぐ
        hasHit = true;

        // 弾幕専用のダメージ処理
        playerHealth.TakeBossBulletDamage(
            damage,
            direction,
            barrierKnockbackDistance
        );

        // 命中した弾を消す
        Destroy(gameObject);
    }
}