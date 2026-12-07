// What one operation did, measured on the server and sent to the player who did it
public struct OperationResult
{
    public bool interrupted;     // the patient left the table before the result was in
    public int credits;
    public float patienceChange; // as a fraction of max patience (0.1 = +10% of max). shown vaguely, never as a number
    public int health;
    public bool escaped;         // this outcome made the patient escape
    public bool noteUnlocked;
    public string[] itemsGained;  // e.g. "Bandage x2", added to your inventory
    public string[] itemsLost;    // taken out of your inventory (not counting ones that ended up on the floor)
    public string[] itemsDropped; // new items on the floor (yours that fell out, or ones the patient dropped)
}
