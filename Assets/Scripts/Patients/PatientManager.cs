using UnityEngine;
using System.Collections.Generic;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using FishNet.Managing.Scened;
using FishNet;

//this is a script to keep track of patients which the players have accumulated so far
public class PatientManager : NetworkBehaviour
{
    public static PatientManager Instance;
    public List<PatientSO> allPatients; //all patients that exist in the game

    public List<PatientSO> currentPatients; //patients the players currently have

    public List<PatientSO> unusedPatients; //patients the players do not currently have
    private List<PatientSO> availPatients; //used only for the GetRandomUnusedPatients method, keeps track of which patients are being selected as well (so that they dont have the same option repeated)

    public readonly SyncList<int> spawnedPatients = new SyncList<int>();  //list of patients spawned in the game

    public List<Patient> localSpawnedPatients = new List<Patient>(); //just for testing purposes

    // How many notes have been unlocked per patient, keyed by index in allPatients. Synced for the patient menu. Persists across days.
    public readonly SyncDictionary<int, int> notesRevealed = new SyncDictionary<int, int>();

    // The players' lineup, as indexes into allPatients. Synced so every notebook can build its pages from it,
    // including notebooks that didn't exist yet when a patient was added (like the starting patients, picked in the lobby).
    public readonly SyncList<int> lineup = new SyncList<int>();

    [Header("Starting lineup")]
    public PatientSO startingPatient; // the only patient in the lineup before the first vote. leave empty to use the patient named "PatientZero"


    [Header("First escape stagger")]
    public float firstEscapeMin = 45f; // earliest first escape, in seconds into the day
    public float escapeSpacing = 20f;  // gap between first escapes
    public float escapeJitter = 4f;    // random extra so it isn't clockwork

    private void Awake()
    {
        Instance = this;
        unusedPatients.AddRange(allPatients);
        availPatients = new List<PatientSO>();
    }

    public override void OnStartClient()
    {
        base.OnStartClient();

        // This ensures the object is fully initialized on the network 
        // before you read from or write to SyncVars/SyncObjects
        lineup.OnChange += OnLineupChange;
        SyncNotebookPages();
    }

    private void OnLineupChange(SyncListOperation op, int index, int oldItem, int newItem, bool asServer)
    {
        if (!asServer) SyncNotebookPages();
    }

    // Makes sure the local player's notebook has a page for every patient in the lineup, with every note unlocked so far.
    // Safe to call any number of times: called when the lineup changes and when the local player spawns.
    public void SyncNotebookPages()
    {
        NotebookManager notebook = PlayerMovement.LocalInstance ? PlayerMovement.LocalInstance.myNotebook : null;
        if (!notebook) return;

        foreach (int idx in lineup)
        {
            if (idx < 0 || idx >= allPatients.Count) continue;
            PatientSO patient = allPatients[idx];
            if (notebook.HasPage(patient)) continue;

            notebook.CreatePage(patient);
            notesRevealed.TryGetValue(idx, out int count); // catch up on notes unlocked before this page existed
            for (int i = 0; i < count && i < patient.LogCount; i++)
            {
                string log = patient.GetLog(i);
                if (!string.IsNullOrWhiteSpace(log)) notebook.AddInfoToPatient(patient, log);
            }
        }
    }

    public override void OnStartServer()
    {
        base.OnStartServer();
        if (IsServerInitialized)
        {
            // the lineup starts with Patient Zero only. the vote before day 1 (the lobby loads PT-Vote first)
            // then offers 3 of the others, so day 1 has 2 patients
            PatientSO first = startingPatient ? startingPatient : allPatients.Find(p => p && p.namee == "PatientZero");
            if (first) selectPatient(first);
            else Debug.LogWarning("No starting patient set and no patient named PatientZero, the lineup starts empty.");
        }
        spawnedPatients.OnChange += OnSpawnedPatientsChange;
        FishNet.InstanceFinder.NetworkManager.SceneManager.OnLoadEnd += OnLoadEnd;

    }

    private void OnSpawnedPatientsChange(SyncListOperation op, int index, int oldItem, int newItem, bool asServer)
    {

        for (int i = 0; i < spawnedPatients.Count; i++)
        {
            if (localSpawnedPatients.Count <= i)
            {
                localSpawnedPatients.Add(GetPatientFromId(spawnedPatients[i]));
            }
            else
            {
                localSpawnedPatients[i] = GetPatientFromId(spawnedPatients[i]);
            }

        }
    }

    [Server] // This call only be done on the server, and it automatically does because it subscribe to ebvent :D
    public void OnLoadEnd(SceneLoadEndEventArgs args)
    {
        if (!IsServerInitialized)
        {
            return;
        }
        string targetSceneName = "entity test scene";

        foreach (UnityEngine.SceneManagement.Scene scene in args.LoadedScenes)
        {
            if (scene.name == targetSceneName)
            {
                SpawnAllPatients();
            }
            if (scene.name == "PT-Game")
            {
                SpawnAllPatients();
            }
        }

    }

    public List<PatientSO> getRandomUnusedPatients(int count) //gets x patients that the players dont currently have
    {
        if (count >= unusedPatients.Count)
        {
            count = unusedPatients.Count; //hopefully will never happen, but if there arent enough unusedpatients left in the pool theyll just have less to choose from
        }

        List<PatientSO> ret = new List<PatientSO>();
        if (count == 0)
        {
            return ret;//hopefully will never happen, but if there arent 0 unusedpatients left in the pool they will just have no option (automatically proceed)
        }
        availPatients.Clear(); // otherwise leftovers from earlier days can repeat or offer owned patients
        availPatients.AddRange(unusedPatients);


        for (int i = 0; i < count; i++)
        {
            int r = Random.Range(0, availPatients.Count);
            ret.Add(availPatients[r]);

            availPatients.Remove(availPatients[r]);
        }
        Debug.Log(ret);
        return ret;
    }

    [Server]
    public void selectPatient(PatientSO patient)
    {
        currentPatients.Add(patient);
        unusedPatients.Remove(patient);

        lineup.Add(allPatients.IndexOf(patient)); // every notebook adds a page for it (see SyncNotebookPages). operations unlock its notes
    }

    // Call after a completed operation. Unlocks the next note for this patient, if any are left.
    [Server]
    public void RevealNextNote(PatientSO patient)
    {
        if (!patient) return; // patients spawned mid-day have no SO

        int idx = allPatients.IndexOf(patient);
        notesRevealed.TryGetValue(idx, out int count);
        // skip empty logs so an unwritten log3 doesn't eat an operation
        while (count < patient.LogCount && string.IsNullOrWhiteSpace(patient.GetLog(count)))
        {
            count++;
        }
        if (count >= patient.LogCount)
        {
            notesRevealed[idx] = count;
            return; // everything is already known
        }

        RpcAddNotebookInfo(idx, patient.GetLog(count));
        notesRevealed[idx] = count + 1;
    }

    // Notes unlocked for this patient (empty logs don't count). Works on clients.
    public int GetResearchLevel(PatientSO patient)
    {
        int idx = allPatients.IndexOf(patient);
        if (idx < 0 || !notesRevealed.TryGetValue(idx, out int count)) return 0;

        int level = 0;
        for (int i = 0; i < count && i < patient.LogCount; i++)
        {
            if (!string.IsNullOrWhiteSpace(patient.GetLog(i))) level++;
        }
        return level;
    }

    // Notes that exist for this patient
    public static int GetResearchMax(PatientSO patient)
    {
        int max = 0;
        for (int i = 0; i < patient.LogCount; i++)
        {
            if (!string.IsNullOrWhiteSpace(patient.GetLog(i))) max++;
        }
        return max;
    }

    [ObserversRpc]
    private void RpcAddNotebookInfo(int patientIndex, string info)
    {
        if (PlayerMovement.LocalInstance != null)
        {
            PlayerMovement.LocalInstance.myNotebook.AddInfoToPatient(allPatients[patientIndex], info);
        }
    }

    public List<Patient> GetAllSpawnedPatients()
    {
        List<Patient> result = new List<Patient>();
        foreach (int id in spawnedPatients)
        {
            Patient patient = GetPatientFromId(id);
            if (patient)
            {
                result.Add(patient);
            }
        }
        return result;
    }

    [Server]
    public void SpawnAllPatients() //only call to reset
    {
        spawnedPatients.Clear();

        // shuffled order, so a different patient goes first each day
        List<int> order = new List<int>();
        for (int i = 0; i < currentPatients.Count; i++) order.Insert(Random.Range(0, order.Count + 1), i);

        for (int i = 0; i < currentPatients.Count; i++)
        {
            Patient p = SpawnPatient(i);
            if (!p || p.patienceDecay <= 0f) continue;

            // pick when this patient should first escape, then hold its patience until the drain would land there
            float target = firstEscapeMin + order.IndexOf(i) * escapeSpacing + Random.Range(0f, escapeJitter);
            p.drainDelay = Mathf.Max(0f, target - p.maxPatience / p.patienceDecay);
        }
    }

    [Server]
    public void DespawnPatient(Patient patient)
    {
        spawnedPatients.Remove(patient.GetComponent<NetworkObject>().ObjectId);
        Despawn(patient);
    }

    [Server]
    public Patient SpawnPatient(int index)
    {
        // walk the floors in order, using however many rooms each one has
        int slot = index;
        FloorManager floor = null;
        foreach (FloorManager f in MapManager.Instance.floors)
        {
            if (slot < f.patientSpawns.Count)
            {
                floor = f;
                break;
            }
            slot -= f.patientSpawns.Count;
        }
        if (!floor)
        {
            Debug.LogError($"No room for patient {index} ({currentPatients[index].namee}). Add a room to a FloorManager.");
            return null;
        }

        GameObject go = Instantiate(currentPatients[index].prefab);
        Patient patient = go.GetComponent<Patient>();
        patient.spawn = floor.patientSpawns[slot];
        patient.roomBounds = floor.patientRooms[slot];
        patient.agent.Warp(patient.spawn.position);
        patient.patientSO = currentPatients[index];
        Spawn(go);
        patient.patientIndex.Value = allPatients.IndexOf(currentPatients[index]);
        spawnedPatients.Add(go.GetComponent<NetworkObject>().ObjectId);
        return patient;
    }

    [Server] // this is for patients which are spawned in during the day, ie: if a patient spawns in other patients
    public void SpawnPatientAt(GameObject patient, Transform trans)
    {
        GameObject go = Instantiate(patient);
        go.transform.position = trans.position;
        Spawn(go);
        spawnedPatients.Add(go.GetComponent<NetworkObject>().ObjectId);
    }


    public Patient GetPatientFromId(int id)
    {
        NetworkObject netObj;
        FishNet.InstanceFinder.NetworkManager.ClientManager.Objects.Spawned.TryGetValue(id, out netObj);

        if (netObj != null)
        {
            return netObj.GetComponent<Patient>();
        }
        return null;
    }


}