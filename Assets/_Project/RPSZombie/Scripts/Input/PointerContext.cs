using UnityEngine;

namespace RPSZombie.Input
{
    public readonly struct PointerContext
    {
        public PointerContext(Camera camera, Ray ray, RaycastHit hit, Vector2 screenPosition, Vector2 delta)
        {
            Camera = camera;
            Ray = ray;
            Hit = hit;
            ScreenPosition = screenPosition;
            Delta = delta;
        }

        public Camera Camera { get; }
        public Ray Ray { get; }
        public RaycastHit Hit { get; }
        public Vector2 ScreenPosition { get; }
        public Vector2 Delta { get; }
    }
}
