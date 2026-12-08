using System.Collections.Generic;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;
using System.Collections;

public class CleaningSection : NetworkBehaviour
{
    public List<Door> necessaryDoors; //this section cant be activated unless these doors are already down

    public List<Patient> zonePatients = new List<Patient>(); //list of patients currently in the zone, only has to be known on server

    public List<PlayerStats> zonePlayers = new List<PlayerStats>();

    public readonly SyncVar<bool> activatable = new SyncVar<bool>();

    public Coroutine preparation;

    [SerializeField] private int cleanCost = 30; // credits spent per cleanup

    [Header("Sweep")]
    [SerializeField] private float sweepDuration = 0.8f;
    [SerializeField] private Color sweepColor = new Color(0f, 0f, 0f, 0.85f);
    [SerializeField] private int sweepSortingOrder = 50; // above floor and patients, below UI

    private static Sprite squareSprite; // generated once, shared by every zone
    private bool sweeping; // server only: true while a clean is in progress

    void Update()
    {
        if (!IsServerStarted)
        {
            return;
        }
        //if any of the necessary doors are open, this cant be used
        for (int i = 0; i < necessaryDoors.Count; i++)
        {
            if (necessaryDoors[i] && !necessaryDoors[i].closed.Value)
            {
                if (preparation != null)
                {
                    StopCoroutine(preparation);
                    preparation = null;
                }
                activatable.Value = false;
                return;
            }
        }

        //5 seconds after doors are closed, it can be cleaned. Only start one timer at a time.
        if (preparation == null && !activatable.Value && !sweeping)
        {
            preparation = StartCoroutine(PrepareCleaning(5));
        }
    }

    // source: the security terminal that asked, so failure text shows above it. can be null
    [ServerRpc(RequireOwnership = false)]
    public void CleanUp(Interactable source)
    {
        if (!activatable.Value || sweeping)
        {
            Feedback(source, "Not ready yet!");
            return;
        }
        if (zonePatients.Count <= 0 && zonePlayers.Count <= 0) //if there arent any entities in the zone, it wont be fired
        {
            Feedback(source, "Nothing to clean up!");
            return;
        }
        if (!GameManager.Instance.TrySpendCredits(cleanCost)) //if you dont have enough credits, you cant clean
        {
            Feedback(source, $"Not enough credits! ({cleanCost} needed)");
            return;
        }

        activatable.Value = false;
        PlaySweepVisualAllClients();
        StartCoroutine(ServerSweep());
    }

    [Server]
    private static void Feedback(Interactable source, string text)
    {
        if (source) source.SpawnFeedback(text);
    }

    [Server]
    public IEnumerator PrepareCleaning(int seconds) //zone cant be cleared until all doors have been down for 5 seconds
    {
        yield return new WaitForSeconds(seconds);
        activatable.Value = true;
        preparation = null;
    }

    // ─────────────────────── Sweep ───────────────────────
    // The shadow's leading edge crosses the zone left to right, then its trailing edge follows.
    // Anything inside the dark band gets cleaned. Anyone who makes it out the far side, or slips
    // in behind the trailing edge, survives.

    // Where the dark band is at a given point in the sweep (0 to 1), as world x positions.
    private void GetBandEdges(float p, Bounds b, out float trailX, out float leadX)
    {
        float lead = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(p * 2f));
        float trail = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(p * 2f - 1f));
        trailX = b.min.x + b.size.x * trail;
        leadX = b.min.x + b.size.x * lead;
    }

    [Server]
    private IEnumerator ServerSweep()
    {
        Collider2D zone = GetComponent<Collider2D>();
        if (!zone) yield break;
        Bounds b = zone.bounds;

        sweeping = true;
        float t = 0f;
        while (t < sweepDuration)
        {
            t += Time.deltaTime;
            GetBandEdges(Mathf.Clamp01(t / sweepDuration), b, out float trailX, out float leadX);

            // Copy the lists first: Contain() can move a patient out of the trigger,
            // which removes it from zonePatients while we're looping.
            foreach (Patient patient in new List<Patient>(zonePatients))
            {
                if (patient && InBand(patient.transform.position.x, trailX, leadX))
                {
                    patient.Contain();
                    zonePatients.Remove(patient);
                }
            }
            foreach (PlayerStats player in new List<PlayerStats>(zonePlayers))
            {
                if (player && !player.isDead.Value && InBand(player.transform.position.x, trailX, leadX))
                {
                    player.Die();
                }
            }
            yield return null;
        }
        sweeping = false;
    }

    private static bool InBand(float x, float trailX, float leadX) => x >= trailX && x <= leadX;

    [ObserversRpc(RunLocally = true)]
    private void PlaySweepVisualAllClients()
    {
        StartCoroutine(SweepVisual());
    }

    private IEnumerator SweepVisual()
    {
        Collider2D zone = GetComponent<Collider2D>();
        if (!zone) yield break;
        Bounds b = zone.bounds;

        if (!squareSprite)
        {
            Texture2D tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            squareSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        }

        GameObject shadow = new GameObject("CleaningSweep");
        SpriteRenderer sr = shadow.AddComponent<SpriteRenderer>();
        sr.sprite = squareSprite;
        sr.color = sweepColor;
        sr.sortingOrder = sweepSortingOrder;

        float t = 0f;
        while (t < sweepDuration)
        {
            t += Time.deltaTime;
            GetBandEdges(Mathf.Clamp01(t / sweepDuration), b, out float trailX, out float leadX);
            shadow.transform.position = new Vector3((trailX + leadX) * 0.5f, b.center.y, 0f);
            shadow.transform.localScale = new Vector3(Mathf.Max(leadX - trailX, 0.001f), b.size.y, 1f);
            yield return null;
        }
        Destroy(shadow);
    }

    // ─────────────────────── Zone tracking ───────────────────────

    //[Server]
    private void OnTriggerEnter2D(Collider2D other) {
        if (!IsServerStarted)
        {
            return;
        }
        Patient patient = other.gameObject.GetComponent<Patient>();
        if (patient && !zonePatients.Contains(patient))
        {
            zonePatients.Add(patient);
        }
        PlayerStats player = other.gameObject.GetComponent<PlayerStats>();
        if (player && !zonePlayers.Contains(player))
        {
            zonePlayers.Add(player);
        }
    }

    //[Server]
    private void OnTriggerExit2D(Collider2D other) {
        if (!IsServerStarted)
        {
            return;
        }
        Patient patient = other.gameObject.GetComponent<Patient>();
        if (patient)
        {
            zonePatients.Remove(patient);
        }
        PlayerStats player = other.gameObject.GetComponent<PlayerStats>();
        if (player)
        {
            zonePlayers.Remove(player);
        }
    }
}