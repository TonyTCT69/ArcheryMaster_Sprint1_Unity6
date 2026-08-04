using UnityEngine;

/// <summary>
/// Drives Stickman's twelve authored poses from the central aiming state machine.
/// The equipped bow and arrow remain owned by GameController.
/// </summary>
public sealed class StickmanPoseRig : MonoBehaviour
{
    public const int PoseCount = 12;
    private readonly Sprite[] poses = new Sprite[PoseCount];
    private SpriteRenderer body;
    private int currentState;
    private float stateStartedAt;
    private int displayedPose = -1;

    private static readonly int[][] StateSequences =
    {
        new[] { 0 },
        new[] { 1, 2, 3, 4, 5 },
        new[] { 6 },
        new[] { 7, 8 },
        new[] { 9 },
        new[] { 10 },
        new[] { 11, 0 }
    };

    private static readonly float[] FrameDurations =
        { 1f, 0.055f, 1f, 0.05f, 1f, 1f, 0.075f };

    public void Initialize(SpriteRenderer renderer)
    {
        body = renderer;
        for (int i = 0; i < poses.Length; i++)
        {
            Texture2D texture = Resources.Load<Texture2D>(
                "Textures/Characters/Roster/Gameplay/Stickman/stickman_pose_" + i);
            if (texture != null)
                poses[i] = Sprite.Create(texture,
                    new Rect(0f, 0f, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f), 360f, 0, SpriteMeshType.FullRect);
        }
        SetPose(0);
    }

    public void SetState(int state)
    {
        currentState = state;
        stateStartedAt = Time.unscaledTime;
        SetPose(StateSequences[Mathf.Clamp(state, 0, StateSequences.Length - 1)][0]);
    }

    private void Update()
    {
        int safeState = Mathf.Clamp(currentState, 0, StateSequences.Length - 1);
        int[] sequence = StateSequences[safeState];
        if (sequence.Length == 1)
            return;
        int frame = Mathf.Min(sequence.Length - 1,
            Mathf.FloorToInt((Time.unscaledTime - stateStartedAt) /
                FrameDurations[safeState]));
        SetPose(sequence[frame]);
    }

    private void SetPose(int index)
    {
        if (displayedPose == index)
            return;
        if (body != null && poses[index] != null)
        {
            body.sprite = poses[index];
            displayedPose = index;
        }
    }
}
