using FishNet.Object.Synchronizing;
using UnityEngine;
using static PatientInteractions;

// Freezes, and stops losing patience, while any player is looking at it.
// Wears a blindfold at all times except while chasing a player.
public class PatientBoo : Patient
{
    // Synced so every client can put the blindfold back on while Boo is watched.
    private readonly SyncVar<bool> isWatched = new SyncVar<bool>();

    [Header("Boo Visuals")]
    [SerializeField] private SpriteRenderer bodyRenderer;
    [SerializeField] private Sprite blindfoldSprite; // patientboocalm.png
    [SerializeField] private Sprite chasingSprite;   // PatientBoo.png

    public override void Awake()
    {
        base.Awake();
        if (!bodyRenderer) bodyRenderer = GetComponent<SpriteRenderer>();
    }

    private void LateUpdate()
    {
        if (!bodyRenderer) return;

        string state = stateName.Value;
        bool chasing = state == nameof(ChaseState) || state == nameof(AttackCooldownState);

        // Blindfold comes off only while chasing AND nobody is looking at it.
        bool showFace = chasing && !isWatched.Value;

        Sprite wanted = showFace ? chasingSprite : blindfoldSprite;
        if (wanted && bodyRenderer.sprite != wanted)
        {
            bodyRenderer.sprite = wanted;
        }
    }

    protected override void ServerPreUpdate()
    {
        bool watched = GetPlayersLookingAtMe().Count > 0;
        if (isWatched.Value != watched) isWatched.Value = watched; // only send when it changes
        agent.isStopped = watched;
    }

    public override float GetPatienceDrain() => isWatched.Value ? 0f : base.GetPatienceDrain();
    protected override void DefineInteractions()
    {
        // (unchanged)
        DefineInteraction(Lobotomy, Numbers(5, -30, -20), Numbers(10, -15, -10), Numbers(10, 0, 0),     Numbers(15, 20, 0), Numbers(20, 35, 0), Numbers(25, 50, 0));
        DefineInteraction(Observe,       Numbers(10, -10, -10), Numbers(10, 0, -10),   Numbers(10, 10, 0),  Numbers(10, 20, 0),   Numbers(10, 30, 0),  Numbers(10, 35, 0));
        DefineInteraction(Bribe,         Numbers(10, -30, -50), Numbers(10, -20, -30), Numbers(10, 0, -20), Numbers(10, 10, -10), Numbers(10, 10, 0),  Numbers(10, 20, 0));
        DefineInteraction(Therapy,       Numbers(10, -10, -10), Numbers(10, 0, 0),     Numbers(15, 10, 0),  Numbers(20, 10, 0),   Numbers(20, 20, 0),  Numbers(30, 30, 10));
        DefineInteraction(ElectricChair, Numbers(10, -10, -10), Numbers(10, -5, -10),  Numbers(10, 0, 0),   Numbers(10, 5, 0),    Numbers(10, 10, 0),  Numbers(10, 20, 10));
    }
}