using System.Collections;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class DissolveOnDeath : MonoBehaviour
{
    static readonly int ThresholdId = Shader.PropertyToID("_Threshold");

    [SerializeField] float duration = 0.6f;

    SpriteRenderer sr;
    Material material;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        // .material makes a per-object copy, so only this enemy dissolves.
        material = sr.material;
    }

    public void Die() => StartCoroutine(Dissolve());

    IEnumerator Dissolve()
    {
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            material.SetFloat(ThresholdId, t / duration);
            yield return null;
        }
        Destroy(gameObject);
    }

    void OnDestroy() => Destroy(material);
}
