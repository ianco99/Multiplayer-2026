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

	[RPCTEST]
	public void Original()
	{
		Debug.Log("Original");
	}	
}
