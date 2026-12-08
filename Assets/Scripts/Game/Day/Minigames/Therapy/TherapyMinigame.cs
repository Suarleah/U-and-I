using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SocialPlatforms.Impl;
using UnityEngine.UI;

public class TherapyMinigame : MinigameBase
{
    [Header("Lines")]
    public LineRenderer patientLine;
    public LineRenderer playerLine;
    public int pointCount = 5; // how many points make up each wave's curve
    public float displayWidth = 8f; // how wide the wave stretches in local space
    public float scrollSpeed = 2f; // how fast the wave scrolls sideways over time

    [Header("Patient Wave")]
    public float patientAmplitude;
    public float patientFrequency;
    public Vector2 amplitudeRange = new Vector2(0.5f, 3f); // min/max for random target
    public Vector2 frequencyRange = new Vector2(1f, 4f); // min/max for random target

    [Header("Things Player Touches")]
    public Slider amplitudeSlider;
    public Slider frequencySlider;
    public float playerAmplitude;
    public float playerFrequency;

    [Header("Difficulty")]
    public Image timerVisual;
    // How far off still counts as a match, as a fraction of that slider's range (0.15 = within 15% of the range).
    // A fraction instead of raw units, because the sliders use very different scales (amplitude 50 to 340, frequency 0.1 to 0.5).
    public float amplitudeTolerance = 0.15f;
    public float frequencyTolerance = 0.25f;
    public float timeGiven = 20f; // seconds allowed per round
    public float[] timeLeftForRoll = { 0.5f, 0.4f, 0.3f, 0.2f, 0.1f }; // fraction of time left needed for a 6, 5, 4, 3, 2. anything slower is a 1
    [SerializeField] private float scoreTime;

    public override void Open()
    {
        base.Open();

        //I need system for the Singles so it makes me do this :(
        patientAmplitude = UnityEngine.Random.Range(amplitudeRange.x, amplitudeRange.y); // roll a random target amplitude
        patientFrequency = UnityEngine.Random.Range(frequencyRange.x, frequencyRange.y); // roll a random target frequency

        playerAmplitude = amplitudeSlider.value; // will probs just be 0 anyways but whatever
        playerFrequency = frequencySlider.value;

        scoreTime = timeGiven;
    }

    public void OnAmplitudeChanged(Single value)
    {
        playerAmplitude = value; // update player amplitude whenever the slider moves
    }

    public void OnFrequencyChanged(Single value)
    {
        playerFrequency = value; // update player frequency whenever the slider moves
    }

    void Update()
    {
        float phase = Time.time * scrollSpeed; // constantly increasing becaus time count up :D

        PlotWave(patientLine, patientAmplitude, patientFrequency, phase); // redraw the target wave every frame
        PlotWave(playerLine, playerAmplitude, playerFrequency, phase); // redraw the player wave every frame

        scoreTime -= Time.deltaTime;
        if (scoreTime <= 0f)
        {
            scoreTime = 0f;
            CheckMatch();
        }
        timerVisual.fillAmount = scoreTime / timeGiven;
    }

    private void PlotWave(LineRenderer line, float amplitude, float frequency, float phase)
    {
        line.positionCount = pointCount;

        for (int i = 0; i < pointCount; i++)
        {
            float t = (float)i / (pointCount - 1); // 0 to 1 normalized
            float screenX = t * displayWidth; // screen position 0 to ~1500
            float y = amplitude * Mathf.Sin((frequency * t * Mathf.PI * 2f) + phase); // frequency=cycles(s waves) visible on screen

            line.SetPosition(i, new Vector3(screenX, y, 0f));
        }
    }


    public void ResetSliders()
    {
        amplitudeSlider.value = 0;
        frequencySlider.value = 0;
    }
    public void CheckMatch()
    {
        float ampRange = Mathf.Max(0.0001f, amplitudeRange.y - amplitudeRange.x);
        float freqRange = Mathf.Max(0.0001f, frequencyRange.y - frequencyRange.x);
        bool ampMatch = Mathf.Abs(playerAmplitude - patientAmplitude) <= amplitudeTolerance * ampRange; // check amplitude closeness
        // if they are within amplitudeTolerance (a fraction of the slider's range) of each other, they did it!!!
        bool freqMatch = Mathf.Abs(playerFrequency - patientFrequency) <= frequencyTolerance * freqRange; // check frequency closeness

        if (ampMatch && freqMatch) // both need to be within tolerance to pass
        {
            Debug.Log("Close enough");
            

            float timeLeft = scoreTime / timeGiven;
            for (int i = 0; i < timeLeftForRoll.Length; i++)
            {
                if (timeLeft >= timeLeftForRoll[i])
                {
                    OnGameResult(6 - i); // 6 for the fastest, then 5, 4...
                    return;
                }
            }
            OnGameResult(1); // matched, but slowly (or right as time ran out)
            return;
        }
        else if (scoreTime == 0)
        {
            OnGameResult(0); // fail
        }
    }

    public void OnGameResult(int result)
    {
        Debug.Log(result);

        Finish(result);
    }

    public override void Configure(Patient patient)
    {
        TherapySettings s = patient.GetTherapySettings();
        timeGiven = s.timeGiven;
        amplitudeTolerance = s.amplitudeTolerance;
        frequencyTolerance = s.frequencyTolerance;
    }
}