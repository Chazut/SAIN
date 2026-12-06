using UnityEngine;

namespace SAIN.Editor;

// SPT 5.0: Unity's Cursor is set directly (the 4.1 reflection kept Unity 4 support, which the interop build doesn't need).
internal static class CursorSettings
{
    private static bool _displayingWindow;

    public static bool DisplayingWindow
    {
        get { return _displayingWindow; }
        set
        {
            if (_displayingWindow == value)
            {
                return;
            }

            _displayingWindow = value;

            if (_displayingWindow)
            {
                _previousCursorLockState = (int)Cursor.lockState;
                _previousCursorVisible = Cursor.visible;
            }
            else
            {
                if (!_previousCursorVisible || _previousCursorLockState != 0) // 0 = CursorLockMode.None
                {
                    SetUnlockCursor(_previousCursorLockState, _previousCursorVisible);
                }
            }
        }
    }

    public static void InitCursor() { }

    public static void SetUnlockCursor(int lockState, bool cursorVisible)
    {
        Cursor.lockState = (CursorLockMode)lockState;
        Cursor.visible = cursorVisible;
    }

    private static int _previousCursorLockState;
    private static bool _previousCursorVisible;
}
