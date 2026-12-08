using static PatientInteractions;

// The baseline patient. Uses every default state and hook.
public class PatientZero : Patient
{
    protected override void DefineInteractions()
    {
        
        // Each line: outcomes for rolls 1 through 6. Numbers(credits, patience, playerHealth).
        DefineInteraction(Lobotomy,      Numbers(25, -70, -60), Numbers(30, -50, -40), Numbers(40, -40, -30), Numbers(45, -30, -20), Numbers(55, -20, -10), Numbers(70, -10, -10));
        DefineInteraction(Observe,       Numbers(15, -20, -20), Numbers(15, -10, -10), Numbers(25, 0, -10), Numbers(25, 0, 0), Numbers(30, 10, 0), Numbers(40, 10, 0));
        DefineInteraction(Bribe,         Numbers(10, -30, -15), Numbers(10, -20, 0),   Numbers(10, -10, 0), Numbers(10, 0, 0),    Numbers(10, 5, 5),    Numbers(10, 10, 10));
        DefineInteraction(Therapy,       Numbers(10, 0, -20), Numbers(15, 10, -10), Numbers(15, 20, 0), Numbers(25, 20, 0), Numbers(25, 30, 0), Numbers(30, 40, 0));
        DefineInteraction(ElectricChair, Numbers(25, -60, -60), Numbers(30, -50, -50), Numbers(40, -40, -40), Numbers(40, -30, -30), Numbers(45, -20, -20), Numbers(60, -10, -10));
    }
}