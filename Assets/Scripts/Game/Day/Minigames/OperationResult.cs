// What one operation did, measured on the server and sent to the player who did it
public struct OperationResult
{
    public bool interrupted;   // the patient left the table before the result was in
    public int credits;
    public float patience;
    public int health;
    public bool escaped;       // this outcome made the patient escape
    public bool noteUnlocked;
}
