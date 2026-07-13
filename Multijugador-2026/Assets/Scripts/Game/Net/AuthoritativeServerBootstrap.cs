using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Net
{
    public sealed class AuthoritativeServerBootstrap : MonoBehaviour
    {
        private void Start()
        {
            Debug.LogError("I AM IN BOOTSTRAP");

            SceneManager.LoadScene("Gameplay", LoadSceneMode.Additive);
        }
    }
}
