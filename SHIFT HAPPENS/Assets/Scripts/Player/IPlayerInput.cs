using System;
using UnityEngine;

public interface IPlayerInput
{
    Vector2 Move { get; }
    bool IsSneakHeld { get; }
    Vector2 AimScreenPosition { get; }
    Vector2 AimStick { get; }
    bool IsAimActive { get; }
    bool UsingGamepad { get; }
    string InteractPrompt { get; }

    event Action Interacted;
    event Action Reloaded;
}
