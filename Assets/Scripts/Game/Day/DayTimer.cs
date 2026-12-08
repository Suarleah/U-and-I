using TMPro;
using UnityEngine;

public class DayTimer : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI text;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        GameManager.Instance.daytime.OnChange += OnChangeTimer;
    }


    void OnChangeTimer(float prev, float next, bool asServer)
    {
        
        text.text = "time: " + Mathf.Max(0, (int)next);
        // the day ending when time runs out is handled by GameManager on the server.
        // doing it here ran it on every machine (twice on the host), which loaded the next scene twice
    }

    void OnDestroy()
    {
        GameManager.Instance.daytime.OnChange -= OnChangeTimer;
    }
}
