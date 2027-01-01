using System.Collections.Generic;
using UnityEngine;

namespace OmnitrixV5.Audio
{
    public enum OmnitrixSoundEvent { Boot, Dial, Select, Confirm, Transform, Revert, Unlock, Error }

    [System.Serializable]
    public sealed class OmnitrixSoundBinding
    {
        public OmnitrixSoundEvent eventId;
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 0.8f;
    }

    [RequireComponent(typeof(AudioSource))]
    public sealed class OmnitrixAudioBus : MonoBehaviour
    {
        [SerializeField] private OmnitrixSoundBinding[] bindings;
        private AudioSource _source;
        private readonly Dictionary<OmnitrixSoundEvent, AudioClip> _generated = new Dictionary<OmnitrixSoundEvent, AudioClip>();

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.loop = false;
            _source.spatialBlend = 0f;
        }

        public void Play(OmnitrixSoundEvent soundEvent)
        {
            if (_source == null) return;
            foreach (OmnitrixSoundBinding binding in bindings ?? new OmnitrixSoundBinding[0])
            {
                if (binding != null && binding.eventId == soundEvent && binding.clip != null)
                {
                    _source.Stop();
                    _source.clip = binding.clip;
                    _source.volume = binding.volume;
                    _source.Play();
                    return;
                }
            }

            if (!_generated.TryGetValue(soundEvent, out AudioClip generated) || generated == null)
            {
                generated = GenerateOriginalTone(soundEvent);
                _generated[soundEvent] = generated;
            }
            _source.Stop();
            _source.clip = generated;
            _source.volume = 0.58f;
            _source.Play();
        }

        private static AudioClip GenerateOriginalTone(OmnitrixSoundEvent soundEvent)
        {
            float startFrequency;
            float endFrequency;
            float duration;
            switch (soundEvent)
            {
                case OmnitrixSoundEvent.Boot: startFrequency = 190f; endFrequency = 710f; duration = 0.38f; break;
                case OmnitrixSoundEvent.Dial: startFrequency = 340f; endFrequency = 520f; duration = 0.11f; break;
                case OmnitrixSoundEvent.Select: startFrequency = 620f; endFrequency = 880f; duration = 0.09f; break;
                case OmnitrixSoundEvent.Confirm: startFrequency = 440f; endFrequency = 980f; duration = 0.24f; break;
                case OmnitrixSoundEvent.Transform: startFrequency = 90f; endFrequency = 1200f; duration = 0.72f; break;
                case OmnitrixSoundEvent.Revert: startFrequency = 880f; endFrequency = 170f; duration = 0.32f; break;
                case OmnitrixSoundEvent.Unlock: startFrequency = 510f; endFrequency = 1450f; duration = 0.48f; break;
                default: startFrequency = 260f; endFrequency = 120f; duration = 0.18f; break;
            }

            const int sampleRate = 22050;
            int sampleCount = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] samples = new float[sampleCount];
            double phase = 0.0;
            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleCount;
                float frequency = Mathf.Lerp(startFrequency, endFrequency, t * t);
                phase += 2.0 * Mathf.PI * frequency / sampleRate;
                float attack = Mathf.Clamp01(t * 22f);
                float release = Mathf.Clamp01((1f - t) * 5f);
                float envelope = attack * release;
                float fundamental = Mathf.Sin((float)phase);
                float harmonic = Mathf.Sin((float)(phase * 2.01)) * 0.24f;
                float transient = soundEvent == OmnitrixSoundEvent.Transform ? Mathf.Sin(t * 90f) * 0.12f : 0f;
                samples[i] = Mathf.Clamp((fundamental + harmonic + transient) * envelope * 0.42f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("Omnitrix Original " + soundEvent, sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        public void StopAll()
        {
            if (_source != null) _source.Stop();
        }

        private void OnDestroy()
        {
            foreach (AudioClip clip in _generated.Values)
                if (clip != null) Destroy(clip);
            _generated.Clear();
        }
    }
}
