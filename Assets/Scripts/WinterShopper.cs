using UnityEngine;

[ExecuteAlways]
public sealed class WinterShopper : MonoBehaviour
{
    [SerializeField] string variant;
    GameObject model;

    void OnEnable()
    {
        var source = Resources.Load<GameObject>("MarketWinter/character-" + variant);
        var outfit = Resources.Load<Material>("MarketWinter/shopper-" + variant);
        if (!source || !outfit || model) return;

        model = Instantiate(source, transform, false);
        model.hideFlags = HideFlags.DontSave;
        foreach (var part in model.GetComponentsInChildren<MeshRenderer>())
            part.sharedMaterial = outfit;
    }

    void OnDisable()
    {
        if (!model) return;
        if (Application.IsPlaying(gameObject)) Destroy(model);
        else DestroyImmediate(model);
        model = null;
    }
}
