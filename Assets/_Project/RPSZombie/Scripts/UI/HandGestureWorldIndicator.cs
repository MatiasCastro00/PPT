using RPSZombie.Core;
using RPSZombie.Gestures;
using RPSZombie.Hands;
using UnityEngine;

namespace RPSZombie.UI
{
    public sealed class HandGestureWorldIndicator : MonoBehaviour
    {
        [SerializeField] private ZombieHand hand;
        [SerializeField] private Transform followAnchor;
        [SerializeField] private Camera facingCamera;
        [SerializeField] private GameObject rockIcon;
        [SerializeField] private GameObject paperIcon;
        [SerializeField] private GameObject scissorsIcon;
        [SerializeField] private GameObject invalidIcon;
        [SerializeField] private Vector3 localOffset = new Vector3(0.68f, 0.34f, 0.18f);

        private readonly GestureDetector detector = new GestureDetector();

        private void OnEnable()
        {
            if (hand != null)
            {
                hand.HandChanged += HandleHandChanged;
            }

            Refresh();
        }

        private void OnDisable()
        {
            if (hand != null)
            {
                hand.HandChanged -= HandleHandChanged;
            }
        }

        private void LateUpdate()
        {
            if (followAnchor != null)
            {
                transform.position = followAnchor.TransformPoint(localOffset);
            }

            if (facingCamera != null)
            {
                Vector3 cameraDirection = transform.position - facingCamera.transform.position;
                if (cameraDirection.sqrMagnitude > 0.0001f)
                {
                    transform.rotation = Quaternion.LookRotation(cameraDirection.normalized, facingCamera.transform.up);
                }
            }
        }

        private void HandleHandChanged(ZombieHand changedHand)
        {
            Refresh();
        }

        private void Refresh()
        {
            if (hand == null)
            {
                return;
            }

            GestureEvaluation evaluation = detector.Evaluate(hand.BuildSnapshot());
            SetIconActive(rockIcon, evaluation.IsValid && evaluation.Gesture == GestureType.Rock);
            SetIconActive(paperIcon, evaluation.IsValid && evaluation.Gesture == GestureType.Paper);
            SetIconActive(scissorsIcon, evaluation.IsValid && evaluation.Gesture == GestureType.Scissors);
            SetIconActive(invalidIcon, !evaluation.IsValid || evaluation.Gesture == GestureType.Invalid);
        }

        private static void SetIconActive(GameObject icon, bool active)
        {
            if (icon != null && icon.activeSelf != active)
            {
                icon.SetActive(active);
            }
        }

#if UNITY_EDITOR
        public void EditorConfigure(
            ZombieHand configuredHand,
            Transform anchor,
            Camera camera,
            GameObject rock,
            GameObject paper,
            GameObject scissors,
            GameObject invalid)
        {
            hand = configuredHand;
            followAnchor = anchor;
            facingCamera = camera;
            rockIcon = rock;
            paperIcon = paper;
            scissorsIcon = scissors;
            invalidIcon = invalid;
        }
#endif
    }
}
