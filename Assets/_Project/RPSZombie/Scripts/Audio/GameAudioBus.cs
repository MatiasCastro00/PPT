using System;
using RPSZombie.Core;
using UnityEngine;

namespace RPSZombie.Audio
{
    [Serializable]
    public sealed class AudioCueClip
    {
        [SerializeField] private AudioCue cue;
        [SerializeField] private AudioClip clip;

        public AudioCue Cue => cue;
        public AudioClip Clip => clip;
    }

    public sealed class GameAudioBus : MonoBehaviour
    {
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioCueClip[] cueClips = Array.Empty<AudioCueClip>();

        public event Action<AudioCue> CueRaised;

        public void Play(AudioCue cue)
        {
            CueRaised?.Invoke(cue);

            if (audioSource == null)
            {
                return;
            }

            for (int i = 0; i < cueClips.Length; i++)
            {
                if (cueClips[i].Cue == cue && cueClips[i].Clip != null)
                {
                    audioSource.PlayOneShot(cueClips[i].Clip);
                    return;
                }
            }
        }

#if UNITY_EDITOR
        public void EditorConfigure(AudioSource source)
        {
            audioSource = source;
        }
#endif
    }
}
