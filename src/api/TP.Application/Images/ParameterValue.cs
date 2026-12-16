namespace TP.Application.Images;

public sealed record ParameterValue(Guid ParameterId, string? Value = null, ReadOnlyMemory<byte> ImageBytes = default);
