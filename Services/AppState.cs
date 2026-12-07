namespace DriveNow.Services;

/// Per-user (per-circuit) shared state. Services raise <see cref="OnChange"/>
/// after creating, updating or deleting data so that other components
/// (dashboard figures, nav badges) can refresh without a page reload.
public class AppState
{
    public event Action? OnChange;

    public void NotifyDataChanged() => OnChange?.Invoke();
}
