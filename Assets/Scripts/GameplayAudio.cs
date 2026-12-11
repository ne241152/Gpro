using System.Collections.Generic;
using UnityEngine;

public enum GameplaySound
{
    Whip,
    Beam,
    PlayerHit,
    LevelUp
}

public static class GameplayAudio
{
    private const float ButtonClickGain = 1.2f;
    private static readonly Dictionary<GameplaySound, AudioClip> clips = new();
    private static readonly Dictionary<GameplaySound, int> lastPlayedFrame = new();
    private static AudioSource soundSource;
    private static AudioSource musicSource;
    private static AudioSource transitionSoundSource;

    public static void StartBattleMusic()
    {
        // キャラクター選択後、通常戦が始まるときに流す BGM。
        PlayMusic(Resources.Load<AudioClip>("GameplayMusic/Champion_s_Joyride"), volume: 0.15f);
    }

    public static void PlayMusic(AudioClip clip, float volume = 0.30f)
    {
        if (clip == null) return;

        if (musicSource == null)
        {
            musicSource = CreateSource("Battle Music");
            musicSource.loop = true;
        }

        musicSource.volume = volume;
        if (musicSource.clip == clip && musicSource.isPlaying) return;

        // 同じ AudioSource で曲を切り替え、通常戦とボス戦の BGM が重ならないようにする。
        musicSource.clip = clip;
        musicSource.Play();
    }

    public static void StopBattleMusic()
    {
        if (musicSource != null) musicSource.Stop();
    }

    public static void PlayOneShot(AudioClip clip)
    {
        if (clip != null) GetSoundSource().PlayOneShot(clip);
    }

    public static void PlaySceneTransitionSound(AudioClip clip, float volumeScale = 1f)
    {
        if (clip == null) return;

        if (transitionSoundSource == null)
        {
            // タイトルからストーリーに移った後も、クリック音の最後まで再生する。
            transitionSoundSource = CreateSource("Scene Transition Sound");
            Object.DontDestroyOnLoad(transitionSoundSource.gameObject);
        }

        transitionSoundSource.PlayOneShot(clip, volumeScale * ButtonClickGain);
    }

    public static void Play(GameplaySound sound)
    {
        AudioSource source = GetSoundSource();

        // ビームが複数方向に出ても、同じフレームには一度だけ鳴らす。
        int frame = Time.frameCount;
        if (lastPlayedFrame.TryGetValue(sound, out int previousFrame) && previousFrame == frame)
            return;

        if (!clips.TryGetValue(sound, out AudioClip clip))
        {
            clip = Resources.Load<AudioClip>($"GameplaySounds/{sound}");
            clips.Add(sound, clip);
        }

        if (clip == null) return;

        source.PlayOneShot(clip);
        lastPlayedFrame[sound] = frame;
    }

    private static AudioSource GetSoundSource()
    {
        if (soundSource == null)
        {
            soundSource = CreateSource("Sound Effects");
            lastPlayedFrame.Clear();
        }

        return soundSource;
    }

    private static AudioSource CreateSource(string name)
    {
        AudioSource source = new GameObject(name).AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        return source;
    }
}
