public class Matches
{
	public Voogle.proto.Matches	matches;
	public float				normalizedDuration;

	private Matches(Voogle.proto.Matches matches, float normalizedDuration)
	{
		this.matches = matches;
		this.normalizedDuration = normalizedDuration;
	}

	public static Matches	Create(Voogle.proto.Matches matches, float durationPriority)
	{
		return new Matches(matches, durationPriority);
	}
}
