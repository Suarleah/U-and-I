using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Bottom-left panel shown while you're next to a patient. Everything it shows comes from synced values,
// so it reads the same on host and clients.
public class PatientInfoPanel : MonoBehaviour
{
    public static PatientInfoPanel Instance;

    public Canvas canvas;
    public TextMeshProUGUI nameText;

    [Header("Patience")]
    public Image patienceFill;          // Image Type: Filled, Horizontal
    public TextMeshProUGUI patienceText;
    public Gradient patienceColors;     // left = empty (red), right = full (green)

    [Header("Research")]
    public TextMeshProUGUI researchText;
    public Button notebookButton;

    [Header("Following")]
    public TextMeshProUGUI followStatusText;
    public Button followButton;
    public TextMeshProUGUI followButtonLabel;

    private PatientInteractable target;

    void Awake()
    {
        Instance = this;
        if (!canvas) canvas = GetComponent<Canvas>();
        notebookButton.onClick.AddListener(OpenNotebook);
        followButton.onClick.AddListener(ToggleFollow);
        target = null;
        canvas.enabled = false;
    }

    // Called every frame by UIManager with the closest patient in range, or null
    public void Show(PatientInteractable patient)
    {
        if (patient == target) return;
        target = patient;
        canvas.enabled = patient != null;
        if (patient) Refresh();
    }

    void Update()
    {
        if (target) Refresh();
        else if (canvas.enabled) canvas.enabled = false; // patient despawned while shown
    }

    private void Refresh()
    {
        Patient p = target.self;
        PatientSO so = p.GetSO();
        PlayerMovement me = PlayerMovement.LocalInstance;

        if (nameText) nameText.text = so ? so.namee : p.name;

        // patience
        float max = Mathf.Max(1f, p.maxPatience);
        float fraction = Mathf.Clamp01(p.patience.Value / max);
        patienceFill.fillAmount = fraction;
        patienceFill.color = patienceColors.Evaluate(fraction);
        patienceText.text = $"Patience {Mathf.CeilToInt(p.patience.Value)} / {Mathf.RoundToInt(max)}";

        // research
        int level = so && PatientManager.Instance ? PatientManager.Instance.GetResearchLevel(so) : 0;
        int total = so ? PatientManager.GetResearchMax(so) : 0;
        researchText.text = $"Research {level} / {total}";
        notebookButton.interactable = so != null;

        // following
        GameObject leader = p.followingPlayer;
        bool mine = me && leader == me.gameObject;
        bool onTable = p.operatedSync.Value;

        if (onTable) followStatusText.text = "On the operating table";
        else if (mine) followStatusText.text = "Following you";
        else if (leader) followStatusText.text = "Following " + leader.GetComponent<PlayerStats>().playerName.Value;
        else followStatusText.text = "In its room";

        followButton.interactable = !onTable && me && !me.stats.isDead.Value;
        followButtonLabel.text = mine ? "Unfollow" : leader ? "Take over" : "Follow";
    }

    private void OpenNotebook()
    {
        if (!target || PlayerMovement.LocalInstance == null) return;
        PatientSO so = target.self.GetSO();
        if (so) PlayerMovement.LocalInstance.myNotebook.OpenPageFor(so);
    }

    private void ToggleFollow()
    {
        if (target) target.ToggleFollow();
    }
}
