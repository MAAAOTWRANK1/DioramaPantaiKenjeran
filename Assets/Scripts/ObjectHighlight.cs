using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Temporary golden tint for focused objects using per-material property blocks.
/// Shared assets and original material colors are not mutated.
/// </summary>
public sealed class ObjectHighlight : MonoBehaviour
{
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    static readonly int LegacyColor = Shader.PropertyToID("_Color");
    static readonly Color HighlightColor = new Color(1f, 0.80f, 0.20f, 1f);

    sealed class Slot
    {
        public Renderer renderer;
        public int index;
        public MaterialPropertyBlock previous;
    }

    readonly List<Slot> slots = new List<Slot>();
    Interactable target;

    public void SetTarget(Interactable next)
    {
        if (target == next) return;
        Clear();
        target = next;
        if (next == null) return;

        foreach (var renderer in next.GetComponentsInChildren<Renderer>())
        {
            if (!(renderer is MeshRenderer) && !(renderer is SkinnedMeshRenderer)) continue;
            var materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                Material mat = materials[i];
                if (mat == null) continue;
                int property = mat.HasProperty(BaseColor) ? BaseColor :
                    mat.HasProperty(LegacyColor) ? LegacyColor : -1;
                if (property < 0) continue;

                var previous = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(previous, i);
                var applied = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(applied, i);
                // Respect an existing renderer-wide block if the material slot had none.
                if (applied.isEmpty) renderer.GetPropertyBlock(applied);
                Color original = applied.HasColor(property) ? applied.GetColor(property) : mat.GetColor(property);
                Color tint = Color.Lerp(original, HighlightColor, 0.60f);
                tint.a = original.a;
                applied.SetColor(property, tint);
                slots.Add(new Slot { renderer = renderer, index = i, previous = previous });
                renderer.SetPropertyBlock(applied, i);
            }
        }
    }

    public void Clear()
    {
        foreach (var slot in slots)
            if (slot.renderer != null)
                slot.renderer.SetPropertyBlock(slot.previous.isEmpty ? null : slot.previous, slot.index);
        slots.Clear();
        target = null;
    }

    void OnDisable() => Clear();
    void OnDestroy() => Clear();
}
