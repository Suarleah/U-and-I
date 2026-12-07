using UnityEngine;
using FishNet;
using FishNet.Object;
using System;

public class UIManager : MonoBehaviour
{
    public GameObject player;
    public Interactable currentInteraction; //the interactable that is currently being interacted with, if any (mostly because interactables can be spawned in, the UImanager must keep track of this)

    public static UIManager Instance;

    public bool modalOpen; // true while a screen that blocks interacting is up (operation results)
    public Canvas OperatingRoomCanvas;
    public Canvas MinimapCanvas;
    public Interactable bottomLeftCornerInteraction; // some interaction UIs (patient canvas, operatingroomswitcher canvas) use the bottom left space, and shouldnt overlap 



    //public Canvas c;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        player = FishNet.InstanceFinder.ClientManager.Connection.FirstObject.gameObject;
        Instance = this;
    }

    // Update is called once per frame
    void Update()
    {
        ProximityUICheck();
            
    }

    public void Close()
    {
        if (currentInteraction)
        {
            currentInteraction.Close();
        }
    }

    
    public void UIButtonPressed(PatientInteractionInfo info) //info is usually just the button name, 
    {
        if (currentInteraction)
        {
            currentInteraction.UIButtonPressed(info);
        } else if (bottomLeftCornerInteraction)
        {   
            bottomLeftCornerInteraction.UIButtonPressed(info);
        }
        
    }

    public void UIButtonPressed(string info) //info is usually just the button name, 
    {
        if (currentInteraction)
        {
            currentInteraction.UIButtonPressed(info);
        } else if (bottomLeftCornerInteraction)
        {   
            bottomLeftCornerInteraction.UIButtonPressed(info);
        }
        
    }


    //some objects have UI popups when you're near them. This checks nearby objects and displays the UI of the nearest one within a certain range.
    void ProximityUICheck()
    {
        // everything starts hidden each frame. the closest interactable turns its panel back on below
        if (OperatingRoomCanvas) OperatingRoomCanvas.enabled = false;
        bottomLeftCornerInteraction = null;
        PatientInteractable nearPatient = null;

        LayerMask mask;
        if (player.GetComponent<PlayerStats>().isDead.Value) //some interactables can only be interacted with when alive or dead, note clock out can always be interacted with
        {
            mask = LayerMask.GetMask("DeadInteractable") + LayerMask.GetMask("ClockOut");
        }
        else
        {
            mask = LayerMask.GetMask("AliveInteractable") + LayerMask.GetMask("ItemInteractable") + LayerMask.GetMask("ClockOut");
        }

        Collider2D[] colliders = Physics2D.OverlapCircleAll(player.transform.position, 5f, mask);
        float mindist = float.MaxValue;
        GameObject curobj = null; //current closest interactable object

        for (int i = 0; i < colliders.Length; i++) //find closest
        {
            Interactable interactable = colliders[i].gameObject.GetComponent<Interactable>();
            if (!interactable) continue;
            if (!interactable.enabled)
            {
                interactable.closest = false;
                continue;
            }

            float d = Vector2.Distance(colliders[i].transform.position, player.transform.position);
            if (d < mindist)
            {
                if (curobj) curobj.GetComponent<Interactable>().closest = false; //set previous closest to false
                curobj = colliders[i].gameObject;
                mindist = d;
            }
            else
            {
                interactable.closest = false; // in range, but not the closest
            }
        }

        if (curobj)
        {
            curobj.GetComponent<Interactable>().closest = true;
            float dist = Vector3.Distance(player.transform.position, curobj.transform.position);

            PatientInteractable patient = curobj.GetComponent<PatientInteractable>();
            if (patient && dist < 5f)
            {
                nearPatient = patient;
                bottomLeftCornerInteraction = patient;
            }

            if (curobj.GetComponent<OperatingRoomSwitcher>() && dist < 5f)
            {
                OperatingRoomCanvas.enabled = true;
                bottomLeftCornerInteraction = curobj.GetComponent<OperatingRoomSwitcher>();
            }
        }

        if (PatientInfoPanel.Instance) PatientInfoPanel.Instance.Show(nearPatient);
    }
}
