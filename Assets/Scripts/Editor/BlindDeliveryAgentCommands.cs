using System;
using System.Linq;
using System.Reflection;
using Unity.Pipeline.Commands;
using UnityEngine;
using UnityEngine.UIElements;

namespace BlindDelivery.Editor
{
    /// <summary>
    /// Agent-callable commands for driving the running game. These only synthesise the same
    /// button press a player would make; they do not reach into gameplay state directly.
    /// </summary>
    public static class BlindDeliveryAgentCommands
    {
        const string Group = "hud";
        const string SimulateSingleClick = "SimulateSingleClick";

        static MethodInfo clickMethod;
        static bool clickMethodResolved;

        /// <summary>
        /// The single adapter over UI Toolkit's internal click entry point. It validates the
        /// signature once and reports absence instead of throwing from a name lookup.
        /// </summary>
        static MethodInfo ClickMethod()
        {
            if (clickMethodResolved) return clickMethod;
            clickMethodResolved = true;

            foreach (MethodInfo method in typeof(Clickable).GetMethods(
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                if (method.Name != SimulateSingleClick) continue;
                ParameterInfo[] parameters = method.GetParameters();
                if (parameters.Length == 2 &&
                    typeof(EventBase).IsAssignableFrom(parameters[0].ParameterType) &&
                    parameters[1].ParameterType == typeof(int))
                {
                    clickMethod = method;
                    break;
                }
            }

            return clickMethod;
        }

        /// <summary>
        /// Clicks a named UI Toolkit Button in the loaded scene. Useful for Play-mode smoke tests
        /// driven by an agent through `unity command hud click_button --name ShopButton`.
        /// </summary>
        [CliCommand(Group + ".click_button",
            "Click a named UI Toolkit button in Play mode",
            MainThreadRequired = true)]
        public static object ClickButton(
            [CliArg("name", "Button element name, e.g. ShopButton", Required = true)] string name,
            [CliArg("document", "Optional UIDocument object name, e.g. ItemHud")] string document = null)
        {
            if (!Application.isPlaying) return Result(false, null, name, "not_playing");
            if (string.IsNullOrWhiteSpace(name)) return Result(false, null, name, "missing_name");

            MethodInfo method = ClickMethod();
            if (method == null) return Result(false, null, name, "click_api_unavailable");

            UIDocument[] documents = UnityEngine.Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None);
            if (!string.IsNullOrWhiteSpace(document))
            {
                documents = documents.Where(d =>
                    d.gameObject.name == document || d.name == document).ToArray();
            }

            foreach (UIDocument source in documents)
            {
                VisualElement root = source.rootVisualElement;
                if (root == null) continue;

                Button button = UQueryExtensions.Query<Button>(root, name).First();
                if (button == null) continue;
                if (button.clickable == null) return Result(false, source.gameObject.name, name, "no_clickable");

                // A real pointer gesture supplies an event; pass one so handlers that read event
                // information see the same shape as a player tap.
                var press = new PointerUpEvent();
                method.Invoke(button.clickable, new object[] { press, 0 });
                return Result(true, source.gameObject.name, name, "clicked");
            }

            return Result(false, null, name, "not_found");
        }

        static object Result(bool clicked, string document, string button, string reason)
            => new { clicked, document, button, reason };
    }
}
