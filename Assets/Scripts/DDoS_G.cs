
using System.Collections;
using UnityEngine;

public class DDoSG : MonoBehaviour
{
    private static readonly int AttackPhaseId = Shader.PropertyToID("_AttackPhase");
    private static readonly int WavePatternId = Shader.PropertyToID("_WavePattern");
    private static readonly int HasPatternId = Shader.PropertyToID("_HasPattern");

    [Header("攻撃設定")]
    public int damage = 25;
    public float warningDuration = 2f;
    public float attackDuration = 0.3f;

    [Header("バリア防御時の設定")]
    [Min(0f)]
    public float barrierKnockbackDistance = 1.5f;

    private Vector2 bossPosition;

    [Header("攻撃画像")]
    public Sprite warningSprite;
    public Sprite attackSprite;

    [Header("攻撃の色")]
    public Color warningColor =
        new Color(1f, 0f, 0f, 0.25f);

    public Color attackColor =
        new Color(1f, 0f, 0f, 1f);

    [Header("当たり判定の設定")]
    public bool showHitbox = true;

    private SpriteRenderer spriteRenderer;
    private PolygonCollider2D attackCollider;
    private Material effectMaterial;

    private bool isAttackActive = false;
    private bool hasHit = false;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        attackCollider = GetComponent<PolygonCollider2D>();

        // 予告中は攻撃判定を無効にする
        attackCollider.enabled = false;

        Shader shader = Resources.Load<Shader>("BossDDoSGEffect");
        if (shader != null && shader.isSupported)
        {
            effectMaterial = new Material(shader);
            Texture2D pattern = Resources.Load<Texture2D>("BossOuterWavePattern");
            if (pattern != null)
            {
                effectMaterial.SetTexture(WavePatternId, pattern);
                effectMaterial.SetFloat(HasPatternId, 1f);
            }

            spriteRenderer.sharedMaterial = effectMaterial;
        }
    }

    void Start()
    {
        StartCoroutine(AttackSequence());
    }

    void Update()
    {
        // 攻撃判定が有効な間だけ可視化
        if (showHitbox && isAttackActive)
        {
            DrawHitbox();
        }
    }

    // 攻撃開始時のボスの位置を取得
    public void SetBossPosition(Vector2 position)
    {
        bossPosition = position;
    }

    IEnumerator AttackSequence()
    {
        // 攻撃予告
        if (warningSprite != null)
            spriteRenderer.sprite = warningSprite;

        yield return PlayPhase(warningDuration, false, warningColor);

        // 攻撃発生
        if (attackSprite != null)
            spriteRenderer.sprite = attackSprite;

        isAttackActive = true;
        attackCollider.enabled = true;

        yield return PlayPhase(attackDuration, true, attackColor);

        // 攻撃終了
        isAttackActive = false;
        attackCollider.enabled = false;

        Destroy(gameObject);
    }

    // 当たり判定を緑色の線で表示
    void DrawHitbox()
    {
        if (attackCollider == null)
            return;

        for (int i = 0; i < attackCollider.pathCount; i++)
        {
            Vector2[] points = attackCollider.GetPath(i);

            for (int j = 0; j < points.Length; j++)
            {
                Vector3 start = transform.TransformPoint(
                    points[j] + attackCollider.offset
                );

                Vector3 end = transform.TransformPoint(
                    points[(j + 1) % points.Length]
                    + attackCollider.offset
                );

                Debug.DrawLine(start, end, Color.green);
            }
        }
    }

    IEnumerator PlayPhase(float duration, bool active, Color fallbackColor)
    {
        if (effectMaterial == null)
        {
            spriteRenderer.color = fallbackColor;
            yield return new WaitForSeconds(duration);
            yield break;
        }

        spriteRenderer.color = Color.white;
        float started = Time.time;
        do
        {
            float progress = Mathf.Clamp01((Time.time - started) / Mathf.Max(duration, 0.001f));
            effectMaterial.SetVector(AttackPhaseId, new Vector4(active ? 1f : 0f, progress, 0f, 0f));
            yield return null;
        }
        while (Time.time - started < duration);
    }

    void OnDestroy()
    {
        if (effectMaterial != null)
            Destroy(effectMaterial);
    }

    void OnTriggerEnter2D(Collider2D collision)
    {
        if (!isAttackActive || hasHit)
            return;

        PlayerHealth playerHealth =
            collision.GetComponentInParent<PlayerHealth>();

        if (playerHealth == null)
            return;

        // 同じ攻撃で複数回ダメージを受けない
        hasHit = true;

        // ボスから離れる方向を計算
        Vector2 direction =
            (Vector2)playerHealth.transform.position - bossPosition;

        if (direction == Vector2.zero)
            direction = Vector2.right;

        // バリアに対応したダメージ処理
        playerHealth.TakeBossDamage(
            damage,
            direction.normalized,
            barrierKnockbackDistance
        );

        Debug.Log("DDoS巨大G攻撃が命中しました！");
    }
}
