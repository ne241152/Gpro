using UnityEngine;

public class WizardAutoAttack : MonoBehaviour
{
    public GameObject meteorPrefab;
    public float attackInterval = 1.0f;
    public float detectRadius = 26f;
    public float visualOpacity = 1f;
    public float damageMultiplier = 1f;
    [Tooltip("ダメージの基準にする攻撃力。この攻撃力のときにメテオ本来のダメージになり、攻撃力が上がるとその分強くなる")]
    public float referenceAttackPower = 3f;
    [System.NonSerialized] public WizardPlayerController attackSource;

    void Awake()
    {
        attackSource = GetComponent<WizardPlayerController>();
    }

    private float timer = 0f;

    void Update()
    {
        GameObject[] targets = FindEnemiesInRange();

        if (targets.Length == 0)
        {
            timer = 0f;
            return;
        }

        timer += Time.deltaTime;

        if (timer >= attackInterval)
        {
            timer = 0f;

            // 画面内の敵から重複なしでランダムに最大8体を選ぶ。
            int targetCount = Mathf.Min(8, targets.Length);
            for (int i = 0; i < targetCount; i++)
            {
                int selected = Random.Range(i, targets.Length);
                GameObject target = targets[selected];
                targets[selected] = targets[i];
                targets[i] = target;
                SpawnMeteor(target);
            }
        }
    }

    // 全部の敵を調べず、物理エンジンの範囲検索で画面に映る範囲の敵だけを取り出してから調べる
    private readonly System.Collections.Generic.List<Collider2D> overlapBuffer = new System.Collections.Generic.List<Collider2D>();
    private readonly System.Collections.Generic.HashSet<GameObject> found = new System.Collections.Generic.HashSet<GameObject>();
    private static readonly ContactFilter2D OverlapFilter = new ContactFilter2D { useTriggers = true };

    GameObject[] FindEnemiesInRange()
    {
        Camera gameCamera = Camera.main;
        if (gameCamera == null) return System.Array.Empty<GameObject>();

        Vector2 min = gameCamera.ViewportToWorldPoint(new Vector3(0f, 0f, 0f));
        Vector2 max = gameCamera.ViewportToWorldPoint(new Vector3(1f, 1f, 0f));
        overlapBuffer.Clear();
        found.Clear();
        Physics2D.OverlapArea(min, max, OverlapFilter, overlapBuffer);
        foreach (Collider2D col in overlapBuffer)
        {
            if (col == null) continue;
            GameObject owner = col.CompareTag("Enemy") ? col.gameObject
                : col.attachedRigidbody != null && col.attachedRigidbody.CompareTag("Enemy") ? col.attachedRigidbody.gameObject : null;
            if (owner != null) found.Add(owner);
        }
        GameObject[] enemies = new GameObject[found.Count];
        found.CopyTo(enemies);

        return System.Array.FindAll(enemies, enemy =>
        {
            if (Vector2.Distance(transform.position, enemy.transform.position) > detectRadius)
                return false;

            Vector3 viewport = gameCamera.WorldToViewportPoint(enemy.transform.position);
            return viewport.z > 0f && viewport.x >= 0f && viewport.x <= 1f
                && viewport.y >= 0f && viewport.y <= 1f;
        });
    }

    void SpawnMeteor(GameObject target)
    {
        if (meteorPrefab == null || target == null) return;

        Vector3 spawnPos = target.transform.position + new Vector3(0, 3f, 0);
        GameObject meteor = Instantiate(meteorPrefab, spawnPos, Quaternion.identity);
        Meteor projectile = meteor.GetComponent<Meteor>();
        // 攻撃力（リスクベース認証の倍率を含む）に比例させる
        float powerRate = attackSource != null && referenceAttackPower > 0f
            ? attackSource.EffectiveAttackPower / referenceAttackPower : 1f;
        if (projectile != null) projectile.damageMultiplier = damageMultiplier * powerRate;
        SpectralAppearance.Apply(meteor, visualOpacity);
    }
}
