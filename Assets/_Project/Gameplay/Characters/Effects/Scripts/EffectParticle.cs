using UnityEngine;

namespace SG {
    // EP133: метка на частицах эффекта — по ней менеджер эффектов находит и снимает нужные частицы
    public class EffectParticle : MonoBehaviour
    {
        public EffectParticleType effectType;
    }
}
