using System;
using System.Collections.Generic;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using Gameplay;
using NetBanana.BaseDLL;
using NetBanana.Events;
using NetBanana.Packets;
using NetBanana.Reflection;
using UnityEngine;


//TODO: revise circular references
//TODO: Lists and collections
public class CarController : MonoBehaviour
{
    EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
    NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();

    //[Net(1)] public float moveSpeed = 50f;
    public float turnSpeed = 100f;
    //[Net(10020)] private pijita[] poto = new pijita[0];
    [Net(10022, PacketMetadata.Simple)]
    private List<SynchroClass> potosi = new List<SynchroClass>()
    {
        new SynchroClass(),
        new SynchroClass(),
        new SynchroClass(),
        new SynchroClass()
    };

    [Net(20230)] public Dictionary<int, List<SynchroClass>> synchroDictionary;

    private Rigidbody rb;

    private float moveInput = 0;
    private float turnInput;
    [Net(4)] public int carNumber;

    private float dictionarytimer = 3.0f;

    private float elapsed;
    private bool startCounting = false;
    private bool done = false;

    void Awake()
    {
        int ownerId = NetworkSpawnContext.ConsumePendingOwner(NetworkService.MyClientId);
        EventBus.Raise<StartRootEvent>(GetType(), this, ownerId);

        rb = GetComponent<Rigidbody>();
        if (rb == null) rb = GetComponentInChildren<Rigidbody>();
    }

    void Update()
    {
        moveInput = Input.GetAxis("Vertical");
        turnInput = Input.GetAxis("Horizontal");

        if (!startCounting)
            return;

        elapsed += Time.deltaTime;

        if (elapsed >= dictionarytimer && done == false)
        {
            Debug.LogError("Changed dictionary value");
            synchroDictionary = new Dictionary<int, List<SynchroClass>>()
            {
                { 2,new List < SynchroClass >() {new SynchroClass(2), new SynchroClass()} },
                { 0,new List<SynchroClass>() { new SynchroClass(699), new SynchroClass(2), new SynchroClass(61770) } }
            };

            done = true;
        }

    }

    void FixedUpdate()
    {
        if (Input.GetKeyDown(KeyCode.K))
            SynchroHook();

        if(Input.GetKeyDown(KeyCode.P))
            startCounting = true;

        Movement();
    }

    private void Movement()
    {
        //REPLACE WITH CHARACTER CONTROLLER MOVEMENT (GOAT)
    }

    [ContextMenu("Pull the hook")]
    private void SynchroHook()
    {
        SynchroMethod();
    }


    [RPC(1)]
    private void SynchroMethod()
    {
        Debug.Log("synchroMethod");

        potosi[0] = new SynchroClass();

        potosi[1] = new SynchroClass(2.0f);

        potosi[2].dartada = 5.0f;
    }
}

[Serializable]
public class SynchroClass
{
    public SynchroClass()
    {
    }

    public SynchroClass(float value)
    {
        dartada = value;
    }

    [Net(200)] public float dartada;
}

struct garchita
{
    [Net(600)] public float chotita;
    [Net(602)] public SynchroClass pititoni;
}