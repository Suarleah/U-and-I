using System.Collections.Generic;
using UnityEngine;
using static PatientInteractions;

// Hates company: loses patience for each player or patient within shyRange, and nothing otherwise.
// When escaped, it only goes after players who look at it, and never loses them once it does.
public class PatientShy : Patient
{
    public float shyRange;

    protected override void BuildStates()
    {
        base.BuildStates();
        Chase = new RelentlessChaseState(this);
    }

    public override float GetPatienceDrain() => patienceDecay * CountEntitiesWithin(shyRange);

    public override GameObject FindTarget()
    {
        foreach (PlayerMovement watcher in GetPlayersLookingAtMe())
        {
            if (!IsUntargetable(watcher.gameObject)) return watcher.gameObject; // safe zone watchers are left alone
        }
        return null;
    }

    protected override PatientState PickEscapeState() => Wander; // waits until someone looks at it

    protected override void DefineInteractions()
    {
        DefineInteraction(Lobotomy,      Numbers(15, 15, -20), Numbers(25, 0, -15), Numbers(30, 0, -10), Numbers(35, 5, -10), Numbers(45, 10, -5), Numbers(55, -5, -20));
        DefineInteraction(Observe,       Numbers(15, 10, -15), Numbers(20, -5, -15), Numbers(25, -10, -10), Numbers(30, -10, -10), Numbers(35, -15, -5), Numbers(45, -15, -15));
        DefineInteraction(Bribe,         Numbers(10, -30, -50), Numbers(10, -20, -30), Numbers(10, 0, -20),   Numbers(10, 10, -10), Numbers(10, 10, 0),  Numbers(10, 20, 0));
        DefineInteraction(Therapy,       Numbers(15, 10, -20), Numbers(20, -10, -15), Numbers(25, -15, -10), Numbers(30, -15, -10), Numbers(35, -20, -5), Numbers(45, -20, -15));
        DefineInteraction(ElectricChair, Numbers(15, 15, -15), Numbers(25, 5, -10), Numbers(30, 0, -10), Numbers(35, 5, -5), Numbers(45, 5, -5), Numbers(60, 10, 0));
    }
}

// Chase that keeps going even when the target isn't looking anymore.
public class RelentlessChaseState : ChaseState
{
    public RelentlessChaseState(Patient patient) : base(patient) { }
    protected override bool ContinueWithoutSight => true;
}