namespace Ekom.Umb.SkuProductPicker.Models;

public sealed class SkuProductPickerKeysRequest
{
    public Guid DocumentKey { get; init; }
    public IReadOnlyList<Guid> Keys { get; init; } = Array.Empty<Guid>();
}
