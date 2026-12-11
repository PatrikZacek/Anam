namespace Anam.Experiments;
/// <summary>Exact task inputs, observed outputs and one-bit environmental feedback.</summary>
public sealed record Experiment004Episode(int Number, byte[] Inputs, byte[] Outputs, bool BatchCorrect, bool FeedbackDelivered);
