using CursedKnight;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    [SerializeField] private AudioSource sfxSource;

    [Header("Card Effects")]
    [SerializeField] private AudioClip cardHoverSound;
    [SerializeField] private AudioClip attackCardPlaySound;
    [SerializeField] private AudioClip blockCardPlaySound;
    [SerializeField] private AudioClip powerCardPlaySound;
    [SerializeField] private AudioClip rewardCardRevealSound;

    [Space(10)] [Header("UI Effects")] 
    [Header("Button Sounds")]
    [SerializeField] private AudioClip buttonClickSound;

    [Header("Start/End Turn Sounds")]
    [SerializeField] private AudioClip startTurnSound;
    [SerializeField] private AudioClip endTurnSound;

    [Header("Screen Sounds")]
    [SerializeField] private AudioClip cardViewOpenSound;
    [SerializeField] private AudioClip cardViewCloseSound;
    [SerializeField] private AudioClip mapOpenSound;
    [SerializeField] private AudioClip mapCloseSound;
    [SerializeField] private AudioClip mapNodeSelectSound;

    [Header("Battle Music")]
    [SerializeField] private AudioClip actOneBattleMusic;
    [SerializeField] private AudioClip actTwoBattleMusic;
    [SerializeField] private AudioClip actThreeBattleMusic;
    [SerializeField] private AudioClip bossBattleMusic;
    [SerializeField] private AudioClip finalBossBattleMusic;

    [Header("Other Music")]
    [SerializeField] private AudioClip mainMenuMusic;
    [SerializeField] private AudioClip victoryMusic;
    [SerializeField] private AudioClip defeatMusic;
    [SerializeField] private float battleMusicVolume = 0.3f;

    private const double CardHoverInterval = 0.08;
    private double _nextCardHoverTime;

    private AudioSource _musicSource;

    private float _musicVolume = 1f;

    private void Awake()
    {
        _musicSource = gameObject.AddComponent<AudioSource>();
        _musicSource.playOnAwake = false;
        _musicSource.loop = true;
        _musicSource.spatialBlend = 0f;
        _musicSource.volume = battleMusicVolume * _musicVolume;
    }

    public void SetMasterVolume(float volume)
    {
        AudioListener.volume = Mathf.Clamp01(volume);
    }

    public void SetSoundEffectsVolume(float volume)
    {
        sfxSource.volume = Mathf.Clamp01(volume);
    }

    public void SetMusicVolume(float volume)
    {
        _musicVolume = Mathf.Clamp01(volume);

        _musicSource.volume = battleMusicVolume * _musicVolume;
    }

    private void PlaySoundEffect(AudioClip clip)
    {
        // Muting pauses the listener. Don't queue one-shots to play on unmute.
        if (AudioListener.pause || clip == null) return;
        sfxSource.PlayOneShot(clip);
    }

    public void PlayCardHoverSound()
    {
        // Overlapping cards can fire several pointer entries within one audio frame.
        var now = AudioSettings.dspTime;
        if (AudioListener.pause || now < _nextCardHoverTime) return;

        _nextCardHoverTime = now + CardHoverInterval;
        PlaySoundEffect(cardHoverSound);
    }

    public void PlayRewardCardRevealSound()
    {
        if (rewardCardRevealSound == null) return;
        PlaySoundEffect(rewardCardRevealSound);
    }

    public void PlayCardPlaySound(Card.CardType cardType)
    {
        switch (cardType)
        {
            case Card.CardType.Attack:
                PlaySoundEffect(attackCardPlaySound);
                break;
            case Card.CardType.Defense:
                PlaySoundEffect(blockCardPlaySound);
                break;
            case Card.CardType.Power:
            case Card.CardType.Utility:
                PlaySoundEffect(powerCardPlaySound);
                break;
        }
    }

    public void PlayButtonClickedSound()
    {
        PlaySoundEffect(buttonClickSound);
    }

    public void PlayStartTurnSound()
    {
        PlaySoundEffect(startTurnSound);
    }

    public void PlayEndTurnSound()
    {
        PlaySoundEffect(endTurnSound);
    }
    
    public void PlayCardViewOpenSound()
    {
        PlaySoundEffect(cardViewOpenSound);
    }

    public void PlayCardViewCloseSound()
    {
        PlaySoundEffect(cardViewCloseSound);
    }

    public void PlayMapOpenSound()
    {
        PlaySoundEffect(mapOpenSound);
    }

    public void PlayMapCloseSound()
    {
        PlaySoundEffect(mapCloseSound);
    }

    public void PlayMapNodeSelectSound()
    {
        if (mapNodeSelectSound == null) return;
        PlaySoundEffect(mapNodeSelectSound);
    }

    public void PlayActOneBattleMusic()
    {
        PlayMusic(actOneBattleMusic, true);
    }

    public void PlayActTwoBattleMusic()
    {
        PlayMusic(actTwoBattleMusic, true);
    }

    public void PlayActThreeBattleMusic()
    {
        PlayMusic(actThreeBattleMusic, true);
    }

    public void PlayBossBattleMusic()
    {
        PlayMusic(bossBattleMusic, true);
    }

    public void PlayFinalBossBattleMusic()
    {
        PlayMusic(finalBossBattleMusic, true);
    }

    public void PlayMainMenuMusic()
    {
        PlayMusic(mainMenuMusic, true);
    }

    public void PlayVictoryMusic()
    {
        PlayMusic(victoryMusic, true);
    }

    public void PlayDefeatMusic()
    {
        PlayMusic(defeatMusic, false);
    }

    private void PlayMusic(AudioClip music, bool loop)
    {
        _musicSource.Stop();
        if (music == null) return;

        _musicSource.clip = music;
        _musicSource.loop = loop;
        _musicSource.volume = battleMusicVolume * _musicVolume;
        _musicSource.Play();
    }

    public void StopBattleMusic()
    {
        _musicSource.Stop();
    }

    public void SetMuted(bool isMuted)
    {
        AudioListener.pause = isMuted;
    }
}