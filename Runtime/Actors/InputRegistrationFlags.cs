using System;

namespace JamKit.Actors.Input
{
    [Flags]
    public enum InputRegistrationFlags
    {
        Started = 2,
        Performed = 4,
        Cancelled = 8,
        All = Started | Performed | Cancelled
    }
}
