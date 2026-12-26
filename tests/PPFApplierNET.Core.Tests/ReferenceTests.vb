Imports System.IO
Imports System.Runtime.InteropServices
Imports Xunit

''' <summary>Tes yang butuh compiler C. Ditandai "skipped" (bukan lulus) kalau cc tidak ada.</summary>
Friend NotInheritable Class ReferenceTheoryAttribute
    Inherits TheoryAttribute

    Public Sub New()
        If ReferenceTool.CompilerPath Is Nothing Then Skip = "C compiler (cc) not found"
    End Sub
End Class

''' <summary>Meng-compile kode C asli sekali, lalu menjalankannya.</summary>
Friend Module ReferenceTool
    Public ReadOnly CompilerPath As String =
        If(RuntimeInformation.IsOSPlatform(OSPlatform.Windows), Nothing,
           {"/usr/bin/cc", "/usr/local/bin/cc"}.FirstOrDefault(AddressOf File.Exists))

    Private ReadOnly Executable As New Lazy(Of String)(AddressOf Compile)

    Private Function Compile() As String
        Dim target = Path.Combine(AppContext.BaseDirectory, "reference", "harness")
        ' Sanitizer menghentikan program C kalau ada akses memori yang salah, jadi hasilnya bisa dipercaya.
        Dim code = Execute(CompilerPath, {"-w", "-g", "-fsanitize=address,undefined", "-fno-sanitize-recover=all",
                                          "-D_FILE_OFFSET_BITS=64", "-D_LARGEFILE64_SOURCE",
                                          "-o", target, target & ".c"})
        Assert.Equal(0, code)
        Return target
    End Function

    Public Function Run(mode As String, imagePath As String, patchPath As String) As Integer
        Return Execute(Executable.Value, {mode, imagePath, patchPath})
    End Function

    Private Function Execute(program As String, arguments As String()) As Integer
        Dim info As New ProcessStartInfo(program) With {.RedirectStandardInput = True, .RedirectStandardOutput = True}
        For Each argument In arguments
            info.ArgumentList.Add(argument)
        Next
        Using process = Diagnostics.Process.Start(info)
            Try
                process.StandardInput.Write("yyyy") ' jawab "ya" untuk setiap pertanyaan "continue?"
                process.StandardInput.Close()
            Catch ex As IOException
                ' Program sudah selesai tanpa membaca input.
            End Try
            Dim drain = process.StandardOutput.ReadToEndAsync()
            If Not process.WaitForExit(10_000) Then
                process.Kill()
                Throw New TimeoutException($"{program} did not finish.")
            End If
            drain.Wait()
            Return process.ExitCode
        End Using
    End Function
End Module

''' <summary>Hasil VB.NET harus sama persis, byte per byte, dengan kode C asli.</summary>
Public Class ReferenceTests
    <ReferenceTheory>
    <InlineData(1, 0, False, False, Nothing)>
    <InlineData(2, 0, True, False, Nothing)>
    <InlineData(2, 0, True, False, "Hello from PPF2")>
    <InlineData(3, 0, False, False, Nothing)>
    <InlineData(3, 0, True, False, "Hello from PPF3")>
    <InlineData(3, 1, True, False, Nothing)>
    <InlineData(3, 0, True, True, "With undo")>
    Public Sub Apply_matches_the_original_C_code(version As Integer, imageType As Integer, withBlock As Boolean,
                                                 hasUndo As Boolean, fileId As String)
        Using ws As New Workspace()
            ws.Save(ws.NewPatch(version, CByte(imageType), withBlock, hasUndo, fileId))
            AssertSameAsC(ws, "apply", ignoreWarnings:=False)
        End Using
    End Sub

    <ReferenceTheory>
    <InlineData(2)>
    <InlineData(3)>
    Public Sub Forced_apply_matches_the_original_C_code(version As Integer)
        Using ws As New Workspace()
            Dim patch = ws.NewPatch(version)
            patch.Block(0) = CByte(patch.Block(0) Xor 1)
            patch.ImageSize += 1UI
            patch.Records.Add((110_000, {1, 2, 3}, Nothing)) ' melewati akhir image
            ws.Save(patch)
            AssertSameAsC(ws, "apply", ignoreWarnings:=True)
        End Using
    End Sub

    <ReferenceTheory>
    <InlineData("With undo")>
    <InlineData(Nothing)>
    Public Sub Undo_matches_the_original_C_code(fileId As String)
        Using ws As New Workspace()
            ws.Save(ws.NewPatch(3, hasUndo:=True, fileId:=fileId))
            Dim patched = Path.Combine(ws.Folder, "patched.img")
            PpfApplier.Apply(ws.ImagePath, ws.PatchPath, patched)
            File.Move(patched, ws.ImagePath, overwrite:=True)
            AssertSameAsC(ws, "undo", ignoreWarnings:=False)
        End Using
    End Sub

    Private Shared Sub AssertSameAsC(ws As Workspace, mode As String, ignoreWarnings As Boolean)
        Dim copy = Path.Combine(ws.Folder, "c.img")
        File.Copy(ws.ImagePath, copy)
        Assert.Equal(0, ReferenceTool.Run(mode, copy, ws.PatchPath))

        If mode = "undo" Then
            PpfApplier.Undo(ws.ImagePath, ws.PatchPath, ws.OutputPath, ignoreWarnings)
        Else
            PpfApplier.Apply(ws.ImagePath, ws.PatchPath, ws.OutputPath, ignoreWarnings)
        End If

        Dim expected = File.ReadAllBytes(copy)
        Assert.NotEqual(File.ReadAllBytes(ws.ImagePath), expected) ' pastikan C memang mengubah sesuatu
        Assert.Equal(expected, File.ReadAllBytes(ws.OutputPath))
    End Sub
End Class
