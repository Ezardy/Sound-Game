using Latios;
using Unity.Burst;
using Unity.Entities;

namespace Aniki.PlayerInput
{
	public partial struct PlayerInputSystem : ISystem {
		private bool								initialized;
		private UnityObjectRef<PYinPitchDetector>	pitchDetectorRef;
		private LatiosWorldUnmanaged				latiosWorld;

		[BurstCompile]
		public void OnCreate(ref SystemState state) {
			latiosWorld = state.GetLatiosWorldUnmanaged();
			initialized = false;
		}

		// [BurstCompile]
		public void	OnUpdate(ref SystemState state) {
			if (!initialized) {
				if (latiosWorld.worldBlackboardEntity.HasComponent<PlayerInputHost>()) {
					initialized = true;
					pitchDetectorRef = latiosWorld
						.worldBlackboardEntity.GetComponentData<PlayerInputHost>().pitchDetector;
				} else
					state.Enabled = false;
			} else {
				PYinPitchDetector	pitchDetector = pitchDetectorRef.Value;
				foreach (RefRW<PlayerInput> playerInput in SystemAPI.Query<RefRW<PlayerInput>>()) {
					playerInput.ValueRW = new PlayerInput {
						freq = pitchDetector.Frequency,
						volume = pitchDetector.Volume
					};
				}
			}
		}
	}
}
