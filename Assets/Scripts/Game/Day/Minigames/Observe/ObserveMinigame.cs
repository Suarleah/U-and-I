using System.Collections.Generic;
using GameKit.Dependencies.Utilities;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class ObserveMinigame : MinigameBase
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    
    [Header("Minigame")]
    public static ObserveMinigame Instance;
    public Camera cam;

    public Vector3 mousePos;
    public int score; //the final score

    public float parTime = 10f;          // finishing at or under this is a 6
    public float secondsPerRollLost = 3f; // each this-many seconds over par drops the roll by 1
   
    public float timer = 0f;
    public float scoreToFinish = 10f; // fake score needed to end the minigame

    [Header("Observation Meter")]
    public Image observationMeter;    // Image Type: Filled (Horizontal, or Radial 360 around the spotlight)
    public float meterSmoothing = 10f;
    public Color meterColor = Color.white;
    public Color meterLitColor = new Color(1f, 0.85f, 0.3f);
    private float meterDisplay;

    [Header("Difficulty Modifiers")]
    public float spotlightSize;
    public float spotlightFollowSpeed = 6f; // higher = faster
    public float patientSpeed = 200f; // how fast targets wander, in canvas units per second
    public Vector2 wanderInterval = new Vector2(1f, 3f); // min/max seconds before a target picks a new spot
    
    //the score points under here are "fake score". basically once it reaches a final amount, itll end the minigame, but your score is based on your time
    public float scorePerSecond = 1f; //how mcuh score the target gives per second 
    [SerializeField] private float fakescore = 0;


    [Header("Wander")]
    public RectTransform wanderArea; // observetargets stay inside this. leave empty to use the whole canvas

    [Header("Spotlight")]
    public RectTransform cursorUI; 
    private Animator spotlightAnim;
    public RectTransform canvasRect;

     private bool snapSpotlight;        // snap to the mouse on the first frame after opening

    [Header("Target Pointer")]
    public RectTransform targetPointer;  // triangle Image. hidden while any target is in the spotlight
    public float pointerArtAngle = 90f;  // which way the triangle art points: 90 = up, -90 = down, 0 = right
    public float pointerPadding = 25f;   // canvas units between the spotlight's edge and the triangle

    void Awake()
    {
        Instance = this; // set the singleton so other scripts can grab this easily
        if (wanderArea == null) wanderArea = canvasRect; // default to the whole canvas

        spotlightAnim = cursorUI.GetComponent<Animator>(); // grab the animator off the cursor UI
        cursorUI.localScale = new Vector3(spotlightSize, spotlightSize, spotlightSize);
        timer = 0f;

        
        //gameObject.SetActive(false); // start off disabled until the minigame is opened
    }

    public override void Open()
    {
        base.Open();

        score = 0;
        fakescore = 0f;
        snapSpotlight = true; // so the spotlight doesn't fly in from wherever it was last time
        timer = 0f;
        meterDisplay = 0f;
        if (observationMeter) observationMeter.fillAmount = 0f;
    }

        void Update()
    {
        timer += Time.deltaTime;
        UpdateMeter();
        if (cursorUI == null || canvasRect == null || cam == null) 
        {
            return;
        }

        if (!RectTransformUtility.ScreenPointToWorldPointInRectangle(canvasRect, Mouse.current.position.ReadValue(), cam, out Vector3 mouseWorld))
        {
            SetAllLit(false); // mouse off screen = spotlight isn't on anything
            return; // if mouse not on screen
        }

        mousePos = mouseWorld; // save the mouse's world position for other scripts to use

        if (snapSpotlight)
        {
            cursorUI.position = mousePos;
            snapSpotlight = false;
        }
        else
        {
            // follows cursor inexactly instead
            float t = 1f - Mathf.Exp(-spotlightFollowSpeed * Time.deltaTime);
            cursorUI.position = Vector3.Lerp(cursorUI.position, mousePos, t);
        }

        CheckSpotlight();
        UpdatePointer();
    }

    private Vector3 SpotlightCenter() => cursorUI.TransformPoint(cursorUI.rect.center); // works even if the pivot isn't centered

    // lossyScale already includes spotlightSize (set in Configure) and animator scaling
    private float SpotlightRadius() => Mathf.Min(cursorUI.rect.width, cursorUI.rect.height) * 0.5f * cursorUI.lossyScale.x;

    // checks every target against the spotlight circle
    void CheckSpotlight()
    {
        Vector3 center = SpotlightCenter();
        float radius = SpotlightRadius();

        var targets = ObserveMinigameTarget.All;
        for (int i = targets.Count - 1; i >= 0; i--)
        {
            if (i >= targets.Count) continue; // a target got disabled during a callback
            targets[i].SetLit(targets[i].OverlapsCircle(center, radius));
        }
    }

    // Puts the triangle just outside the spotlight's edge, pointing at the nearest target, so finding it isn't luck
    void UpdatePointer()
    {
        if (!targetPointer) return;

        Vector3 center = SpotlightCenter();
        ObserveMinigameTarget nearest = null;
        float best = float.MaxValue;
        foreach (ObserveMinigameTarget t in ObserveMinigameTarget.All)
        {
            float d = (t.transform.position - center).sqrMagnitude;
            if (d < best)
            {
                best = d;
                nearest = t;
            }
        }

        bool show = nearest != null && !AnyTargetLit();
        if (targetPointer.gameObject.activeSelf != show) targetPointer.gameObject.SetActive(show);
        if (!show) return;

        // work in the canvas's own space so it's right whatever the canvas scale or camera
        Vector2 c = canvasRect.InverseTransformPoint(center);
        Vector2 dir = ((Vector2)canvasRect.InverseTransformPoint(nearest.transform.position) - c).normalized;
        float radius = SpotlightRadius() / canvasRect.lossyScale.x;

        targetPointer.position = canvasRect.TransformPoint(c + dir * (radius + pointerPadding));
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        targetPointer.rotation = canvasRect.rotation * Quaternion.Euler(0f, 0f, angle - pointerArtAngle);
    }

    void SetAllLit(bool lit)
    {
        var targets = ObserveMinigameTarget.All;
        for (int i = targets.Count - 1; i >= 0; i--)
        {
            if (i >= targets.Count) continue;
            targets[i].SetLit(lit);
        }
    }

        public void AddScore(float amount)
    {
        fakescore += amount;
        if (fakescore > scoreToFinish)
        {
            float over = Mathf.Max(0f, timer - parTime);
            OnGameResult(6 - Mathf.FloorToInt(over / secondsPerRollLost));
        }
    }

    public void OnGameResult(int result)
    {
        Finish(result);
    }

    private void UpdateMeter()
    {
        if (observationMeter == null) return;

        float target = Mathf.Clamp01(fakescore / scoreToFinish);
        meterDisplay = Mathf.Lerp(meterDisplay, target, 1f - Mathf.Exp(-meterSmoothing * Time.deltaTime));
        observationMeter.fillAmount = meterDisplay;
        observationMeter.color = AnyTargetLit() ? meterLitColor : meterColor;
    }

    private bool AnyTargetLit()
    {
        foreach (ObserveMinigameTarget t in ObserveMinigameTarget.All)
        {
            if (t.IsLit) return true;
        }
        return false;
    }

        public override void Configure(Patient patient)
    {
        ObserveSettings s = patient.GetObserveSettings();
        spotlightSize = s.spotlightSize;
        spotlightFollowSpeed = s.spotlightFollowSpeed;
        patientSpeed = s.patientSpeed;
        wanderInterval = s.wanderInterval;
        parTime = s.parTime;
        secondsPerRollLost = s.secondsPerRollLost;

        cursorUI.localScale = new Vector3(spotlightSize, spotlightSize, spotlightSize); // Awake only does this once
    }
}

