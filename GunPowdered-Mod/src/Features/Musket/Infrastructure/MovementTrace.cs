// MovementTrace.cs - how far named parts moved and turned since the last frame, as one log line

using System.Collections.Generic;
using System.Text;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.Musket.Infrastructure;

/// <summary>Diagnostics for a vibrating model: the change of every part since the frame before.</summary>
internal sealed class MovementTrace
{
    private const float MillimetresPerMetre = 1000f;

    private readonly StringBuilder _line = new();
    private readonly Dictionary<string, Vector3> _places = new();
    private readonly Dictionary<string, Quaternion> _turns = new();

    internal void Begin()
    {
        _line.Length = 0;
        ModLog.Verbose($"MovementTrace.Begin: {_places.Count} place(s) and {_turns.Count} turn(s) known");
    }

    /// <summary>The turn of a part against its parent, in degrees.</summary>
    internal void Turned(string part, Transform t)
    {
        if (t != null)
        {
            Quaternion now = t.localRotation;
            float turned = _turns.TryGetValue(part, out Quaternion before) ? Quaternion.Angle(before, now) : 0f;
            _turns[part] = now;
            _line.Append($"{part} {turned:0.0} deg, ");
        }

        ModLog.Verbose($"MovementTrace.Turned: {part}, there {t != null}");
    }

    /// <summary>The way of a part in the given space (null = the world), in millimetres.</summary>
    internal void Moved(string part, Transform t, Transform space)
    {
        if (t != null)
        {
            Vector3 now = space != null ? space.InverseTransformPoint(t.position) : t.position;
            float moved = _places.TryGetValue(part, out Vector3 before) ? (now - before).magnitude : 0f;
            _places[part] = now;
            _line.Append($"{part} {moved * MillimetresPerMetre:0.0} mm ({t.GetInstanceID()}), ");
        }

        ModLog.Verbose($"MovementTrace.Moved: {part}, there {t != null}");
    }

    internal string Line()
    {
        string line = _line.ToString().TrimEnd(',', ' ');
        ModLog.Verbose($"MovementTrace.Line: returns {line.Length} characters");
        return line;
    }
}
