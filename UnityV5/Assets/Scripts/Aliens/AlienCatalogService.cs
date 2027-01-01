using System.Collections.Generic;
using UnityEngine;

namespace OmnitrixV5.Aliens
{
    [DefaultExecutionOrder(-100)]
    public sealed class AlienCatalogService : MonoBehaviour
    {
        [SerializeField] private List<AlienDefinition> definitions = new List<AlienDefinition>();
        public IReadOnlyList<AlienDefinition> Definitions => definitions;

        private void Awake()
        {
            if (definitions.Count == 0)
                definitions.AddRange(Resources.LoadAll<AlienDefinition>("AlienDefinitions"));
        }

        public IEnumerable<AlienDefinition> PlayableAliens
        {
            get
            {
                foreach (AlienDefinition definition in definitions)
                    if (definition != null && definition.IsPlayable)
                        yield return definition;
            }
        }

        public int PlayableCount
        {
            get
            {
                int count = 0;
                foreach (AlienDefinition ignored in PlayableAliens) count++;
                return count;
            }
        }

        public void SetDefinitions(IEnumerable<AlienDefinition> source)
        {
            definitions.Clear();
            if (source != null) definitions.AddRange(source);
        }
    }
}
