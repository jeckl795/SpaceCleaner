using System;
using SpaceCleaner.Core.Events;

namespace SpaceCleaner.Core.Weapon
{
    public class WeaponSystem
    {
        private int nextInstanceId;

        public GameCore GameCore { get; private set; }

        public event Action<WeaponEffectInfo> WeaponEffectTriggered;

        public WeaponSystem(GameCore gameCore)
        {
            GameCore = gameCore;
        }

        internal int GetNextInstanceId()
        {
            return nextInstanceId++;
        }

        internal void RaiseEffect(WeaponEffectInfo info)
        {
            WeaponEffectTriggered?.Invoke(info);
        }
    }
}
