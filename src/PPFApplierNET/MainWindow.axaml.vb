Imports System.IO
Imports Avalonia.Controls
Imports Avalonia.Input
Imports Avalonia.Interactivity
Imports Avalonia.Markup.Xaml
Imports Avalonia.Platform.Storage

''' <summary>Menghubungkan tombol, dialog file, dan drag-and-drop ke MainViewModel.</summary>
Public Class MainWindow
    Inherits Window

    Private ReadOnly _model As New MainViewModel()
    Private _closeWhenIdle As Boolean

    Public Sub New()
        AvaloniaXamlLoader.Load(Me)
        DataContext = _model
        [AddHandler](DragDrop.DropEvent, AddressOf OnDropFiles)
    End Sub

    Private Async Sub OnPickImage(sender As Object, e As RoutedEventArgs)
        Dim path = Await PickFileAsync("Pilih image game", "Image game", {"*.bin", "*.iso", "*.img"})
        If path IsNot Nothing Then _model.SetImage(path)
    End Sub

    Private Async Sub OnPickPatch(sender As Object, e As RoutedEventArgs)
        Dim path = Await PickFileAsync("Pilih patch", "Patch PPF", {"*.ppf"})
        If path IsNot Nothing Then _model.SetPatch(path)
    End Sub

    Private Async Sub OnPickFolder(sender As Object, e As RoutedEventArgs)
        Dim folders = Await StorageProvider.OpenFolderPickerAsync(
            New FolderPickerOpenOptions With {.Title = "Pilih folder hasil"})
        Dim path = folders.FirstOrDefault()?.TryGetLocalPath()
        If path IsNot Nothing Then _model.SetOutputFolder(path)
    End Sub

    Private Async Function PickFileAsync(title As String, typeName As String, patterns As String()) As Task(Of String)
        Dim files = Await StorageProvider.OpenFilePickerAsync(
            New FilePickerOpenOptions With {
                .Title = title,
                .FileTypeFilter = {New FilePickerFileType(typeName) With {.Patterns = patterns},
                                   New FilePickerFileType("Semua file") With {.Patterns = {"*"}}}})
        Return files.FirstOrDefault()?.TryGetLocalPath()
    End Function

    Private Sub OnDropFiles(sender As Object, e As DragEventArgs)
        Dim files = e.DataTransfer.TryGetFiles()
        If files Is Nothing Then Return
        For Each dropped In files
            Dim path = dropped.TryGetLocalPath()
            If path IsNot Nothing AndAlso File.Exists(path) Then _model.SetDroppedFile(path)
        Next
    End Sub

    Private Async Sub OnStart(sender As Object, e As RoutedEventArgs)
        Await RunAsync(ignoreWarnings:=False)
    End Sub

    Private Async Sub OnForce(sender As Object, e As RoutedEventArgs)
        Await RunAsync(ignoreWarnings:=True)
    End Sub

    Private Async Function RunAsync(ignoreWarnings As Boolean) As Task
        Await _model.StartAsync(ignoreWarnings)
        If _closeWhenIdle Then Close()
    End Function

    Private Sub OnCancel(sender As Object, e As RoutedEventArgs)
        _model.Cancel()
    End Sub

    Private Sub OnDismiss(sender As Object, e As RoutedEventArgs)
        _model.DismissWarning()
    End Sub

    Private Async Sub OnOpenFolder(sender As Object, e As RoutedEventArgs)
        Dim folder = Path.GetDirectoryName(_model.OutputPath)
        Await Launcher.LaunchDirectoryInfoAsync(New DirectoryInfo(folder))
    End Sub

    ''' <summary>Kalau ditutup saat bekerja, hentikan dulu supaya file sementara terhapus.</summary>
    Protected Overrides Sub OnClosing(e As WindowClosingEventArgs)
        If _model.IsBusy Then
            e.Cancel = True
            _closeWhenIdle = True
            _model.Cancel()
        End If
        MyBase.OnClosing(e)
    End Sub
End Class
