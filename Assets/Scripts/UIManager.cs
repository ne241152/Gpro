using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class UIManager : MonoBehaviour
{
    private const float BiometricAttackBonusPercent = 50f;

    [Header("Panels")]
    public GameObject titlePanel;
    public GameObject gameHUDPanel;
    public GameObject levelUpPanel;
    public GameObject resultPanel;

    [Header("Level Up Images")]
    public Sprite phase1Image;
    public Sprite phase2Image;
    public Sprite phase3Image;
    public Sprite extraWithoutSsoImage;
    public Sprite extraWithoutCompanionImage;
    public Sprite extraWithoutRiskImage;
    public Button[] skillButtons = System.Array.Empty<Button>();

    private bool bossVictoryStarted;

    private int firstPhase3Card;
    private int[] displayedCards = { 1, 2, 3 };
    private Vector2[] originalCardPositions;
    private Vector2[] originalHintPositions;

    private Image levelUpPanelImage;
    
    [Header("Game Systems")]
    public WizardPlayerController player;
    public GameObject enemySpawner; 

    [Header("Barrier")]
    public LinkBarrierController linkBarrier;

    [Header("UI Elements")]
    public TextMeshProUGUI resultText;

    [Header("Result UI")]
    public RectTransform surveyButton;
    public RectTransform exitButton;
    public RectTransform characterSelectButton;

    [System.Serializable]
    public class ResultLayout
    {
        public Sprite background;
        public Vector2 surveyPosition;
        public Vector2 surveySize;
        public Vector2 exitPosition;
        public Vector2 exitSize;

        public Vector2 characterSelectPosition;
        public Vector2 characterSelectSize;
    }

    [Header("Result Layout Settings")]
    public ResultLayout result01 = new ResultLayout();
    public ResultLayout result02 = new ResultLayout();
    public ResultLayout result03 = new ResultLayout();

    [Header("Hint UI")]
    public GameObject hintPanel;       // ネタバレを出すポップアップ画面
    public TextMeshProUGUI hintText;   // ネタバレの文章を入れるテキスト
    
    // ボタンの場所を記憶する枠
    public RectTransform HintButton_1;
    public RectTransform HintButton_2;
    public RectTransform HintButton_3;

    void Start()
    {
        levelUpPanelImage = levelUpPanel.GetComponent<Image>();
        originalCardPositions = new Vector2[skillButtons.Length];
        originalHintPositions = new Vector2[3];
        RectTransform[] hints = { HintButton_1, HintButton_2, HintButton_3 };
        for (int i = 0; i < skillButtons.Length; i++)
            originalCardPositions[i] = ((RectTransform)skillButtons[i].transform).anchoredPosition;
        for (int i = 0; i < hints.Length; i++)
            if (hints[i] != null) originalHintPositions[i] = hints[i].anchoredPosition;

        //ゲーム開始前はバリアを無効化
        if (linkBarrier != null)
        {
            linkBarrier.DeactivateBarrier();
        }

        ShowTitle(); // 起動時はタイトル画面を表示
    }

    // タイトル画面を表示
    public void ShowTitle()
    {
        GameplayAudio.StopBattleMusic();
        titlePanel.SetActive(true);
        gameHUDPanel.SetActive(false);
        levelUpPanel.SetActive(false);
        resultPanel.SetActive(false);
        
        if (player != null) player.gameObject.SetActive(false);
        if (enemySpawner != null) enemySpawner.SetActive(false);

        Time.timeScale = 0; 
    }

    // ゲーム開始
    public void StartGame()
    {
        titlePanel.SetActive(false);
        gameHUDPanel.SetActive(true);
        
        if (player != null) player.gameObject.SetActive(true);
        if (enemySpawner != null) enemySpawner.SetActive(true);

        Time.timeScale = 1;
        GameplayAudio.StartBattleMusic();
    }

    // レベルアップ画面を表示
    public void ShowLevelUp(int phase)
    {
        if (bossVictoryStarted || phase < 1 || phase > 4) return;
        hintPanel.SetActive(false);
        displayedCards = new[] { 1, 2, 3 };
        if (phase == 1)
        {
            levelUpPanelImage.sprite = phase1Image;
        }
        else if (phase == 2)
        {
            levelUpPanelImage.sprite = phase2Image;
        }
        else if (phase == 3)
        {
            levelUpPanelImage.sprite = phase3Image;
        }
        else if (phase == 4)
        {
            switch (firstPhase3Card)
            {
                case 1:
                    levelUpPanelImage.sprite = extraWithoutSsoImage;
                    displayedCards = new[] { 3, 2 };
                    break;
                case 2:
                    levelUpPanelImage.sprite = extraWithoutRiskImage;
                    displayedCards = new[] { 1, 3 };
                    break;
                case 3:
                    levelUpPanelImage.sprite = extraWithoutCompanionImage;
                    displayedCards = new[] { 1, 2 };
                    break;
                default: return;
            }
        }
        ConfigureCardButtons(phase == 4);

        levelUpPanel.SetActive(true);

        Time.timeScale = 0;
    }

    // 強化カードを選んだ時の処理
    public void SelectSkillCard(int cardNo)
    {
        if (!levelUpPanel.activeSelf || cardNo < 1 || cardNo > displayedCards.Length) return;
        cardNo = displayedCards[cardNo - 1];
        if (player.BattlePhase == 4 && cardNo == firstPhase3Card) return;
        Debug.Log("Card " + cardNo + " が押されました");
        switch (player.BattlePhase){
            case 1:
                switch (cardNo){
                    case 1:
                        player.IncreaseMaxHP(20);
                        player.IncreaseDefense(20f);
                        player.DecreaseAttackSpeed(20f);
                        break;
                    case 2:
                        player.EnablePasskey();
                        break;
                    case 3:
                        player.EnableRevive();
                        player.DecreaseMoveSpeed(10f);
                        break;
                }
                break;
            case 2:
                switch (cardNo){
                    case 1:
                        player.EnableDelayBomb();
                        break;
                    case 2:
                        player.IncreaseAttackPowerPercent(BiometricAttackBonusPercent);
                        player.IncreaseAttackSpeed(BiometricAttackBonusPercent);
                        player.IncreaseMoveSpeed(50f);
                        player.EnableBiometric();
                        break;
                    case 3:
                        player.CreateDrone();
                        break;
                }
                break;
            case 3:
            case 4:
                if (player.BattlePhase == 3)
                {
                    firstPhase3Card = cardNo;
                }
                switch (cardNo){
                    case 1:
                        // バリアを有効化
                        if (linkBarrier != null)
                        {
                            linkBarrier.ActivateBarrier();
                        }
                        else
                        {
                            Debug.LogWarning("LinkBarrierが設定されていません");
                        }
                        break;
                    case 2:
                        player.EnableRiskScanner();
                        break;
                    case 3:
                        player.CreateCompanion();
                        break;
                }
                break;
        }
        // パスキー・生体認証・同期パスキーの3枚がそろったら、特別なパワーアップを発動する
        player.TryCompletePasskeySet();
        // 3回目のレベルアップ（Lv4）のカード選択を終えた時点から、無双モード → 強襲までを計測する。
        // （関数名は以前の仕様「レベル3」のまま）
        if (player.currentLevel >= 4) player.MarkLevel3Acquired();
        player.BattlePhase++;
        player.UpdateExpBar();
        levelUpPanel.SetActive(false);
        Time.timeScale = 1;
    }

    public void ShowBossVictory(Vector3 bossPosition)
    {
        if (bossVictoryStarted) return;
        bossVictoryStarted = true;
        var prefab = Resources.Load<BossVictorySequence>("BossVictory/VictorySequence");
        if (prefab != null) Instantiate(prefab).Begin(this, bossPosition);
        else ShowResult(true);
    }

    // クリアまたは失敗画面を表示
    public void ShowResult(bool isClear)
    {
        if (bossVictoryStarted && !isClear) return;
        GameplayAudio.StopBattleMusic();
        resultPanel.SetActive(true);
        gameHUDPanel.SetActive(false);
        Time.timeScale = 0;

        // リザルト画面を判定
        ResultLayout layout;

        if (!isClear)
        {
            layout = result03;
        }
        else if (player != null && player.HasPasskeySet)
        {
            layout = result01;
        }
        else
        {
            layout = result02;
        }

        // 背景画像を切り替える
        Image resultImage = resultPanel.GetComponent<Image>();
        resultImage.sprite = layout.background;
        resultImage.preserveAspect = true;

        // 既存のリザルトテキストを非表示
        if (resultText != null)
        {
            resultText.gameObject.SetActive(false);
        }

        // 背景の表示サイズに合わせて座標を調整
        Canvas.ForceUpdateCanvases();

        RectTransform panelRect =
            resultPanel.GetComponent<RectTransform>();

        float scale = Mathf.Min(
            panelRect.rect.width / 2560f,
            panelRect.rect.height / 1440f
        );

        // アンケートボタンの位置・サイズ
        surveyButton.anchoredPosition =
            layout.surveyPosition * scale;

        surveyButton.sizeDelta =
            layout.surveySize * scale;

        // タイトルへ戻るボタンの位置・サイズ
        exitButton.anchoredPosition =
            layout.exitPosition * scale;

        exitButton.sizeDelta =
            layout.exitSize * scale;

        // キャラクター選択ボタンの位置・サイズ
        if (characterSelectButton != null)
        {
            characterSelectButton.anchoredPosition =
                layout.characterSelectPosition * scale;

            characterSelectButton.sizeDelta =
                layout.characterSelectSize * scale;

            characterSelectButton.gameObject.SetActive(true);
        }

        surveyButton.gameObject.SetActive(true);
        exitButton.gameObject.SetActive(true);
    }

    // Webサイトを開く
    public void OpenWebsite()
    {
        Application.OpenURL("https://project.ne.senshu-u.ac.jp/2026/24/");
    }

    public void OpenSurvey()
    {
        Application.OpenURL("https://docs.google.com/forms/d/e/1FAIpQLSforOUgzDrITUtWusPw-tadVGyV5ta7bs2cNZtYD0lzk1360w/viewform?usp=header");
    }

    // キャラクター選択画面に戻る
    public void BackToCharacterSelect()
    {
        GameplayAudio.StopBattleMusic();
        Time.timeScale = 1f;
        SceneManager.LoadScene("Select Scene");
    }

    // 「？」ボタンを押したときに呼ばれる処理
    public void ShowHint(int cardNo)
    {
        if (cardNo < 1 || cardNo > displayedCards.Length) return;
        cardNo = displayedCards[cardNo - 1];
        Debug.Log("ヒントボタンが押されました: " + cardNo);
        hintPanel.SetActive(true); 

        switch (player.BattlePhase)
        {
            case 1:
                switch (cardNo)
                {
                    case 1:
                        hintText.text =
                            "文字数を増やし、防御を固める。\n" +
                            "複雑さだけでなく「長さ」も重要な防御力。\n" +
                            "解読にはより多くの時間が必要となり、敵は簡単には突破できない。\n" +
                            "しかし扱いづらくなり行動は少し鈍くなる。\n\n" +
                            "<color=#FF0000>効果</color>\n" +
                            "最大HP・防御力 <color=#FFFF00>UP</color>\n" +
                            "攻撃速度 <color=#00BFFF>DOWN</color>";
                        //hintText.text = "【長いパスワード】\n\n文字数が多いほど解読時間は爆発的に伸びます。\n強力ですが、入力が面倒になるため「攻撃速度低下」のデメリットがついています。";
                        break;
                    case 2:
                        hintText.text =
                            "その鍵は、本物の扉しか開かない。\n" +
                            "デバイス内だけに保存される秘密鍵という\n" +
                            "特別な鍵で本人確認を行うため、\n" +
                            "偽サイトでは認証が成立しない。\n" +
                            "フィッシング攻撃を完全に見抜き、\n" +
                            "安全にアカウントを守る。\n\n" +
                            "<color=#FF0000>効果</color>\n" +
                            "フィッシングの敵からのダメージを<color=#FFFF00>無効化</color>\n" +
                            "取得経験値 <color=#00BFFF>−40％</color>";
                        //hintText.text = "【パスキー(Passkey)】\n\nこのカードの正体は最新の認証技術「パスキー」です。\nデバイス内蔵の鍵を使うため、偽サイト(フィッシング)による被害を完全に無効化します！";
                        break;
                    case 3:
                        hintText.text =
                            "最後の砦は、まだ残っている。\n" +
                            "パスワードだけでは突破されても、\n" +
                            "別回線で届く一時的な認証コードが\n" +
                            "侵入者を阻む。\n" +
                            "二重の守りがアカウントを救ってくれる。\n\n" +
                            "<color=#FF0000>効果</color>\n" +
                            "一度だけ致命傷を受けても<color=#FFFF00>復活</color>\n" +
                            "（復活後無敵時間付き）\n" +
                            "移動速度<color=#00BFFF>DOWN</color>";
                        //hintText.text = "【二段階認証(2FA)】\n\nパスワードだけでなく、スマホのSMSなどに届くコードを使う防衛手段です。\n万が一パスワードが突破されても、二重の鍵でアカウントを復活・保護できます。";
                        break;
                }
                break;
            case 2:
                switch (cardNo)
                {
                    case 1:
                        hintText.text =
                            "認証コードの到着を、静かに待つ。\n" +
                            "端末に届く数桁の数字を確認し、\n" +
                            "打ち込むまでのわずかなタイムラグ。\n" +
                            "待たされる時間は長いが、\n" +
                            "確認された一撃は確実な破壊をもたらす。\n\n" +
                            "<color=#FF0000>効果</color>\n" +
                            "発動までのラグのある\n" +
                            "<color=#FFFF00>広範囲、高威力攻撃</color>を得る";
                        //hintText.text = "【SMS認証】\n\nSMSで届く認証コードを確認し、入力することで本人確認を行います。\nコードの受信や入力には時間がかかるため、ゲームでは着弾までにラグがある強力な攻撃として表現しています。";
                        break;
                    case 2:
                        hintText.text =
                            "身体そのものを、最速の鍵とする。\n" +
                            "指紋や顔の特徴を直接照合し、\n" +
                            "パスワード入力なしで認証を完了する。\n" +
                            "記憶や入力の手間を一切省いた\n" +
                            "一瞬の判断が、圧倒的な速度を生む。\n\n" +
                            "<color=#FF0000>効果</color>\n" +
                            $"攻撃力・攻撃速度 <color=#FFFF00>+{BiometricAttackBonusPercent}%</color>\n" +
                            "生体非対応の敵には<color=#00BFFF>無効</color>";
                        //hintText.text = "【生体認証】\n\n指紋や顔などの身体的な特徴を使って本人確認を行う技術です。\nパスワード入力が不要で素早く認証できますが、端末の対応状況や利用環境によっては認証できない場合もあります。";
                        break;
                    case 3:
                        hintText.text =
                            "記憶された情報が、入力を自動化する。\n" +
                            "過去のログイン履歴を呼び出し、\n" +
                            "認証をスムーズに行う便利な機能。\n" +
                            "しかし、手入力との速度差により\n" +
                            "処理のテンポにはムラが生じる。\n\n" +
                            "<color=#FF0000>効果</color>\n" +
                            "サポートドローンを<color=#FFFF00>1基追加</color>";
                        //hintText.text = "【オートフィル（自動入力）】\n\n保存したIDやパスワードなどを自動入力し、ログインの手間を減らす機能です。\n便利ですが、利用できない場合は手入力が必要になるため、ゲームでは攻撃間隔が変動するドローンとして表現しています。";
                        break;
                }
                break;
            case 3:
            case 4:
                switch (cardNo)
                {
                    case 1:
                        hintText.text =
                            "ひとつの鍵で、全ての扉が開く。\n" +
                            "一度の認証で連携する全機能へアクセスし、\n" +
                            "利用者の利便性を極限まで引き出す仕組み。\n" +
                            "しかし、急所が一箇所に集約されるため、\n" +
                            "ひとつの防壁の崩壊が全体の危機を招く。\n\n" +
                            "<color=#FF0000>効果</color>\n" +
                            "周囲に４つの<color=#FFFF00>バリアを展開</color>\n" +
                            "一つが壊れると<color=#00BFFF>全て壊れる</color>";
                        //hintText.text = "【シングルサインオン(SSO)】\n\n一度の認証で複数のサービスにログインできる便利な仕組みです。\nしかし、認証の中心となるアカウントが乗っ取られると、連携する複数のサービスにも被害が広がる危険があります。";
                        break;
                    case 2:
                        hintText.text =
                            "危険度を察知し、防壁は形を変える。\n" +
                            "アクセス元の位置や環境から\n" +
                            "リスクを自動検知する。\n" +
                            "包囲されたその瞬間、システムは厳重警戒\n" +
                            "モードへ移行する。\n\n" +
                            "<color=#FF0000>効果</color>\n" +
                            "周囲の敵が少ない：<color=#FFFF00>移動速度アップ</color>\n" +
                            "敵が多い：<color=#FFFF00>攻撃力・防御力アップ</color>";
                        //hintText.text = "【リスクベース認証】\n\nログインする場所や端末、普段と異なる操作などから不正アクセスの危険度を判断する仕組みです。\n危険度が低い場合は簡単にログインでき、高い場合は追加認証を求めることで、安全性と利便性を両立します。";
                        break;
                    case 3:
                        hintText.text =
                            "ひとつの鍵が、すべての端末を繋ぐ。\n" +
                            "スマホやPCなど自分の端末間で鍵が同期。\n" +
                            "面倒な入力なしで即座に認証が完了。\n" +
                            "同期された分身が共に攻撃を行う。\n\n" +
                            "<color=#FF0000>効果</color>\n" +
                            "プレイヤーと同じ攻撃する分身を<color=#FFFF00>1体配置</color>";
                        //hintText.text = "【同期パスキー】\n\nパスキーは対応するクラウドサービスを通じて、複数の端末間で同期できます。\n同じパスキーを別の端末でも利用できるため、端末を変えてもパスワードを入力せずに、安全でスムーズなログインが可能になります。";
                        break;
                }
                break;
        }
    }

    // 「閉じる」ボタンを押したときに呼ばれる処理
    public void CloseHint()
    {
        hintPanel.SetActive(false); 
    }

    void ConfigureCardButtons(bool extraSelection)
    {
        RectTransform[] hints = { HintButton_1, HintButton_2, HintButton_3 };
        for (int i = 0; i < skillButtons.Length; i++)
        {
            bool visible = !extraSelection || i < 2;
            skillButtons[i].gameObject.SetActive(visible);
            if (i < hints.Length && hints[i] != null) hints[i].gameObject.SetActive(visible);
            if (!visible) continue;

            RectTransform rect = (RectTransform)skillButtons[i].transform;
            Vector2 position = originalCardPositions[i];
            if (extraSelection)
            {
                float parentWidth = ((RectTransform)rect.parent).rect.width;
                position.x = (i == 0 ? -0.185f : 0.185f) * parentWidth;
            }
            rect.anchoredPosition = position;
            if (i < hints.Length && hints[i] != null)
            {
                Vector2 hintPosition = originalHintPositions[i];
                hintPosition.x += position.x - originalCardPositions[i].x;
                hints[i].anchoredPosition = hintPosition;
            }
        }
    }
}
