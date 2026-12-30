using Il2CppInterop.Runtime;
using Il2CppScheduleOne.Dialogue;
using Il2CppScheduleOne.Economy;
using UnityEngine.Events;
using ShouldShow = Il2CppScheduleOne.Dialogue.DialogueController.DialogueChoice.ShouldShowCheck;

namespace DealerLogistics;

/// <summary>One answer in the dealers' own dialogue.</summary>
internal static class Conversation
{
    public static void AddChoice(Dealer dealer)
    {
        var choice = new DialogueController.DialogueChoice
        {
            ChoiceText = Text.Ask,
            Enabled = true,
            onChoosen = new UnityEvent(),
            shouldShowCheck = DelegateSupport.ConvertDelegate<ShouldShow>((Func<bool, bool>)(_ => dealer != null && dealer.IsRecruited)),
        };
        choice.onChoosen.AddListener((UnityAction)(() => Mod.Guard("order", () =>
            dealer.DialogueHandler.ShowWorldspaceDialogue(Dispatcher.Order(dealer), 3f))));
        // Next to the game's own dealer answers, before "Never mind".
        dealer.DialogueController.AddDialogueChoice(choice, dealer.assignCustomersChoice?.Priority ?? 0);
    }
}
