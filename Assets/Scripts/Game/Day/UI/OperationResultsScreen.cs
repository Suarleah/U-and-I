using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Shown after a minigame. Stays up until the player closes it (Continue, E, or Escape).
// Opens right away with the roll, then SetResult fills in what happened when the server reports back.
public class OperationResultsScreen : MonoBehaviour
{
    public static OperationResultsScreen Instance;

    public Canvas canvas;
    public InputActionAsset inputAsset;  // same asset Interactable uses (for the E key)
    public TextMeshProUGUI titleText;    // "Lobotomy on Boo"
    public TextMeshProUGUI rollText;     // the big number
    public Image rollDie;                // optional die art
    public Sprite[] dieFaces;            // 6 sprites, roll 1 first
    public TextMeshProUGUI gradeText;
    public string[] grades = { "Awful", "Poor", "Poor", "Good", "Good", "Perfect" };
    public TextMeshProUGUI detailsText;  // Rich Text on
    public Button closeButton;
    public Color goodColor = new Color(0.4f, 1f, 0.4f);
    public Color badColor = new Color(1f, 0.4f, 0.4f);
    public float bigPatienceChange = 0.25f; // a change this big (fraction of max patience) counts as "much" calmer / more agitated

    private InputAction interactAction;
    private bool openedThisFrame;

    public bool IsOpen => canvas.enabled;

    void Awake()
    {
        Instance = this;
        if (!canvas) canvas = GetComponent<Canvas>();
        interactAction = inputAsset.FindAction("Interact");
        closeButton.onClick.AddListener(Close);
        canvas.enabled = false;

        // the list can get long (items), so shrink the text to fit instead of overflowing the panel
        detailsText.enableAutoSizing = true;
        detailsText.fontSizeMax = detailsText.fontSize;
        detailsText.fontSizeMin = 14f;
    }

    public void Open(Patient patient, string interactionName, int roll)
    {
        PatientSO so = patient ? patient.GetSO() : null;
        titleText.text = so ? $"{interactionName} on {so.namee}" : interactionName;
        rollText.text = $"{roll}/6";
        if (rollDie && dieFaces != null && dieFaces.Length >= roll) rollDie.sprite = dieFaces[roll - 1];
        gradeText.text = grades[Mathf.Clamp(roll - 1, 0, grades.Length - 1)];
        detailsText.text = "...";

        canvas.enabled = true;
        openedThisFrame = true;
        UIManager.Instance.modalOpen = true;
        SetMovement(false);
    }

    public void SetResult(OperationResult r)
    {
        if (r.interrupted)
        {
            detailsText.text = "The patient got away before you finished.";
            return;
        }

        // only lines for things that actually happened
        StringBuilder sb = new StringBuilder();
        AddLine(sb, "Credits", r.credits);
        if (r.escaped) sb.AppendLine(Colored("The patient escaped!", badColor));
        else AddMood(sb, r.patienceChange);
        AddLine(sb, "Health", r.health);
        AddItems(sb, "Items gained", r.itemsGained, goodColor);
        AddItems(sb, "Items lost", r.itemsLost, badColor);
        AddItems(sb, "Dropped on the floor", r.itemsDropped, Color.white);
        if (r.noteUnlocked) sb.AppendLine("New note in your notebook");

        detailsText.text = sb.Length > 0 ? sb.ToString() : "Nothing changed.";
    }

    void Update()
    {
        if (!IsOpen) return;
        if (openedThisFrame) // don't let the input that ended the minigame also close this
        {
            openedThisFrame = false;
            return;
        }
        if (interactAction.WasPerformedThisFrame() || Keyboard.current.escapeKey.wasPressedThisFrame) Close();
    }

    public void Close()
    {
        canvas.enabled = false;
        UIManager.Instance.modalOpen = false;
        SetMovement(true);
    }

    private void SetMovement(bool canMove)
    {
        PlayerMovement me = PlayerMovement.LocalInstance;
        if (!me) return;
        me.canMove = canMove;
        if (!canMove) me.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero; // canMove alone leaves the last velocity on
    }

    private void AddLine(StringBuilder sb, string label, int amount)
    {
        if (amount == 0) return;
        string sign = amount > 0 ? "+" : "";
        sb.AppendLine($"{label}: {Colored(sign + amount, amount > 0 ? goodColor : badColor)}");
    }

    // patience is deliberately vague: players only get a feel for it
    private void AddMood(StringBuilder sb, float change)
    {
        if (Mathf.Abs(change) < 0.01f) return;
        string text = change >= bigPatienceChange ? "Seems much calmer"
                    : change > 0f ? "Seems a little calmer"
                    : change <= -bigPatienceChange ? "Seems much more agitated"
                    : "Seems a little more agitated";
        sb.AppendLine(Colored(text, change > 0f ? goodColor : badColor));
    }

    private void AddItems(StringBuilder sb, string label, string[] items, Color color)
    {
        if (items == null || items.Length == 0) return;
        sb.AppendLine($"{label}: {Colored(string.Join(", ", items), color)}");
    }

    private static string Colored(string s, Color c) => $"<color=#{ColorUtility.ToHtmlStringRGB(c)}>{s}</color>";
}
