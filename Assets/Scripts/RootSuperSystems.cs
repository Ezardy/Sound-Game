using Aniki.PlayerInput;
using Aniki.XSynth;
using Latios;
using Latios.Myri.Systems;
using Lattice;
using Unity.Entities;

public partial class PlayerInputSuperSystem : RootSuperSystem {
	protected override void	CreateSystems() {
		GetOrCreateAndAddUnmanagedSystem<PlayerInputSystem>();
	}
}

[UpdateInGroup(typeof(SimulationSystemGroup))]
public partial class LatticeSuperSystem : RootSuperSystem {
	protected override void CreateSystems() {
		GetOrCreateAndAddManagedSystem<LatticeBeginSystem>();
		GetOrCreateAndAddManagedSystem<LatticeDefaultPhase>();
		GetOrCreateAndAddManagedSystem<LatticeEndSystem>();
	}
}

[UpdateInGroup(typeof(PresentationSystemGroup), OrderLast = true)]
public partial class LatticeDebugSuperSystem : RootSuperSystem {
	protected override void CreateSystems() {
		GetOrCreateAndAddManagedSystem<LatticeDebugUpdateSystem>();
	}
}
