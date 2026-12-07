using UnityEngine;

// Following a player around. Loses patience slower than when contained.
public class FollowingState : PatientState
{
    public FollowingState(Patient patient) : base(patient) { }

    public override void Enter()
    {
        Agent.speed = patient.followingSpeed;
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