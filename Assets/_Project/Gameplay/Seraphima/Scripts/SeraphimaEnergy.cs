using System;
using UnityEngine;

namespace SG {
    // Серафима: шкала энергии. Каждое её действие стоит энергии, энергия восстанавливается сама.
    public class SeraphimaEnergy : MonoBehaviour
    {
        [SerializeField] float max = 100f;
        [SerializeField] float regenPerSecond = 8f;

        public float Current { get; private set; }
        public float Max => max;
        public event Action<float> Changed;

        void Awake()
        {
            Current = max;
        }

        void Update()
        {
            if (Current >= max)
                return;

            Current = Mathf.Min(max, Current + regenPerSecond * Time.deltaTime);
            Changed?.Invoke(Current);
        }

        public bool TrySpend(float amount)
        {
            if (Current < amount)
                return false;

            Current -= amount;
            Changed?.Invoke(Current);
            return true;
        }
    }
}
