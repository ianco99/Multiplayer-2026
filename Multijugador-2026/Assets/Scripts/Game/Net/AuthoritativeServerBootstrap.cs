using Gameplay;
using NetBanana.BaseDLL;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Net
{
    public sealed class AuthoritativeServerBootstrap : MonoBehaviour
    {
        private void Start()
        {
            Debug.LogError("I AM IN BOOTSTRAP");
            GameSession.AuthorityMode = NetworkAuthorityMode.ServerAuthoritative;
            GameSession.bootstrappedSession = true;
            SceneManager.LoadScene("ServerGameplay", LoadSceneMode.Additive);
        }
    }
}
