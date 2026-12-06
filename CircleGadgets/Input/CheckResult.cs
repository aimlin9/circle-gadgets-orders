using CircleGadgets.Models;

namespace CircleGadgets.Input;

// The outcome of checking every order: the good ones and the skipped ones.
public sealed record CheckResult(IReadOnlyList<Order> Accepted, IReadOnlyList<RejectedOrder> Rejected);
