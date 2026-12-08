using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

public class MusicManager : MonoBehaviour
{
    [SerializeField] AudioMixerGroup _musicMixer;
    List<AudioClip> _hubMusicClips;
    AudioSourceLerper _hubMusic;

    List<AudioClip> _combatMusicClips;
    AudioSourceLerper _combatMusic;

    List<AudioClip> _upgradeMusicClips;
    AudioSourceLerper _upgradeMusic;

    List<AudioClip> _bossMusicClips;
    AudioSourceLerper _bossMusic;

    List<AudioClip> _eliteMusicClips;
    AudioSourceLerper _eliteMusic;

    List<AudioClip> _gameOverMusicClips;
    AudioSourceLerper _gameOverMusic;

    List<AudioClip> _sneakMusicClips;
    AudioSourceLerper _sneakMusic;

    float _musicVol = 1f;//0.2f;

    List<AudioSourceLerper> _audioLerpers = new();

    private void Awake()
    {
        _hubMusicClips = new(Resources.LoadAll<AudioClip>("Music/Hub"));
        _combatMusicClips = new(Resources.LoadAll<AudioClip>("Music/Combat"));
        _upgradeMusicClips = new(Resources.LoadAll<AudioClip>("Music/Upgrade"));
        _bossMusicClips = new(Resources.LoadAll<AudioClip>("Music/Boss"));
        _eliteMusicClips = new(Resources.LoadAll<AudioClip>("Music/Elite"));
        _gameOverMusicClips = new(Resources.LoadAll<AudioClip>("Music/Game Over"));
        _sneakMusicClips = new(Resources.LoadAll<AudioClip>("Music/Sneak"));

        _hubMusicClips.AddRange(_upgradeMusicClips);

        _hubMusic = AudioSourceLerper.Create("Hub Music", this.transform, _hubMusicClips);
        _combatMusic = AudioSourceLerper.Create("Combat Music", this.transform, _combatMusicClips);
        _upgradeMusic = AudioSourceLerper.Create("Upgrade Music", this.transform, _upgradeMusicClips);
        _bossMusic = AudioSourceLerper.Create("Boss Music", this.transform, _bossMusicClips);
        _eliteMusic = AudioSourceLerper.Create("Elite Music", this.transform, _eliteMusicClips);
        _gameOverMusic = AudioSourceLerper.Create("Game Over Music", this.transform, _gameOverMusicClips);
        _sneakMusic = AudioSourceLerper.Create("Sneak Music", this.transform, _sneakMusicClips);

        _audioLerpers = new List<AudioSourceLerper> { _hubMusic, _combatMusic, _upgradeMusic, _bossMusic, _eliteMusic, _gameOverMusic, _sneakMusic };

        // Init 0 Volume
        _audioLerpers.ForEach(x =>
        {
            x.Volume.LerpMult = 0.75f;
            x.Volume.Value = 0f;
            x.AudioSource.outputAudioMixerGroup = _musicMixer;
            x.DoesPause = false;
        });

        _isMuted = PlayerPrefs.GetInt("MusicMuted", 0) > 0;
    }

    private void Start()
    {
        // Random init start time
        _audioLerpers.ForEach(audioLerper =>
        {
            Random.InitState(System.DateTime.Now.Ticks.GetHashCode());
            audioLerper.AudioSource.time = Random.Range(0f, 1f) * audioLerper.AudioSource.clip.length;
        });
    }

    bool _isMuted = false;
    public void ToggleMute()
    {
        _isMuted = !_isMuted;
        PlayerPrefs.SetInt("MusicMuted", _isMuted ? 1 : 0);
    }

    private void Update()
    {
        bool allPlayersDead = PlayerManager.I.AreAllPlayersDead();
        var visibleEnemyCount = PlayerManager.I.PlayerList.FindAll(x => x.Actor.Senses.EnemyActors.Count > 0).Count;

        float combatPitch = 1f;
        if (PlayerManager.I.PlayerList.Count > 0)
        {
            float avgHealthPercent = 0f;
            PlayerManager.I.PlayerList.ForEach(player =>
            {
                avgHealthPercent += player.Actor.Stats.HealthPercent;
            });
            avgHealthPercent /= PlayerManager.I.PlayerList.Count;

            combatPitch = avgHealthPercent.Remap(0.25f, 0.5f, 1.1f, 1f);
            combatPitch *= avgHealthPercent.Remap(0f, 0.25f, 1.1f, 1f);
            if (avgHealthPercent <= 0f)
            {
                combatPitch = 0.25f;
            }
        }
        _bossMusic.Pitch.Target = _combatMusic.Pitch.Target = _eliteMusic.Pitch.Target = combatPitch;
        //_upgradeMusic.Pitch.Target = UpgradeManager.I.IsUpgrading ? 0.975f :( DungeonManager.I.IsEncounterOver ? 0.9675f : 1.1f);
        _upgradeMusic.Pitch.LerpMult = 1.5f;
        _gameOverMusic.Pitch.Target = allPlayersDead ? 1f : 1.15f;

        // Paused
        if(PauseMenu.IsPaused)
        {
            PlayAudio(_sneakMusic);
        }
        // GameOver
        else if (allPlayersDead)
        {
            PlayAudio(_gameOverMusic);
        }
        // Upgrading / Idle
        else if(UpgradeManager.I.IsUpgrading)
        {
            PlayAudio(_upgradeMusic);
        }
        // Encounter Defeated
        else if(DungeonManager.I.IsEncounterOver && DungeonManager.I.MainDungeonData.Coordinate.y != 0)
        {
            PlayAudio(_sneakMusic);
        }
        // Hub
        else if(DungeonManager.I.MainDungeonData.Coordinate.y == 0)
        {
            PlayAudio(_hubMusic);
        }
        // Combat
        else
        {
            // Boss
            if (DungeonManager.I.MainDungeonData.IsBoss || DungeonManager.I.MainDungeonData.IsFinalBoss)
            {
                PlayAudio(_bossMusic);
            }
            // Sneak
            else if (visibleEnemyCount == 0)
            {
                PlayAudio(_sneakMusic);
            }
            // Elite
            else if (DungeonManager.I.MainDungeonData.EliteTier > 0)
            {

                PlayAudio(_eliteMusic);
            }
            // Combat
            else
            {
                PlayAudio(_combatMusic);
            }
        }

        if (Input.GetKeyDown(KeyCode.M)) ToggleMute();
        if (_isMuted)
        {
            _audioLerpers.ForEach(audioLerper =>
            {
                audioLerper.Volume.Target = 0f;
            });
        }
    }

    void PlayAudio(AudioSourceLerper playSource)
    {
        _hubMusic.Volume.Target = playSource == _hubMusic ? _musicVol : 0f;
        _combatMusic.Volume.Target = playSource == _combatMusic ? _musicVol : 0f;
        _upgradeMusic.Volume.Target = playSource == _upgradeMusic ? _musicVol : 0f;
        _bossMusic.Volume.Target = playSource == _bossMusic ? _musicVol : 0f;
        _eliteMusic.Volume.Target = playSource == _eliteMusic ? _musicVol : 0f;
        _gameOverMusic.Volume.Target = playSource == _gameOverMusic ? _musicVol : 0f;
        _sneakMusic.Volume.Target = playSource == _sneakMusic ? _musicVol : 0f;
    }
}
