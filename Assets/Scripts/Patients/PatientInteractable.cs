using UnityEngine;
using FishNet.Object;

// Lets a player start or stop having this patient follow them (E key, or the button in PatientInfoPanel).
// The server decides and syncs it through Patient.follower, so it works the same for host and clients.
public class PatientInteractable : Interactable
{
    public Patient self;

    public override void Interact()
    {
        ToggleFollow();
    }

    // Also called by PatientInfoPanel's follow button
    public void ToggleFollow()
    {
        RequestToggleFollow(player.GetComponent<PlayerMovement>());
    }

    [ServerRpc(RequireOwnership = false)]
    private void RequestToggleFollow(PlayerMovement requester)
    {
        if (!requester || Patient.IsDead(requester.gameObject)) return;
        if (self.IsEscaped || self.IsBeingOperated) return;

        if (self.followingPlayer == requester.gameObject) // already following you, so stop
        {
            self.SetFollower(null);
            SpawnFeedback("Stopped Following!");
            return;
        }

        if (self.resting.Value) // just had an operation
        {
            SpawnFeedback($"Needs a break! ({Mathf.CeilToInt(self.RestTimeLeft)}s)");
            return;
        }

        // one follower per player: drop whoever was following you before
        Patient previous = Patient.FindFollowing(requester.NetworkObject);
        if (previous) previous.SetFollower(null);

        self.SetFollower(requester); // takes it over if it was following someone else
        SpawnFeedback("Started Following!");
    }

    public void Update()
    {
        localOnCD = onCD.Value;
        if (closest)
        {
            c.gameObject.SetActive(true);
            if (Vector2.Distance(transform.position, player.transform.position) > 5f)
            {
                closest = false;
            }
        }
        else
        {
            c.gameObject.SetActive(false);
        }
    }

    public override void Close()
    {
        closest = false;
        interacting = false;
    }
}
