using CubeWorld.Core;
using CubeWorld.Rendering;
using UnityEngine;

namespace CubeWorld.Characters
{
    /// <summary>
    /// Aspecto del personaje: un muñeco de cubos marrón (estilo Unrailed) con
    /// andares de "pato", y el cubo que lleva en la mano.
    /// Solo es visual: el movimiento real está en PlayerController.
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
            Color dark = brown * 0.75f; dark.a = 1f;
            Color light = Color.Lerp(brown, Color.white, 0.25f);

            _model = new GameObject("Model").transform;
            _model.SetParent(transform, false);

            // Piernas (con el pivote en la cadera para poder balancearlas)
            _legL = Pivot("LegL", new Vector3(-0.12f, 0.4f, 0f));
            _legR = Pivot("LegR", new Vector3(0.12f, 0.4f, 0f));
            PrimitiveFactory.Cube("Leg", _legL, new Vector3(0f, -0.2f, 0f), new Vector3(0.18f, 0.4f, 0.22f), dark);
            PrimitiveFactory.Cube("Leg", _legR, new Vector3(0f, -0.2f, 0f), new Vector3(0.18f, 0.4f, 0.22f), dark);

            // Cuerpo y cabeza
            PrimitiveFactory.Cube("Body", _model, new Vector3(0f, 0.68f, 0f), new Vector3(0.5f, 0.56f, 0.4f), brown);
            PrimitiveFactory.Cube("Head", _model, new Vector3(0f, 1.26f, 0f), new Vector3(0.62f, 0.6f, 0.56f), light);
            PrimitiveFactory.Cube("EyeL", _model, new Vector3(-0.14f, 1.3f, 0.285f), new Vector3(0.08f, 0.12f, 0.02f), Color.black, false);
            PrimitiveFactory.Cube("EyeR", _model, new Vector3(0.14f, 1.3f, 0.285f), new Vector3(0.08f, 0.12f, 0.02f), Color.black, false);

            // Brazos (pivote en el hombro)
            _armL = Pivot("ArmL", new Vector3(-0.32f, 0.9f, 0f));
            _armR = Pivot("ArmR", new Vector3(0.32f, 0.9f, 0f));
            PrimitiveFactory.Cube("Arm", _armL, new Vector3(0f, -0.2f, 0f), new Vector3(0.14f, 0.4f, 0.16f), brown);
            PrimitiveFactory.Cube("Arm", _armR, new Vector3(0f, -0.2f, 0f), new Vector3(0.14f, 0.4f, 0.16f), brown);

            _heldAnchor = Pivot("HeldAnchor", new Vector3(0f, 0.78f, 0.46f));
        }

        private Transform Pivot(string name, Vector3 localPos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(_model, false);
            t.localPosition = localPos;
            return t;
        }

        private void RefreshHeld()
        {
            if (_heldCube != null) Destroy(_heldCube);
            _heldCube = null;
            if (_ctx.Hand.IsEmpty) return;
            _heldCube = PrimitiveFactory.Cube("HeldCube", _heldAnchor, Vector3.zero, Vector3.one * 0.45f, _ctx.Hand.Type.Color);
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
