namespace DriveNow.Services;

// Per-user (per-circuit) shared state. Services raise OnChange
// after creating, updating or deleting data so that other components
// (dashboard figures, nav badges) can refresh without a page reload.
public class AppState
{
    public event Action? OnChange;

    public void NotifyDataChanged() => OnChange?.Invoke();

    // One-off success message carried from one page to the next
    // (e.g. "Car added" shown on the list after saving on the form page).
    private string? _flashMessage;

    public void SetFlash(string message) => _flashMessage = message;

    // Returns the message once and clears it.
    public string? TakeFlash()
    {
        var message = _flashMessage;
        _flashMessage = null;
        return message;
    }
}
