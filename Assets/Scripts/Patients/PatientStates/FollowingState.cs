using UnityEngine;

// Following a player around. Loses patience slower than when contained.
public class FollowingState : PatientState
{
    public FollowingState(Patient patient) : base(patient) { }

    private float followTime; // how long it's been following this time

    public override void Enter()
    {
        Agent.speed = patient.followingSpeed;
        followTime = 0f;
    }

    public override void Tick()
    {
        GameObject leader = patient.followingPlayer;
        if (!leader || Patient.IsDead(leader))
        {
            patient.follower.Value = null;
            patient.ChangeState(patient.Contained);
            return;
        }
        if (patient.DrainPatience(patient.followingDrainDivisor)) return; // escaped

        followTime += Time.deltaTime;
        if (followTime >= patient.followTimeout) // gets bored and goes back to its room
        {
            patient.follower.Value = null;
            patient.StartRest(); // same lockout as after an operation, so it can't be kept following by pressing follow again
            patient.interactable.SpawnFeedback("Lost interest!");
            patient.ChangeState(patient.Contained);
            return;
        }

        Vector3 target = leader.transform.position;
        
        if (Vector2.Distance(target, patient.transform.position) > patient.followDistance)
        {
            Agent.SetDestination(target);
        }
        else
        {
            Agent.ResetPath();
        }
    }
}