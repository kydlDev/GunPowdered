// GunPowderedApi.Weapons.cs - True when the item is an Iron Musket

using System;
using GunPowdered.Core;
using GunPowdered.Features.Musket.Infrastructure;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered;

// The game-side part of the public API (D-097): members that take or give game objects. The pure part (capacity, stats)
// is in src/Core/GunPowderedApi.cs.
public static partial class GunPowderedApi
{
    public static partial class Musket
    {
        private static bool _hooked;

        /// <summary>True when the item is an Iron Musket.</summary>
        public static bool IsMusket(ItemDrop.ItemData item)
        {
            bool isMusketResult = MusketGun.IsMusket(item);
            if (RuleLog.Due("Musket.IsMusket:1", RuleLog.StatusSeconds))
            {
                ModLog.Every("Musket.IsMusket:1", RuleLog.StatusSeconds,
                    $"Musket.IsMusket: returns {RuleLog.Shown(isMusketResult)}");
            }

            return isMusketResult;
        }

        /// <summary>How many cartridges this musket holds (0 .. <see cref="Capacity" />), or -1 when the item is not a
        /// musket.</summary>
        public static int GetLoaded(ItemDrop.ItemData musket)
        {
            int getLoadedResult = MusketGun.IsMusket(musket) ? MusketGun.Loaded(musket) : -1;
            if (RuleLog.Due("Musket.GetLoaded:3", RuleLog.StatusSeconds))
            {
                ModLog.Every("Musket.GetLoaded:3", RuleLog.StatusSeconds,
                    $"Musket.GetLoaded: returns {RuleLog.Shown(getLoadedResult)}");
            }

            return getLoadedResult;
        }

        /// <summary>
        ///     Sets how many cartridges this musket holds; values outside 0 .. <see cref="Capacity" /> are brought
        ///     inside. No cartridge is taken from or given to anyone. The load is stored on the item (custom data), so
        ///     it is saved with it. Returns the load stored, or -1 when the item is not a musket.
        /// </summary>
        public static int SetLoaded(ItemDrop.ItemData musket, int loaded)
        {
            int setLoadedResult = MusketGun.IsMusket(musket) ? MusketGun.SetLoaded(musket, loaded) : -1;
            if (RuleLog.Due("Musket.SetLoaded:5", RuleLog.StatusSeconds))
            {
                ModLog.Every("Musket.SetLoaded:5", RuleLog.StatusSeconds,
                    $"Musket.SetLoaded: returns {RuleLog.Shown(setLoadedResult)}");
            }

            return setLoadedResult;
        }

        /// <summary>The musket the player holds in hand, or null.</summary>
        public static ItemDrop.ItemData HeldBy(Player player)
        {
            ItemDrop.ItemData heldByResult = MusketGun.Held(player);
            if (RuleLog.Due("Musket.HeldBy:7", RuleLog.StatusSeconds))
            {
                ModLog.Every("Musket.HeldBy:7", RuleLog.StatusSeconds,
                    $"Musket.HeldBy: returns {RuleLog.Shown(heldByResult)}");
            }

            return heldByResult;
        }

        private static event Action<MusketShot> _shotFired;

        /// <summary>
        ///     Raised after every musket shot, on the client of the player who fired (other clients see the bullet, not
        ///     the event). A listener that throws is logged and does not stop the shot or other listeners.
        /// </summary>
        public static event Action<MusketShot> ShotFired
        {
            add
            {
                Hook();
                _shotFired += value;
            }
            remove => _shotFired -= value;
        }

        private static void Hook()
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"Musket.Hook - tick {System.Environment.TickCount}");
            }

            if (_hooked)
            {
                if (RuleLog.Due("Musket.Hook:9", RuleLog.StatusSeconds))
                {
                    ModLog.Every("Musket.Hook:9", RuleLog.StatusSeconds,
                        $"Musket.Hook: returns because _hooked - _hooked={RuleLog.Shown(_hooked)}");
                }

                return;
            }

            _hooked = true;
            MusketGun.Fired += Pass;
        }

        private static void Pass(Player shooter, ItemDrop.ItemData musket, Vector3 muzzle, Vector3 direction, int left,
            GameObject bullet)
        {
            Action<MusketShot> listeners = _shotFired;
            if (listeners == null)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose($"Musket.Pass: returns because listeners == null (line 55) - " +
                        $"shooter={RuleLog.Shown(shooter)}, musket={RuleLog.Shown(musket)}, " +
                        $"muzzle={RuleLog.Shown(muzzle)}, direction={RuleLog.Shown(direction)}, " +
                        $"left={RuleLog.Shown(left)}, bullet={RuleLog.Shown(bullet)}");
                }

                return;
            }

            var shot = new MusketShot(shooter, musket, muzzle, direction, left, bullet);
            foreach (Delegate d in listeners.GetInvocationList())
            {
                try
                {
                    ((Action<MusketShot>)d)(shot);
                }
                catch (Exception e)
                {
                    // foreign code: another mod's listener ran here - its exception types are not ours to know, so the
                    // catch-all is the only catch
                    ModLog.Warn("GunPowderedApi.Musket.ShotFired: a listener failed (" + d.Method.DeclaringType + "." +
                                d.Method.Name + "): " + e.GetType().FullName + ": " + e.Message + "\n" + e.StackTrace);
                }
            }
        }
    }

    /// <summary>One musket shot, as <see cref="Musket.ShotFired" /> reports it.</summary>
    public sealed class MusketShot
    {
        internal MusketShot(Player shooter, ItemDrop.ItemData musket, Vector3 muzzle, Vector3 direction,
            int cartridgesLeft, GameObject bullet)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"MusketShot.MusketShot(shooter={RuleLog.Shown(shooter)}, musket={RuleLog.Shown(musket)}, " +
                        $"muzzle={RuleLog.Shown(muzzle)}, direction={RuleLog.Shown(direction)}, " +
                        $"cartridgesLeft={RuleLog.Shown(cartridgesLeft)}, bullet={RuleLog.Shown(bullet)})");
            }

            Shooter = shooter;
            Weapon = musket;
            Muzzle = muzzle;
            Direction = direction;
            CartridgesLeft = cartridgesLeft;
            Bullet = bullet;
        }

        /// <summary>The player who fired.</summary>
        public Player Shooter { get; }

        /// <summary>The musket item that fired (its load is already one less).</summary>
        public ItemDrop.ItemData Weapon { get; }

        /// <summary>Where the bullet left the muzzle (world).</summary>
        public Vector3 Muzzle { get; }

        /// <summary>The direction the bullet flies (normalised, spread included).</summary>
        public Vector3 Direction { get; }

        /// <summary>Cartridges still loaded after this shot.</summary>
        public int CartridgesLeft { get; }

        /// <summary>The flying bullet (a projectile; it is gone after a hit or
        /// <see cref="Musket.BulletSeconds" />).</summary>
        public GameObject Bullet { get; }
    }
}
