using System;
using SpaceCleaner.Core.Events;

namespace SpaceCleaner.Core.Player
{
    public class PlayerSystem
    {
        public GameCore GameCore { get; private set; }
        public PlayerData PlayerData { get; private set; }
        public PlayerInstance PlayerInstance { get; private set; }
        public bool IsMoving => PlayerInstance.IsMoving;

        public event Action<PlayerAttackEventArgs> WeaponAttacked;

        public PlayerSystem(GameCore gameCore)
            : this(gameCore, new PlayerData())
        {
        }

        public PlayerSystem(GameCore gameCore, PlayerData playerData)
        {
            GameCore = gameCore;
            PlayerData = playerData;

            Position2D gravityPosition = GameCore.LevelSystem.LevelData.GravityFieldPosition;
            PlayerInstance = new PlayerInstance(
                GameCore,
                PlayerData,
                new Position2D(gravityPosition.X, gravityPosition.Y - PlayerData.StartOffset),
                GameCore.LevelSystem.LevelData.WeaponDatas);
        }

        internal void Loop(float deltaTime)
        {
            PlayerInstance.Loop(deltaTime);
        }

        internal void NotifyWeaponAttacked(
            int targetMeteorId,
            Position2D playerPosition,
            Position2D meteorPosition,
            string weaponId)
        {
            WeaponAttacked?.Invoke(new PlayerAttackEventArgs(
                targetMeteorId,
                playerPosition,
                meteorPosition,
                weaponId));
        }
    }
}
