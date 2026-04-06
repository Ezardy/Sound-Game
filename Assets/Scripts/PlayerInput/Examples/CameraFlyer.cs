using UnityEngine;

public class CameraFlyer : MonoBehaviour {
	[SerializeField, Range(0.01f, 1f)]
	private float	sensetivity = 0.05f;
	[SerializeField, Range(0.01f, 1f)]
	private float	speed = 0.5f;
	
	private InputSystem_Actions	input;
	
	private void	Start() {
		input = new();
		input.Enable();
	}

	private void	Update() {
		InputSystem_Actions.CameraActions	actions = input.Camera;

		Vector2	move = actions.Move.ReadValue<Vector2>();
		Vector2	look = actions.Look.ReadValue<Vector2>();
		float	level = actions.Level.ReadValue<float>();
		float	sprint = actions.Sprint.ReadValue<float>();

		transform.Rotate(-look.y * sensetivity, look.x * sensetivity, 0);
		transform.Translate(speed * (sprint + 1) * new Vector3(move.x, level, move.y));
	}

	private void OnDestroy() {
		input.Dispose();
	}
}
