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
    private static readonly Dictionary<GameplaySound, AudioClip> clips = new();
    private static readonly Dictionary<GameplaySound, int> lastPlayedFrame = new();
    private static AudioSource soundSource;
    private static AudioSource musicSource;

    public static void StartBattleMusic()
    {
        if (musicSource == null)
        {
            AudioClip clip = Resources.Load<AudioClip>("GameplayMusic/Battle");
            if (clip == null) return;

            musicSource = CreateSource("Battle Music");
            musicSource.clip = clip;
            musicSource.loop = true;
            musicSource.volume = 0.30f;
        }

        if (!musicSource.isPlaying) musicSource.Play();
    }

    public static void StopBattleMusic()
    {
        if (musicSource != null) musicSource.Stop();
    }

    public static void PlayOneShot(AudioClip clip)
    {
        if (clip != null) GetSoundSource().PlayOneShot(clip);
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
