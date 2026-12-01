using System;
using UnityEngine;

namespace MossyCavern
{
    public enum CavernAbility
    {
        None = 0,
        Projectile = 1,
        DoubleJump = 2,
        Dash = 3,
        WallJump = 4
    }

    public class CavernAbilitySystem : MonoBehaviour
    {
        [Header("Starting Abilities")]
        public bool startWithAllAbilities = true;

        public bool HasProjectile { get; private set; }
        public bool HasDoubleJump { get; private set; }
        public bool HasDash { get; private set; }
        public bool HasWallJump { get; private set; }

        public event Action<CavernAbility> AbilityUnlocked;
        public event Action AbilitiesChanged;

        private void Awake()
        {
            var world = FindAnyObjectByType<CavernWorldManager>();
            if (world != null && world.useAdditiveScenes)
                startWithAllAbilities = false;
            ResetAbilities();
        }

        public bool Has(CavernAbility ability) => ability switch
        {
            CavernAbility.None => true,
            CavernAbility.Projectile => HasProjectile,
            CavernAbility.DoubleJump => HasDoubleJump,
            CavernAbility.Dash => HasDash,
            CavernAbility.WallJump => HasWallJump,
            _ => false
        };

        public bool Unlock(CavernAbility ability)
        {
            if (ability == CavernAbility.None || Has(ability)) return false;
            SetAbility(ability, true);
            AbilityUnlocked?.Invoke(ability);
            AbilitiesChanged?.Invoke();
            return true;
        }

        public void ResetAbilities()
        {
            HasProjectile = startWithAllAbilities;
            HasDoubleJump = startWithAllAbilities;
            HasDash = startWithAllAbilities;
            HasWallJump = startWithAllAbilities;
            AbilitiesChanged?.Invoke();
        }

        private void SetAbility(CavernAbility ability, bool value)
        {
            switch (ability)
            {
                case CavernAbility.Projectile: HasProjectile = value; break;
                case CavernAbility.DoubleJump: HasDoubleJump = value; break;
                case CavernAbility.Dash: HasDash = value; break;
                case CavernAbility.WallJump: HasWallJump = value; break;
            }
        }

        public static string GetDisplayName(CavernAbility ability) => ability switch
        {
            CavernAbility.Projectile => "ORBE ARCANO",
            CavernAbility.DoubleJump => "SALTO DOBLE",
            CavernAbility.Dash => "DASH SOMBRIO",
            CavernAbility.WallJump => "GARRA DE MANTIS",
            _ => ""
        };

        public static string GetControlHint(CavernAbility ability) => ability switch
        {
            CavernAbility.Projectile => "RMB / Q para apuntar  +  LMB / F para lanzar",
            CavernAbility.DoubleJump => "ESPACIO / W / A en el aire para segundo salto",
            CavernAbility.Dash => "SHIFT / K / B para impulso veloz con invulnerabilidad",
            CavernAbility.WallJump => "Desliza sobre un muro y pulsa ESPACIO / A para saltar",
            _ => ""
        };
    }
}
