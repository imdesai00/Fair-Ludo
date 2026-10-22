using System.Runtime.CompilerServices;

// RollResult can only be constructed inside this assembly (by DiceService).
// The test assembly is the single exception, so engine tests can script rolls.
[assembly: InternalsVisibleTo("Ludo.Logic.Tests")]
