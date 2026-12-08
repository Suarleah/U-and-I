using System.Collections.Generic;
using FishNet.Connection;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class OperatingTable : Interactable
{
    InputActionAsset MinigameInputs;
    public ConnectWires wiresminigame;
    public TherapyMinigame therapyminigame;
    public ObserveMinigame observeMinigame;
    public LobotomyMinigame lobotomyMinigame;

    public enum Operation
    {
        Observe = 0,
        Therapy = 1,
        Lobotomy = 2,
        Electric_Chair = 3
    }

    public TextMeshProUGUI operationTooltipText;

    public Operation mode;

    // true while any player is mid-minigame on this table
    public readonly SyncVar<bool> inUse = new SyncVar<bool>();

    // local (client side) info about the operation this client is running
    private MinigameBase activeMinigame;
    private Patient operatingPatient;
    private string operatingInteraction;
    public float operatingRange = 20f; // how close the patient must be to the table to operate on

    void Update()
    {
        localOnCD = onCD.Value;
        if (closest)
        {
            c.gameObject.SetActive(true);
            if (Vector2.Distance(gameObject.transform.position, player.transform.position) > 5f)
            {
                closest = false;
            }
        }
        else
        {
            c.gameObject.SetActive(false);
        }

        if (Vector3.Distance(player.transform.position, transform.position) > 10f)
        {
            Close();
        }
        operationTooltipText.text = "press \"E\" to perform " + mode.ToString() + ".";
    }

    public override void Interact()
    {
        if (onCD.Value)
        {
            GiveFeedback("On Cooldown!");
            return;
        }
        if (inUse.Value)
        {
            GiveFeedback("Table in use!");
            return;
        }

        PlayerMovement pm = player.GetComponent<PlayerMovement>();
        Patient patient = pm.followingPatient;
        if (!patient)
        {
            GiveFeedback("No patient following!!");
            return;
        }

        if (Vector2.Distance(patient.transform.position, transform.position) > operatingRange)
        {
            GiveFeedback("Patient too far away!");
            return;
        }

        MinigameBase game = GetMinigame(mode);
        if (!game)
        {
            return;
        }

        operatingPatient = patient;
        operatingInteraction = GetInteractionName(mode);
        activeMinigame = game;

        UIManager.Instance.currentInteraction = this;
        interacting = true;
        pm.canMove = false;

        BeginOperation(patient);

        game.onFinished = OnMinigameFinished;
        game.Configure(patient);
        game.Open();
    }

    // Called by the minigame (through MinigameBase.Finish) with a roll from 1 to 6.
    private void OnMinigameFinished(int roll)
    {
        Patient patient = operatingPatient; // Close() clears these
        string interaction = operatingInteraction;

        activeMinigame = null; // cleared before Close() so Close doesn't treat this as a cancel
        Close();

        if (OperationResultsScreen.Instance) OperationResultsScreen.Instance.Open(patient, interaction, roll);
        SubmitOperationResult(patient, interaction, roll, player);
        GiveFeedback("Rolled a " + roll);
    }

    public override void Close()
    {
        // Closing while a minigame is still open (pressing E, walking away) cancels the operation.
        if (activeMinigame)
        {
            activeMinigame.Cancel();
            activeMinigame = null;
            CancelOperation(operatingPatient);
        }

        operatingPatient = null;
        operatingInteraction = null;
        player.GetComponent<PlayerMovement>().canMove = true;

        closest = false;
        interacting = false;

        if (UIManager.Instance.currentInteraction == this)
        {
            UIManager.Instance.currentInteraction = null;
        }
    }

    // ─────────────────────── Server side ───────────────────────

    [ServerRpc(RequireOwnership = false)]
    private void BeginOperation(Patient patient)
    {
        if (!patient)
        {
            return;
        }
        if (Vector2.Distance(patient.transform.position, transform.position) > operatingRange)
        {
            return;
        }
        if (!patient.StartOperation())
        {
            return;
        }
        inUse.Value = true;
    }

    [ServerRpc(RequireOwnership = false)]
    private void SubmitOperationResult(Patient patient, string interactionName, int roll, GameObject p, NetworkConnection caller = null)
    {
        inUse.Value = false;
        StartCoroutine(goOnCooldown(cooldown));

        if (!patient || !patient.IsBeingOperated)
        {
            ShowResultTarget(caller, new OperationResult { interrupted = true });
            return;
        }

        PlayerStats stats = p ? p.GetComponent<PlayerStats>() : null;
        InventoryManager inv = p ? p.GetComponentInChildren<InventoryManager>() : null;
        Dictionary<ItemSO, int> invBefore = CountInventory(inv);
        HashSet<ItemInteractable> floorBefore = new HashSet<ItemInteractable>(FindObjectsByType<ItemInteractable>(FindObjectsSortMode.None));
        PatientSO so = patient.patientSO;
        float creditsBefore = GameManager.Instance.credits.Value;
        float patienceBefore = patient.patience.Value;
        int healthBefore = stats ? stats.health.Value : 0;
        int notesBefore = so ? PatientManager.Instance.GetResearchLevel(so) : 0;

        // End the operation BEFORE resolving, so an outcome that calls Escape() or
        // ChangeState(...) isn't immediately overwritten by EndOperation.
        patient.EndOperation();
        patient.ResolveInteraction(interactionName, roll, p);
        PatientManager.Instance.RevealNextNote(so); // each completed operation unlocks one more note

        // items: compare the inventory before and after, and look for new items on the floor
        Dictionary<ItemSO, int> dropped = new Dictionary<ItemSO, int>();
        foreach (ItemInteractable item in FindObjectsByType<ItemInteractable>(FindObjectsSortMode.None))
        {
            if (!floorBefore.Contains(item) && item.itemSO) Add(dropped, item.itemSO, 1);
        }
        Dictionary<ItemSO, int> gained = new Dictionary<ItemSO, int>();
        Dictionary<ItemSO, int> lost = new Dictionary<ItemSO, int>();
        Dictionary<ItemSO, int> invAfter = CountInventory(inv);
        HashSet<ItemSO> allItems = new HashSet<ItemSO>(invBefore.Keys);
        allItems.UnionWith(invAfter.Keys);
        foreach (ItemSO item in allItems)
        {
            invBefore.TryGetValue(item, out int before);
            invAfter.TryGetValue(item, out int after);
            if (after > before) Add(gained, item, after - before);
            else if (after < before)
            {
                dropped.TryGetValue(item, out int onFloor);
                int reallyLost = before - after - onFloor; // ones that fell on the floor are listed as dropped instead
                if (reallyLost > 0) Add(lost, item, reallyLost);
            }
        }

        ShowResultTarget(caller, new OperationResult
        {
            itemsGained = ItemList(gained),
            itemsLost = ItemList(lost),
            itemsDropped = ItemList(dropped),
            credits = Mathf.RoundToInt(GameManager.Instance.credits.Value - creditsBefore),
            patienceChange = patient.maxPatience > 0f ? (patient.patience.Value - patienceBefore) / patient.maxPatience : 0f,
            health = stats ? stats.health.Value - healthBefore : 0,
            escaped = patient.IsEscaped,
            noteUnlocked = so && PatientManager.Instance.GetResearchLevel(so) > notesBefore,
        });
    }

    [TargetRpc]
    private void ShowResultTarget(NetworkConnection conn, OperationResult result)
    {
        if (OperationResultsScreen.Instance) OperationResultsScreen.Instance.SetResult(result);
    }

    [ServerRpc(RequireOwnership = false)]
    private void CancelOperation(Patient patient)
    {
        inUse.Value = false;
        if (patient)
        {
            patient.EndOperation(rest: false); // backed out, so it keeps following and doesn't need a break
        }
    }

    // ─────────────────────── Helpers ───────────────────────

    private static Dictionary<ItemSO, int> CountInventory(InventoryManager inv)
    {
        Dictionary<ItemSO, int> counts = new Dictionary<ItemSO, int>();
        if (!inv) return counts;
        foreach (ItemInstance slot in inv.items)
        {
            if (slot != null && slot.definition) Add(counts, slot.definition, slot.count);
        }
        return counts;
    }

    private static void Add(Dictionary<ItemSO, int> counts, ItemSO item, int amount)
    {
        counts.TryGetValue(item, out int n);
        counts[item] = n + amount;
    }

    // "Bandage x2", "Map"
    private static string[] ItemList(Dictionary<ItemSO, int> counts)
    {
        List<string> lines = new List<string>();
        foreach (KeyValuePair<ItemSO, int> kv in counts)
        {
            string itemName = kv.Key.name.Replace("ItemSO", "").Trim(); // BandageItemSO -> Bandage
            lines.Add(kv.Value > 1 ? $"{itemName} x{kv.Value}" : itemName);
        }
        return lines.ToArray();
    }

    private MinigameBase GetMinigame(Operation op)
    {
        switch (op)
        {
            case Operation.Observe:        return observeMinigame;
            case Operation.Therapy:        return therapyminigame;
            case Operation.Lobotomy:       return lobotomyMinigame;
            case Operation.Electric_Chair: return wiresminigame;
        }
        return null;
    }

    private string GetInteractionName(Operation op)
    {
        switch (op)
        {
            case Operation.Observe:        return PatientInteractions.Observe;
            case Operation.Therapy:        return PatientInteractions.Therapy;
            case Operation.Lobotomy:       return PatientInteractions.Lobotomy;
            case Operation.Electric_Chair: return PatientInteractions.ElectricChair;
        }
        return null;
    }

    
}