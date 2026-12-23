// MusketAction.cs - What the arms do with the musket right now (D-092): the shouldered hold, the recoil of ...

namespace GunPowdered.Features.Musket.Domain;

/// <summary>
///     What the arms do with the musket right now (D-092): the shouldered hold, the recoil of a shot, or loading
///     cartridges.
/// </summary>
internal enum MusketAction
{
    Hold,
    Fire,
    Reload
}
