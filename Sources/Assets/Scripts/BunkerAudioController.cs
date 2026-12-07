using UnityEngine;

namespace Bunker17
{
    /// <summary>Centralized ambience and one-shot sound playback.</summary>
    public sealed class BunkerAudioController : MonoBehaviour
    {
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource effectsSource;
        [SerializeField] private AudioClip ambience;
        [SerializeField] private AudioClip[] incidentCues;
        [SerializeField] private AudioClip endDay;
        [SerializeField] private AudioClip[] positives;
        [SerializeField] private AudioClip[] negatives;
        private bool muted;
        private int lastPositive = -1;
        private int lastNegative = -1;

        public void Configure(AudioSource music, AudioSource effects, AudioClip ambientClip,
            AudioClip[] eventClips, AudioClip endDayClip, AudioClip[] positiveClips, AudioClip[] negativeClips)
        {
            musicSource = music;
            effectsSource = effects;
            ambience = ambientClip;
            incidentCues = eventClips;
            endDay = endDayClip;
            positives = positiveClips;
            negatives = negativeClips;
        }

        public void Begin()
        {
            musicSource.clip = ambience;
            musicSource.loop = true;
            musicSource.volume = 0.51f;
            effectsSource.volume = 0.32f;
            musicSource.Play();
        }

        public void ToggleMute()
        {
            muted = !muted;
            musicSource.mute = muted;
            effectsSource.mute = muted;
            Debug.Log(muted ? "Bunker audio muted." : "Bunker audio unmuted.");
        }

        public void PlayEndDay() => Play(endDay, 0.34f, 0.98f, 1.01f);
        public void PlayEventCue(int eventId)
        {
            if (incidentCues == null || eventId <= 0 || eventId >= incidentCues.Length) return;
            Play(incidentCues[eventId], 0.34f, 1f, 1f);
        }
        public void PlayPositive() => Play(Pick(positives, ref lastPositive), 0.34f, 0.98f, 1.04f);
        public void PlayNegative() => Play(Pick(negatives, ref lastNegative), 0.34f, 0.96f, 1.02f);

        private static AudioClip Pick(AudioClip[] clips, ref int lastIndex)
        {
            if (clips == null || clips.Length == 0) return null;
            if (clips.Length == 1) return clips[0];
            int next = Random.Range(0, clips.Length - 1);
            if (next >= lastIndex) next++;
            lastIndex = next;
            return clips[next];
        }

        private void Play(AudioClip clip, float volume, float minPitch, float maxPitch)
        {
            if (clip == null || effectsSource == null) return;
            effectsSource.pitch = Random.Range(minPitch, maxPitch);
            effectsSource.PlayOneShot(clip, volume);
        }
    }
}
