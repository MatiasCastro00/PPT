namespace RPSZombie.Input
{
    public interface IWorldDragTarget
    {
        void BeginDrag(PointerContext context);
        void Drag(PointerContext context);
        void EndDrag(PointerContext context);
    }
}
