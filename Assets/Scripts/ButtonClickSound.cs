using UnityEngine;

public class ButtonClickSound : MonoBehaviour
{
    [SerializeField] private AudioClip clickClip;

    [Tooltip("クリック音の音量倍率。1 が元の音量です。")]
    [SerializeField, Min(0f)] private float volumeScale = 1f;

    public void Play()
    {
        // シーンが切り替わってもクリック音が鳴り続けるようにする。
        GameplayAudio.PlaySceneTransitionSound(clickClip, volumeScale);
    }
}
