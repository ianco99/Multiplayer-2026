using UnityEngine;

public class TestRPC : MonoBehaviour
{
	void Awake()
	{
#if UNITY_EDITOR
		RPCHooker.ApplyHooks();
#endif
	}

	void Start()
	{
		Original();
	}

	[RPC]
	public void Original()
	{
		Debug.Log("Original");
	}	
}
