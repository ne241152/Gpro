using UnityEngine;

public class BossActionManager : MonoBehaviour
{
    // テスト用の行動モード
    public enum ActionMode
    {
        Normal,
        LaserOnly,
        AreaOnly,
        TeleportOnly,
        FanOnly,
        RandomOnly,
        PhishingOnly,
        DDoSLineOnly,
        DDoSGOnly
    }

    // ボスが実行できる行動
    private enum BossAction
    {
        Teleport,
        Laser,
        Area,
        Fan,
        Random,
        Phishing,
        DDoSLine,
        DDoSG
    }

    [Header("行動モード")]
    public ActionMode actionMode = ActionMode.Normal;

    [Header("行動間の待機時間")]
    public float firstPhaseActionDelay = 1f;
    public float secondPhaseActionDelay = 0.5f;

    [Header("ボス出現後の待機時間")]
    public float initialDelay = 1f;

    [Header("ボスの攻撃ボイス")]
    [Range(0f, 1f)] public float voiceVolume = 0.85f;

    private AudioSource voiceSource;
    private AudioClip giantGVoice;
    private AudioClip beamVoice;
    private AudioClip healVoice;
    private AudioClip phishingVoice;
    private AudioClip barrageVoice;
    private AudioClip pendingVoice;

    // 攻撃ごとの抽選の重み
    [System.Serializable]
    public class AttackWeights
    {
        [Min(0)] public int laser = 20;
        [Min(0)] public int area = 20;
        [Min(0)] public int fan = 20;
        [Min(0)] public int phishing = 20;
        [Min(0)] public int ddosLine = 20;
        [Min(0)] public int random = 0;
        [Min(0)] public int ddosG = 0;
    }

    [Header("第一形態の攻撃確率")]
    public AttackWeights firstPhaseWeights = new AttackWeights();

    [Header("第二形態の攻撃確率")]
    public AttackWeights secondPhaseWeights = new AttackWeights
    {
        laser = 15,
        area = 15,
        fan = 15,
        phishing = 20,
        ddosLine = 15,
        random = 15,
        ddosG = 5
    };

    [Header("テレポート後の攻撃回数")]
    [Min(1)] public int firstPhaseAttackCount = 1;
    [Min(1)] public int secondPhaseAttackCount = 2;

    private BossController bossController;
    private EnemyHealth enemyHealth;

    private BossTeleport bossTeleport;
    private BossLaserAttack bossLaserAttack;
    private BossAreaAttack bossAreaAttack;
    private BossBruteForceAttack bossBruteForceAttack;
    private BossPhishingAttack bossPhishingAttack;
    private BossDDoSLineAttack bossDDoSLineAttack;
    private BossDDoSGAttack bossDDoSGAttack;

    private WizardPlayerController playerController;

    private float timer;
    private int actionIndex;

    private bool wasBusy;
    private bool previousSecondPhase;

    // 直前に実行した攻撃
    private BossAction? lastAttack = null;

    // ランダム抽選に使用する攻撃一覧
    private readonly BossAction[] attackCandidates =
    {
        BossAction.Laser,
        BossAction.Area,
        BossAction.Fan,
        BossAction.Phishing,
        BossAction.DDoSLine,
        BossAction.Random,
        BossAction.DDoSG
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

        bossBruteForceAttack = GetComponent<BossBruteForceAttack>();

        bossPhishingAttack = GetComponent<BossPhishingAttack>();

        bossDDoSLineAttack = GetComponent<BossDDoSLineAttack>();

        bossDDoSGAttack = GetComponent<BossDDoSGAttack>();

        voiceSource = gameObject.AddComponent<AudioSource>();
        voiceSource.playOnAwake = false;
        voiceSource.spatialBlend = 0f;
        giantGVoice = Resources.Load<AudioClip>("GameplaySounds/BossGiantG");
        beamVoice = Resources.Load<AudioClip>("GameplaySounds/BossBeam");
        healVoice = Resources.Load<AudioClip>("GameplaySounds/BossHeal");
        phishingVoice = Resources.Load<AudioClip>("GameplaySounds/BossPhishing");
        barrageVoice = Resources.Load<AudioClip>("GameplaySounds/BossBarrage");

        timer = initialDelay;
    }

    void PlayAttackVoice(BossAction action)
    {
        AudioClip clip = action switch
        {
            BossAction.DDoSG => giantGVoice,
            BossAction.Laser or BossAction.DDoSLine => beamVoice,
            BossAction.Area => healVoice,
            BossAction.Phishing => phishingVoice,
            BossAction.Fan or BossAction.Random => barrageVoice,
            _ => null
        };

        if (clip == null) return;

        // 第二形態の連続攻撃でも、先のセリフを最後まで再生する。
        if (voiceSource.isPlaying)
            pendingVoice = clip;
        else
            voiceSource.PlayOneShot(clip, voiceVolume);
    }

    void StopVoice()
    {
        pendingVoice = null;
        if (voiceSource != null && voiceSource.isPlaying)
            voiceSource.Stop();
    }

    void OnDisable()
    {
        StopVoice();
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
            StopVoice();
            timer = initialDelay;
            actionIndex = 0;
            wasBusy = false;
            return;
        }

        if (Time.timeScale == 0f)
        {
            if (playerController == null || playerController.hp <= 0)
                StopVoice();
            return;
        }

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
        {
            StopVoice();
            return;
        }

        if (pendingVoice != null && !voiceSource.isPlaying)
        {
            voiceSource.PlayOneShot(pendingVoice, voiceVolume);
            pendingVoice = null;
        }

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

        BossAction? selectedAction =
            GetNextAction(secondPhase);

        // 選択できる攻撃がない場合
        if (!selectedAction.HasValue)
        {
            timer = 0.5f;
            return;
        }

        BossAction nextAction = selectedAction.Value;

        // 次の行動を実行
        bool started = StartAction(nextAction);

        if (started)
        {
            PlayAttackVoice(nextAction);
            wasBusy = true;

            if (actionMode == ActionMode.Normal)
            {
                // テレポート以外は直前の攻撃として記録
                if (nextAction != BossAction.Teleport)
                {
                    lastAttack = nextAction;
                }

                // 形態ごとの攻撃回数
                int attackCount = secondPhase
                    ? secondPhaseAttackCount
                    : firstPhaseAttackCount;

                attackCount = Mathf.Max(1, attackCount);

                // テレポート1回 + 指定した攻撃回数
                actionIndex =
                    (actionIndex + 1) % (attackCount + 1);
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
        
        bool bruteForceAttacking =
            bossBruteForceAttack != null &&
            bossBruteForceAttack.IsAttacking;
        
        bool phishingAttacking =
            bossPhishingAttack != null &&
            bossPhishingAttack.IsAttacking;
        
        bool ddosLineAttacking =
            bossDDoSLineAttack != null &&
            bossDDoSLineAttack.IsAttacking;

        bool ddosGAttacking =
            bossDDoSGAttack != null &&
            bossDDoSGAttack.IsAttacking;

        return teleporting ||
            laserAttacking ||
            areaAttacking ||
            bruteForceAttacking ||
            phishingAttacking ||
            ddosLineAttacking ||
            ddosGAttacking;
    }

    // 攻撃ごとの抽選の重みを取得
    int GetAttackWeight(BossAction action, bool secondPhase)
    {
        AttackWeights weights = secondPhase
            ? secondPhaseWeights
            : firstPhaseWeights;

        // 第一形態では使用しない攻撃
        if (!secondPhase &&
            (action == BossAction.Random ||
            action == BossAction.DDoSG))
        {
            return 0;
        }

        // 直前と同じ攻撃は選択しない
        if (lastAttack.HasValue &&
            lastAttack.Value == action)
        {
            return 0;
        }

        switch (action)
        {
            case BossAction.Laser:
                return Mathf.Max(0, weights.laser);

            case BossAction.Area:
                return Mathf.Max(0, weights.area);

            case BossAction.Fan:
                return Mathf.Max(0, weights.fan);

            case BossAction.Phishing:
                return Mathf.Max(0, weights.phishing);

            case BossAction.DDoSLine:
                return Mathf.Max(0, weights.ddosLine);

            case BossAction.Random:
                return Mathf.Max(0, weights.random);

            case BossAction.DDoSG:
                return Mathf.Max(0, weights.ddosG);
        }

        return 0;
    }

    // 重みに応じてランダムに攻撃を選択
    BossAction? SelectRandomAttack(bool secondPhase)
    {
        int totalWeight = 0;

        // 抽選対象の重みを合計
        foreach (BossAction action in attackCandidates)
        {
            totalWeight += GetAttackWeight(action, secondPhase);
        }

        // 選択できる攻撃がない場合
        if (totalWeight <= 0)
            return null;

        int randomValue = Random.Range(0, totalWeight);

        foreach (BossAction action in attackCandidates)
        {
            int weight = GetAttackWeight(action, secondPhase);

            if (randomValue < weight)
                return action;

            randomValue -= weight;
        }

        return null;
    }

    // 次の行動を決める
    BossAction? GetNextAction(bool secondPhase)
    {
        switch (actionMode)
        {
            case ActionMode.LaserOnly:
                return BossAction.Laser;

            case ActionMode.AreaOnly:
                return BossAction.Area;

            case ActionMode.TeleportOnly:
                return BossAction.Teleport;

            case ActionMode.FanOnly:
                return BossAction.Fan;

            case ActionMode.RandomOnly:
                return BossAction.Random;

            case ActionMode.PhishingOnly:
                return BossAction.Phishing;

            case ActionMode.DDoSLineOnly:
                return BossAction.DDoSLine;

            case ActionMode.DDoSGOnly:
                return BossAction.DDoSG;

            default:

                // 行動の最初はテレポート
                if (actionIndex == 0)
                    return BossAction.Teleport;

                // それ以外はランダム攻撃
                return SelectRandomAttack(secondPhase);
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
            
            case BossAction.Fan:
                return bossBruteForceAttack != null &&
                    bossBruteForceAttack.TryStartAttack(
                        BossBruteForceAttack.AttackType.Fan
                    );

            case BossAction.Random:
                return bossBruteForceAttack != null &&
                    bossBruteForceAttack.TryStartAttack(
                        BossBruteForceAttack.AttackType.Random
                    );
            
            case BossAction.Phishing:
                return bossPhishingAttack != null &&
                    bossPhishingAttack.TryStartAttack();
            
            case BossAction.DDoSLine:
                return bossDDoSLineAttack != null &&
                    bossDDoSLineAttack.TryStartAttack();
                
            case BossAction.DDoSG:
                return bossDDoSGAttack != null &&
                    bossDDoSGAttack.TryStartAttack();
        }

        return false;
    }
}
