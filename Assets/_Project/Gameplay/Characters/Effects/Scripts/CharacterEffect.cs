using UnityEngine;

namespace SG {
    // EP127: базовый эффект персонажа (ScriptableObject). Наследники описывают, что эффект делает
    public class CharacterEffect : ScriptableObject
    {
        public int effectID;

        public virtual void ProcessEffect(CharacterManager character)
        {

        }
    }
}
