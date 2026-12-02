using UnityEngine;

public class BossActionManager : MonoBehaviour
{
    // テスト用の行動モード
    public enum ActionMode
    {
        Normal,
        LaserOnly,
        AreaOnly,
        TeleportOnly
    }

    // ボスが実行できる行動
    private enum BossAction
    {
        Teleport,
        Laser,
        Area
    }

    [Header("行動モード")]
    public ActionMode actionMode = ActionMode.Normal;

    [Header("行動間の待機時間")]
    public float firstPhaseActionDelay = 1f;
    public float secondPhaseActionDelay = 0.5f;

    [Header("ボス出現後の待機時間")]
    public float initialDelay = 1f;

    private BossController bossController;
    private EnemyHealth enemyHealth;

    private BossTeleport bossTeleport;
    private BossLaserAttack bossLaserAttack;
    private BossAreaAttack bossAreaAttack;

    private WizardPlayerController playerController;

    private float timer;
    private int actionIndex;

    private bool wasBusy;
    private bool previousSecondPhase;

    // 第一形態の行動順
    private readonly BossAction[] firstPhasePattern =
    {
        BossAction.Teleport,
        BossAction.Laser,
        BossAction.Teleport,
        BossAction.Area
    };

    // 第二形態の行動順
    private readonly BossAction[] secondPhasePattern =
    {
        BossAction.Teleport,
        BossAction.Laser,
        BossAction.Area,

        BossAction.Teleport,
        BossAction.Area,
        BossAction.Laser
    };

    void Awake()
    {
        bossController =
            GetComponent<BossController>();

        enemyHealth =
            GetComponent<EnemyHealth>();

        bossTeleport =
            GetComponent<BossTeleport>();

        bossLaserAttack =
            GetComponent<BossLaserAttack>();

        bossAreaAttack =
            GetComponent<BossAreaAttack>();

        timer = initialDelay;
    }

    void Update()
    {
        if (bossController == null ||
            enemyHealth == null)
            return;

        // 死亡時・形態変化中は行動しない
        if (bossController.IsTransitioning ||
            enemyHealth.hp <= 0f)
        {
            timer = initialDelay;
            actionIndex = 0;
            wasBusy = false;
            return;
        }

        if (Time.timeScale == 0f)
            return;

        // プレイヤーを取得
        if (playerController == null)
        {
            GameObject playerObject =
                GameObject.FindGameObjectWithTag("Player");

            if (playerObject != null)
            {
                playerController =
                    playerObject.GetComponentInParent
                    <WizardPlayerController>();
            }
        }

        // プレイヤーがいない・死亡している場合
        if (playerController == null ||
            playerController.hp <= 0)
            return;

        bool secondPhase =
            bossController.IsSecondPhase;

        // 第二形態に切り替わった時
        if (secondPhase != previousSecondPhase)
        {
            previousSecondPhase = secondPhase;

            actionIndex = 0;
            timer = initialDelay;
            wasBusy = false;
        }

        // 移動・攻撃中は次の行動を開始しない
        if (IsBossBusy())
        {
            wasBusy = true;
            return;
        }

        // 行動が終了した直後
        if (wasBusy)
        {
            wasBusy = false;

            timer = secondPhase
                ? secondPhaseActionDelay
                : firstPhaseActionDelay;
        }

        // 次の行動まで待機
        timer -= Time.deltaTime;

        if (timer > 0f)
            return;

        BossAction nextAction =
            GetNextAction(secondPhase);

        // 次の行動を実行
        bool started = StartAction(nextAction);

        if (started)
        {
            wasBusy = true;

            // 正常に開始できた場合だけ
            // 次の行動へ進む
            if (actionMode == ActionMode.Normal)
            {
                BossAction[] pattern = secondPhase
                    ? secondPhasePattern
                    : firstPhasePattern;

                actionIndex =
                    (actionIndex + 1) % pattern.Length;
            }

            Debug.Log(
                "ボスの行動開始：" + nextAction +
                " / 形態：" +
                (secondPhase ? "第二形態" : "第一形態")
            );
        }
        else
        {
            // 開始できなかった場合は少し待って再試行
            timer = 0.5f;
        }
    }

    // ボスが何らかの行動中か確認
    bool IsBossBusy()
    {
        bool teleporting =
            bossTeleport != null &&
            bossTeleport.IsTeleporting;

        bool laserAttacking =
            bossLaserAttack != null &&
            bossLaserAttack.IsAttacking;

        bool areaAttacking =
            bossAreaAttack != null &&
            bossAreaAttack.IsAttacking;

        return teleporting ||
               laserAttacking ||
               areaAttacking;
    }

    // 次の行動を決める
    BossAction GetNextAction(bool secondPhase)
    {
        switch (actionMode)
        {
            case ActionMode.LaserOnly:
                return BossAction.Laser;

            case ActionMode.AreaOnly:
                return BossAction.Area;

            case ActionMode.TeleportOnly:
                return BossAction.Teleport;

            default:

                BossAction[] pattern = secondPhase
                    ? secondPhasePattern
                    : firstPhasePattern;

                return pattern[
                    actionIndex % pattern.Length
                ];
        }
    }

    // 各スクリプトに行動開始を指示
    bool StartAction(BossAction action)
    {
        switch (action)
        {
            case BossAction.Teleport:

                return bossTeleport != null &&
                    bossTeleport.TryStartTeleport();

            case BossAction.Laser:

                return bossLaserAttack != null &&
                    bossLaserAttack.TryStartAttack();

            case BossAction.Area:

                return bossAreaAttack != null &&
                    bossAreaAttack.TryStartAttack();
        }

        return false;
    }
}
