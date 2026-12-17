using UnityEngine;
using UnityEngine.UIElements;

namespace AccessibilityDemo
{
    /// <summary>
    /// Flow for the UI Toolkit test: "Neues Spiel" switches to a second screen with a text field,
    /// a slider and a toggle; the seed field's tooltip (read as screen reader help text) and the visible
    /// hint carry the same text. "Zurück" returns.
    /// </summary>
    [RequireComponent(typeof(UIDocument), typeof(AccessibleScreen))]
    public class UitkTestFlow : MonoBehaviour
    {
        const string ShareHint = "Teile deinen Seed mit Freunden — gleicher Code, gleiche Galaxis. "
            + "Vergleicht, wie eure Crew und eure Entscheidungen die Reise verändern.";

        VisualElement _mainMenu;
        VisualElement _newGame;
        AccessibleScreen _screen;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            _screen = GetComponent<AccessibleScreen>();
            _mainMenu = root.Q("main-menu");
            _newGame = root.Q("new-game-screen");
            root.Q<TextField>("seed").tooltip = ShareHint;
            root.Q<Label>("share-hint").text = ShareHint;
            root.Q<Button>("new-game").clicked += ShowNewGame;
            root.Q<Button>("back").clicked += ShowMainMenu;
            root.Q<Button>("quit").clicked += Application.Quit;
            ShowMainMenu();
        }

        void ShowMainMenu()
        {
            _newGame.style.display = DisplayStyle.None;
            _mainMenu.style.display = DisplayStyle.Flex;
            _screen.Enter(_mainMenu, null);
        }

        void ShowNewGame()
        {
            _mainMenu.style.display = DisplayStyle.None;
            _newGame.style.display = DisplayStyle.Flex;
            _screen.Enter(_newGame, "Neues Spiel. Gib einen Seed ein und prüfe die Einstellungen.");
        }
    }
}
