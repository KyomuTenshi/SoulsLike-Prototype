using System;
using UnityEngine;
using Yarn.Unity;

namespace SG {
    // Общая шина игровых событий: на неё подписываются задания (QuestManager) и ивенты мира (WorldEvent).
    // Убийства идут отдельным событием CharacterStatsManager.Died.
    public static class GameEvents
    {
        // Подобран предмет: имя предмета и объект, с которого его подобрали
        public static event Action<string, GameObject> ItemPickedUp;
        // Именованное событие: из кода, из Yarn (<<game_event id>>) или из WorldEvent
        public static event Action<string> Raised;

        public static void PickedUp(string itemName, GameObject source)
        {
            ItemPickedUp?.Invoke(itemName, source);
        }

        public static void Raise(string id)
        {
            if (string.IsNullOrEmpty(id))
                return;
            Raised?.Invoke(id);
        }

        // <<game_event dragon_seen>>
        [YarnCommand("game_event")]
        public static void YarnRaise(string id) => Raise(id);
    }
}
