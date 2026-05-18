using ianco99.ToolBox.Services;
using NetBanana.Logs;
using Network;
using Network.BaseDLL;
using Network.Packets;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Gameplay
{
    public class NetPlayerCar : MonoBehaviour, INetworkObject
    {
        public int NetworkId { get; set; }
        public int OwnerClientId { get; set; }
        public int TypeId => 1;

        private static readonly Vector3[] SpawnPositions = new Vector3[]
        {
            new Vector3(0.4200001f,0.499998182f,-11.1000004f),
            new Vector3(0.4200001f,0.499998182f,0.1000004f)
        };

        public static Vector3 GetSpawnPosition(int networkId) => SpawnPositions[networkId % 2];

        private bool _isOwner;
        private float _sendTimer;
        private const float SEND_INTERVAL = 0.05f;

        private Vector3 _targetPos;
        private Quaternion _targetRot;
        [SerializeField] private Transform model;

        private bool _inputDisabled = false;
        private float _speedMultiplier = 1f;
        private Rigidbody rb;

        [SerializeField] private GameObject camera;
        
        NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();

        public byte[] SerializeInitialState() => Array.Empty<byte>();
        public void LoadInitialState(byte[] data) { }

        public void Initialize()
        {
            Vector3 spawnPos = GetSpawnPosition(NetworkId);
            transform.position = spawnPos;
            _targetPos = spawnPos;
            _targetRot = transform.rotation;
           rb = GetComponentInChildren<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
                rb.useGravity = false;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            _isOwner = !NetworkService.IsServer && OwnerClientId == NetworkService.MyClientId;
            Debug.LogError($"[NetPlayerCar.Initialize] networkId={NetworkId} ownerClientId={OwnerClientId} myClientId={NetworkService.MyClientId} isServer={NetworkService.IsServer} isOwner={_isOwner}");
            if (_isOwner)
            {
                camera.SetActive(true);
                if (RaceHud.Instance != null) RaceHud.Instance.SetMyCarNetworkId(NetworkId);
                if (LocalInventory.Instance != null) LocalInventory.Instance.RegisterMyCar(this);
            }
        }

        private void Update()
        {
            if (_isOwner)
                OwnerUpdate();
            else
                RemoteUpdate();
        }

        private void OwnerUpdate()
        {
            if (_inputDisabled) return;

            float v = Input.GetAxisRaw("Vertical");
            float h = Input.GetAxisRaw("Horizontal");

            model.Translate(Vector3.forward * v * 10f * _speedMultiplier * Time.deltaTime);
            model.Rotate(Vector3.up, h * 60f * Time.deltaTime);

            NetBananaConsole.Error($"{model.position}");
            _sendTimer += Time.deltaTime;
            if (_sendTimer >= SEND_INTERVAL)
            {
                _sendTimer = 0f;
                //SendCarState();
            }
        }

        private void RemoteUpdate()
        {
            transform.position = Vector3.Lerp(transform.position, _targetPos, 10f * Time.deltaTime);
            transform.rotation = Quaternion.Lerp(transform.rotation, _targetRot, 10f * Time.deltaTime);
        }

        private bool _loggedFirstSend = false;
        private void SendCarState()
        {
            if (!_loggedFirstSend)
            {
                _loggedFirstSend = true;
                Debug.LogError($"[NetPlayerCar] First SendCarState networkId={NetworkId} myClientId={NetworkService.MyClientId}");
            }
            Vector3 pos = transform.position;
            float yaw = transform.eulerAngles.y;

            List<byte> data = new List<byte>();
            data.AddRange(BitConverter.GetBytes(NetworkId));
            data.AddRange(BitConverter.GetBytes(pos.x));
            data.AddRange(BitConverter.GetBytes(pos.y));
            data.AddRange(BitConverter.GetBytes(pos.z));
            data.AddRange(BitConverter.GetBytes(yaw));

            NetworkPacket packet = NetworkService.CustomPacket(
                new PacketType(NetCarState.ID),
                PacketMetadata.Simple,
                NetworkService.MyClientId,
                data.ToArray());
            NetworkService.SendToServer(packet);
        }

        public void ApplyRemoteState(NetCarState state)
        {
            _targetPos = new Vector3(state.posX, state.posY, state.posZ);
            _targetRot = Quaternion.Euler(0f, state.yaw, 0f);
        }

        public void ApplyEffect(int effectType, float duration)
        {
            if (effectType == NetCarEffect.EFFECT_SPIN)
                StartCoroutine(SpinEffect(duration));
            else if (effectType == NetCarEffect.EFFECT_HALF_SPEED)
                StartCoroutine(HalfSpeedEffect(duration));
            else if (effectType == NetCarEffect.EFFECT_STOPPED)
                StartCoroutine(StoppedEffect(duration));
        }

        private IEnumerator SpinEffect(float duration)
        {
            _inputDisabled = true;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                transform.Rotate(Vector3.up, 360f * Time.deltaTime);
                elapsed += Time.deltaTime;
                yield return null;
            }
            _inputDisabled = false;
        }

        private IEnumerator HalfSpeedEffect(float duration)
        {
            _speedMultiplier = 0.5f;
            yield return new WaitForSeconds(duration);
            _speedMultiplier = 1f;
        }

        private IEnumerator StoppedEffect(float duration)
        {
            _inputDisabled = true;
            yield return new WaitForSeconds(duration);
            _inputDisabled = false;
        }
    }
}
