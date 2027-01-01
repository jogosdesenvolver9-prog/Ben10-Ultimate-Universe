using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmnitrixV5.Aliens
{
    public enum AlienSeries { Classic, AlienForce, UltimateAlien, Omniverse }
    public enum AlienAssetState { MetadataOnly, ModelImported, RigVerified, ProductionReady }

    [Serializable]
    public sealed class AlienAbilityDefinition
    {
        public string abilityId;
        public string displayName;
        public string animatorState;
        public AnimationClip animation;
        public ParticleSystem effectPrefab;
        public AudioClip audio;
        [Min(0f)] public float cooldownSeconds = 2f;

        public bool IsReady => animation != null && effectPrefab != null;
    }

    [CreateAssetMenu(menuName = "Omnitrix V5/Alien Definition")]
    public sealed class AlienDefinition : ScriptableObject
    {
        public string alienId;
        public string displayName;
        public AlienSeries series;
        [TextArea] public string description;
        public GameObject modelPrefab;
        public RuntimeAnimatorController animator;
        public AnimationClip idle;
        public AnimationClip introduction;
        public AnimationClip transformation;
        public AudioClip selectionSound;
        public AudioClip transformationSound;
        public ParticleSystem abilityEffect;
        public List<AlienAbilityDefinition> abilities = new List<AlienAbilityDefinition>();
        public AlienAssetState assetState = AlienAssetState.MetadataOnly;

        public bool IsPlayable =>
            modelPrefab != null &&
            animator != null &&
            idle != null &&
            introduction != null &&
            transformation != null &&
            assetState == AlienAssetState.ProductionReady;

        public bool HasPlayableAbility(int index)
        {
            return IsPlayable && abilities != null &&
                   index >= 0 && index < abilities.Count &&
                   abilities[index] != null && abilities[index].IsReady;
        }
    }
}
