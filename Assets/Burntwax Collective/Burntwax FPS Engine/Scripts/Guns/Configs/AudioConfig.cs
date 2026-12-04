using System;
using UnityEngine;
using Random = UnityEngine.Random;


namespace Burntwax
{

    [CreateAssetMenu(fileName = "Audio Config", menuName = "Guns/Audio Config", order = 5)]
    public class AudioConfig : ScriptableObject
    {
        [Range(0, 1f)] public float volume = 1f;
        public AudioClip[] fireClips;
        public AudioClip emptyClip;
        public AudioClip[] reloadClips;
        public AudioClip lastBulletClip;
        public AudioClip[] aimClips;
        public AudioClip[] equipClips;
        [Range(0f, 1f)] public float tailVolume = 0.55f;
        [Min(0f)] public float tailDelay = 0.12f;
        public AudioClip[] tailClips;

        public void PlayShootingClip(AudioSource audioSource, bool isLastBullet = false)
        {
            if (audioSource == null)
            {
                return;
            }

            if (isLastBullet && lastBulletClip != null)
            {
                audioSource.PlayOneShot(lastBulletClip, volume);
            }
            else if (fireClips != null && fireClips.Length > 0)
            {
                AudioClip clip = fireClips[Random.Range(0, fireClips.Length)];
                if (clip != null)
                {
                    audioSource.PlayOneShot(clip, volume);
                }
            }
        }

        public void PlayAimClip(AudioSource audioSource)
        {
            PlayRandomClip(audioSource, aimClips);
        }

        public void PlayEquipClip(AudioSource audioSource)
        {
            PlayRandomClip(audioSource, equipClips);
        }

        public void PlayTailClip(AudioSource audioSource)
        {
            if (audioSource == null || tailClips == null || tailClips.Length == 0)
            {
                return;
            }

            AudioClip clip = tailClips[Random.Range(0, tailClips.Length)];
            if (clip != null)
            {
                audioSource.PlayOneShot(clip, volume * tailVolume);
            }
        }

        private void PlayRandomClip(AudioSource audioSource, AudioClip[] clips)
        {
            if (audioSource == null || clips == null || clips.Length == 0)
            {
                return;
            }

            AudioClip clip = clips[Random.Range(0, clips.Length)];
            if (clip != null)
            {
                audioSource.PlayOneShot(clip, volume);
            }
        }

        public void PlayEmptyClip(AudioSource audioSource)
        {
            // Debug.Log("PlayEmptyClip");
            if (emptyClip != null)
            {
                audioSource.PlayOneShot(emptyClip, volume);
            }
        }

    }

}
