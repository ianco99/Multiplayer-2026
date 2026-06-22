using System.Collections.Generic;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Events;
using NetBanana.Reflection;
using UnityEngine;


//TODO: revise circular references
//TODO: Lists and collections
public class CarController : MonoBehaviour
{
	EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

	[Net(1)] public float moveSpeed = 50f;
	public float turnSpeed = 100f;
	[Net(10020)] private pijita poto = new();
	private Rigidbody rb;
	
	[Net(013013)] private Dictionary<int, garchita> datat;

	[Net(0)] private float moveInput = 0;
	[Net(3)] private float turnInput;
	[Net(4)] public int carNumber;
	[Net(6000)] private garchita garchona = new();

	void Awake()
	{
		EventBus.Raise<StartRootEvent>(GetType(), this);

		rb = GetComponent<Rigidbody>();
		if (rb == null) rb = GetComponentInChildren<Rigidbody>();
	}

	void Update()
	{
		moveInput = Input.GetAxis("Vertical");
		turnInput = Input.GetAxis("Horizontal");
	}

	void FixedUpdate()
	{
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
	}
}

class pijita
{
	[Net(200)] public float dartada = 1;
}

struct garchita
{
	[Net(600)] public float chotita;
	[Net(602)] public pijita pititoni;
}