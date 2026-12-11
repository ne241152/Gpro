using System.Collections.Generic;
using UnityEngine;

public class Meteor : MonoBehaviour
{
    public float fallSpeed = 6f;
    public float lifeTime = 2f;
    public int damage = 3;
    public float damageMultiplier = 1f;
    [Min(0f)] public float hitDelay = 0.2f;
    [Tooltip("着弾した点から、この半径にいる敵すべてにダメージを与える")]
    [Min(0f)] public float splashRadius = 2.2f;

    [Header("着弾の演出（見た目だけ。強さには関わらない）")]
    [Tooltip("着弾したときに順に表示する爆発のコマ。未設定なら演出なしで消える")]
    public Sprite[] explosionFrames;
    [Tooltip("爆発の1コマを表示する時間（秒）")]
    [Min(0.01f)] public float explosionFrameDuration = 0.07f;
    [Tooltip("爆発の不透明度。色が濃すぎて敵が見えにくくならないよう、少し透かす")]
    [Range(0f, 1f)] public float explosionAlpha = 0.6f;

    private float elapsedTime;
    private float lifeTimer;
    private SpriteRenderer spriteRenderer;
    private int explosionFrameIndex;
    private float explosionTimer;

    void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        if (hasHit)
        {
            UpdateExplosion();
            return;
        }

        transform.position += Vector3.down * fallSpeed * Time.deltaTime;
        // 何にも当たらなかったときは、一定時間で消す（爆発の途中で消えないよう、自分で数える）
        lifeTimer += Time.deltaTime;
        if (lifeTimer >= lifeTime) Destroy(gameObject);
    }

    void OnTriggerEnter2D(Collider2D collision)
    {
        TryHit(collision);
    }

    void OnTriggerStay2D(Collider2D collision)
    {
        TryHit(collision);
    }

    void FixedUpdate()
    {
        elapsedTime += Time.fixedDeltaTime;
    }

    private bool hasHit;

    void TryHit(Collider2D collision)
    {
        if (hasHit || elapsedTime < hitDelay) return;
        if (!collision.CompareTag("Enemy")) return;

        hasHit = true;
        float hitDamage = damage * damageMultiplier;

        // 当たった敵には必ず当て、着弾した点の周りの敵にもまとめて当てる
        HashSet<EnemyHealth> damaged = new HashSet<EnemyHealth>();
        EnemyHealth enemyHealth = collision.GetComponent<EnemyHealth>();
        if (enemyHealth != null && damaged.Add(enemyHealth)) enemyHealth.TakeDamage(hitDamage, true);
        if (splashRadius > 0f)
        {
            foreach (Collider2D other in Physics2D.OverlapCircleAll(transform.position, splashRadius))
            {
                if (!other.CompareTag("Enemy")) continue;
                EnemyHealth nearby = other.GetComponentInParent<EnemyHealth>();
                if (nearby != null && damaged.Add(nearby)) nearby.TakeDamage(hitDamage, true);
            }
        }

        StartExplosion();
    }

    // 着弾した場所で爆発のコマを再生する。最後のコマの輪が、当たる範囲（splashRadius）と重なる大きさにする
    void StartExplosion()
    {
        if (spriteRenderer == null || explosionFrames == null || explosionFrames.Length == 0 || explosionFrames[0] == null)
        {
            Destroy(gameObject);
            return;
        }

        foreach (Collider2D body in GetComponents<Collider2D>()) body.enabled = false;
        Rigidbody2D rigidBody = GetComponent<Rigidbody2D>();
        if (rigidBody != null) rigidBody.simulated = false;

        // 色（分身の透明度など）は保ったまま、爆発の分だけ透かして、絵を差し替える
        Color color = spriteRenderer.color;
        color.a *= explosionAlpha;
        spriteRenderer.color = color;
        spriteRenderer.sprite = explosionFrames[0];
        float spriteDiameter = explosionFrames[0].bounds.size.x;
        if (spriteDiameter > 0f && splashRadius > 0f)
        {
            float scale = splashRadius * 2f / spriteDiameter;
            transform.localScale = new Vector3(scale, scale, 1f);
        }
        explosionFrameIndex = 0;
        explosionTimer = 0f;
    }

    void UpdateExplosion()
    {
        // 演出なしで消える場合（StartExplosion で Destroy 済み）は何もしない
        if (spriteRenderer == null || explosionFrames == null || explosionFrames.Length == 0) return;
        explosionTimer += Time.deltaTime;
        while (explosionTimer >= explosionFrameDuration)
        {
            explosionTimer -= explosionFrameDuration;
            explosionFrameIndex++;
            if (explosionFrameIndex >= explosionFrames.Length)
            {
                Destroy(gameObject);
                return;
            }
            spriteRenderer.sprite = explosionFrames[explosionFrameIndex];
        }
    }
}
