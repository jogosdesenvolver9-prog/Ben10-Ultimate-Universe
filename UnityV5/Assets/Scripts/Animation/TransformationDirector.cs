using System.Collections;
using UnityEngine;
using OmnitrixV5.Aliens;
using OmnitrixV5.Devices;

namespace OmnitrixV5.Core
{
    public sealed class TransformationDirector : MonoBehaviour
    {
        [SerializeField] private Camera arCamera;
        [SerializeField] private ParticleSystem globalPulse;
        [SerializeField] private AudioSource audioSource;
        [SerializeField, Min(0.2f)] private float presentationDistance = 0.9f;
        private GameObject _activeAlien;
        private Coroutine _routine;

        private void Awake()
        {
            if (arCamera == null) arCamera = Camera.main;
            if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
        }

        public void PreviewAlien(AlienDefinition alien)
        {
            if (alien == null || !alien.IsPlayable) return;
            ReplaceAlien(alien);
            PlayClip(alien, alien.idle);
        }

        public void PlayTransformation(OmnitrixDeviceProfile device, AlienDefinition alien)
        {
            if (alien == null || !alien.IsPlayable || device == null) return;
            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(TransformationRoutine(device, alien));
        }

        private IEnumerator TransformationRoutine(OmnitrixDeviceProfile device, AlienDefinition alien)
        {
            if (device.activationSound != null) audioSource.PlayOneShot(device.activationSound);
            PlayParticle(globalPulse);
            yield return new WaitForSecondsRealtime(0.34f);

            if (alien.transformationSound != null) audioSource.PlayOneShot(alien.transformationSound);
            PlayParticle(alien.abilityEffect);
            ReplaceAlien(alien);
            PlayClip(alien, alien.transformation);
            yield return new WaitForSecondsRealtime(1.1f);
            _routine = null;
        }

        public void PlayAlienPresentation(AlienDefinition alien)
        {
            if (alien == null || !alien.IsPlayable) return;
            if (_activeAlien == null || _activeAlien.name != "Alien Presentation — " + alien.displayName)
                ReplaceAlien(alien);
            PlayClip(alien, alien.introduction);
        }

        public bool PlayAbility(AlienDefinition alien, AlienAbilityDefinition ability)
        {
            if (alien == null || ability == null || !ability.IsReady || _activeAlien == null) return false;
            if (!_activeAlien.TryGetComponent(out Animator animator)) return false;

            animator.runtimeAnimatorController = alien.animator;
            animator.Play(ability.animation.name, 0, 0f);
            if (ability.audio != null) audioSource.PlayOneShot(ability.audio);

            ParticleSystem effect = Instantiate(ability.effectPrefab, _activeAlien.transform.position, _activeAlien.transform.rotation);
            effect.Play(true);
            Destroy(effect.gameObject, 8f);
            return true;
        }

        public void PlayRevert()
        {
            PlayParticle(globalPulse);
            if (_activeAlien != null) Destroy(_activeAlien);
            _activeAlien = null;
        }

        private void ReplaceAlien(AlienDefinition alien)
        {
            if (alien == null || alien.modelPrefab == null || arCamera == null) return;
            if (_activeAlien != null) Destroy(_activeAlien);
            Vector3 position = arCamera.transform.position + arCamera.transform.forward * presentationDistance;
            _activeAlien = Instantiate(alien.modelPrefab, position,
                Quaternion.LookRotation(-arCamera.transform.forward, arCamera.transform.up));
            _activeAlien.name = "Alien Presentation — " + alien.displayName;
        }

        private void PlayClip(AlienDefinition alien, AnimationClip clip)
        {
            if (alien == null || clip == null || _activeAlien == null) return;
            if (!_activeAlien.TryGetComponent(out Animator animator)) return;
            animator.runtimeAnimatorController = alien.animator;
            // Imported Animator Controller states must use the same names as the configured clips.
            animator.Play(clip.name, 0, 0f);
        }

        private static void PlayParticle(ParticleSystem particle)
        {
            if (particle == null) return;
            particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            particle.Play(true);
        }

        private void OnDestroy()
        {
            if (_routine != null) StopCoroutine(_routine);
            if (_activeAlien != null) Destroy(_activeAlien);
        }
    }
}
