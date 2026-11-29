using Adw;
using Gdk;
using Gtk;
using Microsoft.Extensions.Logging;

namespace NearShare;

sealed partial class MainWindow
{
    private readonly ILoggerFactory _loggerFactory = Program.Logging;

    partial void Initialize()
    {
        SetupMenu();
        SetupSendPage();
    }

    void SetupMenu()
    {
        // Settings Menu
        {
            var settingsAction = Gio.SimpleAction.New("settings", null);
            settingsAction.OnActivate += (s, e) =>
            {
                SettingsDialog dialog = SettingsDialog.NewWithProperties([]);
                dialog.Present(this);
            };
            Program.App.AddAction(settingsAction);
        }

        // About Menu
        {
            var aboutAction = Gio.SimpleAction.New("about", null);
            aboutAction.OnActivate += (s, e) => { AboutDialog.Instance.Present(this); };
            Program.App.AddAction(aboutAction);
        }
    }

    void SetupSendPage()
    {
        // Drag'n'drop
        {
            DropTarget dropTarget = DropTarget.New(Gio.FileHelper.GetGType(), DragAction.Copy);
            dropTarget.OnDrop += DropTarget_OnDrop;
            SendPage.AddController(dropTarget);
        }

        // Share file
        {
            ShareFileAction.OnActivated += async (button, data) =>
            {
                var dialog = FileDialog.New();

                Gio.File? file = null;
                try
                {
                    file = await dialog.OpenAsync(this);
                }
                catch
                {
                }

                if (file?.GetPath() is null)
                    return;

                SendFile(file);
            };
        }

        // Share clipboard
        {
            ShareClipboardAction.OnActivated += async (button, data) =>
            {
                string? clipboardContent = null;
                try
                {
                    clipboardContent = await button.GetClipboard().ReadTextAsync();
                }
                catch
                {
                }

                if (string.IsNullOrEmpty(clipboardContent))
                    return;

                SendText(clipboardContent);
            };
        }

        // Share text
        {
            ShareTextAction.OnActivated += (button, data) =>
            {
                SendTextDialog dialog = SendTextDialog.NewWithProperties([]);
                dialog.SendText += SendText;
                dialog.SetTransientFor(this);
                dialog.Present();
            };
        }

        // Download
        {
            DownloadAction.OnActivated += async (sender, args) =>
            {
                try
                {
                    await UriLauncher.New("https://nearshare.shortdev.de/download/").LaunchAsync(this);
                }
                catch (Exception e)
                {
                    Console.Error.WriteLine(e);
                }
            };
        }

        // Open Faq
        {
            OpenFaqAction.OnActivated += async (sender, args) =>
            {
                try
                {
                    await UriLauncher.New("https://nearshare.shortdev.de/faq/").LaunchAsync(this);
                }
                catch (Exception e)
                {
                    Console.Error.WriteLine(e);
                }
            };
        }

        // Setup Windows
        {
            SetupWindowsAction.OnActivated += async (sender, args) =>
            {
                try
                {
                    await UriLauncher.New("https://nearshare.shortdev.de/setup/").LaunchAsync(this);
                }
                catch (Exception e)
                {
                    Console.Error.WriteLine(e);
                }
            };
        }
    }

    bool DropTarget_OnDrop(DropTarget sender, DropTarget.DropSignalArgs args)
    {
        if (args.Value.GetObject() is not Gio.File file)
            return false;

        if (file.GetPath() is null)
            return false;

        SendFile(file);
        return true;
    }

    void SendFile(Gio.File file)
        => StartTransfer(new FileTransfer(file));

    void SendText(string? text)
    {
        if (text is null)
            return;

        if (Uri.TryCreate(text, UriKind.Absolute, out var uri))
        {
            StartTransfer(new UriTransfer(uri));
            return;
        }

        StartTransfer(new TextTransfer(text));
    }

    async void StartTransfer(ITransfer transfer)
    {
        using var cdp = await CdpUtils.Create(Environment.MachineName, _loggerFactory);
        using ShareDialog dialog = ShareDialog.Create(transfer, cdp);
        dialog.Present(this);
        try
        {
            await dialog.ExecuteAsync();
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            Adw.AlertDialog errorDialog = new()
            {
                Heading = ex.GetType().Name,
                Body = ex.Message,
                CloseResponse = "ok",
                DefaultResponse = "ok"
            };
            errorDialog.AddResponse("ok", "Ok");
            errorDialog.Present(this);
        }
    }
}