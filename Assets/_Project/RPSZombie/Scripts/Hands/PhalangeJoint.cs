using System;
using UnityEngine;

namespace RPSZombie.Hands
{
    public sealed class PhalangeJoint : MonoBehaviour
    {
        [SerializeField] private Vector3 localCurlAxis = Vector3.right;
        [SerializeField] private float maxCurlDegrees = 82f;
        [SerializeField, Range(0f, 1f)] private float curl01;

        public event Action<PhalangeJoint> CurlChanged;

        public float Curl01 => curl01;
        public float MaxCurlDegrees => maxCurlDegrees;
        public Vector3 LocalCurlAxis => localCurlAxis.sqrMagnitude > 0f ? localCurlAxis.normalized : Vector3.right;

        private void OnValidate()
        {
            ApplyRotation();
        }

        public void SetCurl(float value)
        {
            float clamped = Mathf.Clamp01(value);
            if (Mathf.Approximately(curl01, clamped))
            {
                return;
            }

            curl01 = clamped;
            ApplyRotation();
            CurlChanged?.Invoke(this);
        }

        public Quaternion GetLocalRotationForCurl(float value)
        {
            return Quaternion.AngleAxis(Mathf.Clamp01(value) * maxCurlDegrees, LocalCurlAxis);
        }

        private void ApplyRotation()
        {
            transform.localRotation = GetLocalRotationForCurl(curl01);
        }
    }
}
