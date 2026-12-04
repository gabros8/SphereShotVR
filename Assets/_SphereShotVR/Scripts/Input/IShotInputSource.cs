using System;

namespace SphereShotVR
{
    public interface IShotInputSource
    {
        event Action<ShotCommand> ShotRequested;
    }
}
