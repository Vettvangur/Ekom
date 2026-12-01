using System.Globalization;

namespace Ekom.Utilities;

/// <summary>
/// Supplies UI localization for background imports that inherit an invariant UI culture.
/// Does not change numeric formatting, content cultures, or process-wide defaults.
/// </summary>
internal sealed class ImportUiCultureScope : IDisposable
{
    private readonly CultureInfo _originalCulture = CultureInfo.CurrentUICulture;
    private bool _disposed;

    public ImportUiCultureScope()
    {
        if (string.IsNullOrEmpty(_originalCulture.Name))
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        CultureInfo.CurrentUICulture = _originalCulture;
    }
}
