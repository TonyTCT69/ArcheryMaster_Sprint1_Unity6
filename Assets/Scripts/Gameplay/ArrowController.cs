using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class ArrowController : MonoBehaviour
{
    private const int SweepHitCapacity = 16;

    private GameController game;
    private Rigidbody2D body;
    private Collider2D ownCollider;
    private readonly List<RaycastHit2D> sweepHits =
        new List<RaycastHit2D>(SweepHitCapacity);
    private bool launched;
    private bool resolved;
    private float windAcceleration;
    private bool nearMissReported;
    private Vector2 previousTipPosition;
    private bool hasPreviousTip;
    private TrailRenderer trail;
    private ArrowFlightTrailVisual flightTrailVisual;
    private FireTrailNew fireTrailVisual;
    private HuntTrailNew huntTrailVisual;
    private RainbowTrail rainbowTrailVisual;
    private LightningTrailNew lightningTrailVisual;
    private Vector3 originalScale;
    private float launchTime;
    private bool impactAnimationRunning;
    private Vector3 impactBaseScale;
    private Quaternion impactBaseRotation;
    private string currentArrowId;
    private string currentEffectId;
    private ProjectileEffectDefinition currentEffectDefinition;

    public void Configure(GameController owner)
    {
        Configure(owner, null, null);
    }

    public void Configure(
        GameController owner,
        string arrowId,
        ProjectileEffectDefinition effectDefinition)
    {
        game = owner;
        currentArrowId = arrowId;
        currentEffectId =
            effectDefinition != null ? effectDefinition.EffectId : null;
        currentEffectDefinition = effectDefinition;
        body = GetComponent<Rigidbody2D>();
        ownCollider = GetComponent<Collider2D>();
        trail = GetComponent<TrailRenderer>();
        ApplyTrail(currentEffectDefinition);
        originalScale = transform.localScale;
    }

    private void ApplyTrail(ProjectileEffectDefinition effectDefinition)
    {
        if (trail == null)
            return;

        RemoveAttachedEffectVisual(fireTrailVisual);
        RemoveAttachedEffectVisual(huntTrailVisual);
        RemoveAttachedEffectVisual(rainbowTrailVisual);
        RemoveAttachedEffectVisual(lightningTrailVisual);
        fireTrailVisual = null;
        huntTrailVisual = null;
        rainbowTrailVisual = null;
        lightningTrailVisual = null;
        trail.enabled = true;
        trail.emitting = false;
        trail.Clear();
        trail.transform.localScale = Vector3.one;
        trail.transform.localRotation = Quaternion.identity;

        string effectId = effectDefinition != null
            ? effectDefinition.EffectId
            : ProjectileEffectSelection.NoneId;
        if ((effectId == "effect_fire" || effectId == "effect_hunt" ||
             effectId == "effect_rainbow" || effectId == "effect_lightning") &&
            effectDefinition != null &&
            !string.IsNullOrEmpty(effectDefinition.TrailPrefabId))
        {
            GameObject prefab = Resources.Load<GameObject>(
                effectDefinition.TrailPrefabId);
            if (prefab != null)
            {
                trail.enabled = false;
                GameObject instance = Instantiate(prefab, transform);
                instance.name = prefab.name;
                instance.transform.localPosition = Vector3.zero;
                instance.transform.localRotation = Quaternion.identity;
                fireTrailVisual = instance.GetComponent<FireTrailNew>();
                huntTrailVisual = instance.GetComponent<HuntTrailNew>();
                rainbowTrailVisual = instance.GetComponent<RainbowTrail>();
                lightningTrailVisual = instance.GetComponent<LightningTrailNew>();
                return;
            }
        }

        flightTrailVisual = GetComponent<ArrowFlightTrailVisual>();
        if (flightTrailVisual == null)
            flightTrailVisual = gameObject.AddComponent<ArrowFlightTrailVisual>();
        flightTrailVisual.Configure(trail, effectId);
    }

    private static void RemoveAttachedEffectVisual(Component visual)
    {
        if (visual != null)
            Destroy(visual.gameObject);
    }

    public void Launch(float horizontalWind)
    {
        launched = true;
        launchTime = Time.unscaledTime;
        windAcceleration = horizontalWind;

        PlayLaunchEffect();
        if (lightningTrailVisual != null)
            lightningTrailVisual.BeginFlight();
        else if (rainbowTrailVisual != null)
            rainbowTrailVisual.BeginFlight();
        else if (huntTrailVisual != null)
            huntTrailVisual.BeginFlight();
        else if (fireTrailVisual != null)
            fireTrailVisual.BeginFlight();
        else if (trail != null)
        {
            flightTrailVisual.BeginFlight();
        }
        previousTipPosition =
            GetVisibleArrowTipWorld();

        hasPreviousTip = true;
        Destroy(gameObject, 10f);
    }

    public void CaptureFlightVisualScale()
    {
        // Configure runs while this object is parented to the bow. Re-capture
        // after the release transfer so FixedUpdate preserves the equivalent
        // scale in ArrowContainer space instead of restoring the bow-local one.
        originalScale = transform.localScale;
    }

    private void FixedUpdate()
    {
        if (!launched || resolved || body == null)
            return;

        body.AddForce(Vector2.right * windAcceleration, ForceMode2D.Force);

        Vector2 velocity = body.linearVelocity;
        if (velocity.sqrMagnitude > 0.04f)
            body.MoveRotation(Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg);

        UpdateFlightPolish(velocity);

        // Détection de secours continue : les callbacks Trigger peuvent être
        // sautés lorsqu'un flèche rapide traverse un petit collider entre
        // deux étapes de physique. On balaie donc réellement la pointe depuis
        // sa position précédente jusqu'à sa position actuelle.
        if (TryResolveSweptTarget())
            return;

        if (!nearMissReported && game.CheckNearMiss(transform.position))
        {
            nearMissReported = true;
            game.RegisterNearMiss();
        }

        if (transform.position.y < -5.3f ||
            Mathf.Abs(transform.position.x) > 10f)
        {
            ResolveMiss();
            return;
        }

        previousTipPosition =
            GetVisibleArrowTipWorld();

        hasPreviousTip = true;
    }


    private bool TryResolveSweptTarget()
    {
        if (!hasPreviousTip || game == null)
            return false;

        Vector2 currentTip = GetVisibleArrowTipWorld();
        Vector2 delta = currentTip - previousTipPosition;
        float distance = delta.magnitude;

        if (distance < 0.001f)
            return false;

        Vector2 direction = delta / distance;

        // Le petit rayon représente l'épaisseur réelle de la pointe et rend
        // la détection stable sur les appareils dont le pas physique varie.
        int hitCount = Physics2D.CircleCast(
            previousTipPosition,
            0.050f,
            direction,
            ContactFilter2D.noFilter,
            sweepHits,
            distance + 0.16f
        );

        RaycastHit2D bestHit = default;
        bool found = false;
        float bestDistance = float.MaxValue;

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit2D hit = sweepHits[i];
            Collider2D candidate = hit.collider;

            if (candidate == null || candidate == ownCollider)
                continue;

            bool isFruit = game.IsFruit(candidate);
            bool isVictim = game.IsVictim(candidate);

            if (!isFruit && !isVictim)
                continue;

            float hitDistance = hit.distance;

            // En cas de chevauchement presque identique entre le fruit et la
            // tête, le fruit gagne uniquement s'il est à la même distance.
            bool sameDistanceFruitPriority =
                found &&
                isFruit &&
                game.IsVictim(bestHit.collider) &&
                Mathf.Abs(hitDistance - bestDistance) <= 0.035f;

            if (!found ||
                hitDistance < bestDistance - 0.001f ||
                sameDistanceFruitPriority)
            {
                found = true;
                bestDistance = hitDistance;
                bestHit = hit;
            }
        }

        if (!found)
            return false;

        ResolveSweptHit(bestHit);
        return resolved;
    }

    private void ResolveSweptHit(RaycastHit2D hit)
    {
        Collider2D target = hit.collider;

        if (target == null || resolved || game == null)
            return;

        Vector2 impactPoint = hit.point;

        if (game.IsFruit(target))
        {
            resolved = true;

            Vector2 fruitCenter = target.bounds.center;
            float normalizedDistance = Vector2.Distance(
                impactPoint,
                fruitCenter
            ) / Mathf.Max(
                0.01f,
                target.bounds.extents.magnitude
            );

            Transform visualImpactParent =
                target.transform.parent != null
                ? target.transform.parent
                : target.transform;

            StickAtImpact(visualImpactParent, impactPoint, 0.050f);
            StartImpactAnimation(true, 0.34f);
            game.RegisterHit(
                normalizedDistance, impactPoint, currentEffectDefinition);
            return;
        }

        if (game.IsVictim(target))
        {
            resolved = true;

            Transform victimRoot =
                VictimController.Instance != null
                ? VictimController.Instance.GetVictimRoot(target)
                : null;

            if (victimRoot == null)
            {
                victimRoot = target.transform;
                while (victimRoot.parent != null &&
                       game.IsVictim(
                           victimRoot.parent.GetComponent<Collider2D>()
                       ))
                {
                    victimRoot = victimRoot.parent;
                }
            }

            StickAtImpact(victimRoot, impactPoint, 0.040f);
            StartImpactAnimation(false, 0.46f);
            game.SpawnProjectileImpact(
                currentEffectDefinition, impactPoint, transform.rotation);
            game.RegisterVictimHit();
        }
    }

    private void UpdateFlightPolish(Vector2 velocity)
    {
        float speed01 = Mathf.InverseLerp(7f, 24f, velocity.magnitude);

        if (lightningTrailVisual != null)
            lightningTrailVisual.SetSpeedPresence(speed01);
        else if (rainbowTrailVisual != null)
            rainbowTrailVisual.SetSpeedPresence(speed01);
        else if (huntTrailVisual != null)
            huntTrailVisual.SetSpeedPresence(speed01);
        else if (fireTrailVisual != null)
            fireTrailVisual.SetSpeedPresence(speed01);
        else if (trail != null)
        {
            // La traînée gagne légèrement en présence avec la vitesse, sans
            // modifier la trajectoire ni la puissance réelle du flèche.
            flightTrailVisual.SetSpeedPresence(speed01);
        }

        // Correctif 14 : aucune variation de taille pendant le vol.
        // Le flèche conserve la même taille avant le tir, en vol, dans le
        // fruit, sur la victime et lorsqu'il sort du cadre.
        transform.localScale = originalScale;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (resolved || game == null)
            return;

        Vector2 impactPoint =
            GetPreciseImpactPoint(other);

        if (game.IsFruit(other))
        {
            resolved = true;

            Vector2 fruitCenter =
                other.bounds.center;

            float normalizedDistance =
                Vector2.Distance(
                    impactPoint,
                    fruitCenter
                ) /
                Mathf.Max(
                    0.01f,
                    other.bounds.extents.magnitude
                );

            Transform visualImpactParent =
                other.transform.parent != null
                ? other.transform.parent
                : other.transform;

            StickAtImpact(
                visualImpactParent,
                impactPoint,
                0.050f
            );

            StartImpactAnimation(
                true,
                0.34f
            );

            game.RegisterHit(
                normalizedDistance,
                impactPoint,
                currentEffectDefinition
            );
        }
        else if (game.IsVictim(other))
        {
            // Le fruit est placé directement au-dessus de la tête et ses
            // colliders peuvent chevaucher la zone de détection de la victime.
            // On vérifie donc toujours la trajectoire de la pointe contre le
            // fruit avant de comptabiliser un tir manqué.
            if (TryResolveFruitBeforeVictim())
                return;

            resolved = true;

            Transform victimRoot =
                other.transform;

            while (victimRoot.parent != null &&
                   game.IsVictim(
                       victimRoot.parent.GetComponent<
                           Collider2D
                       >()
                   ))
            {
                victimRoot =
                    victimRoot.parent;
            }

            StickAtImpact(
                victimRoot,
                impactPoint,
                0.040f
            );

            StartImpactAnimation(
                false,
                0.46f
            );

            game.SpawnProjectileImpact(
                currentEffectDefinition, impactPoint, transform.rotation);
            game.RegisterVictimHit();
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (resolved)
            return;

        Vector2 impactPoint = collision.contactCount > 0
            ? collision.GetContact(0).point
            : (Vector2)transform.position;

        if (game != null)
            game.RegisterWorldImpact(
                impactPoint, false, currentEffectDefinition);

        ResolveMiss();
    }

    private void ResolveMiss()
    {
        if (resolved || game == null)
            return;

        resolved = true;

        if (game != null && transform.position.y < -4.7f)
            game.RegisterWorldImpact(
                transform.position, false, currentEffectDefinition);

        body.linearVelocity = Vector2.zero;
        body.angularVelocity = 0f;
        body.bodyType = RigidbodyType2D.Kinematic;
        game.RegisterMiss();
    }

    private bool TryResolveFruitBeforeVictim()
    {
        Vector2 direction =
            GetTravelDirection();

        Vector2 currentTip =
            GetVisibleArrowTipWorld();

        Vector2 startTip =
            hasPreviousTip
            ? previousTipPosition
            : currentTip -
              direction * 0.50f;

        RaycastHit2D[] hits =
            Physics2D.LinecastAll(
                startTip,
                currentTip +
                direction * 0.22f
            );

        RaycastHit2D nearestFruitHit =
            default;

        bool fruitFound = false;
        float nearestDistance =
            float.MaxValue;

        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null ||
                !game.IsFruit(hit.collider))
            {
                continue;
            }

            float distance =
                Vector2.Distance(
                    startTip,
                    hit.point
                );

            if (!fruitFound ||
                distance < nearestDistance)
            {
                fruitFound = true;
                nearestDistance = distance;
                nearestFruitHit = hit;
            }
        }

        if (!fruitFound)
            return false;

        Collider2D fruitHitbox =
            nearestFruitHit.collider;

        Vector2 impactPoint =
            nearestFruitHit.point;

        Vector2 fruitCenter =
            fruitHitbox.bounds.center;

        float normalizedDistance =
            Vector2.Distance(
                impactPoint,
                fruitCenter
            ) /
            Mathf.Max(
                0.01f,
                fruitHitbox.bounds.extents.magnitude
            );

        resolved = true;

        Transform visualImpactParent =
            fruitHitbox.transform.parent != null
            ? fruitHitbox.transform.parent
            : fruitHitbox.transform;

        StickAtImpact(
            visualImpactParent,
            impactPoint,
            0.050f
        );

        StartImpactAnimation(
            true,
            0.34f
        );

        game.RegisterHit(
            normalizedDistance,
            impactPoint,
            currentEffectDefinition
        );

        return true;
    }

    private Vector2 GetPreciseImpactPoint(
        Collider2D target)
    {
        Vector2 direction =
            GetTravelDirection();

        Vector2 currentTip =
            GetVisibleArrowTipWorld();

        Vector2 startTip =
            hasPreviousTip
            ? previousTipPosition
            : currentTip -
              direction * 0.35f;

        RaycastHit2D[] hits =
            Physics2D.LinecastAll(
                startTip,
                currentTip +
                direction * 0.12f
            );

        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == target)
                return hit.point;
        }

        // ClosestPoint from outside gives the exact collider surface.
        Vector2 outsidePoint =
            startTip -
            direction * 0.02f;

        Vector2 surface =
            target.ClosestPoint(
                outsidePoint
            );

        if ((surface - outsidePoint).sqrMagnitude >
            0.000001f)
        {
            return surface;
        }

        return target.ClosestPoint(
            currentTip
        );
    }

    private Vector2 GetTravelDirection()
    {
        if (body != null &&
            body.linearVelocity.sqrMagnitude >
            0.001f)
        {
            return body.linearVelocity.normalized;
        }

        return transform.right;
    }

    private Vector2 GetVisibleArrowTipWorld()
    {
        SpriteRenderer renderer =
            GetComponent<SpriteRenderer>();

        if (renderer == null ||
            renderer.sprite == null)
        {
            return transform.position;
        }

        Vector3 localTip =
            new Vector3(
                renderer.sprite.bounds.max.x,
                renderer.sprite.bounds.center.y,
                0f
            );

        return transform.TransformPoint(
            localTip
        );
    }

    private void StartImpactAnimation(
        bool fruitImpact,
        float duration)
    {
        if (impactAnimationRunning)
            return;

        impactAnimationRunning = true;

        // Après SetParent(..., true), la localScale dépend de l'échelle du
        // fruit ou du personnage. Il faut mémoriser cette valeur locale réelle
        // pour préserver la taille mondiale du flèche. Utiliser originalScale
        // rendait le flèche plus petit dans le fruit et plus grand sur la cible.
        impactBaseScale = transform.localScale;
        impactBaseRotation = transform.rotation;

        StartCoroutine(
            AnimateEmbeddedArrow(
                fruitImpact,
                Mathf.Max(0.12f, duration)
            )
        );
    }

    private IEnumerator AnimateEmbeddedArrow(
        bool fruitImpact,
        float duration)
    {
        float startedAt = Time.unscaledTime;
        float rotationDirection =
            Random.value < 0.5f
            ? -1f
            : 1f;

        float wobbleDegrees =
            fruitImpact
            ? 7.5f
            : 5.0f;

        float squashAmount =
            fruitImpact
            ? 0.18f
            : 0.11f;

        while (this != null &&
               Time.unscaledTime - startedAt < duration)
        {
            float elapsed =
                Time.unscaledTime - startedAt;

            float progress =
                Mathf.Clamp01(
                    elapsed / duration
                );

            float envelope =
                1f - progress;

            envelope *= envelope;

            float wobble =
                Mathf.Sin(
                    elapsed *
                    (fruitImpact ? 62f : 48f)
                ) *
                wobbleDegrees *
                envelope *
                rotationDirection;

            transform.rotation =
                impactBaseRotation *
                Quaternion.Euler(
                    0f,
                    0f,
                    wobble
                );

            float compression =
                Mathf.Sin(
                    progress *
                    Mathf.PI
                ) *
                squashAmount *
                envelope;

            transform.localScale =
                new Vector3(
                    impactBaseScale.x *
                    (1f - compression),
                    impactBaseScale.y *
                    (1f + compression * 0.65f),
                    impactBaseScale.z
                );

            yield return null;
        }

        if (this == null)
            yield break;

        transform.rotation =
            impactBaseRotation;

        transform.localScale =
            impactBaseScale;

        impactAnimationRunning = false;

        if (fruitImpact)
        {
            Destroy(
                gameObject,
                0.10f
            );
        }
    }

    private void StickAtImpact(
        Transform parent,
        Vector2 impactPoint,
        float embedDepth)
    {
        Vector2 direction =
            GetTravelDirection();

        body.linearVelocity =
            Vector2.zero;

        body.angularVelocity =
            0f;

        body.bodyType =
            RigidbodyType2D.Kinematic;

        transform.rotation =
            Quaternion.Euler(
                0f,
                0f,
                Mathf.Atan2(
                    direction.y,
                    direction.x
                ) *
                Mathf.Rad2Deg
            );

        // Measure the real visible sprite tip after rotation, then move the
        // whole arrow so the tip is exactly at the target surface.
        Vector2 currentTip =
            GetVisibleArrowTipWorld();

        Vector2 desiredTip =
            impactPoint +
            direction *
            embedDepth;

        transform.position +=
            (Vector3)(
                desiredTip -
                currentTip
            );

        transform.SetParent(
            parent,
            true
        );

        Collider2D arrowCollider =
            GetComponent<Collider2D>();

        if (arrowCollider != null)
            arrowCollider.enabled = false;

        TrailRenderer trail =
            GetComponent<TrailRenderer>();

        if (lightningTrailVisual != null)
        {
            lightningTrailVisual.StopAndDetach();
            lightningTrailVisual = null;
        }
        else if (rainbowTrailVisual != null)
        {
            rainbowTrailVisual.StopAndDetach();
            rainbowTrailVisual = null;
        }
        else if (huntTrailVisual != null)
        {
            huntTrailVisual.StopAndDetach();
            huntTrailVisual = null;
        }
        else if (fireTrailVisual != null)
        {
            fireTrailVisual.StopAndDetach();
            fireTrailVisual = null;
        }
        else if (trail != null)
        {
            flightTrailVisual.StopImmediately();
        }
    }

    private void PlayLaunchEffect()
    {
        if (currentEffectDefinition == null ||
            (currentEffectId != "effect_rainbow" &&
             currentEffectId != "effect_lightning"))
            return;
        if (!string.IsNullOrEmpty(currentEffectDefinition.LaunchPrefabId))
        {
            GameObject prefab = Resources.Load<GameObject>(
                currentEffectDefinition.LaunchPrefabId);
            if (prefab != null)
                Instantiate(prefab, transform.position, transform.rotation);
        }
        if (AudioController.Instance != null)
            AudioController.Instance.PlayEffect(Resources.Load<AudioClip>(
                currentEffectDefinition.LaunchSoundId), 1f);
    }

}
