using UnityEngine;

namespace SG
{
    // Общий буфер для проверок OverlapSphere, которые идут каждый кадр (поиск целей врагами, подсказки взаимодействия):
    // обычный OverlapSphere создаёт новый массив при каждом вызове и забивает сборщик мусора.
    // Результат нужно прочитать сразу, не вызывая другой поиск внутри цикла.
    public static class PhysicsBuffer
    {
        public static readonly Collider[] Colliders = new Collider[64];

        public static int OverlapSphere(Vector3 position, float radius, int layerMask = Physics.DefaultRaycastLayers, QueryTriggerInteraction triggers = QueryTriggerInteraction.UseGlobal)
        {
            return Physics.OverlapSphereNonAlloc(position, radius, Colliders, layerMask, triggers);
        }
    }
}
