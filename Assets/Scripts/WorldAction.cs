using System;

public class WorldAction : Interactable
{
    private Func<string> prompt;
    private Action action;

    public void Configure(Func<string> getPrompt, Action interact)
    {
        prompt = getPrompt;
        action = interact;
    }

    public override string GetPrompt() => prompt?.Invoke() ?? base.GetPrompt();
    public override void OnInteract() => action?.Invoke();
}
