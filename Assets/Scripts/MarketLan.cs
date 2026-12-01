using UnityEngine;

namespace MarketMVP
{
    // LAN multiplayer was removed from this public build.
    // The property stays so the existing single-player guards compile unchanged.
    public sealed partial class MarketGame
    {
        bool LanRunning=>false;
    }
}
