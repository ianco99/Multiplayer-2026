using Shooter.Architecture.Models;
using Shooter.View.Network;
using UnityEngine;

namespace Shooter.View.PowerUps
{
    public sealed class PowerUpView : MonoBehaviour, INetworkView
    {
        [SerializeField] private Transform visual;
        [SerializeField] private float spinDegreesPerSecond = 90f;
        [SerializeField] private float bobHeight = 0.25f;
        [SerializeField] private float bobSpeed = 2f;

        private PowerUpModel model;
        private float elapsed;

        public void Bind(uint networkID, object model)
        {
            this.model = model as PowerUpModel;
        }

        public void Unbind()
        {
            model = null;
        }

        private void Update()
        {
            if (model == null)
                return;

            visual.gameObject.SetActive(model.IsActive);

            if (!model.IsActive)
                return;

            elapsed += Time.deltaTime;
            transform.position = new Vector3(model.PositionX, model.PositionY + Mathf.Sin(elapsed * bobSpeed) * bobHeight, model.PositionZ);
            visual.localRotation = Quaternion.Euler(0f, elapsed * spinDegreesPerSecond, 0f);
        }
    }
}
