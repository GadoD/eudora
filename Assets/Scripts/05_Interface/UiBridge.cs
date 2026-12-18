using System;
using UnityEngine;

// Ponte simples dos sistemas para a UI. Sem reflexao: chama o
// UIManager direto, e nao faz nada se a UI nao estiver na cena.
public static class UiBridge
{
    static UIManager UI => UIManager.Instance;

    public static void Toast(string msg) { if (UI != null) UI.Toast(msg); else Debug.Log("[Toast] " + msg); }
    public static void ShowDifficultyPanel() => UI?.ShowDifficultyPanel();
    public static void ShowShop() => UI?.ShowShop();
    public static void ShowBuild() => UI?.ShowBuild();
    public static void ClosePanels() => UI?.ClosePanels();
    public static void ShowGameOver(int kills) => UI?.ShowGameOver(kills);
    public static void SetPausedUI(bool paused) => UI?.SetPausedUI(paused);
    public static void OnPartyChanged() => UI?.OnPartyChanged();
    public static void OnRestart() => UI?.OnRestart();

    public static bool TryConfirmExtreme(Action onConfirmed)
    {
        if (UI == null) return false;
        UI.RequestExtremeConfirmation(onConfirmed);
        return true;
    }
}
