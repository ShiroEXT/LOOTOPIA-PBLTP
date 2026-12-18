using System;

namespace Lootopia
{
    public class GameUIState
    {
        public UIPanelType ActivePanel { get; private set; } = UIPanelType.None;
        public bool IsGameplayInputBlocked => ActivePanel != UIPanelType.None;
        public bool IsPaused =>
            ActivePanel == UIPanelType.Pause ||
            ActivePanel == UIPanelType.Settings ||
            ActivePanel == UIPanelType.GameOver ||
            ActivePanel == UIPanelType.Victory;

        public event Action<UIPanelType> OnPanelChanged;
        public event Action<string, bool> OnToastRequested;

        public void OpenPanel(UIPanelType panel)
        {
            if (ActivePanel == panel) return;
            ActivePanel = panel;
            UnityEngine.Time.timeScale = IsPaused ? 0f : 1f;
            OnPanelChanged?.Invoke(ActivePanel);
        }

        public void TogglePanel(UIPanelType panel)
        {
            if (ActivePanel == panel)
            {
                CloseAll();
            }
            else
            {
                OpenPanel(panel);
            }
        }

        public void CloseAll()
        {
            if (ActivePanel == UIPanelType.None) return;
            ActivePanel = UIPanelType.None;
            UnityEngine.Time.timeScale = 1f;
            OnPanelChanged?.Invoke(ActivePanel);
        }

        public void Notify(string message, bool isError = false)
        {
            OnToastRequested?.Invoke(message, isError);
        }
    }
}
