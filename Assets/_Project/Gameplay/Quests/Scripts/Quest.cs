using System;
using System.Collections.Generic;
using UnityEngine;

namespace SG {
    public enum ObjectiveType
    {
        PickUpItem,    // подобрать предмет (target — объект на земле, key — имя предмета, можно пусто)
        KillTargets,   // убить всех персонажей внутри target
        ReachLocation, // дойти до target (радиус reachRadius)
        GameEvent      // дождаться события key (GameEvents.Raise / <<game_event key>>) requiredCount раз
    }

    public enum QuestState { NotStarted, Active, Completed }

    [Serializable]
    public class QuestObjective
    {
        public string id = "objective";
        [TextArea] public string text = "Цель";
        public ObjectiveType type;
        [Tooltip("PickUpItem: имя предмета (пусто — любой предмет, подобранный с target). GameEvent: id события")]
        public string key;
        [Tooltip("Куда указывает метка задания. Для KillTargets — родитель врагов")]
        public Transform target;
        [Tooltip("ReachLocation: на каком расстоянии от target цель выполнена")]
        public float reachRadius = 3f;
        [Tooltip("PickUpItem и GameEvent: сколько раз нужно")]
        public int requiredCount = 1;

        [NonSerialized] public int progress;
        [NonSerialized] public int total;
        [NonSerialized] public bool done;
        [NonSerialized] public bool targetWasSet;
    }

    // Одно задание в сцене. Цели идут по очереди, как в Skyrim: следующая появляется, когда выполнена предыдущая.
    public class Quest : MonoBehaviour
    {
        public string id = "quest";
        public string title = "Задание";
        [TextArea(2, 6)] public string description;
        [Tooltip("Главное задание: в журнале выше остальных")]
        public bool mainQuest = true;
        [Tooltip("Начать сразу при старте сцены")]
        public bool startOnBegin;
        public List<QuestObjective> objectives = new List<QuestObjective>();

        public QuestState State { get; internal set; }
        public int CurrentIndex { get; internal set; }

        public QuestObjective Current =>
            State == QuestState.Active && CurrentIndex >= 0 && CurrentIndex < objectives.Count ? objectives[CurrentIndex] : null;
    }
}
