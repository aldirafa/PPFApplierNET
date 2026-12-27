Imports System.IO
Imports Xunit

Public Class MultiplePatchTests
    <Fact>
    Public Sub Patches_are_applied_in_order()
        Using ws As New Workspace()
            Dim first = SavePatch(ws, "a.ppf", {1, 1, 1})
            Dim second = SavePatch(ws, "b.ppf", {2, 2})
            Assert.Equal({2, 2, 1}, ApplyAll(ws, "ab.img", first, second))
            Assert.Equal({1, 1, 1}, ApplyAll(ws, "ba.img", second, first))
        End Using
    End Sub

    <Fact>
    Public Sub A_patch_made_for_the_result_so_far_is_accepted()
        Using ws As New Workspace()
            ' Patch kedua hanya cocok dengan image yang sudah berisi patch pertama.
            Dim first = SavePatch(ws, "a.ppf", {1, 1, 1}, offset:=&H9320)
            Dim block = ws.Slice(&H9320, 1024)
            For i = 0 To 2
                block(i) = 1
            Next
            Dim second = SavePatch(ws, "b.ppf", {2}, block:=block)

            Assert.Equal(CByte(2), ApplyAll(ws, "ok.img", first, second)(0))
            Dim ex = Assert.Throws(Of PpfValidationException)(Sub() ApplyAll(ws, "wrong.img", second, first))
            Assert.Equal(second, ex.PatchPath)
        End Using
    End Sub

    <Fact>
    Public Sub A_patch_made_for_the_original_is_accepted_after_another()
        Using ws As New Workspace()
            ' Patch pertama mengubah area yang diperiksa patch kedua.
            Dim block = ws.Slice(&H9320, 1024)
            Dim first = SavePatch(ws, "a.ppf", {CByte(block(0) Xor 1)}, offset:=&H9320, block:=block)
            Dim second = SavePatch(ws, "b.ppf", {2}, block:=block)
            Assert.Equal(CByte(2), ApplyAll(ws, "out.img", first, second)(0))
        End Using
    End Sub

    <Fact>
    Public Sub Accepting_one_mismatch_does_not_accept_the_next()
        Using ws As New Workspace()
            Dim wrongBlock(1023) As Byte
            Dim first = SavePatch(ws, "a.ppf", {1}, block:=wrongBlock)
            Dim second = SavePatch(ws, "b.ppf", {2}, block:=wrongBlock)
            Dim output = Path.Combine(ws.Folder, "out.img")

            Dim ex = Assert.Throws(Of PpfValidationException)(
                Sub() PpfApplier.Apply(ws.ImagePath, {first, second}, output, {first}))
            Assert.Equal(second, ex.PatchPath)
            Assert.False(File.Exists(output))
            Assert.Empty(Directory.GetFiles(ws.Folder, "*.ppftmp"))

            PpfApplier.Apply(ws.ImagePath, {first, second}, output, {first, second})
            Assert.True(File.Exists(output))
        End Using
    End Sub

    <Fact>
    Public Sub A_damaged_patch_is_named_and_nothing_is_written()
        Using ws As New Workspace()
            Dim first = SavePatch(ws, "a.ppf", {1})
            Dim damaged = SavePatch(ws, "b.ppf", {2, 2})
            File.WriteAllBytes(damaged, File.ReadAllBytes(damaged).SkipLast(1).ToArray())
            Dim ex = Assert.Throws(Of PpfFormatException)(Sub() ApplyAll(ws, "out.img", first, damaged))
            Assert.Equal(damaged, ex.PatchPath)
            Assert.False(File.Exists(Path.Combine(ws.Folder, "out.img")))
        End Using
    End Sub

    Private Shared Function SavePatch(ws As Workspace, name As String, data As Byte(),
                                      Optional offset As Long = 0, Optional block As Byte() = Nothing) As String
        Dim builder As New PatchBuilder With {.Block = block}
        builder.Records.Add((offset, data, Nothing))
        Dim target = Path.Combine(ws.Folder, name)
        File.WriteAllBytes(target, builder.Build())
        Return target
    End Function

    ''' <summary>Mengembalikan 3 byte pertama dari hasilnya.</summary>
    Private Shared Function ApplyAll(ws As Workspace, name As String, ParamArray patches As String()) As Byte()
        Dim output = Path.Combine(ws.Folder, name)
        PpfApplier.Apply(ws.ImagePath, patches, output, Array.Empty(Of String)())
        Return File.ReadAllBytes(output).Take(3).ToArray()
    End Function
End Class
