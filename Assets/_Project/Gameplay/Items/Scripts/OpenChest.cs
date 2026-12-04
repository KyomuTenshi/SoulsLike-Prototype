using System.Collections;
using UnityEngine;

namespace SG {
    public class OpenChest : Interactable
    {
        OpenChest openChest;

        public Transform playerStandingPosition;
        public GameObject itemSpawner;
        public WeaponItem itemInChest;

        // В туториале крышка открывается клипом аниматора (animator.Play("Chest Open")). У модели из пакета
        // chest-animation нет клипа открытия (только мультяшные Win/Lose/Wave), поэтому крышка поворачивается кодом
        // вокруг своего шарнира. Если поле пустое, крышка ищется по имени объекта в модели.
        [Header("Chest Lid")]
        public Transform lid;
        public string lidObjectName = "chest_lid_g";
        public float lidOpenAngle = 100f;
        public float lidOpenDuration = 0.8f;
        public Transform itemSpawnPoint;

        [Header("Item Drop")]
        [Tooltip("Как далеко от сундука падает предмет, м")]
        public float itemDropDistance = 1.4f;
        [Tooltip("Насколько высоко подлетает предмет, м")]
        public float itemDropHeight = 1.2f;
        public float itemDropDuration = 0.6f;
        [Tooltip("Разброс направления вылета, градусы")]
        public float itemDropSpread = 35f;

        bool isOpened;

        public string WorldId { get; private set; }
        string ItemId => WorldId + "/item";

        private void Awake()
        {
            openChest = GetComponent<OpenChest>();
            WorldId = WorldState.MakeId(this);

            if (lid == null)
                lid = FindChildRecursive(transform, lidObjectName);
        }

        public override void Interact(PlayerManager playerManager)
        {
            // Без этой проверки за секунду до исчезновения компонента сундук можно было открыть повторно.
            if (isOpened)
                return;

            isOpened = true;
            WorldState.MarkOpened(WorldId);

            Vector3 rotationDirection = transform.position - playerManager.transform.position;
            rotationDirection.y = 0;
            rotationDirection.Normalize();

            // В туториале Slerp за один кадр почти не доворачивал игрока: ставим сразу лицом к сундуку.
            if (rotationDirection != Vector3.zero)
            {
                playerManager.transform.rotation = Quaternion.LookRotation(rotationDirection);
            }

            playerManager.OpenChestInteraction(playerStandingPosition);

            if (lid != null)
                StartCoroutine(OpenLid());

            StartCoroutine(SpawnItemInChest());
        }

        // Сундук, открытый в сохранении: крышка сразу поднята, а неподобранный предмет лежит рядом
        public void RestoreOpened()
        {
            isOpened = true;

            if (lid != null && playerStandingPosition != null)
            {
                Vector3 away = transform.position - playerStandingPosition.position;
                away.y = 0;
                if (away.sqrMagnitude > 0.0001f)
                    lid.RotateAround(lid.position, Vector3.Cross(Vector3.up, away.normalized), lidOpenAngle);
            }

            if (itemSpawner != null && !WorldState.IsLooted(ItemId))
            {
                Vector3 towardsPlayer = playerStandingPosition != null ? playerStandingPosition.position - transform.position : transform.forward;
                towardsPlayer.y = 0;
                if (towardsPlayer.sqrMagnitude < 0.0001f)
                    towardsPlayer = transform.forward;

                Vector3 position = transform.position + towardsPlayer.normalized * itemDropDistance;
                if (Physics.Raycast(position + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 10f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    position.y = hit.point.y;

                GameObject item = Instantiate(itemSpawner, position, transform.rotation);
                WeaponPickUp weaponPickUp = item.GetComponent<WeaponPickUp>();
                if (weaponPickUp != null)
                {
                    if (itemInChest != null)
                        weaponPickUp.weapon = itemInChest;
                    weaponPickUp.SetWorldId(ItemId);
                }
            }

            Destroy(this);
        }

        // Крышка поворачивается вокруг своего шарнира (pivot объекта крышки) от игрока: передний край уходит вверх.
        private IEnumerator OpenLid()
        {
            Vector3 awayFromPlayer = transform.position - playerStandingPosition.position;
            awayFromPlayer.y = 0;
            awayFromPlayer.Normalize();

            Vector3 hingeAxis = Vector3.Cross(Vector3.up, awayFromPlayer);
            Vector3 hingePoint = lid.position;

            float rotated = 0;

            while (rotated < lidOpenAngle)
            {
                float step = lidOpenAngle * Time.deltaTime / Mathf.Max(lidOpenDuration, 0.01f);
                step = Mathf.Min(step, lidOpenAngle - rotated);
                lid.RotateAround(hingePoint, hingeAxis, step);
                rotated += step;
                yield return null;
            }
        }

        private IEnumerator SpawnItemInChest()
        {
            yield return new WaitForSeconds(1f);

            if (itemSpawner != null)
            {
                Transform spawnPoint = itemSpawnPoint != null ? itemSpawnPoint : transform;
                GameObject spawnedItem = Instantiate(itemSpawner, spawnPoint.position, spawnPoint.rotation);

                // В туториале weapon присваивается самому префабу (itemSpawner), и это меняло ассет в проекте.
                // Здесь меняется только созданная копия.
                WeaponPickUp weaponPickUp = spawnedItem.GetComponent<WeaponPickUp>();

                if (weaponPickUp != null && itemInChest != null)
                {
                    weaponPickUp.weapon = itemInChest;
                }

                if (weaponPickUp != null)
                    weaponPickUp.SetWorldId(ItemId);

                // В туториале предмет просто появляется внутри сундука. Здесь он вылетает и падает рядом.
                yield return DropItem(spawnedItem.transform);
            }

            Destroy(openChest);
        }

        // Предмет вылетает дугой из сундука в сторону игрока и ложится на землю
        private IEnumerator DropItem(Transform item)
        {
            // Пока предмет в воздухе, его нельзя подобрать
            Collider[] itemColliders = item.GetComponentsInChildren<Collider>();
            foreach (Collider itemCollider in itemColliders)
                itemCollider.enabled = false;

            Vector3 towardsPlayer = playerStandingPosition != null ? playerStandingPosition.position - transform.position : transform.forward;
            towardsPlayer.y = 0;
            if (towardsPlayer.sqrMagnitude < 0.0001f)
                towardsPlayer = transform.forward;

            Vector3 dropDirection = Quaternion.Euler(0, Random.Range(-itemDropSpread, itemDropSpread), 0) * towardsPlayer.normalized;
            Vector3 startPosition = item.position;
            Vector3 landingPosition = transform.position + dropDirection * itemDropDistance;
            landingPosition.y = startPosition.y;

            // Высота земли в точке падения
            if (Physics.Raycast(landingPosition + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 10f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                landingPosition.y = hit.point.y;
            }

            Quaternion startRotation = item.rotation;
            float elapsed = 0;

            while (elapsed < itemDropDuration && item != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / itemDropDuration);

                Vector3 position = Vector3.Lerp(startPosition, landingPosition, t);
                position.y += Mathf.Sin(t * Mathf.PI) * itemDropHeight;
                item.position = position;
                item.rotation = startRotation * Quaternion.Euler(0, t * 360f, 0);
                yield return null;
            }

            if (item == null)
                yield break;

            item.position = landingPosition;
            item.rotation = startRotation;

            foreach (Collider itemCollider in itemColliders)
            {
                if (itemCollider != null)
                    itemCollider.enabled = true;
            }
        }

        private static Transform FindChildRecursive(Transform parent, string childName)
        {
            foreach (Transform child in parent)
            {
                if (child.name == childName)
                    return child;

                Transform found = FindChildRecursive(child, childName);
                if (found != null)
                    return found;
            }

            return null;
        }
    }
}
