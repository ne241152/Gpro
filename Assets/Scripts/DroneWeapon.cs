using UnityEngine;

public class DroneWeapon : MonoBehaviour
{
    public Transform player;
    public GameObject bulletPrefab;

    public float radius = 3f;
    public float rotateSpeed = 60f;
    public float bulletSpeed = 20f;
    public float playerWidthRatio = 1f / 3f;
    public Sprite leftSprite;
    public Sprite rightSprite;
    public float visualOpacity = 1f;
    public float damageMultiplier = 1f;
    [System.NonSerialized] public WizardPlayerController attackSource;

    private SpriteRenderer droneRenderer;

    void Start()
    {
        nextAttackInterval = RandomAttackInterval();
        droneRenderer = GetComponent<SpriteRenderer>();
        if (player == null || droneRenderer == null || droneRenderer.sprite == null) return;
        Transform visual = player.Find("WizardSprite");
        SpriteRenderer playerRenderer = visual != null ? visual.GetComponent<SpriteRenderer>() : null;
        if (playerRenderer == null) return;

        float width = droneRenderer.sprite.bounds.size.x;
        if (width > 0f) {
            float scale = playerRenderer.bounds.size.x * playerWidthRatio / width;
            transform.localScale = new Vector3(scale, scale, 1f);
        }
    }

    //攻撃系
    [Header("2方向に撃つ設定")]
    [Tooltip("1回の攻撃で撃つレーザーの本数。狙った敵を中心に左右へ開く")]
    [Min(1)] public int shotCount = 2;
    [Tooltip("レーザーを開く角度（度）。2本なら狙った方向から ±この角度")]
    [Min(0f)] public float spreadAngle = 15f;
    [Tooltip("レーザー1本のダメージ（固定）。ゾンビを削り、通常攻撃1発で倒せる量にしている")]
    [Min(0f)] public float shotDamage = 10f / 3f;
    public float minAttackInterval = 0.6f;
    public float maxAttackInterval = 1.4f;
    private float attackTimer = 0f;
    private float nextAttackInterval;

    float RandomAttackInterval()
    {
        float minimum = Mathf.Max(0.05f, minAttackInterval);
        return Random.Range(minimum, Mathf.Max(minimum, maxAttackInterval));
    }

    float angle;

    void Update()
    {
        if (player == null) return;

        angle += rotateSpeed * Time.deltaTime;

        float x = Mathf.Cos(angle * Mathf.Deg2Rad) * radius;
        float y = Mathf.Sin(angle * Mathf.Deg2Rad) * radius;

        transform.position = player.position + new Vector3(x, y, 0);

        attackTimer += Time.deltaTime;
        if (attackTimer >= nextAttackInterval)
        {
            FireDrone();
            attackTimer = 0f;
            nextAttackInterval = RandomAttackInterval();
        }
    }

    void FireDrone()//transform.positionがDroneになっている
    {
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        GameObject nearest = null;
        float minDist = Mathf.Infinity;
        foreach (GameObject e in enemies)
        {
            float dist = Vector2.Distance(transform.position, e.transform.position);
            if (dist < minDist)
            {
                minDist = dist;
                nearest = e;
            }
        }
        if (nearest == null || bulletPrefab == null)
            return;

        Vector2 dir =(nearest.transform.position - transform.position).normalized;
        if (droneRenderer != null) {
            Sprite facing = dir.x < 0 ? leftSprite : rightSprite;
            if (facing != null) droneRenderer.sprite = facing;
        }
        float damage = shotDamage * damageMultiplier
            * (attackSource != null ? attackSource.RiskAttackMultiplier : 1f);
        int count = Mathf.Max(1, shotCount);
        for (int i = 0; i < count; i++)
        {
            // 本数に合わせて、-spreadAngle から +spreadAngle まで均等に並べる（1本なら真っすぐ）
            float offset = count == 1 ? 0f : Mathf.Lerp(-spreadAngle, spreadAngle, i / (float)(count - 1));
            Vector2 shotDir = Quaternion.Euler(0f, 0f, offset) * dir;
            GameObject b = Instantiate(bulletPrefab, transform.position, Quaternion.identity);
            SpectralAppearance.Apply(b, visualOpacity);
            b.GetComponent<Rigidbody2D>().linearVelocity = shotDir * bulletSpeed;
            b.GetComponent<Bullet>().damage = damage;
        }
    }
}
