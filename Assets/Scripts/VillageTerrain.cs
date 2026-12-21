using System;
using UnityEngine;

internal static class VillageTerrain
{
    // The imported island enables mesh collision for every mesh, even single leaves.
    // Keep the authored terrain, buildings, trunks, bridges, fences and rocks solid.
    internal static void Prepare(Transform island, bool backdrop, Camera view)
    {
        // Identify the stray grey construction plane by bounds as well as name.
        // The river is a different object also named Plane.
        var tint = new MaterialPropertyBlock();
        foreach (var r in island.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (r.name == "Plane" && (r.bounds.center-new Vector3(13.54f,.06f,27.89f)).sqrMagnitude < .25f
                && r.bounds.size.y > 9f)
            {
                r.enabled=false;
                if(r.TryGetComponent<Collider>(out var wall))wall.enabled=false;
            }
            if (!r.name.StartsWith("Wild White Flower Patch",StringComparison.Ordinal)) continue;
            var slots=r.sharedMaterials;
            for(int i=0;i<slots.Length;i++){
                if(!slots[i])continue;
                string part=slots[i].name;
                if(part.StartsWith("Yucca_Leaf",StringComparison.Ordinal))
                    tint.SetColor("_BaseColor",new Color(.36f,.62f,.24f));
                else if(part.StartsWith("Yellow",StringComparison.Ordinal))
                    tint.SetColor("_BaseColor",new Color(1f,.67f,.08f));
                else continue;
                r.SetPropertyBlock(tint,i);
            }
            var bounds=r.bounds;
            if (bounds.center.x < 26 || bounds.center.x > 33 || bounds.center.z < -14 ||
                bounds.center.z > -6 || bounds.min.y < 1f) continue;
            // These patches were exported at the windmill plateau elevation.
            r.transform.position -= Vector3.up*(bounds.min.y+.10f);
        }
        // Cull small details on the gameplay camera only. The overview map and
        // the title panorama still render the entire island.
        int detail = LayerMask.NameToLayer("VillageDetail");
        if (!backdrop && detail >= 0)
        {
            var distances = view.layerCullDistances;
            distances[detail] = 50f;
            view.layerCullDistances = distances;
            view.cullingMask |= 1 << detail;
        }
        foreach (var mesh in island.GetComponentsInChildren<MeshCollider>(true))
        {
            if (!mesh.enabled || mesh.isTrigger) continue;
            if (backdrop) { mesh.enabled = false; continue; }
            if (!Decoration(mesh)) continue;
            mesh.enabled = false;
            if (detail >= 0) mesh.gameObject.layer = detail;
        }
    }

    static bool Decoration(MeshCollider mesh)
    {
        string name = mesh.name;
        if (name.StartsWith("Wild White Flower Patch", StringComparison.Ordinal) ||
            name.StartsWith("FLOWER", StringComparison.Ordinal) ||
            name.StartsWith("Flowers_1_", StringComparison.Ordinal)) return true;
        if (!(name.StartsWith("Plane", StringComparison.Ordinal) || name == "02" ||
              name.StartsWith("02.", StringComparison.Ordinal))) return false;
        if (!mesh.TryGetComponent<Renderer>(out var renderer) || !renderer.sharedMaterial) return false;
        return renderer.sharedMaterial.name is
            "Material.038" or "Material.117" or "Material.034" or "Material.043" or
            "Material.059" or "Material.060" or "Material.040" or "Material.058" or
            "Material.044" or "Material.054" or "bark_Mat.002" or "bark_Mat.003";
    }
}
