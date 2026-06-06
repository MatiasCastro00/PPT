using RPSZombie.Audio;
using RPSZombie.Core;
using RPSZombie.Input;
using System;
using UnityEngine;

namespace RPSZombie.Hands
{
    public sealed class PhalangeDragHandle : MonoBehaviour, IWorldDragTarget
    {
        [SerializeField] private ZombieFinger finger;
        [SerializeField] private PhalangeJoint targetJoint;
        [SerializeField] private float screenPreviewLength = 0.25f;
        [SerializeField, Range(12, 80)] private int aimSampleCount = 48;
        [SerializeField] private GameAudioBus audioBus;

        private PhalangeJoint[] influencedJoints = Array.Empty<PhalangeJoint>();
        private float[] startingCurls = Array.Empty<float>();
        private float lastAudioTime;

        public void BeginDrag(PointerContext context)
        {
            CacheInfluencedJointChain();
            PlayBendCue();
        }

        public void Drag(PointerContext context)
        {
            if (finger == null || finger.IsMissing || targetJoint == null)
            {
                return;
            }

            float curlDelta = CalculateMouseAimCurlDelta(context);
            for (int i = 0; i < influencedJoints.Length; i++)
            {
                if (influencedJoints[i] != null)
                {
                    influencedJoints[i].SetCurl(startingCurls[i] + curlDelta);
                }
            }

            PlayBendCue();
        }

        public void EndDrag(PointerContext context)
        {
        }

        private void CacheInfluencedJointChain()
        {
            if (finger == null || targetJoint == null)
            {
                influencedJoints = Array.Empty<PhalangeJoint>();
                startingCurls = Array.Empty<float>();
                return;
            }

            PhalangeJoint[] parentJoints = targetJoint.GetComponentsInParent<PhalangeJoint>();
            int count = 0;
            for (int i = 0; i < parentJoints.Length; i++)
            {
                if (parentJoints[i] != null && parentJoints[i].transform.IsChildOf(finger.transform))
                {
                    count++;
                }
            }

            influencedJoints = new PhalangeJoint[count];
            startingCurls = new float[count];

            int writeIndex = 0;
            for (int i = 0; i < parentJoints.Length; i++)
            {
                PhalangeJoint joint = parentJoints[i];
                if (joint == null || !joint.transform.IsChildOf(finger.transform))
                {
                    continue;
                }

                influencedJoints[writeIndex] = joint;
                startingCurls[writeIndex] = joint.Curl01;
                writeIndex++;
            }
        }

        private float CalculateMouseAimCurlDelta(PointerContext context)
        {
            if (context.Camera == null || targetJoint == null || influencedJoints.Length == 0)
            {
                return 0f;
            }

            Quaternion[] originalRotations = new Quaternion[influencedJoints.Length];
            for (int i = 0; i < influencedJoints.Length; i++)
            {
                originalRotations[i] = influencedJoints[i].transform.localRotation;
            }

            float bestDelta = 0f;
            float bestScore = float.NegativeInfinity;
            int samples = Mathf.Max(2, aimSampleCount);

            for (int i = 0; i <= samples; i++)
            {
                float candidateDelta = Mathf.Lerp(-1f, 1f, i / (float)samples);
                ApplyPreviewCurlDelta(candidateDelta);

                Vector2 pivotScreen = context.Camera.WorldToScreenPoint(targetJoint.transform.position);
                Vector3 tipWorld = targetJoint.transform.position + targetJoint.transform.forward * screenPreviewLength;
                Vector2 tipScreen = context.Camera.WorldToScreenPoint(tipWorld);

                Vector2 pointerDirection = context.ScreenPosition - pivotScreen;
                Vector2 phalangeDirection = tipScreen - pivotScreen;
                if (pointerDirection.sqrMagnitude < 4f || phalangeDirection.sqrMagnitude < 0.0001f)
                {
                    continue;
                }

                float score = Vector2.Dot(pointerDirection.normalized, phalangeDirection.normalized);
                if (score > bestScore)
                {
                    bestScore = score;
                    bestDelta = candidateDelta;
                }
            }

            for (int i = 0; i < influencedJoints.Length; i++)
            {
                influencedJoints[i].transform.localRotation = originalRotations[i];
            }

            return bestDelta;
        }

        private void ApplyPreviewCurlDelta(float curlDelta)
        {
            for (int i = 0; i < influencedJoints.Length; i++)
            {
                if (influencedJoints[i] == null)
                {
                    continue;
                }

                float previewCurl = startingCurls[i] + curlDelta;
                influencedJoints[i].transform.localRotation = influencedJoints[i].GetLocalRotationForCurl(previewCurl);
            }
        }

        private void PlayBendCue()
        {
            if (audioBus == null || Time.unscaledTime - lastAudioTime < 0.12f)
            {
                return;
            }

            lastAudioTime = Time.unscaledTime;
            audioBus.Play(AudioCue.FingerBend);
        }

#if UNITY_EDITOR
        public void EditorConfigure(ZombieFinger configuredFinger, PhalangeJoint configuredJoint, GameAudioBus bus)
        {
            finger = configuredFinger;
            targetJoint = configuredJoint;
            audioBus = bus;
        }

        public void EditorConfigure(ZombieFinger configuredFinger, GameAudioBus bus)
        {
            EditorConfigure(configuredFinger, GetComponent<PhalangeJoint>(), bus);
        }
#endif
    }
}
