using System;
using TankGame.Data;

namespace TankGame.Player
{
    /// <summary>Установленные детали танка: основа, башня, пушка.</summary>
    public class PlayerParts
    {
        public TankPartData Hull { get; private set; }
        public TankPartData Turret { get; private set; }
        public TankPartData Barrel { get; private set; }

        public RunStats Stats { get; }
        public event Action Changed;

        public PlayerParts(RunStats stats) => Stats = stats;

        public TankPartData Get(PartType t)
        {
            switch (t)
            {
                case PartType.Hull: return Hull;
                case PartType.Turret: return Turret;
                default: return Barrel;
            }
        }

        public void InstallStarterParts(TankPartData hull, TankPartData turret, TankPartData barrel)
        {
            Hull = hull;
            Turret = turret;
            Barrel = barrel;
            Apply();
        }

        /// <summary>Ставит деталь в слот независимо от силы (выбор игрока).</summary>
        public void ForceEquip(TankPartData part)
        {
            if (part == null) return;
            switch (part.partType)
            {
                case PartType.Hull: Hull = part; break;
                case PartType.Turret: Turret = part; break;
                default: Barrel = part; break;
            }
            Apply();
        }

        /// <summary>Ставит деталь, если она сильнее установленной. Возвращает true, если установлена.</summary>
        public bool TryEquip(TankPartData part)
        {
            if (part == null) return false;
            var current = Get(part.partType);
            if (current != null && PartScoring.Evaluate(part.mods) <= PartScoring.Evaluate(current.mods))
                return false;
            ForceEquip(part);
            return true;
        }

        void Apply()
        {
            Stats.SetParts(Hull != null ? Hull.mods : null,
                           Turret != null ? Turret.mods : null,
                           Barrel != null ? Barrel.mods : null);
            Changed?.Invoke();
        }
    }
}
