namespace CircleGadgets.Models;

// An order that was skipped, with its position in the file and every reason it failed.
public sealed record RejectedOrder(int Position, string Id, IReadOnlyList<string> Reasons);
