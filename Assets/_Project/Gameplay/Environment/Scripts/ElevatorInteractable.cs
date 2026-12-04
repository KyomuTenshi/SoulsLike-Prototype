using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SG {
    // EP140: лифт. Встал на платформу — она едет на другой конец (вверх или вниз) и везёт стоящих на ней.
    // Поехать снова можно, когда все сошли и снова встали (кнопка «отпущена»).
    public class ElevatorInteractable : Interactable
    {
        [Header("Interactable Collider")]
        [SerializeField] Collider interactableCollider;

        [Header("Destination")]
        [SerializeField] Vector3 destinationHigh;   // HIGHEST POINT ELEVATOR WILL TRAVEL
        [SerializeField] Vector3 destinationLow;    // LOWEST POINT ELEVATOR WILL TRAVEL
        [Tooltip("Сколько секунд длится поездка")]
        [SerializeField] float travelDuration = 3;
        [SerializeField] bool isTravelling = false;
        [SerializeField] bool buttonIsReleased = true;

        // В туториале кнопку нажимает анимация (Animator «Elevator_Button_Press_01»); здесь кнопка просто утапливается
        [Header("Button")]
        [SerializeField] Transform button;
        [SerializeField] float buttonPressDepth = 0.05f;

        // IF DOING MULTIPLAYER, KEEP A LIST OF EVERY CHARACTER ON THE ELEVATOR, NOT JUST THE BUTTON PRESSER
        [SerializeField] List<CharacterManager> charactersOnButton = new List<CharacterManager>();

        Vector3 buttonRestPosition;

        public void Setup(Collider trigger, Vector3 high, Vector3 low, Transform buttonTransform)
        {
            interactableCollider = trigger;
            destinationHigh = high;
            destinationLow = low;
            button = buttonTransform;
        }

        private void Awake()
        {
            if (button != null)
                buttonRestPosition = button.localPosition;
        }

        private void OnTriggerEnter(Collider other)
        {
            CharacterManager character = other.GetComponent<CharacterManager>();

            if (character != null)
            {
                AddCharacterToListOfCharactersStandingOnButton(character);

                if (!isTravelling && buttonIsReleased)
                    ActivateElevator();
            }
        }

        private void OnTriggerExit(Collider other)
        {
            CharacterManager character = other.GetComponent<CharacterManager>();

            if (character != null)
                StartCoroutine(ReleaseButton(character));
        }

        private void ActivateElevator()
        {
            buttonIsReleased = false;

            if (button != null)
                button.localPosition = buttonRestPosition + Vector3.down * buttonPressDepth;

            // В туториале — точное сравнение позиций; здесь — к какому краю платформа ближе
            bool isAtTop = (transform.position - destinationHigh).sqrMagnitude < (transform.position - destinationLow).sqrMagnitude;
            StartCoroutine(MoveElevator(isAtTop ? destinationLow : destinationHigh, travelDuration));
        }

        // В туториале платформа едет Lerp'ом от текущей точки (быстро в начале, медленно в конце) и в конце встаёт на место.
        // Здесь — равномерно за travelDuration; стоящих на платформе двигает тот же сдвиг, что и её саму.
        private IEnumerator MoveElevator(Vector3 finalPosition, float duration)
        {
            isTravelling = true;

            if (duration > 0)
            {
                Vector3 startPosition = transform.position;
                float startTime = Time.time;
                float endTime = startTime + duration;

                while (Time.time < endTime)
                {
                    float t = Mathf.Clamp01((Time.time - startTime) / duration);
                    Vector3 newPosition = Vector3.Lerp(startPosition, finalPosition, Mathf.SmoothStep(0, 1, t));
                    MoveTo(newPosition);
                    yield return null;
                }
            }

            MoveTo(finalPosition);
            isTravelling = false;
        }

        void MoveTo(Vector3 newPosition)
        {
            Vector3 movementVelocity = newPosition - transform.position;
            Vector3 characterMovementVelocity = new Vector3(0, movementVelocity.y, 0);

            // Вверх: сначала персонажи, потом платформа (иначе она въехала бы в них). Вниз — наоборот
            if (movementVelocity.y > 0)
                MoveCharacters(characterMovementVelocity);

            transform.position = newPosition;

            if (movementVelocity.y <= 0)
                MoveCharacters(characterMovementVelocity);
        }

        void MoveCharacters(Vector3 movement)
        {
            for (int i = charactersOnButton.Count - 1; i >= 0; i--)
            {
                CharacterManager character = charactersOnButton[i];

                if (character == null)
                {
                    charactersOnButton.RemoveAt(i);
                    continue;
                }

                CharacterLocomotionManager locomotion = character.GetComponent<CharacterLocomotionManager>();

                if (locomotion != null && locomotion.characterController != null && locomotion.characterController.enabled)
                    locomotion.characterController.Move(movement);
                else
                    character.transform.position += movement;
            }
        }

        private IEnumerator ReleaseButton(CharacterManager character)
        {
            // Пока едем, персонаж остаётся в списке: от тряски он мог на миг выйти из триггера
            while (isTravelling)
                yield return null;

            yield return new WaitForSeconds(0.25f);

            if (interactableCollider != null && character != null && interactableCollider.bounds.Contains(character.transform.position + Vector3.up * 0.1f))
                yield break;

            RemoveCharacterFromListOfCharactersStandingOnButton(character);

            if (charactersOnButton.Count == 0)
            {
                buttonIsReleased = true;

                if (button != null)
                    button.localPosition = buttonRestPosition;
            }
        }

        private void AddCharacterToListOfCharactersStandingOnButton(CharacterManager character)
        {
            if (charactersOnButton.Contains(character))
                return;

            charactersOnButton.Add(character);
        }

        private void RemoveCharacterFromListOfCharactersStandingOnButton(CharacterManager character)
        {
            charactersOnButton.Remove(character);

            // CHECK LIST FOR NULL ITEMS AND REMOVE THEM
            charactersOnButton.RemoveAll(c => c == null);
        }
    }
}
