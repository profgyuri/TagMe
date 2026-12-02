using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MsBox.Avalonia;
using TagMe.Avalonia.Files;
using TagMe.Avalonia.Models;
using TagMe.Avalonia.TagEditing;

namespace TagMe.Avalonia.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private readonly ITrackFetcher  _trackFetcher = null!;
    private readonly ITagFilenameEditor  _tagFilenameEditor = null!;
    private readonly Progress<ScanProgress> _scanProgress = null!;
    private int _previousPercent = -1;
    private CancellationTokenSource _fileScanCts = null!;

    public MainViewModel()
    { }

    public MainViewModel(ITrackFetcher trackFetcher, ITagFilenameEditor tagFilenameEditor)
    {
        _trackFetcher = trackFetcher;
        _tagFilenameEditor = tagFilenameEditor;
        
        _scanProgress = new Progress<ScanProgress>();
        _scanProgress.ProgressChanged += (s, p) =>
        {
            if (p.Percent == _previousPercent) return;
            
            _previousPercent = p.Percent;
            StatusText = p.Percent == 100 ? "Done" : $"{p.Percent}%";
        };
    }

    private List<Track> _allTracks = new();
    
    [ObservableProperty] public partial ObservableCollection<Track> TrackList { get; set; } = new();

    [ObservableProperty] public partial ObservableCollection<Track> SelectedItems { get; set; } = new();
    
    [ObservableProperty] public partial string FilterText { get; set; } = string.Empty;
    
    [ObservableProperty] public partial string StatusText { get; set; } = string.Empty;
    
    [ObservableProperty, NotifyPropertyChangedFor(nameof(IsAnyBusy))] public partial bool AddFilesIsBusy { get; set; } = false;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(IsAnyBusy))] public partial bool AddFolderIsBusy { get; set; } = false;
    public bool IsAnyBusy => AddFilesIsBusy || AddFolderIsBusy;
    
    public async Task AddFiles(IEnumerable<string> files)
    {
        AddFilesIsBusy = true;
        _fileScanCts = new CancellationTokenSource();
        FilterText = string.Empty;
        var tracks = _trackFetcher.GetFromFilePaths(files, _fileScanCts.Token, _scanProgress);
        await foreach (var track in tracks)
        {
            TrackList.Add(track);
        }
        AddFilesIsBusy = false;
    }

    public async Task AddFolder(string folder)
    {
        AddFolderIsBusy = true;
        _fileScanCts = new CancellationTokenSource();
        FilterText = string.Empty;
        var  tracks = _trackFetcher.GetFromFolderPath(folder, _fileScanCts.Token, _scanProgress);
        await foreach (var track in tracks)
        {
            TrackList.Add(track);
        }
        AddFolderIsBusy = false;
    }
    
    public void TagsToFilename(string formula)
    {
        _tagFilenameEditor.SetFilenameFromTags(SelectedItems, formula);
    }

    public void FilenameToTags(string formula)
    {
        _tagFilenameEditor.SetTagsFromFilename(SelectedItems, formula);
    }
    
    public async Task MoveFilesAsync(string folder)
    {
        foreach (var track in SelectedItems)
        {
            try
            {
                track.Path = Path.Combine(folder, track.FileName);
            }
            catch (Exception ex)
            {
                var message = MessageBoxManager.GetMessageBoxStandard("Error", $"Couldn't move file: {ex.Message}");
                await message.ShowAsync();
            }
        }
    }

    [RelayCommand]
    private void ClearGrid()
    {
        FilterText = string.Empty;
        _allTracks.Clear();
        TrackList.Clear();
    }
    
    [RelayCommand]
    public async Task CancelFileScan()
    {
        if (_fileScanCts is {IsCancellationRequested: true})
            return;
        
        await _fileScanCts.CancelAsync();
        StatusText = "Cancelled";
    }
    
    async partial void OnFilterTextChanged(string value)
    {
        try
        {
            var filtered = string.IsNullOrEmpty(value)
                ? _allTracks
                : _allTracks.FilterByValue(value);
            TrackList = new(filtered);
        }
        catch (OperationCanceledException)
        { }
    }
}