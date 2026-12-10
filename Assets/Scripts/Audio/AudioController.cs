using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

public partial class PatrolGame : MonoBehaviour
{
    const string PrefMasterVolume = "TLP_Volume";
    const string PrefMusicVolume = "TLP_MusicVolume";
    const string PrefSfxVolume = "TLP_SfxVolume";
    const string PrefUiVolume = "TLP_UiVolume";

    const int SpatialPoolSize = 6;
    const float DefaultSpatialSpread = 50f;
    const float SpatialMinDistance = 1.5f;
    const float SpatialMaxDistance = 12f;

    float musicVolume = 0.65f;
    float sfxVolume = 0.85f;
    float uiVolume = 0.85f;

    AudioMixer mainMixer;
    AudioMixerGroup musicMixerGroup;
    AudioMixerGroup sfxMixerGroup;
    AudioMixerGroup uiMixerGroup;

    Transform listenerTransform;
    AudioSource musicSource;
    AudioSource uiSource;
    AudioSource playerSfxSource;
    AudioSource hordeLoopSource;
    readonly List<AudioSource> spatialPool = new List<AudioSource>(SpatialPoolSize);
    int spatialPoolIndex;

    AudioClip clipAmbience;
    AudioClip clipButtonClick;
    AudioClip clipPauseResume;
    AudioClip clipWin;
    AudioClip clipGunshot;
    AudioClip clipZombieHit;
    AudioClip clipZombieGroan;
    AudioClip clipZombieCrowd;
    AudioClip clipZombieApproach;
    AudioClip clipCrateSearch;
    AudioClip clipEmptyGun;

    AudioResource resourceZombieGroan;
    AudioResource resourceZombieHit;
    AudioResource resourceGunshot;

    float zombieGroanTimer = 2f;
    bool audioInitialized;

    void InitAudio()
    {
        if (audioInitialized) return;
        audioInitialized = true;

        volume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMasterVolume, 0.7f));
        musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMusicVolume, 0.65f));
        sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefSfxVolume, 0.85f));
        uiVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefUiVolume, 0.85f));

        LoadAudioAssets();
        EnsureSingleAudioListener();
        CreateAudioSources();
        ApplyAudioSettings();
        StartAmbienceMusic();
    }

    void LoadAudioAssets()
    {
        mainMixer = Resources.Load<AudioMixer>("Audio/MainMixer");
        if (mainMixer != null)
        {
            musicMixerGroup = FindMixerGroup("Music");
            sfxMixerGroup = FindMixerGroup("SFX");
            uiMixerGroup = FindMixerGroup("UI") ?? FindMixerGroup("Dialogue") ?? sfxMixerGroup;
        }

        clipAmbience = Resources.Load<AudioClip>("Audio/592272__marcriver29__hospital-horror-ambience");
        clipButtonClick = Resources.Load<AudioClip>("Audio/button click");
        clipPauseResume = Resources.Load<AudioClip>("Audio/pause_resume");
        clipWin = Resources.Load<AudioClip>("Audio/win");
        clipGunshot = Resources.Load<AudioClip>("Audio/37236__shades__gun-pistolone-shot");
        clipZombieHit = Resources.Load<AudioClip>("Audio/can be used when zombie is hit");
        clipZombieGroan = Resources.Load<AudioClip>("Audio/one zombie growning");
        clipZombieCrowd = Resources.Load<AudioClip>("Audio/20 sec of zombies , several zombies sound");
        clipZombieApproach = Resources.Load<AudioClip>("Audio/a lot of zombies approching and sound is getting louder");

        // Optional extra clips / Unity 6 AudioRandomContainers if added later.
        clipCrateSearch = Resources.Load<AudioClip>("Audio/crate_search");
        clipEmptyGun = Resources.Load<AudioClip>("Audio/gun_empty");

        resourceZombieGroan = Resources.Load<AudioResource>("Audio/ZombieGroanContainer");
        resourceZombieHit = Resources.Load<AudioResource>("Audio/ZombieHitContainer");
        resourceGunshot = Resources.Load<AudioResource>("Audio/GunshotContainer");
    }

    AudioMixerGroup FindMixerGroup(string groupName)
    {
        if (mainMixer == null) return null;
        AudioMixerGroup[] groups = mainMixer.FindMatchingGroups(groupName);
        return groups != null && groups.Length > 0 ? groups[0] : null;
    }

    void EnsureSingleAudioListener()
    {
        AudioListener[] existing = FindObjectsByType<AudioListener>();
        if (existing.Length > 0)
        {
            listenerTransform = existing[0].transform;
            for (int i = 1; i < existing.Length; i++)
                existing[i].enabled = false;
            return;
        }

        var listenerObj = new GameObject("PlayerAudioListener");
        listenerObj.transform.SetParent(transform, false);
        listenerObj.AddComponent<AudioListener>();
        listenerTransform = listenerObj.transform;
    }

    void CreateAudioSources()
    {
        musicSource = CreateAudioSource("Audio_Music", 0f, true, musicMixerGroup);
        uiSource = CreateAudioSource("Audio_UI", 0f, false, uiMixerGroup);
        playerSfxSource = CreateAudioSource("Audio_PlayerSFX", 0f, false, sfxMixerGroup);
        hordeLoopSource = CreateAudioSource("Audio_HordeLoop", 1f, true, sfxMixerGroup);
        ConfigureSpatialSettings(hordeLoopSource);

        spatialPool.Clear();
        for (int i = 0; i < SpatialPoolSize; i++)
        {
            AudioSource src = CreateAudioSource("Audio_Spatial_" + i, 1f, false, sfxMixerGroup);
            ConfigureSpatialSettings(src);
            spatialPool.Add(src);
        }
    }

    AudioSource CreateAudioSource(string objectName, float spatialBlend, bool loop, AudioMixerGroup group)
    {
        var go = new GameObject(objectName);
        go.transform.SetParent(transform, false);
        var src = go.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = loop;
        src.spatialBlend = spatialBlend;
        src.outputAudioMixerGroup = group;
        return src;
    }

    static void ConfigureSpatialSettings(AudioSource src)
    {
        src.spatialBlend = 1f;
        src.spread = DefaultSpatialSpread;
        src.dopplerLevel = 0f;
        src.rolloffMode = AudioRolloffMode.Logarithmic;
        src.minDistance = SpatialMinDistance;
        src.maxDistance = SpatialMaxDistance;
    }

    void StartAmbienceMusic()
    {
        if (musicSource == null || clipAmbience == null) return;
        if (musicSource.clip != clipAmbience) musicSource.clip = clipAmbience;
        if (!musicSource.isPlaying) musicSource.Play();
    }

    static float LinearToDecibels(float linear)
    {
        return Mathf.Log10(Mathf.Clamp(linear, 0.0001f, 1f)) * 20f;
    }

    void ApplyAudioSettings()
    {
        if (mainMixer != null)
        {
            AudioListener.volume = 1f;
            mainMixer.SetFloat("MasterVolume", LinearToDecibels(volume));
            mainMixer.SetFloat("MusicVolume", LinearToDecibels(musicVolume));
            mainMixer.SetFloat("SFXVolume", LinearToDecibels(sfxVolume));
            mainMixer.SetFloat("UIVolume", LinearToDecibels(uiVolume));

            if (musicSource != null) musicSource.volume = 0.5f;
            if (uiSource != null) uiSource.volume = 1f;
            if (playerSfxSource != null) playerSfxSource.volume = 1f;
        }
        else
        {
            AudioListener.volume = volume;
            if (musicSource != null) musicSource.volume = musicVolume * 0.5f;
            if (uiSource != null) uiSource.volume = uiVolume;
            if (playerSfxSource != null) playerSfxSource.volume = sfxVolume;
        }
    }

    void SaveAudioSettings()
    {
        PlayerPrefs.SetFloat(PrefMasterVolume, volume);
        PlayerPrefs.SetFloat(PrefMusicVolume, musicVolume);
        PlayerPrefs.SetFloat(PrefSfxVolume, sfxVolume);
        PlayerPrefs.SetFloat(PrefUiVolume, uiVolume);
        PlayerPrefs.Save();
    }

    void UpdateAudio(float dt)
    {
        if (!audioInitialized) return;

        if (listenerTransform != null)
        {
            Vector2 focus = mode == Mode.Playing ? player : new Vector2(8f, 5f);
            listenerTransform.position = new Vector3(focus.x, focus.y, 0f);
        }

        if (musicSource != null)
        {
            float targetMusicScale = mode == Mode.Paused ? 0.4f : 1f;
            float baseMusic = mainMixer != null ? 0.5f : musicVolume * 0.5f;
            musicSource.volume = Mathf.Lerp(musicSource.volume, baseMusic * targetMusicScale, Mathf.Min(1f, dt * 8f));
        }

        if (mode != Mode.Playing)
        {
            if (hordeLoopSource != null && hordeLoopSource.isPlaying)
                hordeLoopSource.Pause();
            return;
        }

        UpdateHordeAndZombieAudio(dt);
    }

    void UpdateHordeAndZombieAudio(float dt)
    {
        int chasingCount = 0;
        Vector2 chasingSum = Vector2.zero;
        Zombie nearest = null;
        float nearestDist = float.MaxValue;

        for (int i = 0; i < zombies.Count; i++)
        {
            Zombie z = zombies[i];
            if (z.dead) continue;
            float d = Vector2.Distance(player, z.pos);
            if (d < nearestDist)
            {
                nearestDist = d;
                nearest = z;
            }
            if (d < 8f)
            {
                chasingCount++;
                chasingSum += z.pos;
            }
        }

        zombieGroanTimer -= dt;
        if (zombieGroanTimer <= 0f && nearest != null && nearestDist < 10.5f)
        {
            PlayZombieGroan(nearest.pos);
            zombieGroanTimer = chasingCount > 0 ? Random.Range(2.4f, 4.4f) : Random.Range(4.5f, 7.5f);
        }

        if (hordeLoopSource == null) return;
        AudioClip desiredClip = chasingCount >= 2 ? clipZombieApproach : clipZombieCrowd;
        if (desiredClip == null || chasingCount == 0)
        {
            if (hordeLoopSource.isPlaying) hordeLoopSource.Pause();
            return;
        }

        Vector2 centroid = chasingSum / chasingCount;
        hordeLoopSource.transform.position = new Vector3(centroid.x, centroid.y, 0f);
        if (hordeLoopSource.clip != desiredClip)
        {
            hordeLoopSource.clip = desiredClip;
            hordeLoopSource.Play();
        }
        else if (!hordeLoopSource.isPlaying)
        {
            hordeLoopSource.UnPause();
            if (!hordeLoopSource.isPlaying) hordeLoopSource.Play();
        }

        float proximity = Mathf.Clamp01(1f - (nearestDist / 9f));
        float hordeScale = Mathf.Clamp01(0.25f + proximity * 0.55f + (chasingCount - 1) * 0.1f);
        hordeLoopSource.volume = hordeScale * (mainMixer != null ? 1f : sfxVolume);
    }

    void PlayButtonClick()
    {
        if (uiSource == null || clipButtonClick == null) return;
        uiSource.pitch = 1f;
        uiSource.PlayOneShot(clipButtonClick, 0.85f);
    }

    void PlayPauseResume()
    {
        if (uiSource == null) return;
        AudioClip clip = clipPauseResume != null ? clipPauseResume : clipButtonClick;
        if (clip == null) return;
        uiSource.pitch = 1f;
        uiSource.PlayOneShot(clip, 0.9f);
    }

    void PlayWin()
    {
        if (uiSource == null || clipWin == null) return;
        uiSource.pitch = 1f;
        uiSource.PlayOneShot(clipWin, 1f);
    }

    void PlayGunshot()
    {
        if (playerSfxSource == null) return;
        if (resourceGunshot != null && !(resourceGunshot is AudioClip))
        {
            playerSfxSource.resource = resourceGunshot;
            playerSfxSource.Play();
            return;
        }
        if (clipGunshot == null) return;
        playerSfxSource.pitch = Random.Range(0.94f, 1.06f);
        playerSfxSource.PlayOneShot(clipGunshot, 0.95f);
    }

    void PlayEmptyGun()
    {
        if (playerSfxSource == null) return;
        AudioClip clip = clipEmptyGun != null ? clipEmptyGun : clipButtonClick;
        if (clip == null) return;
        playerSfxSource.pitch = 0.65f;
        playerSfxSource.PlayOneShot(clip, 0.45f);
    }

    void PlayCrateSearch(bool foundItem)
    {
        if (playerSfxSource == null) return;
        AudioClip clip = clipCrateSearch != null ? clipCrateSearch : clipButtonClick;
        if (clip == null) return;
        playerSfxSource.pitch = foundItem ? Random.Range(1.1f, 1.22f) : 0.78f;
        playerSfxSource.PlayOneShot(clip, foundItem ? 0.65f : 0.45f);
    }

    void PlayZombieHit(Vector2 worldPos)
    {
        PlaySpatialClip(clipZombieHit, resourceZombieHit, worldPos, Random.Range(0.9f, 1.12f), 0.95f);
    }

    void PlayZombieGroan(Vector2 worldPos)
    {
        PlaySpatialClip(clipZombieGroan, resourceZombieGroan, worldPos, Random.Range(0.86f, 1.12f), 0.75f);
    }

    void PlayCaughtSound(Vector2 worldPos)
    {
        PlaySpatialClip(clipZombieGroan, resourceZombieGroan, worldPos, 0.78f, 1f);
    }

    void PlaySpatialClip(AudioClip clip, AudioResource resourceOverride, Vector2 worldPos, float pitch, float volumeScale)
    {
        if (spatialPool.Count == 0) return;
        AudioSource src = spatialPool[spatialPoolIndex];
        spatialPoolIndex = (spatialPoolIndex + 1) % spatialPool.Count;

        src.transform.position = new Vector3(worldPos.x, worldPos.y, 0f);
        src.pitch = pitch;
        float finalVol = volumeScale * (mainMixer != null ? 1f : sfxVolume);

        if (resourceOverride != null && !(resourceOverride is AudioClip))
        {
            src.volume = finalVol;
            src.resource = resourceOverride;
            src.Play();
            return;
        }

        if (clip == null) return;
        src.volume = 1f;
        src.PlayOneShot(clip, finalVol);
    }
}
