using UnityEngine;
using UnityEngine.InputSystem;

// Entrada do jogo pelo Input System novo (pacote Unity.InputSystem),
// que é o padrão dos templates atuais da Unity. Não usa a classe
// antiga UnityEngine.Input, então funciona com Active Input Handling
// em "Input System Package" ou "Both".
public static class GameInput
{
    static readonly Key[] Digits = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6 };

    public static bool KeyDown(Key key)
    {
        Keyboard kb = Keyboard.current;
        return kb != null && kb[key].wasPressedThisFrame;
    }

    public static bool KeyHeld(Key key)
    {
        Keyboard kb = Keyboard.current;
        return kb != null && kb[key].isPressed;
    }

    public static bool DigitDown(int index)
    {
        return index >= 0 && index < Digits.Length && KeyDown(Digits[index]);
    }

    public static bool MouseLeftDown
    {
        get { Mouse m = Mouse.current; return m != null && m.leftButton.wasPressedThisFrame; }
    }

    public static Vector2 MouseDelta
    {
        get { Mouse m = Mouse.current; return m != null ? m.delta.ReadValue() : Vector2.zero; }
    }

    // WASD + setas, no formato dos eixos antigos Horizontal/Vertical.
    public static Vector2 MoveAxis
    {
        get
        {
            float x = (KeyHeld(Key.D) || KeyHeld(Key.RightArrow) ? 1f : 0f)
                    - (KeyHeld(Key.A) || KeyHeld(Key.LeftArrow) ? 1f : 0f);
            float z = (KeyHeld(Key.W) || KeyHeld(Key.UpArrow) ? 1f : 0f)
                    - (KeyHeld(Key.S) || KeyHeld(Key.DownArrow) ? 1f : 0f);
            return new Vector2(x, z);
        }
    }
}
