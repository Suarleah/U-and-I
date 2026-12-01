using UnityEngine;


//this is a scriptable object for each patient, for storing their data/info/descriptions
[CreateAssetMenu(fileName = "PatientSO", menuName = "Scriptable Objects/PatientSO")]
public class PatientSO : ScriptableObject
{
    public GameObject prefab;
    public int id; // useful for finding the right patient
    public string namee; // the name of the patient, two "e"s so it doesnt hide Object.name

    public string desc; // a brief description of what the patient is for when the players are voting
    public Sprite myPhoto; // Image of the patient that shows up when voting



    //these are the logs that they will unlock. We'll probably implement them in another way, but these are here temporarily.
    public string log1;
    public string log2;
    public string log3;
    public string log4;
    public string log5;

    public int LogCount => 5;

    // n is 0-based: 0 = log1, 4 = log5
    public string GetLog(int n)
    {
        switch (n)
        {
            case 0: return log1;
            case 1: return log2;
            case 2: return log3;
            case 3: return log4;
            case 4: return log5;
        }
        return null;
    }



}