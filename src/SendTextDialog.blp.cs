namespace NearShare;

sealed partial class SendTextDialog
{
    partial void Initialize()
    {
        OnResponse += SendTextDialog_OnResponse;
    }

    public event Action<string?>? SendText;
    
    void SendTextDialog_OnResponse(Adw.MessageDialog sender, Adw.MessageDialog.ResponseSignalArgs args)
    {
        if (args.Response != "send")
            return;

        SendText?.Invoke(TextArea.Buffer?.Text);
    }
}
