namespace MoveAndMute.Domain.Puzzle;

public sealed class PuzzleRuleViolationException(string message) : Exception(message);
