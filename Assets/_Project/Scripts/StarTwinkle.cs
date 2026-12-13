using UnityEngine;

// Slowly fades one group of stars down and up again.
public class StarTwinkle : MonoBehaviour
{
    public float speed = 1f;
    public float dimmest = 0.6f;   // 1 = no twinkle, 0 = fades out completely

    private Material material;

    private void Start()
    {
        material = GetComponent<Renderer>().material;
    }

    private void Update()
    {
        float wave = Mathf.Sin(Time.unscaledTime * speed) * 0.5f + 0.5f;
        material.color = new Color(1f, 1f, 1f, Mathf.Lerp(dimmest, 1f, wave));
    }
}
