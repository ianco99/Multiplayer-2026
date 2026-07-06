using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Net
{
    public sealed class AuthoritativeServerBootstrap : MonoBehaviour
    {
        private void Start()
        {
            SceneManager.LoadScene("GameScene", LoadSceneMode.Additive);
        }
    }
}
