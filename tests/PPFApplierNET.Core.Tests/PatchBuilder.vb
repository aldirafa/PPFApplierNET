Imports System.IO
Imports System.Text

''' <summary>Merakit file PPF byte per byte untuk tes, tanpa memakai kode dari Core.</summary>
Friend Class PatchBuilder
    Public Property Version As Integer = 3
    Public Property Description As String = "Test patch"
    Public Property ImageType As Byte = 0
    Public Property Block As Byte()
    Public Property ImageSize As UInteger
    Public Property HasUndo As Boolean
    Public Property FileId As String
    Public ReadOnly Property Records As New List(Of (Offset As Long, Data As Byte(), Undo As Byte()))

    Public Function Build() As Byte()
        Dim output As New MemoryStream()
        Using w As New BinaryWriter(output, Encoding.Latin1)
            w.Write(Encoding.Latin1.GetBytes($"PPF{Version}0"))
            w.Write(CByte(Version - 1))
            w.Write(Encoding.Latin1.GetBytes(Description.PadRight(50)))
            If Version = 2 Then
                w.Write(ImageSize)
                w.Write(Block)
            ElseIf Version = 3 Then
                w.Write(ImageType)
                w.Write(If(Block Is Nothing, CByte(0), CByte(1)))
                w.Write(If(HasUndo, CByte(1), CByte(0)))
                w.Write(CByte(0))
                If Block IsNot Nothing Then w.Write(Block)
            End If
            For Each r In Records
                If Version = 3 Then w.Write(r.Offset) Else w.Write(CUInt(r.Offset))
                w.Write(CByte(r.Data.Length))
                w.Write(r.Data)
                If HasUndo Then w.Write(r.Undo)
            Next
            If FileId IsNot Nothing Then
                w.Write(Encoding.Latin1.GetBytes("@BEGIN_FILE_ID.DIZ" & FileId & "@END_FILE_ID.DIZ"))
                If Version = 2 Then w.Write(CUInt(FileId.Length)) Else w.Write(CUShort(FileId.Length))
            End If
        End Using
        Return output.ToArray()
    End Function
End Class

''' <summary>Folder sementara per tes, berisi image acak yang selalu sama (seed tetap).</summary>
Friend NotInheritable Class Workspace
    Implements IDisposable

    Public ReadOnly Property Folder As String = Directory.CreateTempSubdirectory("ppf-test-").FullName
    Public ReadOnly Property Image As Byte()
    Public ReadOnly Property ImagePath As String
    Public ReadOnly Property PatchPath As String
    Public ReadOnly Property OutputPath As String

    Public Sub New()
        Dim bytes(99_999) As Byte
        Call New Random(1234).NextBytes(bytes)
        Image = bytes
        ImagePath = Path.Combine(Folder, "game.img")
        PatchPath = Path.Combine(Folder, "patch.ppf")
        OutputPath = Path.Combine(Folder, "game-patched.img")
        File.WriteAllBytes(ImagePath, Image)
    End Sub

    Public Function Slice(offset As Integer, count As Integer) As Byte()
        Return Image.Skip(offset).Take(count).ToArray()
    End Function

    ''' <summary>Patch lengkap: record biasa, panjang 0, panjang 255, bertumpuk, dan di byte terakhir.</summary>
    Public Function NewPatch(version As Integer, Optional imageType As Byte = 0, Optional withBlock As Boolean = True,
                             Optional hasUndo As Boolean = False, Optional fileId As String = Nothing) As PatchBuilder
        Dim builder As New PatchBuilder With {.Version = version, .ImageType = imageType, .HasUndo = hasUndo,
                                              .FileId = fileId, .ImageSize = CUInt(Image.Length)}
        If withBlock AndAlso version > 1 Then builder.Block = Slice(If(imageType = 0, &H9320, &H80A0), 1024)

        Dim rng As New Random(99)
        Dim current = CType(Image.Clone(), Byte())
        For Each spot In {(0, 4), (500, 255), (700, 100), (2000, 0), (&H9320, 16), (50_000, 1), (99_990, 10)}
            Dim data(spot.Item2 - 1) As Byte
            rng.NextBytes(data)
            builder.Records.Add((CLng(spot.Item1), data, current.Skip(spot.Item1).Take(spot.Item2).ToArray()))
        Next
        Return builder
    End Function

    Public Sub Save(builder As PatchBuilder)
        File.WriteAllBytes(PatchPath, builder.Build())
    End Sub

    Public Sub Dispose() Implements IDisposable.Dispose
        Directory.Delete(Folder, True)
    End Sub
End Class
