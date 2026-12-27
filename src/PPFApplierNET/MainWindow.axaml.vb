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
        Dim paths = Await PickFilesAsync(Texts.ChooseImage, Texts.ImageFiles, {"*.bin", "*.iso", "*.img"}, several:=False)
        If paths.Length > 0 Then _model.SetImage(paths(0))
    End Sub

    Private Async Sub OnPickPatches(sender As Object, e As RoutedEventArgs)
        Dim paths = Await PickFilesAsync(Texts.AddPatches, Texts.PatchFiles, {"*.ppf"}, several:=True)
        If paths.Length > 0 Then _model.AddPatches(paths)
    End Sub

    Private Async Sub OnPickFolder(sender As Object, e As RoutedEventArgs)
        Dim folders = Await StorageProvider.OpenFolderPickerAsync(
            New FolderPickerOpenOptions With {.Title = Texts.ChooseFolder})
        Dim path = folders.FirstOrDefault()?.TryGetLocalPath()
        If path IsNot Nothing Then _model.SetOutputFolder(path)
    End Sub

    Private Async Function PickFilesAsync(title As String, typeName As String, patterns As String(),
                                          several As Boolean) As Task(Of String())
        Dim files = Await StorageProvider.OpenFilePickerAsync(
            New FilePickerOpenOptions With {
                .Title = title,
                .AllowMultiple = several,
                .FileTypeFilter = {New FilePickerFileType(typeName) With {.Patterns = patterns},
                                   New FilePickerFileType(Texts.AllFiles) With {.Patterns = {"*"}}}})
        Return LocalPaths(files)
    End Function

    Private Sub OnDropFiles(sender As Object, e As DragEventArgs)
        Dim files = e.DataTransfer.TryGetFiles()
        If files IsNot Nothing Then _model.AddDroppedFiles(LocalPaths(files).Where(AddressOf File.Exists))
    End Sub

    Private Shared Function LocalPaths(files As IEnumerable(Of IStorageItem)) As String()
        Return files.Select(Function(dropped) dropped.TryGetLocalPath()).
            Where(Function(path) path IsNot Nothing).ToArray()
    End Function

    Private Sub OnMoveUp(sender As Object, e As RoutedEventArgs)
        _model.MovePatch(PatchOf(sender), -1)
    End Sub

    Private Sub OnMoveDown(sender As Object, e As RoutedEventArgs)
        _model.MovePatch(PatchOf(sender), 1)
    End Sub

    Private Sub OnRemovePatch(sender As Object, e As RoutedEventArgs)
        _model.RemovePatch(PatchOf(sender))
    End Sub

    Private Shared Function PatchOf(sender As Object) As PatchItem
        Return DirectCast(DirectCast(sender, Button).DataContext, PatchItem)
    End Function

    Private Async Sub OnStart(sender As Object, e As RoutedEventArgs)
        Await _model.StartAsync()
        CloseIfRequested()
    End Sub

    Private Async Sub OnForce(sender As Object, e As RoutedEventArgs)
        Await _model.ContinueAnywayAsync()
        CloseIfRequested()
    End Sub

    Private Sub CloseIfRequested()
        If _closeWhenIdle Then Close()
    End Sub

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
