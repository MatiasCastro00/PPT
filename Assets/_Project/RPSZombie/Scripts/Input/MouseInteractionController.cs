using RPSZombie.Core;
using RPSZombie.Hands;
using RPSZombie.Items;
using UnityEngine;

namespace RPSZombie.Input
{
    public sealed class MouseInteractionController : MonoBehaviour
    {
        [SerializeField] private Camera interactionCamera;
        [SerializeField] private LayerMask interactionMask = ~0;
        [SerializeField] private float rayDistance = 30f;

        private IWorldDragTarget activeDragTarget;
        private Vector2 previousPosition;
        private RaycastHit lastHit;
        private readonly RaycastHit[] hits = new RaycastHit[32];

        private void Update()
        {
            if (interactionCamera == null)
            {
                return;
            }

            Vector2 currentPosition = UnityEngine.Input.mousePosition;
            Vector2 delta = currentPosition - previousPosition;
            Ray ray = interactionCamera.ScreenPointToRay(currentPosition);

            int hitCount = Physics.RaycastNonAlloc(
                ray,
                hits,
                rayDistance,
                interactionMask,
                QueryTriggerInteraction.Collide);

            SortHitsByDistance(hitCount);

            if (hitCount > 0)
            {
                lastHit = hits[0];
            }

            PointerContext context = new PointerContext(interactionCamera, ray, lastHit, currentPosition, delta);

            if (UnityEngine.Input.GetMouseButtonDown(0))
            {
                previousPosition = currentPosition;
                TryBeginInteraction(context, hitCount);
            }
            else if (UnityEngine.Input.GetMouseButton(0))
            {
                activeDragTarget?.Drag(context);
            }
            else if (UnityEngine.Input.GetMouseButtonUp(0))
            {
                activeDragTarget?.EndDrag(context);
                activeDragTarget = null;
            }

            previousPosition = currentPosition;
        }

        private void TryBeginInteraction(PointerContext context, int hitCount)
        {
            if (hitCount <= 0)
            {
                return;
            }

            for (int i = 0; i < hitCount; i++)
            {
                IWorldDragTarget dragTarget = GetInterfaceInParents<IWorldDragTarget>(hits[i].collider.transform);
                if (dragTarget == null)
                {
                    continue;
                }

                activeDragTarget = dragTarget;
                PointerContext dragContext = new PointerContext(
                    context.Camera,
                    context.Ray,
                    hits[i],
                    context.ScreenPosition,
                    context.Delta);
                activeDragTarget.BeginDrag(dragContext);
                return;
            }

            if (TryClickHit(context, hitCount, preferSolidColliders: true))
            {
                return;
            }

            TryClickHit(context, hitCount, preferSolidColliders: false);
        }

        private bool TryClickHit(PointerContext context, int hitCount, bool preferSolidColliders)
        {
            for (int i = 0; i < hitCount; i++)
            {
                if (preferSolidColliders && hits[i].collider.isTrigger)
                {
                    continue;
                }

                if (!preferSolidColliders && !hits[i].collider.isTrigger)
                {
                    continue;
                }

                IWorldClickTarget clickTarget = GetInterfaceInParents<IWorldClickTarget>(hits[i].collider.transform);
                if (clickTarget == null)
                {
                    continue;
                }

                PointerContext clickContext = new PointerContext(
                    context.Camera,
                    context.Ray,
                    hits[i],
                    context.ScreenPosition,
                    context.Delta);
                ResolveClickTarget(clickTarget, clickContext).OnWorldClicked(clickContext);
                return true;
            }

            return false;
        }

        private static IWorldClickTarget ResolveClickTarget(IWorldClickTarget clickTarget, PointerContext context)
        {
            if (clickTarget is BodyPartSlot slot &&
                slot.BodyPartType == BodyPartType.Finger &&
                slot.Hand != null &&
                context.Camera != null)
            {
                BodyPartSlot closestSlot = FindClosestFingerSlot(slot.Hand, context.Camera, context.ScreenPosition);
                if (closestSlot != null)
                {
                    return closestSlot;
                }
            }

            return clickTarget;
        }

        private static BodyPartSlot FindClosestFingerSlot(ZombieHand hand, Camera camera, Vector2 screenPosition)
        {
            BodyPartSlot closestSlot = null;
            float closestDistance = float.PositiveInfinity;

            foreach (ZombieFinger finger in hand.Fingers)
            {
                if (finger == null || finger.IsMissing)
                {
                    continue;
                }

                BodyPartSlot slot = finger.GetComponent<BodyPartSlot>();
                if (slot == null || !slot.isActiveAndEnabled)
                {
                    continue;
                }

                float distance = GetClosestScreenDistance(finger, camera, screenPosition);
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closestSlot = slot;
                }
            }

            return closestSlot;
        }

        private static float GetClosestScreenDistance(ZombieFinger finger, Camera camera, Vector2 screenPosition)
        {
            Renderer[] renderers = finger.GetComponentsInChildren<Renderer>(false);
            if (renderers.Length == 0)
            {
                Vector3 rootScreen = camera.WorldToScreenPoint(finger.transform.position);
                return rootScreen.z < 0f ? float.PositiveInfinity : Vector2.Distance(screenPosition, rootScreen);
            }

            float closest = float.PositiveInfinity;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null || !renderers[i].enabled)
                {
                    continue;
                }

                Bounds bounds = renderers[i].bounds;
                Vector3[] samplePoints =
                {
                    bounds.center,
                    new Vector3(bounds.min.x, bounds.center.y, bounds.center.z),
                    new Vector3(bounds.max.x, bounds.center.y, bounds.center.z),
                    new Vector3(bounds.center.x, bounds.min.y, bounds.center.z),
                    new Vector3(bounds.center.x, bounds.max.y, bounds.center.z),
                    new Vector3(bounds.center.x, bounds.center.y, bounds.min.z),
                    new Vector3(bounds.center.x, bounds.center.y, bounds.max.z)
                };

                for (int j = 0; j < samplePoints.Length; j++)
                {
                    Vector3 projected = camera.WorldToScreenPoint(samplePoints[j]);
                    if (projected.z < 0f)
                    {
                        continue;
                    }

                    float distance = Vector2.Distance(screenPosition, projected);
                    if (distance < closest)
                    {
                        closest = distance;
                    }
                }
            }

            return closest;
        }

        private void SortHitsByDistance(int hitCount)
        {
            for (int i = 1; i < hitCount; i++)
            {
                RaycastHit key = hits[i];
                int j = i - 1;
                while (j >= 0 && hits[j].distance > key.distance)
                {
                    hits[j + 1] = hits[j];
                    j--;
                }

                hits[j + 1] = key;
            }
        }

        private static T GetInterfaceInParents<T>(Transform start) where T : class
        {
            Transform current = start;
            while (current != null)
            {
                MonoBehaviour[] behaviours = current.GetComponents<MonoBehaviour>();
                for (int i = 0; i < behaviours.Length; i++)
                {
                    if (behaviours[i] == null || !behaviours[i].isActiveAndEnabled)
                    {
                        continue;
                    }

                    if (behaviours[i] is IWorldDragTarget && IsEnemyHandBehaviour(behaviours[i]))
                    {
                        continue;
                    }

                    if (behaviours[i] is T target)
                    {
                        return target;
                    }
                }

                current = current.parent;
            }

            return null;
        }

        private static bool IsEnemyHandBehaviour(MonoBehaviour behaviour)
        {
            ZombieHand hand = behaviour.GetComponentInParent<ZombieHand>();
            return hand != null && hand.Side == CombatantSide.Enemy;
        }

#if UNITY_EDITOR
        public void EditorConfigure(Camera camera)
        {
            interactionCamera = camera;
        }
#endif
    }
}
