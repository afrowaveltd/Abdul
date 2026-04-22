using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Faruq.Core.Models;

namespace Faruq.ViewModels.FileSystem;

public enum BufferMode { None, Copy, Move }

public partial class ClipboardViewModel : ObservableObject
{
    private BufferMode _bufferMode = BufferMode.None;
    private string _sourcePath = string.Empty;

    public List<FileEntry> CopyBuffer { get; } = [];
    public List<FileEntry> MoveBuffer { get; } = [];

    public BufferMode BufferModeValue
    {
        get => _bufferMode;
        set
        {
            SetProperty(ref _bufferMode, value);
            OnPropertyChanged(nameof(HasBuffer));
        }
    }

    public string SourcePath
    {
        get => _sourcePath;
        set => SetProperty(ref _sourcePath, value);
    }

    public bool HasBuffer => BufferModeValue != BufferMode.None;

    public void CopySelected(IEnumerable<FileEntry> entries, string sourcePath)
    {
        CopyBuffer.Clear();
        MoveBuffer.Clear();
        CopyBuffer.AddRange(entries);
        SourcePath = sourcePath;
        BufferModeValue = BufferMode.Copy;
    }

    public void MoveSelected(IEnumerable<FileEntry> entries, string sourcePath)
    {
        CopyBuffer.Clear();
        MoveBuffer.Clear();
        MoveBuffer.AddRange(entries);
        SourcePath = sourcePath;
        BufferModeValue = BufferMode.Move;
    }

    [RelayCommand]
    private void Paste(string destinationPath)
    {
    }

    [RelayCommand]
    private void ClearBuffer()
    {
        CopyBuffer.Clear();
        MoveBuffer.Clear();
        SourcePath = string.Empty;
        BufferModeValue = BufferMode.None;
    }
}