public class VoiceQuery
{
	public Voogle.proto.VoiceQuery	query;
	public float					normalizedDuration;

	private VoiceQuery(Voogle.proto.VoiceQuery query, float normalizedDuration)
	{
		this.query = query;
		this.normalizedDuration = normalizedDuration;
	}

	public static VoiceQuery	Create(Voogle.proto.VoiceQuery query, float normalizedDuration)
	{
		return new VoiceQuery(query, normalizedDuration);
	}
}
