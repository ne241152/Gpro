
using System.Collections;
using UnityEngine;

public class DDoSLine : MonoBehaviour
{
    [Header("攻撃設定")]
    public int damage = 20;
    public float warningDuration = 1.2f;
    public float attackDuration = 0.3f;

    [Header("攻撃画像")]
    public Sprite warningSprite;
    public Sprite attackSprite;

    [Header("攻撃の色")]
    public Color warningColor =
        new Color(1f, 0f, 0f, 0.25f);

    public Color attackColor =
        new Color(1f, 0f, 0f, 1f);

    private SpriteRenderer spriteRenderer;
    private BoxCollider2D attackCollider;

    private bool isAttackActive = false;
    private bool hasHit = false;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        attackCollider = GetComponent<BoxCollider2D>();

        // 最初は攻撃判定を無効にする
        attackCollider.enabled = false;
    }

    void Start()
    {
        StartCoroutine(AttackSequence());
    }

    IEnumerator AttackSequence()
    {
        // 攻撃予告
        if (warningSprite != null)
            spriteRenderer.sprite = warningSprite;
        
        spriteRenderer.color = warningColor;

        yield return new WaitForSeconds(warningDuration);

        // 攻撃発生
        if (attackSprite != null)
            spriteRenderer.sprite = attackSprite;
        
        spriteRenderer.color = attackColor;
        isAttackActive = true;
        attackCollider.enabled = true;

        yield return new WaitForSeconds(attackDuration);

        // 攻撃終了
        isAttackActive = false;
        attackCollider.enabled = false;

        Destroy(gameObject);
    }

    void OnTriggerEnter2D(Collider2D collision)
    {
        if (!isAttackActive || hasHit)
            return;

        PlayerHealth playerHealth =
            collision.GetComponentInParent<PlayerHealth>();

        if (playerHealth == null)
            return;

        // 同じ攻撃で複数回ダメージを与えない
        hasHit = true;

        playerHealth.TakeDamage(damage);

        Debug.Log("DDoS直線攻撃が命中しました！");
    }
}
