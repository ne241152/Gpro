using UnityEngine;

public class BossOuterWaveAttack : MonoBehaviour
{
    private const float SafeRadius = 20f;
    private const float OutsideTimeRequired = 1.75f;
    private const float MinimumWarningDuration = 4f;
    private const float ReactionTime = 1.5f;
    private const float ReturnSpeedRate = 0.85f;
    private const float SafetyMargin = 0.5f;
    private const float ImpactDuration = 0.65f;
    private const float Cooldown = 5f;
    private const int Damage = 35;
    private const float BarrierKnockbackDistance = 1.5f;

    private BossController bossController;
    private EnemyHealth enemyHealth;
    private WizardPlayerController target;
    private BossOuterWaveVisual visual;

    private Vector2 attackCenter;
    private float outsideTime;
    private float nextAttackTime;
    private float elapsed;
    private float warningDuration;
    private bool impacted;

    public bool IsAttacking { get; private set; }

    void Awake()
    {
        bossController = GetComponent<BossController>();
        enemyHealth = GetComponent<EnemyHealth>();
    }

    public void TrackDistance(WizardPlayerController player)
    {
        if (IsAttacking || Time.time < nextAttackTime ||
            !IsOutside(transform.position, player.transform.position))
        {
            ResetDistance();
            return;
        }

        outsideTime += Time.deltaTime;
    }

    public void ResetDistance()
    {
        outsideTime = 0f;
    }

    public bool TryStartAttack(WizardPlayerController player)
    {
        if (!isActiveAndEnabled || IsAttacking || Time.time < nextAttackTime ||
            outsideTime < OutsideTimeRequired || !CanAttack(player))
            return false;

        attackCenter = transform.position;
        visual = BossOuterWaveVisual.Create(attackCenter, SafeRadius);
        if (visual == null)
            return false;

        target = player;
        // 予告に気づくまで外へ走る距離も含め、引き返す猶予を見積もる。
        float moveSpeed = Mathf.Max(0.1f, player.EffectiveMoveSpeed);
        float distanceToSafety = Vector2.Distance(attackCenter, player.transform.position) - SafeRadius;
        float returnDistance = Mathf.Max(0f, distanceToSafety) + moveSpeed * ReactionTime + SafetyMargin;
        float returnTime = returnDistance / (moveSpeed * ReturnSpeedRate);
        warningDuration = Mathf.Max(MinimumWarningDuration, ReactionTime + returnTime);
        elapsed = 0f;
        impacted = false;
        IsAttacking = true;
        ResetDistance();

        bossController.LockFacing((Vector2)target.transform.position - attackCenter);
        visual.ShowWarning(0f);
        return true;
    }

    void Update()
    {
        if (!IsAttacking)
            return;

        if (!CanAttack(target) || visual == null)
        {
            CancelAttack();
            return;
        }

        if (Time.timeScale == 0f)
            return;

        elapsed += Time.deltaTime;
        if (elapsed < warningDuration)
        {
            visual.ShowWarning(elapsed / warningDuration);
            return;
        }

        if (!impacted)
        {
            impacted = true;
            visual.ShowImpact(0f);

            Vector2 playerPosition = target.transform.position;
            if (IsOutside(attackCenter, playerPosition) &&
                target.TryGetComponent<PlayerHealth>(out var playerHealth))
            {
                playerHealth.TakeBossDamage(
                    Damage,
                    (playerPosition - attackCenter).normalized,
                    BarrierKnockbackDistance
                );
            }
        }

        if (elapsed >= warningDuration + ImpactDuration)
            CancelAttack();
        else
            visual.ShowImpact((elapsed - warningDuration) / ImpactDuration);
    }

    bool CanAttack(WizardPlayerController player)
    {
        return bossController != null && enemyHealth != null &&
            !bossController.IsTransitioning && enemyHealth.hp > 0f &&
            player != null && player.gameObject.activeInHierarchy && player.hp > 0;
    }

    static bool IsOutside(Vector2 center, Vector2 position)
    {
        return (position - center).sqrMagnitude > SafeRadius * SafeRadius;
    }

    public void CancelAttack()
    {
        ResetDistance();
        if (!IsAttacking)
            return;

        IsAttacking = false;
        nextAttackTime = Time.time + Cooldown;
        target = null;
        if (bossController != null)
            bossController.UnlockFacing();
        if (visual != null)
        {
            visual.gameObject.SetActive(false);
            Destroy(visual.gameObject);
            visual = null;
        }
    }

    void OnDisable()
    {
        CancelAttack();
    }
}
