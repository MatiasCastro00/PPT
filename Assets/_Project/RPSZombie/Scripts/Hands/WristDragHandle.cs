using RPSZombie.Audio;
using RPSZombie.Core;
using RPSZombie.Input;
using UnityEngine;

namespace RPSZombie.Hands
{
    public sealed class WristDragHandle : MonoBehaviour, IWorldDragTarget
    {
        [SerializeField] private Transform wristRoot;
        [SerializeField] private float zSensitivity = 0.25f;
        [SerializeField] private float xSensitivity = 0.18f;
        [SerializeField] private float minXDegrees = -90f;
        [SerializeField] private float maxXDegrees = 90f;
        [SerializeField] private GameAudioBus audioBus;

        private float currentX;
        private float currentZ;
        private float lastAudioTime;

        public void BeginDrag(PointerContext context)
        {
            CacheCurrentRotation();
            PlayRotateCue();
        }

        public void Drag(PointerContext context)
        {
            if (wristRoot == null)
            {
                return;
            }

            currentZ -= context.Delta.x * zSensitivity;
            currentX = Mathf.Clamp(currentX + context.Delta.y * xSensitivity, minXDegrees, maxXDegrees);
            wristRoot.localRotation = Quaternion.Euler(currentX, 0f, currentZ);
            PlayRotateCue();
        }

        public void EndDrag(PointerContext context)
        {
        }

        private void PlayRotateCue()
        {
            if (audioBus == null || Time.unscaledTime - lastAudioTime < 0.18f)
            {
                return;
            }

            lastAudioTime = Time.unscaledTime;
            audioBus.Play(AudioCue.WristRotate);
        }

        private void CacheCurrentRotation()
        {
            if (wristRoot == null)
            {
                currentX = 0f;
                currentZ = 0f;
                return;
            }

            Vector3 euler = wristRoot.localEulerAngles;
            currentX = Mathf.Clamp(NormalizeAngle(euler.x), minXDegrees, maxXDegrees);
            currentZ = NormalizeAngle(euler.z);
            wristRoot.localRotation = Quaternion.Euler(currentX, 0f, currentZ);
        }

        private static float NormalizeAngle(float angle)
        {
            return angle > 180f ? angle - 360f : angle;
        }

#if UNITY_EDITOR
        public void EditorConfigure(Transform wrist, GameAudioBus bus)
        {
            wristRoot = wrist;
            audioBus = bus;
        }
#endif
    }
}
