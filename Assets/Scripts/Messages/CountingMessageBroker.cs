using System;
using System.Collections.Generic;
//using UniRx;

public static class CountingMessageBroker {

	//private static readonly MessageBroker			broker = new();
	private static readonly Dictionary<Type, uint>	counters = new();

/*
	public static IDisposable	Subscribe<T>(Action<T> onNext) {
		if (counters.ContainsKey(typeof(T)))
			counters[typeof(T)] += 1;
		else
			counters[typeof(T)] = 1;
		IDisposable	subscription = broker.Receive<T>().Subscribe(onNext);
		return Disposable.Create(() => {
			subscription.Dispose();
			counters[typeof(T)] -= 1;
		});
	}
*/

	public static void	Publish<T>(T message) {
		//if (counters.TryGetValue(typeof(T), out uint count) && count > 0)
		//	broker.Publish(message);
	}

	public static uint	SubscribersCount(Type type) {
		if (!counters.TryGetValue(type, out uint count))
			count = 0;
		return count;
	}
}
