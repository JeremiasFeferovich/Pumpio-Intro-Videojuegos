using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

/// <summary>
/// Helper estático que centraliza el manejo dual de input (InputSystem + Legacy).
/// Único lugar del proyecto que contiene los #if ENABLE_INPUT_SYSTEM para entrada.
/// </summary>
public static class InputHelper
{
    public static bool WasPrimaryPointerPressedThisFrame()
    {
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            return true;
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            return true;
        return false;
#else
        return Input.GetMouseButtonDown(0);
#endif
    }

    public static bool IsPrimaryPointerHeld()
    {
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null && Mouse.current.leftButton.isPressed)
            return true;
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
            return true;
        return false;
#else
        return Input.GetMouseButton(0);
#endif
    }

    public static bool WasPrimaryPointerReleasedThisFrame()
    {
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame)
            return true;
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasReleasedThisFrame)
            return true;
        return false;
#else
        return Input.GetMouseButtonUp(0);
#endif
    }

    public static bool WasSecondaryPointerPressedThisFrame()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
#else
        return Input.GetMouseButtonDown(1);
#endif
    }

    public static Vector3 GetPrimaryPointerScreenPosition()
    {
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null)
            return Mouse.current.position.ReadValue();
        if (Touchscreen.current != null)
            return Touchscreen.current.primaryTouch.position.ReadValue();
        return Vector3.zero;
#else
        return Input.mousePosition;
#endif
    }

    /// <summary>Devuelve 1..9 si se presionó un dígito (incluido numpad) en este frame, o -1 si ninguno.</summary>
    public static int GetPressedDigit()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        if (kb == null)
            return -1;
        if (WasPressed(kb.digit1Key) || WasPressedKey(kb, Key.Numpad1)) return 1;
        if (WasPressed(kb.digit2Key) || WasPressedKey(kb, Key.Numpad2)) return 2;
        if (WasPressed(kb.digit3Key) || WasPressedKey(kb, Key.Numpad3)) return 3;
        if (WasPressed(kb.digit4Key) || WasPressedKey(kb, Key.Numpad4)) return 4;
        if (WasPressed(kb.digit5Key) || WasPressedKey(kb, Key.Numpad5)) return 5;
        if (WasPressed(kb.digit6Key) || WasPressedKey(kb, Key.Numpad6)) return 6;
        if (WasPressed(kb.digit7Key) || WasPressedKey(kb, Key.Numpad7)) return 7;
        if (WasPressed(kb.digit8Key) || WasPressedKey(kb, Key.Numpad8)) return 8;
        if (WasPressed(kb.digit9Key) || WasPressedKey(kb, Key.Numpad9)) return 9;
        return -1;
#else
        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) return 1;
        if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) return 2;
        if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) return 3;
        if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4)) return 4;
        if (Input.GetKeyDown(KeyCode.Alpha5) || Input.GetKeyDown(KeyCode.Keypad5)) return 5;
        if (Input.GetKeyDown(KeyCode.Alpha6) || Input.GetKeyDown(KeyCode.Keypad6)) return 6;
        if (Input.GetKeyDown(KeyCode.Alpha7) || Input.GetKeyDown(KeyCode.Keypad7)) return 7;
        if (Input.GetKeyDown(KeyCode.Alpha8) || Input.GetKeyDown(KeyCode.Keypad8)) return 8;
        if (Input.GetKeyDown(KeyCode.Alpha9) || Input.GetKeyDown(KeyCode.Keypad9)) return 9;
        return -1;
#endif
    }

    public static bool WasEscapePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    public static bool WasEPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.E);
#endif
    }

    public static bool WasEnterPressed()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        if (kb == null)
            return false;
        return kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
#endif
    }

    /// <summary>Devuelve -1 si se presionó Arrow Up, +1 si Arrow Down, o 0 si ninguna en este frame.</summary>
    public static int GetArrowVertical()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        if (kb == null)
            return 0;
        if (WasPressed(kb.upArrowKey)) return -1;
        if (WasPressed(kb.downArrowKey)) return 1;
        return 0;
#else
        if (Input.GetKeyDown(KeyCode.UpArrow)) return -1;
        if (Input.GetKeyDown(KeyCode.DownArrow)) return 1;
        return 0;
#endif
    }

#if ENABLE_INPUT_SYSTEM
    static bool WasPressed(KeyControl keyControl)
    {
        return keyControl != null && keyControl.wasPressedThisFrame;
    }

    static bool WasPressedKey(Keyboard keyboard, Key key)
    {
        if (keyboard == null)
            return false;
        var control = keyboard[key];
        return control != null && control.wasPressedThisFrame;
    }
#endif
}
