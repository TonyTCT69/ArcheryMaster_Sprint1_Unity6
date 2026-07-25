using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lightweight, gameplay-driven 2D rig for Evora.  It never reads input and
/// never spawns projectiles: GameController remains the sole gameplay authority.
/// </summary>
public sealed class EvoraSegmentedRig : MonoBehaviour
{
    public enum VisualState
    {
        Idle, BeginAim, AimHold, FireRelease, Recoil, Recover,
        ReloadStart, ReloadAction, ReloadInsert, ReloadComplete, ReturnToIdle
    }

    // Must match CharacterEvolutionSystem.LoadFrame(..., 360f).  The first
    // segmented version used 100 PPU, making Evora 3.6x larger than Rowan.
    private const float PixelsPerUnit = 360f;
    private const string ResourceRoot =
        "Textures/Characters/Roster/Gameplay/EvoraSegmented/evora_";

    private readonly Dictionary<string, Sprite> sprites =
        new Dictionary<string, Sprite>(StringComparer.Ordinal);

    private Transform visualRoot;
    private Transform torsoPivot;
    private Transform headPivot;
    private Transform backShoulder;
    private Transform backElbow;
    private Transform frontShoulder;
    private Transform frontElbow;
    private Transform backHand;
    private Transform frontHand;
    private Vector3 backHandRestPosition;
    private Vector3 frontHandRestPosition;
    private Transform hair;
    private Transform weaponRig;
    private Transform bowPivot;
    private SpriteRenderer sourceRenderer;
    private VisualState state;
    private float stateStartedAt;
    private float aimNormalized;

    public VisualState State => state;
    public float AimNormalized => aimNormalized;

    public void Initialize(
        SpriteRenderer originalRenderer,
        Transform gameplayBowPivot,
        Transform equippedWeaponRig)
    {
        sourceRenderer = originalRenderer;
        bowPivot = gameplayBowPivot;
        weaponRig = equippedWeaponRig;
        BuildHierarchy();
        sourceRenderer.enabled = false;
        SetState(VisualState.Idle);
    }

    public void SetState(VisualState next)
    {
        if (state == next)
            return;

        state = next;
        stateStartedAt = Time.unscaledTime;
    }

    public void SetAim(float normalized)
    {
        aimNormalized = Mathf.Clamp(normalized, -1f, 1f);
    }

    private void LateUpdate()
    {
        if (visualRoot == null || weaponRig == null)
            return;

        float elapsed = Time.unscaledTime - stateStartedAt;
        float aimingWeight = state == VisualState.Idle ||
                             state == VisualState.ReturnToIdle
            ? 0f
            : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / 0.14f));

        float breath = state == VisualState.Idle
            ? Mathf.Sin(Time.unscaledTime * 1.85f) : 0f;
        float recoil = state == VisualState.FireRelease ||
                       state == VisualState.Recoil
            ? Mathf.Sin(Mathf.Clamp01(elapsed / 0.12f) * Mathf.PI) : 0f;
        float reloadArc = state == VisualState.ReloadStart ||
                          state == VisualState.ReloadAction ||
                          state == VisualState.ReloadInsert
            ? Mathf.Sin(Mathf.Clamp01(elapsed / 0.38f) * Mathf.PI) : 0f;

        torsoPivot.localPosition = new Vector3(
            -0.025f * recoil, breath * 0.012f - reloadArc * 0.012f, 0f);
        torsoPivot.localRotation = Quaternion.Euler(
            0f, 0f, aimNormalized * 2.2f * aimingWeight + recoil * 1.1f);
        headPivot.localRotation = Quaternion.Euler(
            0f, 0f, aimNormalized * 1.4f * aimingWeight - recoil * 0.45f);
        hair.localRotation = Quaternion.Euler(
            0f, 0f, -recoil * 1.8f - reloadArc * 0.7f);

        // The source pose already has both hands wrapped around the weapon.
        // Keeping these anatomical pivots at their authored offsets prevents
        // mobile aim extremes from pulling a limb away from the silhouette.
        ResetArm(backShoulder, backElbow, backHand, backHandRestPosition);
        ResetArm(frontShoulder, frontElbow, frontHand, frontHandRestPosition);
    }

    private Vector2 FindGripLocal(string name, Vector2 fallbackOnWeapon)
    {
        Transform point = weaponRig.Find(name);
        Vector3 world = point != null
            ? point.position
            : weaponRig.TransformPoint(fallbackOnWeapon);
        return visualRoot.InverseTransformPoint(world);
    }

    private void SolveArm(
        Transform shoulder,
        Transform elbow,
        Transform hand,
        Vector2 target,
        float upperLength,
        float lowerLength,
        float bendDirection,
        float artworkOffset)
    {
        Vector2 origin = visualRoot.InverseTransformPoint(shoulder.position);
        Vector2 delta = target - origin;
        float distance = Mathf.Clamp(
            delta.magnitude, Mathf.Abs(upperLength - lowerLength) + 0.01f,
            upperLength + lowerLength - 0.01f);
        float baseAngle = Mathf.Atan2(delta.y, delta.x);
        float shoulderOffset = Mathf.Acos(Mathf.Clamp(
            (upperLength * upperLength + distance * distance -
             lowerLength * lowerLength) / (2f * upperLength * distance),
            -1f, 1f));
        float elbowAngle = Mathf.Acos(Mathf.Clamp(
            (upperLength * upperLength + lowerLength * lowerLength -
             distance * distance) / (2f * upperLength * lowerLength),
            -1f, 1f));

        float shoulderDegrees =
            (baseAngle + bendDirection * shoulderOffset) * Mathf.Rad2Deg;
        float elbowDegrees =
            bendDirection * (180f - elbowAngle * Mathf.Rad2Deg);
        shoulder.localRotation = Quaternion.Euler(
            0f, 0f, Mathf.Clamp(shoulderDegrees + artworkOffset, -105f, 95f));
        elbow.localRotation = Quaternion.Euler(
            0f, 0f, Mathf.Clamp(elbowDegrees, -145f, 145f));
        hand.position = visualRoot.TransformPoint(target);
        hand.rotation = weaponRig.rotation;
    }

    private void BuildHierarchy()
    {
        visualRoot = NewNode("VisualRoot", transform);
        Transform lower = NewNode("LowerBodyRoot", visualRoot);
        AddPart("BackLeg", lower, -2);
        AddPart("FrontLeg", lower, 2);
        AddPart("Pelvis", lower, 1);

        torsoPivot = NewPivot("TorsoPivot", visualRoot, 236f, 270f);
        AddPart("Torso", torsoPivot, 0, 236f, 270f);

        headPivot = NewPivot("HeadPivot", torsoPivot, 238f, 174f, 236f, 270f);
        AddPart("Head", headPivot, 4, 238f, 174f);
        hair = AddPart("HairOverlay", headPivot, 9, 238f, 174f);

        backShoulder = NewPivot(
            "BackShoulderPivot", torsoPivot, 205f, 177f, 236f, 270f);
        AddPart("BackUpperArm", backShoulder, -1, 205f, 177f);
        backElbow = NewPivot(
            "BackForearmPivot", backShoulder, 250f, 198f, 205f, 177f);
        AddPart("BackForearm", backElbow, 0, 250f, 198f);
        backHand = AddPart("BackHand", backElbow, 3, 250f, 198f);

        frontShoulder = NewPivot(
            "FrontShoulderPivot", torsoPivot, 300f, 181f, 236f, 270f);
        AddPart("FrontUpperArm", frontShoulder, 7, 300f, 181f);
        frontElbow = NewPivot(
            "FrontForearmPivot", frontShoulder, 345f, 211f, 300f, 181f);
        AddPart("FrontForearm", frontElbow, 8, 345f, 211f);
        frontHand = AddPart("FrontHand", frontElbow, 10, 345f, 211f);
        backHandRestPosition = backHand.localPosition;
        frontHandRestPosition = frontHand.localPosition;
    }

    private Transform AddPart(
        string partName, Transform parent, int order,
        float pivotX = 256f, float pivotY = 256f)
    {
        Transform part = NewNode(partName, parent);
        part.localPosition = PixelPoint(256f, 256f) - PixelPoint(pivotX, pivotY);
        SpriteRenderer renderer = part.gameObject.AddComponent<SpriteRenderer>();
        renderer.sprite = LoadPart(partName);
        renderer.sortingLayerID = sourceRenderer.sortingLayerID;
        renderer.sortingOrder = sourceRenderer.sortingOrder + order;
        return part;
    }

    private Sprite LoadPart(string partName)
    {
        if (sprites.TryGetValue(partName, out Sprite cached))
            return cached;

        Texture2D texture = Resources.Load<Texture2D>(ResourceRoot + partName);
        if (texture == null)
            return null;

        Sprite sprite = Sprite.Create(
            texture, new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f), PixelsPerUnit, 0,
            SpriteMeshType.FullRect);
        sprite.name = "Evora_" + partName;
        sprites.Add(partName, sprite);
        return sprite;
    }

    private static Transform NewNode(string name, Transform parent)
    {
        Transform node = new GameObject(name).transform;
        node.SetParent(parent, false);
        node.localScale = Vector3.one;
        return node;
    }

    private static Transform NewPivot(
        string name, Transform parent, float x, float y,
        float parentX = 256f, float parentY = 256f)
    {
        Transform pivot = NewNode(name, parent);
        pivot.localPosition = PixelPoint(x, y) - PixelPoint(parentX, parentY);
        return pivot;
    }

    private static Vector3 PixelPoint(float x, float topY)
    {
        return new Vector3(
            (x - 256f) / PixelsPerUnit,
            (256f - topY) / PixelsPerUnit,
            0f);
    }

    private static void ResetArm(
        Transform shoulder,
        Transform elbow,
        Transform hand,
        Vector3 handRestPosition)
    {
        shoulder.localRotation = Quaternion.identity;
        elbow.localRotation = Quaternion.identity;
        hand.localPosition = handRestPosition;
        hand.localRotation = Quaternion.identity;
    }
}
