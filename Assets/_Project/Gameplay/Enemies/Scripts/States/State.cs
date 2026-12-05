using UnityEngine;

namespace SG {
public abstract class State : MonoBehaviour
    {
        public abstract State Tick(EnemyManager enemyManager, EnemyStatsManager enemyStats, EnemyAnimatorManager enemyAnimatorManager);

        // Поворот по пути NavMesh. В туториале враг доворачивается к повороту самого NavMeshAgent, но агент
        // сбрасывается на место каждый кадр (EnemyManager.LateUpdate) и не успевал повернуться: враг бежал прямо.
        // Здесь берётся направление, куда агент хочет идти (desiredVelocity). Пока путь не посчитан — прямо к цели.
        protected void RotateAlongNavMeshPath(EnemyManager enemyManager, Vector3 destination)
        {
            UnityEngine.AI.NavMeshAgent agent = enemyManager.navMeshAgent;
            agent.enabled = true;
            // Агент не на NavMesh (сцена без запечённой карты проходимости или персонаж сошёл с неё):
            // пробуем поставить его на ближайшую точку; не вышло — идём прямо к цели без ошибки SetDestination
            if (!agent.isOnNavMesh && UnityEngine.AI.NavMesh.SamplePosition(agent.transform.position, out UnityEngine.AI.NavMeshHit hit, 3f, UnityEngine.AI.NavMesh.AllAreas))
                agent.Warp(hit.position);
            if (agent.isOnNavMesh)
                agent.SetDestination(destination);

            Vector3 direction = agent.isOnNavMesh ? agent.desiredVelocity : Vector3.zero;
            direction.y = 0;

            if (direction.sqrMagnitude < 0.01f)
            {
                direction = destination - enemyManager.transform.position;
                direction.y = 0;
            }

            if (direction.sqrMagnitude < 0.0001f)
                return;

            Quaternion targetRotation = Quaternion.LookRotation(direction.normalized);
            enemyManager.transform.rotation = Quaternion.Slerp(enemyManager.transform.rotation, targetRotation, enemyManager.rotationSpeed * Time.deltaTime);
        }
    }
}
