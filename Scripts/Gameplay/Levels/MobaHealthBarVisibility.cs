using System;
using System.Collections.Generic;
using System.Linq;

namespace PawnsOfDivinity.Gameplay.Levels;

/// <summary>Stateless rendering filter. The caller supplies the existing selection and the active
/// command's validated target; this never chooses targets or determines friendly/enemy legality.</summary>
public static class MobaHealthBarVisibility
{
    /// <param name="hoveredId">The visible living unit under the cursor; shown for inspection whether or not anything is selected.</param>
    public static IReadOnlySet<string> Resolve(string? selectedId,string? targetId,IEnumerable<MobaUnitPresentation> presentedUnits,string? hoveredId=null)
    {
        var living=presentedUnits.Where(u=>!u.Defeated).Select(u=>u.Id).ToHashSet(StringComparer.Ordinal);
        var visible=new HashSet<string>(StringComparer.Ordinal);
        if(hoveredId is not null&&living.Contains(hoveredId))visible.Add(hoveredId);
        if(selectedId is null||!living.Contains(selectedId))return visible;
        visible.Add(selectedId);
        if(targetId is not null&&living.Contains(targetId))visible.Add(targetId);
        return visible;
    }
}
