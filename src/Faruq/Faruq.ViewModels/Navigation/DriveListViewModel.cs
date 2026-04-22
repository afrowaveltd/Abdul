using System.Collections.ObjectModel;
using Faruq.Core.Models;

namespace Faruq.ViewModels.Navigation;

public class DriveListViewModel
{
    public ObservableCollection<DriveInfo> Drives { get; } = [];
    public ObservableCollection<ClientInfo> RemoteHubs { get; } = [];

    public DriveListViewModel()
    {
        RefreshDrives();
    }

    public void RefreshDrives()
    {
        Drives.Clear();
        foreach (var drive in System.IO.DriveInfo.GetDrives()
            .Where(d => d.IsReady))
        {
            Drives.Add(drive);
        }
    }
}