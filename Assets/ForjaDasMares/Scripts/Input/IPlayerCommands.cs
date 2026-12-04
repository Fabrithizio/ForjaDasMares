using UnityEngine;

namespace ForjaDasMares
{
    // Input adapters supply intentions. Gameplay never reads keyboard or touch APIs.
    public interface IWorldAimCommands
    {
        Vector3 AimDirection { get; }
    }

    // The point on the ground the player aims at (PC: the mouse; phone: the auto-aimed enemy). Abilities that land
    // somewhere (jumps, thrown things) go there, up to their range (Fabricio, 03/12/2026).
    public interface IWorldAimPoint
    {
        bool PontoAlvo(out Vector3 ponto);
    }

    public interface IPlayerCommands
    {
        Vector2 Move { get; }
        Vector2 PointerPosition { get; }
        bool HasPointer { get; }
        bool TakeAttack();
        bool TakeDodge();
        bool TakeReset();
    }
}
