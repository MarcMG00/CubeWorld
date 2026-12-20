using CubeWorld.Core;
using CubeWorld.Rendering;
using UnityEngine;

namespace CubeWorld.Characters
{
    /// <summary>
    /// Aspecto del personaje: un muñeco de cubos marrón (estilo Unrailed) con
    /// andares de "pato", y el cubo que lleva en la mano.
    /// Solo es visual: el movimiento real está en PlayerController. Las piezas las crea CharacterModel.
    /// </summary>
    public class CharacterVisual : MonoBehaviour
    {
        private GameContext _ctx;
        private PlayerController _controller;
        private Transform _model, _legL, _legR, _armL, _armR, _heldAnchor;
        private GameObject _heldCube;
        private float _walkPhase, _stepOffset, _speedBlend, _crouch;

        public void Init(GameContext ctx)
        {
            _ctx = ctx;
            _controller = GetComponent<PlayerController>();
            Build(ctx.Config.playerColor);

            _controller.SteppedUp += rise => _stepOffset -= rise;
            ctx.Hand.Changed += RefreshHeld;
            RefreshHeld();
        }

        private void OnDestroy()
        {
            if (_ctx != null) _ctx.Hand.Changed -= RefreshHeld;
        }

        private void Build(Color brown)
        {
            var model = CharacterModel.Build(transform, CharacterModel.Palette.FromBody(brown));
            _model = model.Root;
            _legL = model.LegL;
            _legR = model.LegR;
            _armL = model.ArmL;
            _armR = model.ArmR;
            _heldAnchor = model.HeldAnchor;
        }

        private void RefreshHeld()
        {
            if (_heldCube != null) Destroy(_heldCube);
            _heldCube = null;
            if (_ctx.Hand.IsEmpty) return;
            // Se dibuja con la forma de su tipo (cubo, rail...), en pequeño
            var type = _ctx.Hand.Type;
            const float scale = 0.45f;
            _heldCube = type.Shape.Build(_heldAnchor, type.Color);
            _heldCube.name = "Held " + type.Id;
            _heldCube.transform.localScale = Vector3.one * scale;
            _heldCube.transform.localPosition = -type.Shape.PreviewOffset * scale;
            ScaleTween.Pop(_heldCube);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            float speed = _controller.Velocity.magnitude;
            _speedBlend = Mathf.MoveTowards(_speedBlend, speed > 0.1f ? 1f : 0f, dt * 6f);
            _walkPhase += dt * Mathf.Max(speed, 1f) * 2.4f;

            float swing = Mathf.Sin(_walkPhase) * 35f * _speedBlend;
            _legL.localRotation = Quaternion.Euler(swing, 0f, 0f);
            _legR.localRotation = Quaternion.Euler(-swing, 0f, 0f);

            bool holding = !_ctx.Hand.IsEmpty;
            float armBase = holding ? -75f : 0f;
            float armSwing = holding ? 0f : swing;
            _armL.localRotation = Quaternion.Euler(armBase - armSwing, 0f, 0f);
            _armR.localRotation = Quaternion.Euler(armBase + armSwing, 0f, 0f);

            // Subir escalón suave + rebote al andar + balanceo lateral
            _stepOffset = Mathf.MoveTowards(_stepOffset, 0f, dt * 8f);
            float bob = Mathf.Abs(Mathf.Sin(_walkPhase)) * 0.07f * _speedBlend;
            float waddle = Mathf.Sin(_walkPhase) * 6f * _speedBlend;
            _crouch = Mathf.MoveTowards(_crouch, _controller.EdgeGuard ? 1f : 0f, dt * 6f);
            _model.localPosition = new Vector3(0f, _stepOffset + bob - _crouch * 0.12f, 0f);
            _model.localScale = new Vector3(1f, 1f - _crouch * 0.06f, 1f);
            _model.localRotation = Quaternion.Euler(0f, 0f, waddle);
        }
    }
}
