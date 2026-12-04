using UnityEngine;

namespace SG {
    // EP136–137: общее движение персонажа на CharacterController (в туториале — вместо Rigidbody).
    // Здесь гравитация, проверка земли, начало падения и приземление; горизонтальное движение задают наследники
    // (игрок — ввод, ИИ — root motion и параметры аниматора).
    public class CharacterLocomotionManager : MonoBehaviour
    {
        protected CharacterManager character;
        public CharacterController characterController;

        public Vector3 moveDirection;
        [Tooltip("Слои, на которых можно стоять. Персонажи и хитбоксы не входят: иначе сфера проверки находила бы самого персонажа")]
        public LayerMask groundLayer = ~((1 << 2) | (1 << 8) | (1 << 9) | (1 << 10) | (1 << 11) | (1 << 14));

        [Header("Gravity Settings")]
        public float inAirTimer;
        [SerializeField] protected Vector3 yVelocity;
        [SerializeField] protected float groundedYVelocity = -20; // THE FORCE APPLIED TO YOU WHILST GROUNDED
        [SerializeField] protected float fallStartYVelocity = -7; // THE FORCE APPLIED TO YOU WHEN YOU BEGIN TO FALL (INCREASES OVER TIME)
        [SerializeField] protected float gravityForce = -25;
        [SerializeField] protected float groundCheckSphereRadius = 0.3f;
        [Tooltip("Ниже края на столько метров персонаж просто шагает вниз (ступенька); дальше — начинает падать")]
        [SerializeField] protected float minimumDistanceNeededToBeginFall = 1f;
        protected bool fallingVelocitySet = false;

        // Горизонтальная скорость в воздухе: инерция шага с уступа
        protected Vector3 airVelocity;

        // Нет в туториале: в начале удара персонаж разворачивается к цели и подшагивает к ней
        // (клипы UAL бьют почти на месте, и враг успевал отойти из-под удара)
        [Header("Attack Lunge")]
        [Tooltip("Максимальный подшаг к цели в начале удара, м")]
        public float attackLungeDistance = 1.8f;
        [Tooltip("Ближе этого к центру цели подшаг не подводит, м")]
        public float attackStopDistance = 1.1f;
        [Tooltip("Подшаг, если цели нет, м")]
        public float attackNoTargetStep = 0.35f;
        [Tooltip("За сколько секунд выполняется подшаг")]
        public float attackLungeDuration = 0.18f;
        [Tooltip("Скорость разворота к цели, градусов в секунду")]
        public float attackTurnSpeed = 1440;

        Vector3 lungeVelocity;
        float lungeTimer;
        Vector3 lungeFacing;

        protected virtual void Awake()
        {
            character = GetComponent<CharacterManager>();
            EnsureCharacterController();
        }

        protected virtual void Start()
        {
            IgnoreOwnColliders();
        }

        // Нет в туториале: там CharacterController добавляется в префабы вручную, а Rigidbody и капсула удаляются.
        // Здесь контроллер создаётся по размерам капсулы персонажа, капсула выключается, а Rigidbody становится
        // kinematic — он нужен, чтобы оружие (триггер) засчитывало касание хитбоксов (тоже триггеров).
        void EnsureCharacterController()
        {
            if (characterController == null)
                characterController = GetComponent<CharacterController>();

            CapsuleCollider capsule = GetComponent<CapsuleCollider>();

            if (characterController == null)
            {
                characterController = gameObject.AddComponent<CharacterController>();

                if (capsule != null)
                {
                    characterController.center = capsule.center;
                    characterController.radius = capsule.radius;
                    characterController.height = capsule.height;
                }

                characterController.slopeLimit = 45;
                characterController.stepOffset = 0.3f;
                characterController.skinWidth = 0.02f;
                characterController.minMoveDistance = 0;
            }

            if (capsule != null)
                capsule.enabled = false;

            Rigidbody body = GetComponent<Rigidbody>();
            if (body != null)
            {
                body.isKinematic = true;
                body.interpolation = RigidbodyInterpolation.None;
                body.useGravity = false;
            }
        }

        // Контроллер не должен упираться в коллайдеры самого персонажа (блокер, модели оружия)
        public void IgnoreOwnColliders()
        {
            if (characterController == null)
                return;

            foreach (Collider ownCollider in GetComponentsInChildren<Collider>(true))
            {
                if (ownCollider != characterController && !ownCollider.isTrigger)
                    Physics.IgnoreCollision(characterController, ownCollider, true);
            }
        }

        public void IgnoreCollisionsWith(GameObject model)
        {
            if (characterController == null || model == null)
                return;

            foreach (Collider modelCollider in model.GetComponentsInChildren<Collider>(true))
                Physics.IgnoreCollision(characterController, modelCollider, true);
        }

        // Цель удара: у игрока — захваченная или ближайшая перед ним, у ИИ — текущая цель
        protected virtual CharacterManager FindAttackTarget()
        {
            return null;
        }

        public void StartAttackLunge()
        {
            CharacterManager target = FindAttackTarget();
            Vector3 direction = transform.forward;
            float distance = attackNoTargetStep;

            if (target != null)
            {
                Vector3 toTarget = target.transform.position - transform.position;
                toTarget.y = 0;
                float distanceToTarget = toTarget.magnitude;

                if (distanceToTarget > 0.01f)
                    direction = toTarget / distanceToTarget;

                distance = Mathf.Clamp(distanceToTarget - attackStopDistance, 0, attackLungeDistance);
            }

            direction.y = 0;
            lungeFacing = direction.sqrMagnitude > 0.001f ? direction.normalized : transform.forward;
            lungeTimer = Mathf.Max(attackLungeDuration, 0.01f);
            lungeVelocity = lungeFacing * (distance / lungeTimer);
        }

        void HandleAttackLunge()
        {
            if (lungeTimer <= 0 || characterController == null || !characterController.enabled)
                return;

            float delta = Mathf.Min(Time.deltaTime, lungeTimer);
            lungeTimer -= delta;

            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(lungeFacing), attackTurnSpeed * delta);

            // Удар прервали (урон) — подшаг тоже. Флаг берётся из аниматора:
            // поле isInteracting у персонажа обновится только в следующем кадре
            Animator animator = character.characterAnimatorManager != null ? character.characterAnimatorManager.anim : null;
            if (animator != null && !animator.GetBool(AnimatorParams.IsInteracting))
            {
                lungeTimer = 0;
                return;
            }

            characterController.Move(lungeVelocity * delta);
        }

        protected virtual void Update()
        {
            HandleGroundCheck();
            HandleAttackLunge();
        }

        public virtual void HandleGroundCheck()
        {
            if (characterController == null || !characterController.enabled)
                return;

            float delta = Time.deltaTime;

            character.isGrounded = Physics.CheckSphere(transform.position, groundCheckSphereRadius, groundLayer, QueryTriggerInteraction.Ignore)
                || characterController.isGrounded;

            if (character.isGrounded && yVelocity.y <= 0)
            {
                // Приземлились после падения
                if (character.isInAir)
                {
                    OnLanded();
                    character.isInAir = false;
                }

                inAirTimer = 0;
                fallingVelocitySet = false;
                yVelocity.y = groundedYVelocity;
                airVelocity = Vector3.zero;
            }
            else
            {
                if (!fallingVelocitySet)
                {
                    fallingVelocitySet = true;
                    yVelocity.y = fallStartYVelocity;
                }

                // Время в воздухе — только пока падаем
                if (yVelocity.y < 0)
                    inAirTimer = inAirTimer + delta;

                yVelocity.y += gravityForce * delta;

                // Шаг со ступеньки — ещё не падение: под ногами земля в пределах minimumDistanceNeededToBeginFall
                if (!character.isInAir && !IsGroundBelow())
                {
                    character.isInAir = true;
                    OnBeginFalling();
                }
            }

            characterController.Move((yVelocity + airVelocity) * delta);
        }

        protected bool IsGroundBelow()
        {
            Vector3 origin = transform.position + Vector3.up * 0.5f;
            return Physics.Raycast(origin, Vector3.down, 0.5f + minimumDistanceNeededToBeginFall, groundLayer, QueryTriggerInteraction.Ignore);
        }

        protected virtual void OnBeginFalling()
        {

        }

        protected virtual void OnLanded()
        {

        }
    }
}
