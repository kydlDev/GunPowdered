// LocalOwnership.cs - EXAMPLE: the example value is a local setting, so this client always owns it. A ...

using KydlCore.Core;

namespace GunPowdered.Features.Example.Infrastructure;

/// <summary>
///     EXAMPLE: the example value is a local setting, so this client always owns it. A networked feature reads its
///     ZNetView / ZDO here.
/// </summary>
internal sealed class LocalOwnership : IOwnership
{
    private const bool IsLocal = true;
    public bool IsOwner => IsLocal;
    public long OwnerId => 0L;
}
