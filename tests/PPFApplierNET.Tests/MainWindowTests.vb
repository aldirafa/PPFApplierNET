Imports System.IO
Imports System.Threading
Imports Avalonia
Imports Avalonia.Controls
Imports Avalonia.Headless
Imports Avalonia.Interactivity
Imports Avalonia.VisualTree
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
                model.AddDroppedFiles({ws.ImagePath})
                Assert.False(Find(Of Button)(window, "StartButton").IsEffectivelyEnabled)
                model.AddDroppedFiles({ws.PatchPath})
                Assert.True(Find(Of Button)(window, "StartButton").IsEffectivelyEnabled)
                Assert.Equal("game.img", Find(Of TextBox)(window, "ImageBox").Text)
                Assert.Equal({"patch.ppf"}, ShownPatches(window))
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
                model.AddPatches({ws.PatchPath})
                Assert.Equal("Info", model.Patches(0).FileId)
                Assert.True(Find(Of CheckBox)(window, "UndoBox").IsVisible)

                Dim patched = Path.Combine(ws.Folder, "game (patched).img")
                Assert.Equal("game (patched).img", Find(Of TextBox)(window, "OutputBox").Text)
                Assert.Equal(patched, model.OutputPath)
                Await Click(window, model, "StartButton")
                Assert.Equal("", model.ErrorText)
                Assert.True(Find(Of Border)(window, "SuccessPanel").IsVisible)
                Assert.NotEqual(ws.Image, File.ReadAllBytes(patched))

                model.SetImage(patched)
                Find(Of CheckBox)(window, "UndoBox").IsChecked = True
                Assert.Equal("Return to original", Find(Of Button)(window, "StartButton").Content)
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
                model.AddPatches({ws.PatchPath})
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
                model.AddPatches({ws.PatchPath})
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
                model.AddDroppedFiles({Path.Combine(ws.Folder, "game.CUE")})
                Assert.Contains(".cue", model.ErrorText)
                Assert.Equal("", model.ImagePath)

                File.WriteAllText(ws.PatchPath, "not a patch")
                model.AddPatches({ws.PatchPath})
                Assert.Contains("not a PPF", model.ErrorText)
                Assert.True(Find(Of Border)(window, "ErrorPanel").IsVisible)

                ws.Save(ws.NewPatch(3))
                model.SetImage(ws.ImagePath)
                model.AddPatches({ws.PatchPath})
                Assert.Equal("", model.ErrorText)

                Find(Of TextBox)(window, "OutputBox").Text = "game.img"
                Await Click(window, model, "StartButton")
                Assert.Contains("already exists", model.ErrorText)

                model.SetOutputFolder(Path.Combine(ws.Folder, "missing"))
                Await Click(window, model, "StartButton")
                Assert.Contains("Folder not found", model.ErrorText)
                Assert.Equal(ws.Image, File.ReadAllBytes(ws.ImagePath))
            End Function)
    End Function

    <Fact>
    Public Function Closing_while_busy_stops_and_cleans_up() As Task
        Return OnWindow(
            Async Function(window, model, ws)
                ws.Save(ws.NewPatch(3))
                model.SetImage(ws.ImagePath)
                model.AddPatches({ws.PatchPath})
                Dim closed = False
                AddHandler window.Closed, Sub() closed = True

                ' Ditutup tepat saat proses dimulai. Memeriksa setelah klik bisa telat, karena patch kecil cepat selesai.
                Dim wasHeld = False
                AddHandler model.PropertyChanged,
                    Sub()
                        If wasHeld OrElse Not model.IsBusy Then Return
                        window.Close()
                        wasHeld = Not closed
                    End Sub

                Find(Of Button)(window, "StartButton").RaiseEvent(New RoutedEventArgs(Button.ClickEvent))
                Await WaitUntil(Function() closed)
                Assert.True(wasHeld) ' ditahan sampai proses berhenti
                Assert.False(File.Exists(model.OutputPath))
                Assert.False(model.IsBusy)
                Assert.Empty(Directory.GetFiles(ws.Folder, "*.ppftmp"))
            End Function)
    End Function

    <Fact>
    Public Function Several_patches_are_listed_reordered_and_applied_in_order() As Task
        Return OnWindow(
            Async Function(window, model, ws)
                Dim first = SavePatch(ws, "first.ppf", {1, 1, 1})
                Dim second = SavePatch(ws, "second.ppf", {2, 2})
                model.SetImage(ws.ImagePath)
                model.AddPatches({second, first, first})
                Assert.Contains("first.ppf is already in the list", model.ErrorText)
                Assert.Equal({"second.ppf", "first.ppf"}, ShownPatches(window))
                Assert.Equal("Apply 2 patches", Find(Of Button)(window, "StartButton").Content)

                ClickInList(window, "Move down", row:=0)
                Assert.Equal({"first.ppf", "second.ppf"}, ShownPatches(window))
                Assert.Equal({1, 2}, model.Patches.Select(Function(item) item.Number))
                Assert.False(ListButtons(window, "Move up")(0).IsEffectivelyEnabled)
                Assert.False(ListButtons(window, "Move down")(1).IsEffectivelyEnabled)

                Dim output = model.OutputPath
                Await Click(window, model, "StartButton")
                Assert.Equal({2, 2, 1}, File.ReadAllBytes(output).Take(3).Select(Function(value) CInt(value)))

                ClickInList(window, "Remove", row:=0)
                Assert.Equal({"second.ppf"}, ShownPatches(window))
                Assert.Equal("Apply patch", Find(Of Button)(window, "StartButton").Content)
            End Function)
    End Function

    <Fact>
    Public Function Each_mismatched_patch_is_asked_about_separately() As Task
        Return OnWindow(
            Async Function(window, model, ws)
                Dim wrongBlock(1023) As Byte
                model.SetImage(ws.ImagePath)
                model.AddPatches({SavePatch(ws, "first.ppf", {1}, wrongBlock), SavePatch(ws, "second.ppf", {2}, wrongBlock)})
                Await Click(window, model, "StartButton")
                Assert.Contains("first.ppf", model.WarningTitle)
                Await Click(window, model, "ForceButton")
                Assert.Contains("second.ppf", model.WarningTitle)
                Assert.False(File.Exists(model.OutputPath))
                Await Click(window, model, "ForceButton")
                Assert.Equal("", model.WarningTitle)
                Assert.True(File.Exists(model.OutputPath))
            End Function)
    End Function

    <Fact>
    Public Function Undo_is_only_offered_for_a_single_patch() As Task
        Return OnWindow(
            Function(window, model, ws)
                ws.Save(ws.NewPatch(3, hasUndo:=True))
                model.SetImage(ws.ImagePath)
                model.AddPatches({ws.PatchPath})
                model.IsUndo = True
                Assert.Equal("game (original).img", model.OutputName)
                model.AddPatches({SavePatch(ws, "second.ppf", {2})})
                Assert.False(model.IsUndo)
                Assert.False(Find(Of CheckBox)(window, "UndoBox").IsVisible)
                Assert.Equal("game (patched).img", model.OutputName)
                Return Task.CompletedTask
            End Function)
    End Function

    <Fact>
    Public Function A_matching_cue_is_created() As Task
        Return OnWindow(
            Async Function(window, model, ws)
                File.WriteAllText(Path.Combine(ws.Folder, "game.cue"), "FILE ""game.img"" BINARY")
                ws.Save(ws.NewPatch(3))
                model.SetImage(ws.ImagePath)
                model.AddPatches({ws.PatchPath})
                Await Click(window, model, "StartButton")
                Assert.Contains(".cue file was created", model.SuccessText)
                Assert.Equal("FILE ""game (patched).img"" BINARY", File.ReadAllText(Path.Combine(ws.Folder, "game (patched).cue")))

                ' Nama yang .cue-nya sudah dipakai juga dilewati.
                File.Delete(model.OutputPath)
                model.SetImage(ws.ImagePath)
                Assert.Equal("game (patched 2).img", model.OutputName)
            End Function)
    End Function

    <Fact>
    Public Function The_window_can_be_shown_in_Indonesian() As Task
        Return OnWindow(
            Async Function(window, model, ws)
                ws.Save(ws.NewPatch(3))
                model.SetImage(ws.ImagePath)
                model.AddPatches({ws.PatchPath})
                Assert.Equal("Pasang patch", Find(Of Button)(window, "StartButton").Content)
                Assert.Equal("Tambah…", Find(Of Button)(window, "PatchButton").Content)
                Await Click(window, model, "StartButton")
                Assert.StartsWith("Selesai!", model.SuccessText)
            End Function, indonesian:=True)
    End Function

    Private Shared Function SavePatch(ws As Workspace, name As String, data As Byte(),
                                      Optional block As Byte() = Nothing) As String
        Dim builder As New PatchBuilder With {.Block = block}
        builder.Records.Add((0, data, Nothing))
        Dim target = Path.Combine(ws.Folder, name)
        File.WriteAllBytes(target, builder.Build())
        Return target
    End Function

    ''' <summary>Nama patch yang benar-benar tergambar di daftar, dari atas ke bawah.</summary>
    Private Shared Function ShownPatches(window As Window) As IEnumerable(Of String)
        window.UpdateLayout()
        Return Find(Of ItemsControl)(window, "PatchList").GetVisualDescendants().OfType(Of TextBlock)().
            Where(Function(block) block.Text IsNot Nothing AndAlso block.Text.EndsWith(".ppf")).
            Select(Function(block) block.Text).ToArray()
    End Function

    Private Shared Function ListButtons(window As Window, name As String) As Button()
        window.UpdateLayout()
        Return Find(Of ItemsControl)(window, "PatchList").GetVisualDescendants().OfType(Of Button)().
            Where(Function(target) Automation.AutomationProperties.GetName(target) = name).ToArray()
    End Function

    Private Shared Sub ClickInList(window As Window, name As String, row As Integer)
        Dim target = ListButtons(window, name)(row)
        Assert.True(target.IsEffectivelyEnabled, $"{name} cannot be clicked")
        target.RaiseEvent(New RoutedEventArgs(Button.ClickEvent))
    End Sub

    Private Shared Function OnWindow(test As Func(Of MainWindow, MainViewModel, Workspace, Task),
                                     Optional indonesian As Boolean = False) As Task
        Return Session.Dispatch(
            Async Function() As Task(Of Boolean)
                Texts.IsIndonesian = indonesian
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
