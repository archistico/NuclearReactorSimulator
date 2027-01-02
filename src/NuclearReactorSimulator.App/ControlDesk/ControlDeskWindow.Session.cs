using Avalonia.Platform.Storage;
using NuclearReactorSimulator.App.Composition;
using NuclearReactorSimulator.App.Persistence;
using NuclearReactorSimulator.App.Runtime;
using NuclearReactorSimulator.Application.ControlRoom.OperatorComputer;

namespace NuclearReactorSimulator.App.ControlDesk;

/// <summary>Session operations: the ones that replace the plant and the ones that need a file. Nothing changes if one fails.</summary>
public sealed partial class ControlDeskWindow
{
    private static readonly FilePickerFileType SessionArchiveFileType = new("Sessione NRS") { Patterns = ["*.nrs-session.json", "*.json"] };
    private readonly DesktopSessionArchiveSaveCoordinator _archiveSaveCoordinator = new();

    private async void OnSessionRequested(DeskSessionRequest request)
    {
        if (_desk is not { } desk)
        {
            return;
        }

        var name = request switch
        {
            DeskSessionRequest.Restart => "DA CAPO",
            DeskSessionRequest.StartRecorded => "REGISTRA",
            DeskSessionRequest.Save => "SALVA",
            DeskSessionRequest.Load => "CARICA",
            _ => "RIPRENDI",
        };
        try
        {
            switch (request)
            {
                case DeskSessionRequest.Restart when _runtimeFactory is not null:
                    var (coordinator, plant) = _runtimeFactory();
                    ReplaceRuntime(coordinator, plant);
                    _desk.SetMessage("DA CAPO: IMPIANTO RIPORTATO ALL'INIZIO, IN PAUSA", fault: false);
                    break;
                case DeskSessionRequest.StartRecorded:
                    Replace(MissionPack(desk) is { } pack
                        ? CompositionRoot.CreateMissionChallenge(pack, enableSessionRecording: true)
                        : CompositionRoot.Create(enableSessionRecording: true));
                    _desk.SetMessage("REGISTRA: SESSIONE NUOVA, REGISTRAZIONE ATTIVA. PREMERE MARCIA", fault: false);
                    break;
                case DeskSessionRequest.RestoreCheckpoint:
                    var checkpoint = desk.Plant.OperatorComputer.SelectedSessionCheckpointId
                        ?? throw new InvalidOperationException("Select a replay-backed checkpoint before restore.");
                    Replace(CompositionRoot.CreateFromSessionArchive(desk.Plant.OperatorComputer.ExportSessionArchive(), checkpoint, MissionPack(desk)));
                    _desk.SetMessage($"RIPRENDI: RICALCOLATO E VERIFICATO IL PUNTO {checkpoint}", fault: false);
                    break;
                case DeskSessionRequest.Save:
                    await SaveAsync(desk);
                    break;
                case DeskSessionRequest.Load:
                    await LoadAsync(desk);
                    break;
            }
        }
        catch (Exception exception) when (DesktopHostFailurePolicy.IsExpectedArchiveOperationFailure(exception)
            || DesktopHostFailurePolicy.IsExpectedRuntimeConstructionFailure(exception))
        {
            desk.SetMessage($"{name}: NON RIUSCITO. {ComputerDesk.SessionReason(exception.Message)}", fault: true);
        }
    }

    private async Task SaveAsync(ControlDeskViewModel desk)
    {
        var saved = await _archiveSaveCoordinator.SaveAsync(
            async () =>
            {
                var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
                {
                    Title = "Salva la sessione",
                    SuggestedFileName = "sessione.nrs-session.json",
                    FileTypeChoices = [SessionArchiveFileType],
                    DefaultExtension = "json",
                });
                return file is null ? null : DesktopSessionArchiveSaveCoordinator.RequireLocalTarget(file.TryGetLocalPath(), file.Name);
            },
            desk.Plant.OperatorComputer.ExportSessionArchive);
        desk.SetMessage(saved is null ? "SALVA: ANNULLATO" : $"SALVA: SCRITTO {saved.DisplayName}", fault: false);
    }

    private async Task LoadAsync(ControlDeskViewModel desk)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Apri una sessione",
            AllowMultiple = false,
            FileTypeFilter = [SessionArchiveFileType],
        });
        if (files.SingleOrDefault() is not { } file)
        {
            desk.SetMessage("CARICA: ANNULLATO", fault: false);
            return;
        }

        await using var stream = await file.OpenReadAsync();
        using var reader = new StreamReader(stream);
        Replace(CompositionRoot.CreateFromSessionArchive(await reader.ReadToEndAsync(), missionPack: MissionPack(desk)));
        _desk!.SetMessage($"CARICA: RICALCOLATA E VERIFICATA LA SESSIONE {file.Name}", fault: false);
    }

    private void Replace(ApplicationRoot root)
    {
        ReplaceRuntime(root.RuntimeCoordinator, root.MainWindowViewModel);
        _desk!.Computer.Open(OperatorComputerPageId.Session);
    }

    private static Application.Scenarios.Challenges.Packs.OperationalChallengePackDefinition? MissionPack(ControlDeskViewModel desk) =>
        desk.Plant.MissionPerformancePackExactId is { } id ? MissionChallengeStartupSelection.ResolveExactId(id) : null;
}
