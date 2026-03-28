using UnityEngine;

public class VFXManager : MonoBehaviour
{
    public static VFXManager I { get; private set; }

    void Awake()
    {
        if (I != null && I != this)
        {
            Destroy(I.gameObject);
        }
        I = this;
    }

    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Piccolo burst bianco quando un oggetto 3D appare sulla carta (Reveal).
    /// Chiamato da CardBehaviour.ShowObject().
    /// </summary>
    public void PlayCardReveal(Vector3 worldPos)
    {
        GameObject go = new GameObject("VFX_CardReveal");
        go.transform.position = worldPos;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();

        ParticleSystem.MainModule main = ps.main;
        main.loop          = false;
        main.startLifetime = 0.4f;
        main.startSpeed    = 0.8f;
        main.startSize     = 0.015f;
        main.startColor    = Color.white;
        main.maxParticles  = 12;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.enabled      = true;
        emission.rateOverTime = 0;
        emission.SetBursts(new ParticleSystem.Burst[]
        {
            new ParticleSystem.Burst(0f, (short)12)   // explicit short cast
        });

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled   = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius    = 0.03f;

        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(Color.white, 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0f, 1f)
            });
        col.color = new ParticleSystem.MinMaxGradient(grad);

        ps.Play();
        Destroy(go, 1f);
    }

    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Esplosione gold quando viene trovata una coppia corretta.
    /// Chiamato da GameController.OnCheck() al punto medio tra le due carte.
    /// </summary>
    public void PlayMatchSuccess(Vector3 worldPos)
    {
        GameObject go = new GameObject("VFX_MatchSuccess");
        go.transform.position = worldPos;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();

        Color gold = new Color(1f, 0.843f, 0f, 1f);   // #FFD700

        ParticleSystem.MainModule main = ps.main;
        main.loop          = false;
        main.startLifetime = 0.8f;
        main.startSpeed    = 1.2f;
        main.startSize     = 0.02f;
        main.startColor    = gold;
        main.maxParticles  = 35;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.enabled      = true;
        emission.rateOverTime = 0;
        emission.SetBursts(new ParticleSystem.Burst[]
        {
            new ParticleSystem.Burst(0f, (short)35)   // explicit short cast
        });

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled   = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius    = 0.06f;

        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(gold, 0f),
                new GradientColorKey(gold, 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0f, 1f)
            });
        col.color = new ParticleSystem.MinMaxGradient(grad);

        ps.Play();
        Destroy(go, 2f);
    }
}
