using static PatientInteractions;

// The baseline patient. Uses every default state and hook.
public class PatientZero : Patient
{
    protected override void DefineInteractions()
    {
        
        // Each line: outcomes for rolls 1 through 6. Numbers(credits, patience, playerHealth).
        DefineInteraction(Lobotomy,      Numbers(15, -35, -30), Numbers(20, -25, -20), Numbers(25, -20, -15), Numbers(30, -15, -10), Numbers(35, -10, -5), Numbers(45, -5, -5));
        DefineInteraction(Observe,       Numbers(10, -10, -10), Numbers(10, -5, -5), Numbers(15, 0, -5), Numbers(15, 0, 0), Numbers(20, 5, 0), Numbers(25, 5, 0));
        DefineInteraction(Bribe,         Numbers(10, -30, -15), Numbers(10, -20, 0),   Numbers(10, -10, 0), Numbers(10, 0, 0),    Numbers(10, 5, 5),    Numbers(10, 10, 10));
        DefineInteraction(Therapy,       Numbers(5, 0, -10), Numbers(10, 5, -5), Numbers(10, 10, 0), Numbers(15, 10, 0), Numbers(15, 15, 0), Numbers(20, 20, 0));
        DefineInteraction(ElectricChair, Numbers(15, -30, -30), Numbers(20, -25, -25), Numbers(25, -20, -20), Numbers(25, -15, -15), Numbers(30, -10, -10), Numbers(40, -5, -5));
    }
}