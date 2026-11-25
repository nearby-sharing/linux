using System.Diagnostics.CodeAnalysis;
using Gtk;
using ShortDev.Microsoft.ConnectedDevices;
using ShortDev.Microsoft.ConnectedDevices.NearShare;
using ShortDev.Microsoft.ConnectedDevices.Transports;
using DeviceWrapper = NearShare.ViewModels.DeviceWrapper;
using Dialog = Adw.Dialog;

namespace NearShare;

sealed partial class ShareDialog : IDisposable
{
    public ITransfer Transfer
    {
        get => field ?? throw new InvalidOperationException("No transfer specified");
        private set;
    }

    public ConnectedDevicesPlatform Cdp
    {
        get => field ?? throw new InvalidOperationException("No transfer specified");
        private set;
    }

    private Gio.ListStore _deviceList;

    public static ShareDialog Create(ITransfer transfer, ConnectedDevicesPlatform cdp)
    {
        var dialog = NewWithProperties([]);
        dialog.Transfer = transfer;
        dialog.Cdp = cdp;
        return dialog;
    }

    [MemberNotNull(nameof(_deviceList))]
    partial void Initialize()
    {
        OnClosed += OnClose;
        _deviceList = SetupDeviceSelection(DeviceList!);
    }

    private Gio.ListStore SetupDeviceSelection(GridView gridView)
    {
        Gio.ListStore items = Gio.ListStore.New(DeviceWrapper.GetGType());

        var itemFactory = BuilderListItemFactory.NewFromBytes(null, Utils.LoadTemplate<ShareDialog>("DeviceItem"));

        gridView.Model = SingleSelection.New(items);
        gridView.Factory = itemFactory;
        gridView.OnActivate += GridView_OnActivate;

        return items;
    }

    readonly TaskCompletionSource _promise = new();
    readonly CancellationTokenSource _discoverCancellation = new();
    readonly CancellationTokenSource _transferCancellation = new();

    readonly HashSet<CdpDevice> _foundDevices = [];

    public async Task ExecuteAsync()
    {
        _foundDevices.Clear();

        Cdp.DeviceDiscovered += OnDeviceDiscovered;
        Cdp.Discover(_discoverCancellation.Token);

        await _promise.Task;

        void OnDeviceDiscovered(ICdpTransport sender, CdpDevice device)
        {
            if (_foundDevices.Add(device))
                _deviceList.Append(DeviceWrapper.Create(device));
        }
    }

    private async void GridView_OnActivate(GridView s, GridView.ActivateSignalArgs args)
    {
        if (_deviceList.GetObject(args.Position) is not DeviceWrapper item)
            return;

        bool isWaitingForAcceptance = true;
        try
        {
            await _discoverCancellation.CancelAsync();

            Stack.VisibleChild = Stack.VisibleChild?.GetNextSibling();

            Progress<NearShareProgress> progress = new();
            progress.ProgressChanged += OnProgress;

            NearShareSender sender = new(Cdp);
            await Transfer.Execute(sender, item.Device!, progress, _transferCancellation.Token);
            _promise.TrySetResult();

            Stack.VisibleChild = Stack.VisibleChild?.GetNextSibling();
        }
        catch (Exception ex)
        {
            _promise.TrySetException(ex);
        }

        void OnProgress(object? sender, NearShareProgress progress)
        {
            if (isWaitingForAcceptance)
            {
                Stack.VisibleChild = Stack.VisibleChild?.GetNextSibling();
                isWaitingForAcceptance = false;
            }

            ProgressBar.Fraction = (double)progress.TransferedBytes / progress.TotalBytes;
        }
    }

    private void OnClose(Dialog sender, EventArgs args)
    {
        _promise.TrySetCanceled();
    }

    public void Dispose()
    {
        _discoverCancellation.Cancel();
        _discoverCancellation.Dispose();

        _transferCancellation.Cancel();
        _transferCancellation.Dispose();
    }
}