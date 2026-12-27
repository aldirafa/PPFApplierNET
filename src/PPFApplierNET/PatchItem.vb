Imports System.IO
Imports PPFApplierNET.Core

''' <summary>Satu baris di daftar patch.</summary>
Public NotInheritable Class PatchItem
    Public ReadOnly Property FilePath As String
    Public ReadOnly Property Details As String
    ''' <summary>Isi file_id.diz, atau kosong.</summary>
    Public ReadOnly Property FileId As String
    Public ReadOnly Property HasUndo As Boolean

    ' Diisi ulang oleh MainViewModel setiap kali urutan berubah.
    Public Property Number As Integer
    Public Property CanMoveUp As Boolean
    Public Property CanMoveDown As Boolean

    Public ReadOnly Property Name As String
        Get
            Return Path.GetFileName(FilePath)
        End Get
    End Property

    Public Sub New(filePath As String)
        Me.FilePath = filePath
        Using patch As New PpfPatch(filePath)
            Dim description = If(patch.Description = "", Texts.NoDescription, patch.Description)
            Details = $"PPF {CInt(patch.Version)}.0 · {description}"
            FileId = If(patch.FileId, "").Trim()
            HasUndo = patch.HasUndo
        End Using
    End Sub
End Class
