Imports System.IO
Imports System.Threading
Imports Xunit

Public Class PpfApplierTests
    <Fact>
    Public Sub Reads_the_patch_information()
        Using ws As New Workspace()
            ws.Save(ws.NewPatch(3, imageType:=1, hasUndo:=True, fileId:="Hello"))
            Using patch As New PpfPatch(ws.PatchPath)
                Assert.Equal(PpfVersion.Ppf3, patch.Version)
                Assert.Equal("Test patch", patch.Description)
                Assert.Equal("Hello", patch.FileId)
                Assert.Equal(PpfImageType.Gi, patch.ImageType)
                Assert.True(patch.HasUndo)
                Assert.Equal(7, patch.ReadRecords().Count())
            End Using
        End Using
    End Sub

    <Fact>
    Public Sub Apply_leaves_the_original_image_untouched()
        Using ws As New Workspace()
            ws.Save(ws.NewPatch(3))
            PpfApplier.Apply(ws.ImagePath, ws.PatchPath, ws.OutputPath)
            Assert.Equal(ws.Image, File.ReadAllBytes(ws.ImagePath))
            Assert.Equal(3, Directory.GetFiles(ws.Folder).Length) ' tidak ada file sementara tersisa
        End Using
    End Sub

    <Fact>
    Public Sub Apply_works_on_a_read_only_image()
        Using ws As New Workspace()
            ws.Save(ws.NewPatch(3))
            File.SetAttributes(ws.ImagePath, FileAttributes.ReadOnly)
            PpfApplier.Apply(ws.ImagePath, ws.PatchPath, ws.OutputPath)
            Assert.True(File.Exists(ws.OutputPath))
            File.SetAttributes(ws.ImagePath, FileAttributes.Normal)
        End Using
    End Sub

    <Fact>
    Public Sub Mismatches_are_reported_and_nothing_is_written()
        Using ws As New Workspace()
            Dim patch = ws.NewPatch(2)
            patch.ImageSize += 1UI
            patch.Block(5) = CByte(patch.Block(5) Xor 1)
            patch.Records.Add((200_000, {1}, Nothing))
            ws.Save(patch)

            Dim expected = PpfWarnings.SizeMismatch Or PpfWarnings.BlockMismatch Or PpfWarnings.WritesPastEnd
            Assert.Equal(expected, PpfApplier.Check(ws.ImagePath, ws.PatchPath))
            Dim ex = Assert.Throws(Of PpfValidationException)(
                Sub() PpfApplier.Apply(ws.ImagePath, ws.PatchPath, ws.OutputPath))
            Assert.Equal(expected, ex.Warnings)
            AssertNothingWritten(ws)
        End Using
    End Sub

    ''' <summary>Di versi C, patch terpotong bisa membuat loop yang nyaris tidak berhenti.</summary>
    <Theory>
    <InlineData(1)>
    <InlineData(2)>
    <InlineData(3)>
    Public Sub Truncated_patches_are_rejected_at_every_length(version As Integer)
        Using ws As New Workspace()
            Dim builder = ws.NewPatch(version)
            Dim whole = builder.Build()

            ' Memotong tepat di batas record menghasilkan patch yang sah, jadi posisi itu dilewati.
            Dim boundaries As New HashSet(Of Integer)
            Dim position = whole.Length
            For Each r In Enumerable.Reverse(builder.Records)
                position -= If(version = 3, 9, 5) + r.Data.Length
                boundaries.Add(position)
            Next
            boundaries.Remove(position) ' nol record: tetap harus ditolak

            For length = 0 To whole.Length - 1
                If boundaries.Contains(length) Then Continue For
                File.WriteAllBytes(ws.PatchPath, whole.Take(length).ToArray())
                Assert.Throws(Of PpfFormatException)(
                    Sub() PpfApplier.Apply(ws.ImagePath, ws.PatchPath, ws.OutputPath, ignoreWarnings:=True))
            Next
            AssertNothingWritten(ws)
        End Using
    End Sub

    <Fact>
    Public Sub Negative_offsets_are_rejected()
        Using ws As New Workspace()
            Dim patch = ws.NewPatch(3)
            patch.Records.Add((-1, {1}, Nothing))
            ws.Save(patch)
            Assert.Throws(Of PpfFormatException)(Function() PpfApplier.Check(ws.ImagePath, ws.PatchPath))
        End Using
    End Sub

    <Theory>
    <InlineData(1, 3_000_000_000L)>
    <InlineData(3, 5_000_000_000L)>
    Public Sub Large_offsets_are_read_correctly(version As Integer, offset As Long)
        Dim builder As New PatchBuilder With {.Version = version}
        builder.Records.Add((offset, {7}, Nothing))
        Using patch As New PpfPatch(New MemoryStream(builder.Build()))
            Assert.Equal(offset, patch.ReadRecords().Single().Offset)
        End Using
    End Sub

    <Fact>
    Public Sub Undo_restores_the_original_image()
        Using ws As New Workspace()
            Dim patch = ws.NewPatch(3, hasUndo:=True)
            patch.Records.RemoveAt(2) ' record yang bertumpuk tidak bisa dibatalkan dengan urutan maju
            ws.Save(patch)
            Dim restored = Path.Combine(ws.Folder, "restored.img")
            PpfApplier.Apply(ws.ImagePath, ws.PatchPath, ws.OutputPath)
            PpfApplier.Undo(ws.OutputPath, ws.PatchPath, restored)
            Assert.Equal(ws.Image, File.ReadAllBytes(restored))
        End Using
    End Sub

    <Fact>
    Public Sub Undo_needs_undo_data()
        Using ws As New Workspace()
            ws.Save(ws.NewPatch(3))
            Assert.Throws(Of InvalidOperationException)(
                Sub() PpfApplier.Undo(ws.ImagePath, ws.PatchPath, ws.OutputPath))
            AssertNothingWritten(ws)
        End Using
    End Sub

    <Fact>
    Public Sub An_existing_output_file_is_never_overwritten()
        Using ws As New Workspace()
            ws.Save(ws.NewPatch(3))
            File.WriteAllText(ws.OutputPath, "keep me")
            Assert.Throws(Of IOException)(Sub() PpfApplier.Apply(ws.ImagePath, ws.PatchPath, ws.OutputPath))
            Assert.Equal("keep me", File.ReadAllText(ws.OutputPath))
        End Using
    End Sub

    <Fact>
    Public Sub Cancelling_during_writing_leaves_no_files_behind()
        Using ws As New Workspace(), source As New CancellationTokenSource()
            ws.Save(ws.NewPatch(3))
            Dim progress As New ImmediateProgress(Sub(value) source.Cancel())
            Assert.Throws(Of OperationCanceledException)(
                Sub() PpfApplier.Apply(ws.ImagePath, ws.PatchPath, ws.OutputPath,
                                       progress:=progress, cancellationToken:=source.Token))
            AssertNothingWritten(ws)
        End Using
    End Sub

    <Fact>
    Public Sub Progress_ends_at_one()
        Using ws As New Workspace()
            ws.Save(ws.NewPatch(3))
            Dim values As New List(Of Double)
            PpfApplier.Apply(ws.ImagePath, ws.PatchPath, ws.OutputPath,
                             progress:=New ImmediateProgress(AddressOf values.Add))
            Assert.Equal(1.0, values.Last())
        End Using
    End Sub

    Private Shared Sub AssertNothingWritten(ws As Workspace)
        Assert.Equal({ws.ImagePath, ws.PatchPath}.Order(), Directory.GetFiles(ws.Folder).Order())
        Assert.Equal(ws.Image, File.ReadAllBytes(ws.ImagePath))
    End Sub

    ''' <summary>Progress(Of T) bawaan melapor dari thread lain; versi ini langsung.</summary>
    Private Class ImmediateProgress
        Implements IProgress(Of Double)

        Private ReadOnly _action As Action(Of Double)

        Public Sub New(action As Action(Of Double))
            _action = action
        End Sub

        Public Sub Report(value As Double) Implements IProgress(Of Double).Report
            _action(value)
        End Sub
    End Class
End Class
