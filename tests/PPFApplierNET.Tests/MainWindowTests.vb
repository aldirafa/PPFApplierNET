Imports System.IO
Imports System.Threading
Imports Avalonia
Imports Avalonia.Controls
Imports Avalonia.Headless
Imports Avalonia.Interactivity
Imports Xunit

''' <summary>Menjalankan jendela aslinya tanpa layar, lalu menekan tombolnya seperti pengguna.</summary>
Public Class MainWindowTests
    Private Shared ReadOnly Session As HeadlessUnitTestSession = HeadlessUnitTestSession.StartNew(GetType(TestApp))

    Public Class TestApp
        Public Shared Function BuildAvaloniaApp() As AppBuilder
            Return AppBuilder.Configure(Of App)().UseHeadless(New AvaloniaHeadlessPlatformOptions())
        End Function
    End Class

    <Fact>
    Public Function Nothing_can_start_until_both_files_are_chosen() As Task
        Return OnWindow(
            Function(window, model, ws)
                ws.Save(ws.NewPatch(3))
                Assert.False(Find(Of Button)(window, "StartButton").IsEffectivelyEnabled)
                model.SetDroppedFile(ws.ImagePath)
                Assert.False(Find(Of Button)(window, "StartButton").IsEffectivelyEnabled)
                model.SetDroppedFile(ws.PatchPath)
                Assert.True(Find(Of Button)(window, "StartButton").IsEffectivelyEnabled)
                Assert.Equal("game.img", Find(Of TextBox)(window, "ImageBox").Text)
                Assert.Equal("patch.ppf", Find(Of TextBox)(window, "PatchBox").Text)
                Return Task.CompletedTask
            End Function)
    End Function

    <Fact>
    Public Function Apply_then_undo_restores_the_image() As Task
        Return OnWindow(
            Async Function(window, model, ws)
                Dim patch = ws.NewPatch(3, hasUndo:=True, fileId:="Info")
                patch.Records.RemoveAt(2) ' record bertumpuk tidak bisa dibatalkan dengan urutan maju
                ws.Save(patch)
                model.SetImage(ws.ImagePath)
                model.SetPatch(ws.PatchPath)
                Assert.True(Find(Of Border)(window, "PatchInfo").IsVisible)

                Dim patched = Path.Combine(ws.Folder, "game (patched).img")
                Assert.Equal("game (patched).img", Find(Of TextBox)(window, "OutputBox").Text)
                Assert.Equal(patched, model.OutputPath)
                Await Click(window, model, "StartButton")
                Assert.Equal("", model.ErrorText)
                Assert.True(Find(Of Border)(window, "SuccessPanel").IsVisible)
                Assert.NotEqual(ws.Image, File.ReadAllBytes(patched))

                model.SetImage(patched)
                Find(Of CheckBox)(window, "UndoBox").IsChecked = True
                Assert.Equal("Kembalikan ke asli", Find(Of Button)(window, "StartButton").Content)
                Dim restored = model.OutputPath
                Await Click(window, model, "StartButton")
                Assert.Equal("", model.ErrorText)
                Assert.Equal(ws.Image, File.ReadAllBytes(restored))
            End Function)
    End Function

    <Fact>
    Public Function A_mismatch_asks_before_continuing() As Task
        Return OnWindow(
            Async Function(window, model, ws)
                Dim patch = ws.NewPatch(2)
                patch.ImageSize += 1UI
                ws.Save(patch)
                model.SetImage(ws.ImagePath)
                model.SetPatch(ws.PatchPath)
                Await Click(window, model, "StartButton")
                Assert.True(Find(Of Border)(window, "WarningPanel").IsVisible)
                Assert.False(Find(Of Button)(window, "StartButton").IsEffectivelyEnabled)
                Assert.False(File.Exists(model.OutputPath))

                Await Click(window, model, "ForceButton")
                Assert.False(Find(Of Border)(window, "WarningPanel").IsVisible)
                Assert.NotEqual("", model.SuccessText)
                Assert.True(File.Exists(model.OutputPath))
            End Function)
    End Function

    <Fact>
    Public Function Dismissing_a_warning_writes_nothing() As Task
        Return OnWindow(
            Async Function(window, model, ws)
                Dim patch = ws.NewPatch(2)
                patch.ImageSize += 1UI
                ws.Save(patch)
                model.SetImage(ws.ImagePath)
                model.SetPatch(ws.PatchPath)
                Await Click(window, model, "StartButton")
                Await Click(window, model, "DismissButton")
                Assert.False(Find(Of Border)(window, "WarningPanel").IsVisible)
                Assert.False(File.Exists(model.OutputPath))
            End Function)
    End Function

    <Fact>
    Public Function Problems_are_explained() As Task
        Return OnWindow(
            Async Function(window, model, ws)
                model.SetDroppedFile(Path.Combine(ws.Folder, "game.CUE"))
                Assert.Contains(".cue", model.ErrorText)
                Assert.Equal("", model.ImagePath)

                File.WriteAllText(ws.PatchPath, "not a patch")
                model.SetPatch(ws.PatchPath)
                Assert.Contains("bukan PPF", model.ErrorText)
                Assert.True(Find(Of Border)(window, "ErrorPanel").IsVisible)

                ws.Save(ws.NewPatch(3))
                model.SetImage(ws.ImagePath)
                model.SetPatch(ws.PatchPath)
                Assert.Equal("", model.ErrorText)

                Find(Of TextBox)(window, "OutputBox").Text = "game.img"
                Await Click(window, model, "StartButton")
                Assert.Contains("sudah ada", model.ErrorText)

                model.SetOutputFolder(Path.Combine(ws.Folder, "missing"))
                Await Click(window, model, "StartButton")
                Assert.Contains("Folder tidak ditemukan", model.ErrorText)
                Assert.Equal(ws.Image, File.ReadAllBytes(ws.ImagePath))
            End Function)
    End Function

    <Fact>
    Public Function Closing_while_busy_stops_and_cleans_up() As Task
        Return OnWindow(
            Async Function(window, model, ws)
                ws.Save(ws.NewPatch(3))
                model.SetImage(ws.ImagePath)
                model.SetPatch(ws.PatchPath)
                Dim closed = False
                AddHandler window.Closed, Sub() closed = True

                Find(Of Button)(window, "StartButton").RaiseEvent(New RoutedEventArgs(Button.ClickEvent))
                Assert.True(model.IsBusy)
                window.Close()
                Assert.False(closed) ' ditahan sampai proses berhenti
                Await WaitUntil(Function() closed)
                Assert.False(model.IsBusy)
                Assert.Empty(Directory.GetFiles(ws.Folder, "*.ppftmp"))
            End Function)
    End Function

    Private Shared Function OnWindow(test As Func(Of MainWindow, MainViewModel, Workspace, Task)) As Task
        Return Session.Dispatch(
            Async Function() As Task(Of Boolean)
                Using ws As New Workspace()
                    Dim window As New MainWindow()
                    window.Show()
                    Await test(window, DirectCast(window.DataContext, MainViewModel), ws)
                    window.Close()
                End Using
                Return True
            End Function, CancellationToken.None)
    End Function

    Private Shared Function Find(Of T As Control)(window As Window, name As String) As T
        Dim control = window.FindControl(Of T)(name)
        Assert.NotNull(control)
        Return control
    End Function

    Private Shared Async Function Click(window As Window, model As MainViewModel, name As String) As Task
        Dim target = Find(Of Button)(window, name)
        Assert.True(target.IsEffectivelyVisible AndAlso target.IsEffectivelyEnabled, $"{name} cannot be clicked")
        target.RaiseEvent(New RoutedEventArgs(Button.ClickEvent))
        Await WaitUntil(Function() model.IsIdle)
    End Function

    Private Shared Async Function WaitUntil(condition As Func(Of Boolean)) As Task
        Dim timer = Stopwatch.StartNew()
        While Not condition()
            Assert.True(timer.Elapsed < TimeSpan.FromSeconds(10), "Timed out")
            Await Task.Delay(10)
        End While
    End Function
End Class
