namespace DomainGate;

internal sealed class State
{
	internal Mode Mode;

	internal string Note;

	internal State(Mode value, string text)
	{
		Mode = value;
		Note = text;
	}
}
