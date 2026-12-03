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
            enemyManager.navMeshAgent.enabled = true;
            enemyManager.navMeshAgent.SetDestination(destination);

            Vector3 direction = enemyManager.navMeshAgent.desiredVelocity;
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
