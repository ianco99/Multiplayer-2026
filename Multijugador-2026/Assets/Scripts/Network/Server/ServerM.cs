

public static class ServerManagerExtensions
{

    public static void DoStuff(this ServerManager serverManager, float a) 
    {
        UnityEngine.Debug.Log("A: " + a.ToString());
    }

}
