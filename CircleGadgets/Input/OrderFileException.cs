namespace CircleGadgets.Input;

// Thrown when the orders file as a whole cannot be used (missing, empty or not a JSON array).
public sealed class OrderFileException(string message) : Exception(message);
