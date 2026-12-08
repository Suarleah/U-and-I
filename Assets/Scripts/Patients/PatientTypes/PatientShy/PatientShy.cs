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
        DefineInteraction(Lobotomy,      Numbers(25, 30, -40), Numbers(40, 0, -30), Numbers(45, 0, -20), Numbers(55, 10, -20), Numbers(70, 20, -10), Numbers(85, -10, -40));
        DefineInteraction(Observe,       Numbers(25, 20, -30), Numbers(30, -10, -30), Numbers(40, -20, -20), Numbers(45, -20, -20), Numbers(55, -30, -10), Numbers(70, -30, -30));
        DefineInteraction(Bribe,         Numbers(10, -30, -50), Numbers(10, -20, -30), Numbers(10, 0, -20),   Numbers(10, 10, -10), Numbers(10, 10, 0),  Numbers(10, 20, 0));
        DefineInteraction(Therapy,       Numbers(25, 20, -40), Numbers(30, -20, -30), Numbers(40, -30, -20), Numbers(45, -30, -20), Numbers(55, -40, -10), Numbers(70, -40, -30));
        DefineInteraction(ElectricChair, Numbers(25, 30, -30), Numbers(40, 10, -20), Numbers(45, 0, -20), Numbers(55, 10, -10), Numbers(70, 10, -10), Numbers(90, 20, 0));
    }
}

// Chase that keeps going even when the target isn't looking anymore.
public class RelentlessChaseState : ChaseState
{
    public RelentlessChaseState(Patient patient) : base(patient) { }
    protected override bool ContinueWithoutSight => true;
}