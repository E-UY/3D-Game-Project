using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

// Puts a soft glow (bloom) around bright things, on every camera.
// To tune it, click Assets/_Project/Resources/Glow/GlowSettings in Unity.
public class GlowEffect : MonoBehaviour
{
    private IEnumerator Start()
    {
        // This tells Unity which settings to use everywhere in the level.
        PostProcessVolume volume = gameObject.AddComponent<PostProcessVolume>();
        volume.isGlobal = true;
        volume.sharedProfile = Resources.Load<PostProcessProfile>("Glow/GlowSettings");

        // The main menu makes its own camera, so wait one frame for it.
        yield return null;

        PostProcessResources shaders =
            Resources.Load<PostProcessResources>("Glow/GlowShaders");

        foreach (Camera view in FindObjectsByType<Camera>(FindObjectsInactive.Include))
        {
            view.allowHDR = true;   // keeps colors brighter than white, which then glow

            PostProcessLayer layer = view.gameObject.AddComponent<PostProcessLayer>();
            layer.Init(shaders);
            layer.volumeTrigger = view.transform;
            layer.volumeLayer = 1 << gameObject.layer;
        }
    }
}
