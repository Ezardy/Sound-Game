using System;
using Unity.VisualScripting;

namespace Aniki.PlayerInput {
	[UnitCategory("Microphone input")]
	[UnitTitle("On Beat")]
	[UnitSubtitle("The unit gets a beat sended by UniRx MessageBroker and publishes the beat info")]
	public class BeatEvent : EventUnit<SpectralFluxInfo> {
		[DoNotSerialize]
		public ValueOutput		BeatInfo {get; private set;}

		private IDisposable			subscription = null;
		protected override bool 	register => true;

		protected override void Definition() {
			base.Definition();
			BeatInfo = ValueOutput<SpectralFluxInfo>("info");
		}

		public override void	StartListening(GraphStack stack) {
			//subscription ??= CountingMessageBroker.Subscribe<SpectralFluxInfo>(info => {
			//		Flow flow = Flow.New(stack.ToReference());
			//		flow.SetValue(BeatInfo, info);
			//		flow.Invoke(trigger);
			//	});
		}

		public override void StopListening(GraphStack stack)
		{
			base.StopListening(stack);
			subscription?.Dispose();
			subscription = null;
		}

		protected override void AssignArguments(Flow flow, SpectralFluxInfo data)
		{
			flow.SetValue(BeatInfo, data);
		}
	}
}
