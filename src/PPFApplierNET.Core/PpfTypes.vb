Public Enum PpfVersion
    Ppf1 = 1
    Ppf2 = 2
    Ppf3 = 3
End Enum

''' <summary>Menentukan letak blok validasi di dalam image (khusus PPF3).</summary>
Public Enum PpfImageType As Byte
    Bin = 0
    Gi = 1
End Enum

''' <summary>Tanda bahwa patch mungkin bukan untuk image ini.</summary>
<Flags>
Public Enum PpfWarnings
    None = 0
    ''' <summary>Ukuran image beda dari yang dicatat patch (PPF2).</summary>
    SizeMismatch = 1
    ''' <summary>1024 byte blok validasi tidak cocok (PPF2/PPF3).</summary>
    BlockMismatch = 2
    ''' <summary>Patch menulis melewati akhir image, jadi file akan membesar.</summary>
    WritesPastEnd = 4
End Enum

''' <summary>Satu potongan data yang harus ditulis di Offset.</summary>
Public NotInheritable Class PpfRecord
    Public ReadOnly Property Offset As Long
    Public ReadOnly Property Data As Byte()
    ''' <summary>Data asli sebelum di-patch. Nothing kalau patch tidak punya data undo.</summary>
    Public ReadOnly Property UndoData As Byte()

    Public Sub New(offset As Long, data As Byte(), undoData As Byte())
        Me.Offset = offset
        Me.Data = data
        Me.UndoData = undoData
    End Sub
End Class

''' <summary>File patch bukan PPF, rusak, atau terpotong.</summary>
Public Class PpfFormatException
    Inherits Exception

    ''' <summary>File patch yang bermasalah, kalau diketahui.</summary>
    Public Property PatchPath As String

    Public Sub New(message As String)
        MyBase.New(message)
    End Sub
End Class

''' <summary>Patch valid, tapi tampaknya bukan untuk image ini. Lihat Warnings.</summary>
Public Class PpfValidationException
    Inherits Exception

    Public ReadOnly Property Warnings As PpfWarnings
    Public ReadOnly Property PatchPath As String

    Public Sub New(warnings As PpfWarnings, patchPath As String)
        MyBase.New($"The patch does not match this image: {warnings}.")
        Me.Warnings = warnings
        Me.PatchPath = patchPath
    End Sub
End Class
