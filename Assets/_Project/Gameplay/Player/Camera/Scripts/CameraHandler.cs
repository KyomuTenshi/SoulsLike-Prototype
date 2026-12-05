using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace SG {
    public class CameraHandler : MonoBehaviour
    {
        InputHandler inputHandler;
        PlayerManager playerManager;

        public Transform targetTransform;               //The transform the camera follows (The Player)
        public Transform cameraTransform;
        public Camera cameraObject;
        public Transform cameraPivotTransform;
        private Transform myTransform;
        private Vector3 cameraTransformPosition;
        public LayerMask ignoreLayers;
        public LayerMask enviromentLayer;
        private Vector3 cameraFollowVelocity = Vector3.zero;

        public static CameraHandler singleton;

        // Чувствительность задаётся в градусах на единицу смещения мыши.
        // В туториале ввод делился на delta (0.02 в FixedUpdate), поэтому значения здесь в 50 раз больше.
        [FormerlySerializedAs("lookSpeed")]
        public float leftAndRightLookSpeed = 5f;
        [FormerlySerializedAs("pivotSpeed")]
        public float upAndDownLookSpeed = 1.5f;

        // В туториале было followSpeed со временем сглаживания delta / followSpeed (больше — быстрее).
        // Поле переименовано, чтобы старое значение из инспектора не переносилось с обратным смыслом.
        [Tooltip("Время сглаживания следования за персонажем, с. Меньше — камера отстаёт меньше. 0 — без задержки.")]
        public float followSmoothTime = 0.05f;
        [Tooltip("То же в воздухе (EP137). Меньше — камера быстрее догоняет падающего персонажа")]
        public float aerialFollowSmoothTime = 0.02f;

        private float targetPosition;
        private float defaultPosition;
        private float leftAndRightAngle;
        private float upAndDownAngle;
        public float minimumLookUpAngle = -35;
        public float maximumLookUpAngle = 35;

        public float cameraSphereRadius = 0.2f;
        public float cameraCollisionOffset = 0.2f;
        public float minimumCollisionOffset = 0.2f;
        public float lockedPivotPosition = 2.25f;
        public float unlockedPivotPosition = 1.65f;

        public Transform currentLockOnTarget;

        List<CharacterManager> aviableTargets = new List<CharacterManager>();
        public Transform nearestLockOnTarget;
        public Transform leftLockOnTarget;
        public Transform rightLockOnTarget;
        public float maximumLockOnDistance = 30;

        private void Awake()
        {
            singleton = this;
            myTransform = transform;
            defaultPosition = cameraTransform.localPosition.z;
            cameraObject = cameraTransform.GetComponent<Camera>();
            ignoreLayers = ~(1 << 8 | 1 << 9 | 1 << 10);
            playerManager = FindFirstObjectByType<PlayerManager>();
            if (playerManager != null)
                targetTransform = playerManager.transform;
            inputHandler = FindFirstObjectByType<InputHandler>();
        }

        public void Start()
        {
            enviromentLayer = LayerMask.NameToLayer("Environment");

            // Без слоя Environment проверка «враг за стеной» в HandleLockOn молча не работает.
            if (enviromentLayer == -1)
                Debug.LogWarning("CameraHandler: слой \"Environment\" не найден — захват цели будет видеть врагов сквозь стены.");
        }

        //FOLLOW THE PLAYER
        public void FollowTarget(float delta)
        {
            // EP137: в воздухе камера догоняет быстрее (в туториале aerialFollowSpeed): падение не обгоняет её
            float smoothTime = playerManager.isInAir ? aerialFollowSmoothTime : followSmoothTime;
            Vector3 targetPosition = Vector3.SmoothDamp(myTransform.position, targetTransform.position, ref cameraFollowVelocity, smoothTime);
            myTransform.position = targetPosition;

            HandleCameraCollisions(delta);
        }

        // Переход между уровнями (LevelTravel): камера сразу за спиной игрока, без догоняющего пролёта
        public void SnapBehind(Transform target)
        {
            myTransform.position = target.position;
            cameraFollowVelocity = Vector3.zero;
            leftAndRightAngle = target.eulerAngles.y;
            upAndDownAngle = 0f;
            myTransform.rotation = Quaternion.Euler(0f, leftAndRightAngle, 0f);
            cameraPivotTransform.localRotation = Quaternion.identity;
        }

        //ROTATE THE CAMERA
        public void HandleCameraRotation()
        {
            // В туториале первое условие написано наоборот (lockOnInput == false && цели нет) — так захват
            // включался бы как раз без цели. Здесь: захват → обычное вращение.
            if (inputHandler.lockOnFlag && currentLockOnTarget != null)
            {
                HandleLockedCameraRotation();
            }
            else
            {
                HandleStandardCameraRotation();
            }
        }

        public void HandleStandardCameraRotation()
        {
            // Дельта мыши — это уже смещение за кадр, поэтому не умножается на deltaTime (в туториале умножается).
            leftAndRightAngle += inputHandler.mouseX * leftAndRightLookSpeed;
            upAndDownAngle -= inputHandler.mouseY * upAndDownLookSpeed;
            upAndDownAngle = Mathf.Clamp(upAndDownAngle, minimumLookUpAngle, maximumLookUpAngle);

            Vector3 rotation = Vector3.zero;
            rotation.y = leftAndRightAngle;
            Quaternion targetRotation = Quaternion.Euler(rotation);
            myTransform.rotation = targetRotation;

            rotation = Vector3.zero;
            rotation.x = upAndDownAngle;

            targetRotation = Quaternion.Euler(rotation);
            cameraPivotTransform.localRotation = targetRotation;
        }

        private void HandleLockedCameraRotation()
        {
            Vector3 dir = currentLockOnTarget.position - transform.position;
            dir.Normalize();
            dir.y = 0;

            Quaternion targetRotation = Quaternion.LookRotation(dir);
            transform.rotation = targetRotation;

            dir = currentLockOnTarget.position - cameraPivotTransform.position;
            dir.Normalize();

            targetRotation = Quaternion.LookRotation(dir);
            Vector3 eulerAngle = targetRotation.eulerAngles;
            // Поворот по Y уже сделан выше на самом CameraHandler, pivot — его дочерний объект,
            // поэтому в localEulerAngles пивота Y обнуляется, иначе поворот по Y применился бы дважды.
            eulerAngle.y = 0;
            cameraPivotTransform.localEulerAngles = eulerAngle;

            // Углы свободной камеры подстраиваются под захват (в туториале не обновляются):
            // иначе после снятия захвата камера рывком возвращалась к направлению, бывшему до него.
            // DeltaAngle переводит угол из 0..360 в -180..180, чтобы наклон вниз не стал 350°.
            leftAndRightAngle = myTransform.eulerAngles.y;
            upAndDownAngle = Mathf.Clamp(Mathf.DeltaAngle(0, eulerAngle.x), minimumLookUpAngle, maximumLookUpAngle);
        }

        //HANDLE COLLISIONS
        private void HandleCameraCollisions(float delta)
        {
            targetPosition = defaultPosition;
            RaycastHit hit;
            Vector3 direction = cameraTransform.position - cameraPivotTransform.position;
            direction.Normalize();

            // Триггеры игнорируются, иначе камера прижималась к персонажу у триггер-зон (огонь, предметы).
            if (Physics.SphereCast(cameraPivotTransform.position, cameraSphereRadius, direction, out hit, Mathf.Abs(targetPosition), ignoreLayers, QueryTriggerInteraction.Ignore))
            {
                float distance = Vector3.Distance(cameraPivotTransform.position, hit.point);
                targetPosition = -(distance - cameraCollisionOffset);
            }

            if (Mathf.Abs(targetPosition) < minimumCollisionOffset)
            {
                targetPosition = -minimumCollisionOffset;
            }

            // К стене камера прижимается сразу (иначе при беге и перекатах она плавно «въезжала» в стену
            // и показывала, что за ней), а отъезжает назад плавно
            float current = cameraTransform.localPosition.z;
            cameraTransformPosition.z = targetPosition > current
                ? targetPosition
                : Mathf.Lerp(current, targetPosition, delta / 0.2f);
            cameraTransform.localPosition = cameraTransformPosition;
        }

        //HANDLE LOCK ON
        public void HandleLockOn()
        {
            float shortestDistance = Mathf.Infinity;
            float shortestDistanceOfLeftTarget = Mathf.Infinity;
            float shortestDistanceOfRightTarget = Mathf.Infinity;

            // Список и цели пересчитываются заново при каждом вызове (в туториале не очищались):
            // при переключении влево/вправо HandleLockOn вызывается повторно, и без очистки в списке
            // копились дубликаты и враги, которые уже ушли из радиуса или из поля зрения.
            aviableTargets.Clear();
            leftLockOnTarget = null;
            rightLockOnTarget = null;

            // Радиус поиска = maximumLockOnDistance (в туториале — число 26): иначе поле в инспекторе
            // не работало бы при значении больше 26.
            Collider[] colliders = Physics.OverlapSphere(targetTransform.position, maximumLockOnDistance);

            for (int i = 0; i < colliders.Length; i++)
            {
                CharacterManager character = colliders[i].GetComponent<CharacterManager>();

                // Без точки захвата (Lock On Transform) персонажа не захватить
                if (character != null && character.lockOnTransform != null)
                {
                    Vector3 lockTargetDirection = character.transform.position - targetTransform.position;
                    float distanceFromTarget = Vector3.Distance(targetTransform.position, character.lockOnTransform.position);
                    float viewableAngle = Vector3.Angle(lockTargetDirection, cameraTransform.forward);
                    RaycastHit hit;

                    // Союзников (фантом — команда игрока) в захват не берём
                    CharacterStatsManager characterStats = character.characterStatsManager;
                    CharacterStatsManager ownStats = playerManager != null ? playerManager.characterStatsManager : null;
                    bool isAlly = characterStats != null && ownStats != null && characterStats.teamIDNumber == ownStats.teamIDNumber;

                    // Мёртвых в захват не берём (нет в оригинале: камера захватывала тело)
                    bool isDead = characterStats != null && characterStats.isDead;

                    if (character.transform.root != targetTransform.transform.root && !isAlly && !isDead
                        && viewableAngle > -50 && viewableAngle < 50 && distanceFromTarget <= maximumLockOnDistance)
                    {
                        Debug.DrawLine(playerManager.lockOnTransform.position, character.lockOnTransform.position);

                        // Враги за стеной не добавляются в список. Если луч ничего не задел, обзор свободен
                        // и враг добавляется (в туториале добавлялся только при попадании луча).
                        // Триггеры игнорируются, иначе зоны огня/предметов перекрывали бы цель.
                        if (Physics.Linecast(playerManager.lockOnTransform.position, character.lockOnTransform.position, out hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                            && hit.transform.gameObject.layer == enviromentLayer)
                        {
                            continue;
                        }

                        aviableTargets.Add(character);
                    }
                }
            }

            for (int k = 0; k < aviableTargets.Count; k++)
            {
                float distanceFromTarget = Vector3.Distance(targetTransform.position, aviableTargets[k].lockOnTransform.position);

                if (distanceFromTarget < shortestDistance)
                {
                    shortestDistance = distanceFromTarget;
                    nearestLockOnTarget = aviableTargets[k].lockOnTransform;
                }

                if (inputHandler.lockOnFlag && currentLockOnTarget != null
                    && aviableTargets[k].lockOnTransform != currentLockOnTarget)
                {
                    // «Лево/право» считается относительно камеры и текущей цели (в туториале — от игрока
                    // и по мировой оси X): мировой X не зависит от того, куда смотрит камера, поэтому при
                    // повороте в другую сторону выбор путался, а знаки left/right были перепутаны.
                    // myTransform камеры вращается только по Y, поэтому его локальный X — горизонталь экрана.
                    Vector3 relativeEnemyPosition = myTransform.InverseTransformPoint(aviableTargets[k].lockOnTransform.position);
                    Vector3 relativeCurrentTargetPosition = myTransform.InverseTransformPoint(currentLockOnTarget.position);
                    var distanceFromLeftTarget = relativeCurrentTargetPosition.x - relativeEnemyPosition.x;
                    var distanceFromRightTarget = relativeEnemyPosition.x - relativeCurrentTargetPosition.x;

                    if (distanceFromLeftTarget > 0 && distanceFromLeftTarget < shortestDistanceOfLeftTarget)
                    {
                        shortestDistanceOfLeftTarget = distanceFromLeftTarget;
                        leftLockOnTarget = aviableTargets[k].lockOnTransform;
                    }

                    if (distanceFromRightTarget > 0 && distanceFromRightTarget < shortestDistanceOfRightTarget)
                    {
                        shortestDistanceOfRightTarget = distanceFromRightTarget;
                        rightLockOnTarget = aviableTargets[k].lockOnTransform;
                    }
                }
            }
        }

        public void ClearLockOnTargets()
        {
            aviableTargets.Clear();
            nearestLockOnTarget = null;
            leftLockOnTarget = null;
            rightLockOnTarget = null;
            currentLockOnTarget = null;
        }

        // Нет в оригинале: захват снимается, если цель умерла или исчезла со сцены
        public bool IsLockOnTargetValid()
        {
            if (currentLockOnTarget == null)
                return false;

            CharacterManager character = currentLockOnTarget.GetComponentInParent<CharacterManager>();
            return character == null || character.characterStatsManager == null || !character.characterStatsManager.isDead;
        }

        // Высота pivot: вызывается каждый кадр из InputHandler.HandleLockOnInput.
        // При захвате цели камера поднимается выше (lockedPivotPosition), чтобы цель была видна из-за плеча.
        public void SetCameraHeight()
        {
            Vector3 velocity = Vector3.zero;
            Vector3 newLockedPivotPosition = new Vector3(0, lockedPivotPosition);
            Vector3 newUnlockedPivotPosition = new Vector3(0, unlockedPivotPosition);

            if (currentLockOnTarget != null)
            {
                cameraPivotTransform.transform.localPosition = Vector3.SmoothDamp(cameraPivotTransform.transform.localPosition, newLockedPivotPosition, ref velocity, Time.deltaTime);
            }
            else
            {
                cameraPivotTransform.transform.localPosition = Vector3.SmoothDamp(cameraPivotTransform.transform.localPosition, newUnlockedPivotPosition, ref velocity, Time.deltaTime);
            }
        }
    }
}
